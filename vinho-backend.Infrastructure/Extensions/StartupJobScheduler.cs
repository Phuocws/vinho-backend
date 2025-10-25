using Hangfire;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;

namespace vinho_backend.Infrastructure.Extensions
{
	public class StartupJobScheduler : IHostedService
	{
		private readonly ILogger<StartupJobScheduler> _logger;
		private readonly IConfiguration _configuration;

		public StartupJobScheduler(ILogger<StartupJobScheduler> logger, IConfiguration configuration)
		{
			_logger = logger;
			_configuration = configuration;
		}

		public Task StartAsync(CancellationToken cancellationToken)
		{
			string template = _configuration["PromptTemplates:MonthlyReport"] ?? throw new Exception("Prompt missing!!");
			// Schedule recurring job: run monthly on day 1 at 03:00 (server local time)
			RecurringJob.AddOrUpdate<IReportJobService>(
				"GenerateMonthlyReports",
				service => service.GenerateMonthlyReportsAsync(template, CancellationToken.None),
				"0 3 1 * *");

			_logger.LogInformation("Scheduled recurring job 'GenerateMonthlyReports' (cron: {Cron}).", "0 3 1 * *");

			// --- NEW: schedule transaction indexing recurring job --------------------------------
			// Config keys (optional):
			// Jobs:Indexing:Cron         - cron expression for recurring indexing (default: daily at 02:00 -> "0 2 * * *")
			// Jobs:Indexing:RunOnStartup - "true" to enqueue an immediate backfill on startup (default: false)
			var indexingCron = _configuration["Jobs:Indexing:Cron"] ?? "0 2 * * *"; // default daily at 02:00
			RecurringJob.AddOrUpdate<ITransactionIndexingService>(
				"IndexAllTransactions",
				service => service.IndexAllTransactionsAsync(CancellationToken.None),
				indexingCron);

			_logger.LogInformation("Scheduled recurring job 'IndexAllTransactions' (cron: {Cron}).", indexingCron);

			// Optional: enqueue an immediate one-off backfill on first startup (controlled via config)
			if (bool.TryParse(_configuration["Jobs:Indexing:RunOnStartup"], out var runOnStartup) && runOnStartup)
			{
				BackgroundJob.Enqueue<ITransactionIndexingService>(s => s.IndexAllTransactionsAsync(CancellationToken.None));
				_logger.LogInformation("Enqueued one-time backfill job 'IndexAllTransactions' on startup because Jobs:Indexing:RunOnStartup=true");
			}

			// Optionally you could enqueue a run immediately on first startup for reports:
			// BackgroundJob.Enqueue<IReportJobService>(s => s.GenerateMonthlyReportsAsync(template, CancellationToken.None));

			return Task.CompletedTask;
		}

		public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
	}
}
