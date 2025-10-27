using vinho_backend.Application.DTOs.Requests.Messages;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Messages;

namespace vinho_backend.Application.Interfaces.Services
{
	public interface IMessageService
	{
		public Task<PagedResponse<GetMessageResponse>> GetAllMessagesAsync(GetPagedMessagesRequest request);
		public Task<BaseResponse<GetMessageResponse>> GetMessageByIdAsync(Guid messageId);
		public Task<bool> CreateMessageAsync(CreateMessageRequest request);
	}
}
