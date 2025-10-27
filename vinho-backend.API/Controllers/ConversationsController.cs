using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.DTOs.Requests.Conversations;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Conversations;
using vinho_backend.Application.Interfaces.Services;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class ConversationsController : ControllerBase
	{
		private readonly IConversationService _conversationService;
		public ConversationsController(IConversationService conversationService)
		{
			_conversationService = conversationService;
		}

		[HttpGet]
		public async Task<PagedResponse<GetConversationResponse>> GetAllConversationsAsync([FromQuery] GetPagedConversationsRequest request)
			=> await _conversationService.GetAllConversationsAsync(request);

		[HttpGet("{conversationId:guid}")]
		public async Task<BaseResponse<GetConversationResponse>> GetConversationByIdAsync([FromRoute] Guid conversationId)
			=> await _conversationService.GetConversationByIdAsync(conversationId);

		[HttpDelete("{conversationId:guid}")]
		public async Task<BaseResponse<bool>> DeleteConversationAsync([FromRoute] Guid conversationId)
			=> await _conversationService.DeleteConversationAsync(conversationId);
	}
}
