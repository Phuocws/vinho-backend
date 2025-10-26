using vinho_backend.Application.DTOs.Requests.Reports;
using vinho_backend.Application.DTOs.Responses.Base;

namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	public interface IAIService
	{
		/// <summary>
		/// Generate a concise AI suggestion for a report based on the request data.
		/// Returns a BaseResponse with the suggestion (Payload) or Fail with an error message.
		/// </summary>
		public Task<BaseResponse<string>> GenerateReportSuggestionAsync(CreateReportRequest request, string promptTemplate, CancellationToken cancellationToken = default);

		/// <summary>
		/// Generate a chat-style response for a free-text prompt.
		/// Returns BaseResponse.Success(Payload = generatedText) or BaseResponse.Fail(...)
		/// </summary>
		public Task<BaseResponse<string>> GenerateChatResponseAsync(string prompt, CancellationToken cancellationToken = default);
	}
}
