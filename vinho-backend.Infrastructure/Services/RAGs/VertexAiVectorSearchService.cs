using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Infrastructure.Helpers;

namespace vinho_backend.Infrastructure.Services.RAGs
{
	public class VertexAiVectorSearchService : IVectorSearchService
	{
		private readonly IConfiguration _configuration;
		private readonly ILogger<VertexAiVectorSearchService> _logger;
		private readonly HttpClient _httpClient;

		private readonly string _projectId;
		private readonly string _projectIdentifier; // numeric project number if provided (preferred for public endpoints)
		private readonly string _location;
		private readonly string _indexEndpointId;
		private readonly string? _deployedIndexId;
		private readonly string? _indexId;
		private readonly string? _publicEndpointDomainName;

		// retry config
		private readonly int _maxAttempts;
		private readonly int _initialBackoffMs;
		private readonly int _maxBackoffMs;

		public VertexAiVectorSearchService(IConfiguration configuration, ILogger<VertexAiVectorSearchService> logger, HttpClient? httpClient = null)
		{
			_configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
			_logger = logger ?? throw new ArgumentNullException(nameof(logger));
			_httpClient = httpClient ?? new HttpClient();

			_projectId = _configuration["VertexAI:ProjectId"] ?? throw new ArgumentNullException("VertexAI:ProjectId not configured");
			// If a numeric project number is provided (common for public endpoint paths), prefer that.
			_projectIdentifier = _configuration["VertexAI:ProjectNumber"] ?? _projectId;

			_location = _configuration["VertexAI:Location"] ?? "us-central1";
			_indexEndpointId = _configuration["VertexAI:IndexEndpointId"] ?? throw new ArgumentNullException("VertexAI:IndexEndpointId not configured");
			_deployedIndexId = _configuration["VertexAI:DeployedIndexId"]; // optional
			_indexId = _configuration["VertexAI:IndexId"]; // optional
			_publicEndpointDomainName = _configuration["VertexAI:PublicEndpointDomainName"];

			_maxAttempts = int.TryParse(_configuration["Jobs:Indexing:UpsertMaxAttempts"], out var ma) ? Math.Max(1, ma) : 3;
			_initialBackoffMs = int.TryParse(_configuration["Jobs:Indexing:UpsertInitialBackoffMs"], out var ib) ? Math.Max(100, ib) : 500;
			_maxBackoffMs = int.TryParse(_configuration["Jobs:Indexing:UpsertMaxBackoffMs"], out var mb) ? Math.Max(1000, mb) : 30000;
		}

		/// <summary>
		/// Convenience search by text. Default implementation throws because embedding generation is model-specific.
		/// Extend this method to call your embedding model then call <see cref="SearchByEmbeddingAsync"/>.
		/// </summary>
		public Task<IEnumerable<VectorSearchResult>> SearchAsync(string query, int topK = 5, CancellationToken cancellationToken = default)
		{
			// Keep simple and explicit: do not automatically generate embeddings here so the developer consciously
			// wires preferred embedding model (and cost/latency).
			throw new NotSupportedException("SearchAsync(query, ...) is not implemented. Generate an embedding and call SearchByEmbeddingAsync(embedding, topK) or extend this service to call your embedding model first.");
		}

