using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Infrastructure.Helpers;

namespace vinho_backend.Infrastructure.Services.RAGs
{
	public class EmbeddingService : IEmbeddingService
	{
		private readonly IConfiguration _configuration;
		private readonly ILogger<EmbeddingService> _logger;
		private readonly HttpClient _httpClient;
		private readonly string _projectId;
		private readonly string _location;
		private readonly string _modelId;
		private readonly int? _expectedDimension;

		// runtime config for retries
		private readonly int _maxAttempts;
		private readonly int _initialBackoffMs;
		private readonly int _maxBackoffMs;

		public EmbeddingService(IConfiguration configuration, ILogger<EmbeddingService> logger, HttpClient? httpClient = null)
		{
			_configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
			_logger = logger ?? throw new ArgumentNullException(nameof(logger));
			_httpClient = httpClient ?? new HttpClient();

			_projectId = _configuration["VertexAI:ProjectId"] ?? throw new ArgumentNullException("VertexAI:ProjectId not configured");
			_location = _configuration["VertexAI:Location"] ?? "asia-southeast1";
			_modelId = _configuration["VertexAI:EmbeddingModel"] ?? "text-embedding-004";

			if (int.TryParse(_configuration["VertexAI:EmbeddingDimension"], out var dim))
				_expectedDimension = dim;

			_maxAttempts = int.TryParse(_configuration["Jobs:Indexing:EmbeddingMaxAttempts"], out var ma) ? Math.Max(1, ma) : 5;
			_initialBackoffMs = int.TryParse(_configuration["Jobs:Indexing:EmbeddingInitialBackoffMs"], out var ib) ? Math.Max(100, ib) : 1000;
			_maxBackoffMs = int.TryParse(_configuration["Jobs:Indexing:EmbeddingMaxBackoffMs"], out var mb) ? Math.Max(1000, mb) : 60000;

			_logger.LogInformation("EmbeddingService initialized for model '{Model}' in {Location}", _modelId, _location);
		}

		public async Task<List<float>?> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
		{
			var res = await GetEmbeddingsAsync(new[] { text }, cancellationToken);
			return res?.FirstOrDefault() ?? null;
		}

		public async Task<List<List<float>?>?> GetEmbeddingsAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default)
		{
			var textList = texts?.Where(t => t != null).Select(t => t ?? string.Empty).ToList() ?? [];
			if (textList.Count == 0) return [];

			// Build request url
			var url = $"https://{_location}-aiplatform.googleapis.com/v1/projects/{_projectId}/locations/{_location}/publishers/google/models/{_modelId}:predict";

			int attempt = 0;
			int backoff = _initialBackoffMs;

			while (true)
			{
				cancellationToken.ThrowIfCancellationRequested();
				attempt++;

				try
				{
					var accessToken = await VertexAiHelpers.GetAccessTokenAsync(cancellationToken);
					_httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

					var instances = textList.Select(t => new { content = t }).ToArray();
					var requestBody = new { instances };
					var json = JsonSerializer.Serialize(requestBody);
					using var content = new StringContent(json, Encoding.UTF8, "application/json");

					_logger.LogDebug("Requesting batch embeddings for {Count} texts to {Url}", textList.Count, url);
					using var resp = await _httpClient.PostAsync(url, content, cancellationToken);
					var respText = await resp.Content.ReadAsStringAsync(cancellationToken);

					if (!resp.IsSuccessStatusCode)
					{
						// handle 429/503 specially to backoff and retry
						_logger.LogWarning("Embedding batch request failed {StatusCode}: {Response}", resp.StatusCode, VertexAiHelpers.Truncate(respText, 2000));

						if ((int)resp.StatusCode == 429 || (int)resp.StatusCode == 503)
						{
							// check Retry-After header
							TimeSpan wait = TimeSpan.FromMilliseconds(backoff);
							if (resp.Headers?.RetryAfter != null)
							{
								if (resp.Headers.RetryAfter.Delta.HasValue)
									wait = resp.Headers.RetryAfter.Delta.Value;
								else if (!string.IsNullOrEmpty(resp.Headers.RetryAfter.Date.ToString()))
									wait = resp.Headers.RetryAfter.Date.Value - DateTimeOffset.UtcNow;
							}

							if (attempt >= _maxAttempts)
							{
								_logger.LogError("Embedding batch reached max attempts ({Max}). Giving up this batch.", _maxAttempts);
								return null;
							}

							_logger.LogWarning("EmbeddingService transient error (status {Status}). Backing off for {Wait} and will retry (attempt {Attempt}/{Max}).", resp.StatusCode, wait, attempt, _maxAttempts);
							await Task.Delay(wait, cancellationToken);
							backoff = Math.Min(backoff * 2, _maxBackoffMs);
							continue;
						}

						// non-transient failure: return null
						_logger.LogError("EmbeddingService non-retryable error: {Status}. Response: {Resp}", resp.StatusCode, VertexAiHelpers.Truncate(respText, 2000));
						return null;
					}

					// success path
					using var doc = JsonDocument.Parse(respText);
					if (!doc.RootElement.TryGetProperty("predictions", out var preds) || preds.ValueKind != JsonValueKind.Array)
					{
						_logger.LogError("Embedding response missing 'predictions' or unexpected format. Raw: {Raw}", VertexAiHelpers.Truncate(respText, 2000));
						return null;
					}

					var results = new List<List<float>?>();
					foreach (var pred in preds.EnumerateArray())
					{
						// attempt to extract numeric array
						List<float>? vector = null;
						foreach (var name in new[] { "embedding", "output", "embeddings", "values" })
						{
							if (pred.TryGetProperty(name, out var prop))
							{
								vector = VertexAiHelpers.TryExtractFloatArray(prop);
								if (vector != null && vector.Count > 0) break;
							}
						}

						if (vector == null)
						{
							vector = VertexAiHelpers.FindFirstNumericArray(pred);
						}

						if (vector == null || vector.Count == 0)
						{
							_logger.LogWarning("EmbeddingService: could not parse embedding for one prediction. Raw prediction: {Pred}", VertexAiHelpers.Truncate(pred.ToString(), 1000));
							results.Add(null);
						}
						else
						{
							if (_expectedDimension.HasValue && vector.Count != _expectedDimension.Value)
							{
								_logger.LogWarning("Embedding dimension mismatch. Expected {Expected} got {Actual}", _expectedDimension, vector.Count);
							}
							results.Add(vector);
						}
					}

					// If returned predictions count doesn't match input count, still return list aligned to predictions.
					return results;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					_logger.LogWarning(ex, "EmbeddingService request attempt {Attempt} failed. Backing off {Backoff}ms.", attempt, backoff);
					if (attempt >= _maxAttempts)
					{
						_logger.LogError("EmbeddingService: reached max attempts ({Max}). Giving up.", _maxAttempts);
						return null;
					}
					await Task.Delay(backoff, cancellationToken);
					backoff = Math.Min(backoff * 2, _maxBackoffMs);
				}
			}
		}
	}
}
