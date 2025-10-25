using vinho_backend.Application.DTOs.Requests.Reports;

namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	public interface IAIService
	{
		/// <summary>
		/// Generate a concise AI suggestion for a report based on the request data.
		/// Returns a non-null, trimmed string (may be empty on failure).
		/// </summary>
		public Task<string> GenerateReportSuggestionAsync(CreateReportRequest request, string promptTemplate, CancellationToken cancellationToken = default);

		public Task<string> GenerateChatResponseAsync(string prompt, CancellationToken cancellationToken = default);
	}
}
