using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.DTOs.Requests.AIs;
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

		[HttpPost("chat")]
		public async Task<ActionResult<string>> Chat([FromBody] RagQueryRequest request, CancellationToken cancellationToken)
		{
			if (request == null || string.IsNullOrWhiteSpace(request.Question))
				return BadRequest("Request must include a non-empty 'Question'.");

			// Optional: derive user id from auth context if you prefer not to pass it.
			var userId = string.IsNullOrWhiteSpace(request.UserId) ? "anonymous" : request.UserId;

			_logger.LogInformation("Received RAG chat request for user {UserId}", userId);

			try
			{
				var response = await _ragChatService.GenerateResponseAsync(userId, request.Question!, cancellationToken);
				return Ok(response ?? string.Empty);
			}
			catch (OperationCanceledException)
			{
				_logger.LogInformation("RAG chat request cancelled for user {UserId}", userId);
				throw;
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Failed to generate RAG response for user {UserId}", userId);
				return StatusCode(500, "Failed to generate response.");
			}
		}
	}
}
