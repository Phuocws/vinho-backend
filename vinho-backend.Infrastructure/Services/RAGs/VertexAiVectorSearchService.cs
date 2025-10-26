using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using vinho_backend.Application.DTOs.Requests.AIs;
using vinho_backend.Application.DTOs.Responses.AIs;
using vinho_backend.Application.DTOs.Responses.Base;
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
		private readonly string? _deployedIndexId; // change every time you redeploy the index
		private readonly string? _indexId;
		private readonly string? _publicEndpointDomainName;

		// retry config
		private readonly int _maxAttempts;
		private readonly int _initialBackoffMs;
		private readonly int _maxBackoffMs;

		public VertexAiVectorSearchService(IConfiguration configuration, ILogger<VertexAiVectorSearchService> logger, HttpClient? httpClient = null)
		{
			_configuration = configuration;
			_logger = logger;
			_httpClient = httpClient ?? new HttpClient();

			_projectId = _configuration["VertexAI:ProjectId"] ?? throw new ArgumentNullException("VertexAI:ProjectId not configured");
			_projectIdentifier = _configuration["VertexAI:ProjectNumber"] ?? _projectId;

			_location = _configuration["VertexAI:Location"] ?? "us-central1";
			_indexEndpointId = _configuration["VertexAI:IndexEndpointId"] ?? throw new ArgumentNullException("VertexAI:IndexEndpointId not configured");
			_deployedIndexId = _configuration["VertexAI:DeployedIndexId"];
			_indexId = _configuration["VertexAI:IndexId"];
			_publicEndpointDomainName = _configuration["VertexAI:PublicEndpointDomainName"];

			_maxAttempts = int.TryParse(_configuration["Jobs:Indexing:UpsertMaxAttempts"], out var ma) ? Math.Max(1, ma) : 3;
			_initialBackoffMs = int.TryParse(_configuration["Jobs:Indexing:UpsertInitialBackoffMs"], out var ib) ? Math.Max(100, ib) : 500;
			_maxBackoffMs = int.TryParse(_configuration["Jobs:Indexing:UpsertMaxBackoffMs"], out var mb) ? Math.Max(1000, mb) : 30000;
		}

		public async Task<BaseResponse<IEnumerable<VectorSearchResult>>> SearchByEmbeddingAsync(Guid userId, IEnumerable<float> embedding, int topK = 20, CancellationToken cancellationToken = default)
		{
			if (embedding == null) return BaseResponse<IEnumerable<VectorSearchResult>>.Fail("Embedding must be provided.");

			try
			{
				var embeddingArray = embedding.ToArray();

				var accessToken = await VertexAiHelpers.GetAccessTokenAsync(cancellationToken);
				_httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

				string endpointUrl;
				if (!string.IsNullOrWhiteSpace(_publicEndpointDomainName))
				{
					endpointUrl = $"https://{_publicEndpointDomainName}/v1/projects/{_projectIdentifier}/locations/{_location}/indexEndpoints/{_indexEndpointId}:findNeighbors";
				}
				else
				{
					endpointUrl = $"https://{_location}-aiplatform.googleapis.com/v1/projects/{_projectIdentifier}/locations/{_location}/indexEndpoints/{_indexEndpointId}:findNeighbors";
				}

				var body = new
				{
					deployedIndexId = _deployedIndexId,
					queries = new[]
					{
						new
						{
							datapoint = new
							{
								featureVector = embeddingArray,
								restricts = new[]
								{
									new { @namespace = "user_id", allowList = new[] { userId.ToString() } }
								}
							},
							neighborCount = topK
						}
					},
					returnFullDatapoint = false,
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
					return BaseResponse<IEnumerable<VectorSearchResult>>.Fail("Vertex AI FindNeighbors returned non-success status.");
				}

				using var doc = JsonDocument.Parse(respText);
				var root = doc.RootElement;

				if (root.TryGetProperty("nearestNeighbors", out var nearestNeighborsArray) && nearestNeighborsArray.GetArrayLength() > 0)
				{
					var firstQueryResult = nearestNeighborsArray[0];
					if (firstQueryResult.TryGetProperty("neighbors", out var neighborsArray))
					{
						var results = new List<VectorSearchResult>();
						foreach (var item in neighborsArray.EnumerateArray())
						{
							var id = string.Empty;
							if (item.TryGetProperty("datapoint", out var dp))
							{
								id = VertexAiHelpers.TryGetString(dp, "datapointId") ?? string.Empty;
							}
							var distance = VertexAiHelpers.TryGetDouble(item, "distance") ?? 0.0;

							var metadata = new Dictionary<string, object>();
							if (item.TryGetProperty("datapoint", out var dp2) && dp2.ValueKind == JsonValueKind.Object)
							{
								foreach (var prop in dp2.EnumerateObject())
								{
									metadata[prop.Name] = VertexAiHelpers.JsonElementToObject(prop.Value) ?? new object();
								}
							}

							results.Add(new VectorSearchResult { Id = id, ScoreOrDistance = distance, Metadata = metadata });
						}
						return BaseResponse<IEnumerable<VectorSearchResult>>.Success(results);
					}
				}

				if (root.TryGetProperty("matches", out var matches) && matches.ValueKind == JsonValueKind.Array)
				{
					var results = new List<VectorSearchResult>();
					foreach (var item in matches.EnumerateArray())
					{
						var id = VertexAiHelpers.TryGetString(item, "id") ?? string.Empty;
						var score = VertexAiHelpers.TryGetDouble(item, "distance") ?? 0.0;
						results.Add(new VectorSearchResult { Id = id, ScoreOrDistance = score, Metadata = new Dictionary<string, object>() });
					}
					return BaseResponse<IEnumerable<VectorSearchResult>>.Success(results);
				}

				_logger.LogWarning("Vertex AI FindNeighbors response didn't contain expected 'nearestNeighbors'/'matches' structure. Raw response: {Raw}", VertexAiHelpers.Truncate(respText, 2000));
				return BaseResponse<IEnumerable<VectorSearchResult>>.Fail("Unexpected response format from Vertex AI FindNeighbors.");
			}
			catch (OperationCanceledException)
			{
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Vertex AI vector search failed");
				return BaseResponse<IEnumerable<VectorSearchResult>>.Fail("Vertex AI vector search failed due to an internal error.");
			}
		}

		// Upsert methods keep original signatures (they can still throw or return normally).
		public Task UpsertDatapointAsync(Guid userId, string id, IEnumerable<float> embedding, CancellationToken cancellationToken = default)
		{
			return UpsertDatapointsAsync(new[] { new VectorDatapoint { Id = id, UserId = userId, Embedding = embedding } }, cancellationToken);
		}

		public async Task UpsertDatapointsAsync(IEnumerable<VectorDatapoint> datapoints, CancellationToken cancellationToken = default)
		{
			var dpList = datapoints?.ToList() ?? new List<VectorDatapoint>();
			if (dpList.Count == 0) return;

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


					var datapointsPayload = dpList.Select(d =>
					{
						var featureVector = d.Embedding?.ToArray() ?? Array.Empty<float>();
						return new
						{
							datapointId = d.Id,
							featureVector,
							// C# 'namespace' keyword escaped with @ to produce JSON "namespace"
							restricts = new[]
							{
									new { @namespace = "user_id", allowList = new[] { d.UserId.ToString() } }
							}
						} as object;
					}).ToArray();

					var body = new { datapoints = datapointsPayload };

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
