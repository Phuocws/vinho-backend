namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	/// <summary>
	/// Produces embeddings for input text using Vertex AI embedding models.
	/// Returns null on failure.
	/// </summary>
	public interface IEmbeddingService
	{
		/// <summary>
		/// Create an embedding vector for the given text.
		/// </summary>
		Task<List<float>?> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default);

		/// <summary>
		/// Create embeddings for multiple input texts in one request (batch).
		/// Returns null on fatal failure; otherwise returns one list per input in same order.
		/// </summary>
		Task<List<List<float>?>?> GetEmbeddingsAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default);
	}
}
