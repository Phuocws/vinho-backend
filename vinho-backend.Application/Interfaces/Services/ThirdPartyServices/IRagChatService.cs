using vinho_backend.Application.DTOs.Requests.AIs;
using vinho_backend.Application.DTOs.Responses.AIs;
using vinho_backend.Application.DTOs.Responses.Base;

namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	public interface IRagChatService
	{
		/// <summary>
		/// Generate a retrieval-augmented response for the user's question.
		/// Returns BaseResponse.Success(Payload = responseText) on success or BaseResponse.Fail(...) on error.
		/// </summary>
		public Task<BaseResponse<RagQueryRespone>> GenerateResponseAsync(RagQueryRequest request, CancellationToken cancellationToken);
	}
}
