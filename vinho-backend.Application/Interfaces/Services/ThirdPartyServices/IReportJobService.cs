namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	public interface IReportJobService
	{
		public Task GenerateMonthlyReportsAsync(string promptTemplate, CancellationToken cancellationToken = default);
	}
}
