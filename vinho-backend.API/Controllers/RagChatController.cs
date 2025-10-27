using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using vinho_backend.Application.DTOs.Requests.AIs;
using vinho_backend.Application.DTOs.Responses.AIs;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class RagChatController : ControllerBase
	{
		private readonly IRagChatService _ragChatService;
		private readonly ILogger<RagChatController> _logger;

		public RagChatController(IRagChatService ragChatService, ILogger<RagChatController> logger)
		{
			_ragChatService = ragChatService;
			_logger = logger;
		}

		private Guid GetCurrentUserId()
		{
			var userIdString = User.FindFirstValue(ClaimTypes.NameIdentifier);
			return Guid.TryParse(userIdString, out var userId) ? userId : Guid.Empty;
		}

		[HttpPost("chat")]
		[Authorize]
		public async Task<BaseResponse<RagQueryRespone>> Chat([FromBody] RagQueryRequest request, CancellationToken cancellationToken)
		{
			try
			{
				var userId = GetCurrentUserId();
				request.UserId = userId;
				var response = await _ragChatService.GenerateResponseAsync(request, cancellationToken);
				return response;
			}
			catch (OperationCanceledException)
			{
				_logger.LogInformation("RAG chat request cancelled for user {UserId}", request.UserId);
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Failed to generate RAG response for user {UserId}", request.UserId);
				return BaseResponse<RagQueryRespone>.Fail("Failed to generate response.");
			}
		}
	}
}