		/// <summary>
		/// Perform a vector search using Vertex AI IndexEndpoint FindNeighbors REST API.
		/// </summary>
		public async Task<IEnumerable<VectorSearchResult>> SearchByEmbeddingAsync(IEnumerable<float> embedding, int topK = 5, CancellationToken cancellationToken = default)
		{
			if (embedding == null) throw new ArgumentNullException(nameof(embedding));

			try
			{
				var embeddingArray = embedding.ToArray();

				var accessToken = await VertexAiHelpers.GetAccessTokenAsync(cancellationToken);
				_httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

				// If a public endpoint domain name is configured, use it. Otherwise fallback to the regional API endpoint.
				string endpointUrl;
				if (!string.IsNullOrWhiteSpace(_publicEndpointDomainName))
				{
					// When using the public endpoint host the path still expects the project identifier (numeric project number is preferred).
					endpointUrl = $"https://{_publicEndpointDomainName}/v1/projects/{_projectIdentifier}/locations/{_location}/indexEndpoints/{_indexEndpointId}:findNeighbors";
				}
				else
				{
					endpointUrl = $"https://{_location}-aiplatform.googleapis.com/v1/projects/{_projectIdentifier}/locations/{_location}/indexEndpoints/{_indexEndpointId}:findNeighbors";
				}

				// Build body matching FindNeighbors REST shape: queries[].datapoint.featureVector
				var body = new
				{
					deployedIndexId = _deployedIndexId,
					queries = new[]
					{
						new
						{
							datapoint = new
							{
								featureVector = embeddingArray
							}
						}
					},
					neighborCount = topK,
					returnFullDatapoint = false
				};

				var json = JsonSerializer.Serialize(body);
				using var content = new StringContent(json, Encoding.UTF8, "application/json");

				using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpointUrl) { Content = content };
				httpRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

				_logger.LogDebug("Calling Vertex AI FindNeighbors endpoint: {Url} (neighborCount={Count})", endpointUrl, topK);
				using var resp = await _httpClient.SendAsync(httpRequest, cancellationToken);

				var respText = await resp.Content.ReadAsStringAsync(cancellationToken);
				if (!resp.IsSuccessStatusCode)
				{
					_logger.LogError("Vertex AI FindNeighbors request failed {Status}\n{Response}", resp.StatusCode, VertexAiHelpers.Truncate(respText, 8000));
					return Enumerable.Empty<VectorSearchResult>();
				}

				using var doc = JsonDocument.Parse(respText);
				var root = doc.RootElement;

				// Typical response: { "nearestNeighbors": [ { "neighbors": [ ... ] } ] }
				if (root.TryGetProperty("nearestNeighbors", out var nearestNeighborsArray) && nearestNeighborsArray.GetArrayLength() > 0)
				{
					var firstQueryResult = nearestNeighborsArray[0];
					if (firstQueryResult.TryGetProperty("neighbors", out var neighborsArray))
					{
						var results = new List<VectorSearchResult>();
						foreach (var item in neighborsArray.EnumerateArray())
						{
							// datapoint datatapointId may be nested under item.datapoint.datapointId
							var id = string.Empty;
							if (item.TryGetProperty("datapoint", out var dp))
							{
								id = VertexAiHelpers.TryGetString(dp, "datapointId") ?? string.Empty;
							}
							// The response commonly provides a distance field
							var distance = VertexAiHelpers.TryGetDouble(item, "distance") ?? 0.0;

							// Optionally extract other datapoint fields as metadata if available and requested in the findNeighbors call
							var metadata = new Dictionary<string, object>();
							if (item.TryGetProperty("datapoint", out var dp2) && dp2.ValueKind == JsonValueKind.Object)
							{
								// Example: datapoint may contain structValue or other fields. Try to convert broadly.
								foreach (var prop in dp2.EnumerateObject())
								{
									metadata[prop.Name] = VertexAiHelpers.JsonElementToObject(prop.Value) ?? new object();
								}
							}

							results.Add(new VectorSearchResult { Id = id, ScoreOrDistance = distance, Metadata = metadata });
						}
						return results;
					}
				}

				// Fallback: try to detect neighbors array at top-level 'matches' or 'neighbors' if API variant differs.
				if (root.TryGetProperty("matches", out var matches) && matches.ValueKind == JsonValueKind.Array)
				{
					var results = new List<VectorSearchResult>();
					foreach (var item in matches.EnumerateArray())
					{
						var id = VertexAiHelpers.TryGetString(item, "id") ?? string.Empty;
						var score = VertexAiHelpers.TryGetDouble(item, "distance") ?? 0.0;
						results.Add(new VectorSearchResult { Id = id, ScoreOrDistance = score, Metadata = new Dictionary<string, object>() });
					}
					return results;
				}

				_logger.LogWarning("Vertex AI FindNeighbors response didn't contain expected 'nearestNeighbors'/'matches' structure. Raw response: {Raw}", VertexAiHelpers.Truncate(respText, 2000));
				return Enumerable.Empty<VectorSearchResult>();
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Vertex AI vector search failed");
				return Enumerable.Empty<VectorSearchResult>();
			}
		}

