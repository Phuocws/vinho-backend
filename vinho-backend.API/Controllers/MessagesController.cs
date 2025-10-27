using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.DTOs.Requests.Messages;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Messages;
using vinho_backend.Application.Interfaces.Services;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class MessagesController : ControllerBase
	{
		private readonly IMessageService _messageService;
		public MessagesController(IMessageService messageService)
		{
			_messageService = messageService;
		}

		[HttpGet]
		public async Task<PagedResponse<GetMessageResponse>> GetAllMessagesAsync([FromQuery] GetPagedMessagesRequest request)
			=> await _messageService.GetAllMessagesAsync(request);

		[HttpGet("{messageId:guid}")]
		public async Task<BaseResponse<GetMessageResponse>> GetMessageByIdAsync([FromRoute] Guid messageId)
			=> await _messageService.GetMessageByIdAsync(messageId);
	}
}
