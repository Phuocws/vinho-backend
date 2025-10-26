using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Infrastructure.Helpers;
using vinho_backend.Persistence.DBContext;

namespace vinho_backend.Infrastructure.Services.Reports
{
	public class ReportSuggestionFiller : IReportSuggestionFiller
	{
		private readonly ViNhoDBContext _dbContext;
		private readonly IAIService _aiService;
		private readonly ILogger<ReportSuggestionFiller> _logger;

		public ReportSuggestionFiller(ViNhoDBContext dbContext, IAIService aiService, ILogger<ReportSuggestionFiller> logger)
		{
			_dbContext = dbContext;
			_aiService = aiService;
			_logger = logger;
		}

		public Task FillSuggestionAsync(Guid reportId)
			=> FillSuggestionAsync(reportId, CancellationToken.None);

		public async Task FillSuggestionAsync(Guid reportId, CancellationToken cancellationToken = default)
		{
			try
			{
				var report = await _dbContext.Reports
					.AsTracking()
					.FirstOrDefaultAsync(r => r.Id == reportId && r.DeletedAt == null, cancellationToken);

				if (report == null)
				{
					_logger.LogWarning("Report {ReportId} not found for suggestion fill.", reportId);
					return;
				}

				// If suggestion already present, nothing to do
				if (!string.IsNullOrWhiteSpace(report.AISuggestion))
				{
					_logger.LogDebug("Report {ReportId} already has AISuggestion. Skipping filler.", reportId);
					return;
				}

				// Build CreateReportRequest from report + recent transactions
				var monthStart = new DateTime(report.Month.Year, report.Month.Month, 1);
				var monthEnd = monthStart.AddMonths(1);

				var tx = await _dbContext.Transactions
					.AsNoTracking()
					.Include(t => t.Category)
					.Where(t => t.UserId == report.UserId && t.TransactionDate >= monthStart && t.TransactionDate < monthEnd && t.DeletedAt == null && t.IsAddedToReports)
					.ToListAsync(cancellationToken);

				var prevStart = monthStart.AddMonths(-1);
				var prevEnd = monthStart;
				var prevTx = await _dbContext.Transactions
					.AsNoTracking()
					.Include(t => t.Category)
					.Where(t => t.UserId == report.UserId && t.TransactionDate >= prevStart && t.TransactionDate < prevEnd && t.DeletedAt == null && t.IsAddedToReports)
					.ToListAsync(cancellationToken);

				// Load budgets for this user & month (include Category for name)
				var budgets = await _dbContext.Budgets
					.AsNoTracking()
					.Include(b => b.Category)
					.Where(b => b.UserId == report.UserId && b.Month == report.Month && b.DeletedAt == null)
					.ToListAsync(cancellationToken);

				var createRequest = ReportRequestFactory.Create(report.UserId, report.Month, tx, prevTx, budgets);

				// Try to generate suggestion with a couple of attempts
				string suggestion = string.Empty;
				var attempts = 0;
				while (attempts < 3)
				{
					attempts++;
					try
					{
						var response = await _aiService.GenerateReportSuggestionAsync(createRequest, null!, cancellationToken);
						suggestion = response.Payload ?? string.Empty;
						break;
					}
					catch (Exception ex) when (attempts < 3)
					{
						_logger.LogWarning(ex, "Filler AI call failed for report {ReportId} (attempt {Attempt}).", reportId, attempts);
						await Task.Delay(TimeSpan.FromSeconds(2 * attempts), cancellationToken);
					}
					catch (Exception ex)
					{
						_logger.LogError(ex, "Filler AI call failed for report {ReportId} after {Attempts}. Giving up.", reportId, attempts);
						suggestion = string.Empty;
					}
				}

				if (!string.IsNullOrWhiteSpace(suggestion))
				{
					report.AISuggestion = suggestion;
					await _dbContext.SaveChangesAsync(cancellationToken);
					_logger.LogInformation("Filled AISuggestion for report {ReportId}.", reportId);
				}
				else
				{
					_logger.LogWarning("No suggestion generated for report {ReportId}.", reportId);
				}
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "Unexpected error while filling suggestion for report {ReportId}.", reportId);
			}
		}
	}
}
