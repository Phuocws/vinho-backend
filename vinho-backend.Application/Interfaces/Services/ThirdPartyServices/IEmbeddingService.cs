using vinho_backend.Application.DTOs.Responses.Base;

namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	public interface IEmbeddingService
	{
		// Returns a BaseResponse with Payload = single embedding (list of floats) on success
		public Task<BaseResponse<List<float>>> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default);

		// Returns a BaseResponse with Payload = list of embeddings aligned to inputs (each item may be null if parsing failed)
		public Task<BaseResponse<List<List<float>?>>> GetEmbeddingsAsync(IEnumerable<string> texts, CancellationToken cancellationToken = default);
	}
}
