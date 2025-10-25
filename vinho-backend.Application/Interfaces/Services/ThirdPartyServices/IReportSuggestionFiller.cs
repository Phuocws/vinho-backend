namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	public interface IReportSuggestionFiller
	{
		public Task FillSuggestionAsync(Guid reportId);
		public Task FillSuggestionAsync(Guid reportId, CancellationToken cancellationToken = default);
	}
}