		public Task UpsertDatapointAsync(string id, IEnumerable<float> embedding, CancellationToken cancellationToken = default)
		{
			// Call batch variant with a single item to avoid duplicating logic
			return UpsertDatapointsAsync(new[] { new VectorDatapoint { Id = id, Embedding = embedding } }, cancellationToken);
		}

		public async Task UpsertDatapointsAsync(IEnumerable<VectorDatapoint> datapoints, CancellationToken cancellationToken = default)
		{
			var dpList = datapoints?.ToList() ?? new List<VectorDatapoint>();
			if (!dpList.Any()) return;

			if (string.IsNullOrWhiteSpace(_indexId))
				throw new InvalidOperationException("VertexAI:IndexId must be configured to call UpsertDatapointsAsync.");

			var endpointUrl = $"https://{_location}-aiplatform.googleapis.com/v1/projects/{_projectIdentifier}/locations/{_location}/indexes/{_indexId}:upsertDatapoints";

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

					var body = new
					{
						datapoints = dpList.Select(d => new
						{
							datapointId = d.Id,
							featureVector = d.Embedding.ToArray()
						}).ToArray()
					};

					var json = JsonSerializer.Serialize(body);
					using var content = new StringContent(json, Encoding.UTF8, "application/json");

					_logger.LogDebug("Calling Vertex AI UpsertDatapoints endpoint for {Count} datapoints...", dpList.Count);
					using var resp = await _httpClient.PostAsync(endpointUrl, content, cancellationToken);
					var respText = await resp.Content.ReadAsStringAsync(cancellationToken);

					if (!resp.IsSuccessStatusCode)
					{
						_logger.LogWarning("Vertex AI UpsertDatapoints failed {Status} (attempt {Attempt}). Response: {Response}", resp.StatusCode, attempt, VertexAiHelpers.Truncate(respText, 2000));

						if ((int)resp.StatusCode == 429 || (int)resp.StatusCode == 503)
						{
							// check Retry-After header
							TimeSpan wait = TimeSpan.FromMilliseconds(backoff);
							if (resp.Headers?.RetryAfter != null)
							{
								if (resp.Headers.RetryAfter.Delta.HasValue)
									wait = resp.Headers.RetryAfter.Delta.Value;
								else if (resp.Headers.RetryAfter.Date.HasValue)
									wait = resp.Headers.RetryAfter.Date.Value - DateTimeOffset.UtcNow;
							}

							if (attempt >= _maxAttempts)
							{
								_logger.LogError("Vertex AI UpsertDatapoints: reached max attempts ({Max}). Giving up this batch.", _maxAttempts);
								return;
							}

							_logger.LogWarning("Vertex AI UpsertDatapoints transient error. Backing off for {Wait} before retrying (attempt {Attempt}/{Max}).", wait, attempt, _maxAttempts);
							await Task.Delay(wait, cancellationToken);
							backoff = Math.Min(backoff * 2, _maxBackoffMs);
							continue;
						}

						// non-transient failure: log and return
						_logger.LogError("Vertex AI UpsertDatapoints non-transient error: {Status}. Response: {Resp}", resp.StatusCode, VertexAiHelpers.Truncate(respText, 2000));
						return;
					}

					_logger.LogInformation("Successfully upserted {Count} datapoints.", dpList.Count);
					return;
				}
				catch (OperationCanceledException)
				{
					throw;
				}
				catch (Exception ex)
				{
					_logger.LogWarning(ex, "Vertex AI UpsertDatapoints attempt {Attempt} failed. Backing off {Backoff}ms.", attempt, backoff);
					if (attempt >= _maxAttempts)
					{
						_logger.LogError("Vertex AI UpsertDatapoints: reached max attempts ({Max}). Giving up.", _maxAttempts);
						return;
					}
					await Task.Delay(backoff, cancellationToken);
					backoff = Math.Min(backoff * 2, _maxBackoffMs);
				}
			}
		}
	}
}
