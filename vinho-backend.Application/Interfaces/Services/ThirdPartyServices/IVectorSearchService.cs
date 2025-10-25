namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	/// <summary>
	/// Minimal interface for performing vector search on a remote vector index (Vertex AI IndexEndpoint).
	/// Implementations should accept embeddings (preferred) and return matching results.
	/// </summary>
	public interface IVectorSearchService
	{
		/// <summary>
		/// Search the index using a text query. By default this method is not implemented because
		/// embedding generation may be model-specific; prefer Generate embedding externally and call
		/// <see cref="SearchByEmbeddingAsync(IEnumerable{float}, int, CancellationToken)"/>.
		/// </summary>
		/// <param name="query">Text query (may be unsupported; see implementer).</param>
		/// <param name="topK">Number of neighbors to return.</param>
		public Task<IEnumerable<VectorSearchResult>> SearchAsync(string query, int topK = 5, CancellationToken cancellationToken = default);

		/// <summary>
		/// Search the index using a pre-computed embedding vector.
		/// </summary>
		/// <param name="embedding">Embedding vector (float values).</param>
		/// <param name="topK">Number of neighbors to return.</param>
		public Task<IEnumerable<VectorSearchResult>> SearchByEmbeddingAsync(IEnumerable<float> embedding, int topK = 5, CancellationToken cancellationToken = default);

		/// <summary>
		/// Upsert a single datapoint (legacy/compat).
		/// </summary>
		public Task UpsertDatapointAsync(string id, IEnumerable<float> embedding, CancellationToken cancellationToken = default);

		/// <summary>
		/// Upsert multiple datapoints in a single request (preferred for backfills).
		/// </summary>
		public Task UpsertDatapointsAsync(IEnumerable<VectorDatapoint> datapoints, CancellationToken cancellationToken = default);
	}

	/// <summary>
	/// Lightweight search result. Distance semantics come from the index (lower may mean better depending on configured metric).
	/// </summary>
	public class VectorSearchResult
	{
		public string Id { get; set; } = string.Empty;
		public double ScoreOrDistance { get; set; }
		public IDictionary<string, object> Metadata { get; set; } = new Dictionary<string, object>();
	}

	/// <summary>
	/// Datapoint model used for batch upsert.
	/// </summary>
	public class VectorDatapoint
	{
		public string Id { get; set; } = string.Empty;
		public IEnumerable<float> Embedding { get; set; } = Array.Empty<float>();
	}
}
