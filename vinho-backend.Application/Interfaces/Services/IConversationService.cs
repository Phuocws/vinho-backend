using vinho_backend.Application.DTOs.Requests.Conversations;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Conversations;

namespace vinho_backend.Application.Interfaces.Services
{
	public interface IConversationService
	{
		public Task<PagedResponse<GetConversationResponse>> GetAllConversationsAsync(GetPagedConversationsRequest request);
		public Task<BaseResponse<GetConversationResponse>> GetConversationByIdAsync(Guid conversationId);
		public Task<Guid> CreateConversationAsync(CreateConversationRequest request);
		public Task<BaseResponse<bool>> DeleteConversationAsync(Guid conversationId);
	}
}
