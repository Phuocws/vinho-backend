using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Domain.Entities;
using vinho_backend.Infrastructure.Helpers;
using vinho_backend.Persistence.DBContext;

namespace vinho_backend.Infrastructure.Services.Reports
{
	public class ReportJobService : IReportJobService
	{
		private readonly IAIService _aiService;
		private readonly ViNhoDBContext _dbContext;
		private readonly ILogger<ReportJobService> _logger;

		public ReportJobService(IAIService aiService, ViNhoDBContext dbContext, ILogger<ReportJobService> logger)
		{
			_aiService = aiService ?? throw new ArgumentNullException(nameof(aiService));
			_dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
			_logger = logger ?? throw new ArgumentNullException(nameof(logger));
		}

		/// <summary>
		/// Best-effort: create reports even if AI fails. If AI fails, enqueue a Hangfire job to fill suggestion later.
		/// Ensures reports are saved before enqueuing filler jobs.
		/// </summary>
		public async Task GenerateMonthlyReportsAsync(string promptTemplate, CancellationToken cancellationToken = default)
		{
			var now = DateTime.UtcNow;
			var targetFirstDay = new DateTime(now.Year, now.Month, 1).AddMonths(-1);
			var monthOnly = DateOnly.FromDateTime(targetFirstDay);
			var rangeStart = targetFirstDay;
			var rangeEnd = targetFirstDay.AddMonths(1);

			_logger.LogInformation("Starting monthly report generation for {Month}", monthOnly);

			var transactions = await _dbContext.Transactions
				.AsNoTracking()
				.Include(t => t.Category)
				.Where(t => t.TransactionDate >= rangeStart && t.TransactionDate < rangeEnd && t.DeletedAt == null && t.IsAddedToReports)
				.ToListAsync(cancellationToken);

			if (transactions.Count == 0)
			{
				_logger.LogInformation("No transactions found for {Month}. Nothing to do.", monthOnly);
				return;
			}

			// Load budgets for target month once (include Category for names)
			var budgetsForMonth = await _dbContext.Budgets
				.AsNoTracking()
				.Include(b => b.Category)
				.Where(b => b.Month == monthOnly && b.DeletedAt == null)
				.ToListAsync(cancellationToken);

			var prevStart = rangeStart.AddMonths(-1);
			var prevEnd = rangeStart;
			var prevTransactions = await _dbContext.Transactions
				.AsNoTracking()
				.Include(t => t.Category)
				.Where(t => t.TransactionDate >= prevStart && t.TransactionDate < prevEnd && t.DeletedAt == null && t.IsAddedToReports)
				.ToListAsync(cancellationToken);

			var groups = transactions.GroupBy(t => t.UserId);

			var reportsToAdd = new List<Report>();

			foreach (var group in groups)
			{
				cancellationToken.ThrowIfCancellationRequested();

				var userId = group.Key;

				var exists = await _dbContext.Reports
					.AnyAsync(r => r.UserId == userId && r.Month == monthOnly && r.DeletedAt == null, cancellationToken);

				if (exists)
				{
					_logger.LogDebug("Report already exists for user {UserId} and month {Month}. Skipping.", userId, monthOnly);
					continue;
				}

				var userPrevTx = prevTransactions.Where(t => t.UserId == userId);
				var userBudgets = budgetsForMonth.Where(b => b.UserId == userId);

				var createRequest = ReportRequestFactory.Create(userId, monthOnly, group, userPrevTx, userBudgets);

				// Lightweight retry logic (no external dependency)
				string suggestion = string.Empty;
				var maxAttempts = 3;
				var attempt = 0;
				while (attempt < maxAttempts)
				{
					attempt++;
					try
					{
						var aiResponse = await _aiService.GenerateReportSuggestionAsync(createRequest, promptTemplate, cancellationToken);
						suggestion = aiResponse?.Payload ?? string.Empty;
						break;
					}
					catch (Exception ex) when (attempt < maxAttempts)
					{
						var delay = TimeSpan.FromSeconds(Math.Pow(2, attempt)); // 2s, 4s, ...
						_logger.LogWarning(ex, "AI call failed for user {UserId} (attempt {Attempt}/{Max}). Retrying in {Delay}s.", userId, attempt, maxAttempts, delay.TotalSeconds);
						await Task.Delay(delay, cancellationToken);
					}
					catch (Exception ex)
					{
						_logger.LogError(ex, "AI call failed for user {UserId} after {Attempts} attempts. Will persist report without suggestion and enqueue filler.", userId, attempt);
						suggestion = string.Empty;
						break;
					}
				}

				var report = new Report
				{
					Id = Guid.NewGuid(),
					UserId = userId,
					Month = monthOnly,
					AISuggestion = suggestion ?? string.Empty,
					TotalIncome = createRequest.TotalIncome,
					TotalExpense = createRequest.TotalExpense,
					CreatedAt = DateTime.UtcNow,
					UpdatedAt = DateTime.UtcNow
				};

				reportsToAdd.Add(report);
			}

			if (reportsToAdd.Count == 0)
			{
				_logger.LogInformation("No new reports to create for {Month}.", monthOnly);
				return;
			}

			// Persist all reports first
			await _dbContext.Reports.AddRangeAsync(reportsToAdd, cancellationToken);
			await _dbContext.SaveChangesAsync(cancellationToken);

			_logger.LogInformation("Created {Count} reports for {Month}.", reportsToAdd.Count, monthOnly);

			// Enqueue filler jobs only after persistence (no CancellationToken in expression)
			foreach (var r in reportsToAdd.Where(r => string.IsNullOrWhiteSpace(r.AISuggestion)))
			{
				try
				{
					BackgroundJob.Enqueue<IReportSuggestionFiller>(s => s.FillSuggestionAsync(r.Id));
				}
				catch (Exception ex)
				{
					_logger.LogError(ex, "Failed to enqueue suggestion filler for report {ReportId}", r.Id);
				}
			}
		}
	}
}
