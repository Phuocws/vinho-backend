using vinho_backend.Application.DTOs.Requests.AIs;
using vinho_backend.Application.DTOs.Responses.AIs;
using vinho_backend.Application.DTOs.Responses.Base;

namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	public interface IVectorSearchService
	{
		public Task<BaseResponse<IEnumerable<VectorSearchResult>>> SearchByEmbeddingAsync(Guid userId, IEnumerable<float> embedding, int topK = 5, CancellationToken cancellationToken = default);

		public Task UpsertDatapointAsync(Guid userId, string id, IEnumerable<float> embedding, CancellationToken cancellationToken = default);

		public Task UpsertDatapointsAsync(IEnumerable<VectorDatapoint> datapoints, CancellationToken cancellationToken = default);
	}
}
