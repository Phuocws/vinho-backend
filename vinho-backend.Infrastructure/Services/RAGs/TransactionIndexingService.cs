using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using vinho_backend.Application.DTOs.Requests.AIs;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Persistence.DBContext;

namespace vinho_backend.Infrastructure.Services.RAGs
{
	public class TransactionIndexingService : ITransactionIndexingService
	{
		private readonly ViNhoDBContext _dbContext;
		private readonly IEmbeddingService _embeddingService;
		private readonly IVectorSearchService _vectorSearchService;
		private readonly ILogger<TransactionIndexingService> _logger;
		private readonly IBackgroundJobClient _backgroundJobClient;
		private readonly IConfiguration _configuration;

		// runtime-configured throttling parameters
		private readonly int _pageSize;
		private readonly int _embeddingBatchSize;
		private readonly int _delayBetweenRequestsMsInitial;
		private readonly int _jitterMaxMs;
		private readonly int _maxRetriesPerItem;
		private readonly int _consecutiveFailureThreshold;
		private readonly TimeSpan _longPause;
		private readonly int _delayIncreaseFactor;
		private readonly int _delayCapMs;

		public TransactionIndexingService(ViNhoDBContext dbContext, IEmbeddingService embeddingService, IVectorSearchService vectorSearchService, ILogger<TransactionIndexingService> logger, IBackgroundJobClient backgroundJobClient, IConfiguration configuration)
		{
			_dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
			_embeddingService = embeddingService ?? throw new ArgumentNullException(nameof(embeddingService));
			_vectorSearchService = vectorSearchService ?? throw new ArgumentNullException(nameof(vectorSearchService));
			_logger = logger ?? throw new ArgumentNullException(nameof(logger));
			_backgroundJobClient = backgroundJobClient ?? throw new ArgumentNullException(nameof(backgroundJobClient));
			_configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));

			// Load settings from configuration with safe defaults.
			_pageSize = int.TryParse(_configuration["Jobs:Indexing:BatchSize"], out var ps) ? Math.Max(1, ps) : 200;
			_embeddingBatchSize = int.TryParse(_configuration["Jobs:Indexing:EmbeddingBatchSize"], out var ebs) ? Math.Max(1, ebs) : 32;
			_delayBetweenRequestsMsInitial = int.TryParse(_configuration["Jobs:Indexing:DelayBetweenRequestsMs"], out var db) ? Math.Max(0, db) : 200;
			_jitterMaxMs = int.TryParse(_configuration["Jobs:Indexing:JitterMaxMs"], out var jm) ? Math.Max(0, jm) : 100;
			_maxRetriesPerItem = int.TryParse(_configuration["Jobs:Indexing:MaxRetriesPerItem"], out var mr) ? Math.Max(1, mr) : 5;
			_consecutiveFailureThreshold = int.TryParse(_configuration["Jobs:Indexing:ConsecutiveFailureThreshold"], out var cft) ? Math.Max(1, cft) : 10;
			_delayIncreaseFactor = int.TryParse(_configuration["Jobs:Indexing:DelayIncreaseFactor"], out var dif) ? Math.Max(1, dif) : 2;
			_delayCapMs = int.TryParse(_configuration["Jobs:Indexing:DelayCapMs"], out var dcap) ? Math.Max(1000, dcap) : 60000;
			_longPause = TimeSpan.FromSeconds(int.TryParse(_configuration["Jobs:Indexing:LongPauseSeconds"], out var lp) ? Math.Max(10, lp) : 60);

			_logger.LogInformation("TransactionIndexingService configured: BatchSize={BatchSize}, EmbeddingBatchSize={EmbeddingBatch}, DelayMs={DelayMs}, JitterMs={Jitter}, MaxRetries={MaxRetries}, FailureThreshold={Threshold}",
			_pageSize, _embeddingBatchSize, _delayBetweenRequestsMsInitial, _jitterMaxMs, _maxRetriesPerItem, _consecutiveFailureThreshold);
		}

		/// <summary>
		/// Enqueue a Hangfire job to index the transaction later.
		/// </summary>
		public void EnqueueIndexTransaction(Guid transactionId)
		{
			// Use interface method so Hangfire can resolve from DI
			_backgroundJobClient.Enqueue<ITransactionIndexingService>(s => s.IndexTransactionAsync(transactionId, CancellationToken.None));
		}

		/// <summary>
		/// Immediate indexing of one transaction. Safe to call from Hangfire or directly.
		/// </summary>
		public async Task IndexTransactionAsync(Guid transactionId, CancellationToken cancellationToken = default)
		{
			try
			{
				var tx = await _dbContext.Transactions
					.AsNoTracking()
					.FirstOrDefaultAsync(t => t.Id == transactionId && t.DeletedAt == null, cancellationToken);

				if (tx == null)
				{
					_logger.LogWarning("IndexTransactionAsync: transaction {Id} not found or deleted", transactionId);
					return;
				}

				// Use description as the text to embed. Adjust if you want extra fields.
				var textToEmbed = tx.Description ?? string.Empty;
				var embedding = await _embeddingService.GetEmbeddingAsync(textToEmbed, cancellationToken);
				if (embedding.Payload == null || embedding.Payload.Count == 0)
				{
					_logger.LogWarning("IndexTransactionAsync: embedding null/empty for transaction {Id}", transactionId);
					return;
				}

				await _vectorSearchService.UpsertDatapointAsync(tx.UserId, transactionId.ToString(), embedding.Payload, cancellationToken);
				_logger.LogInformation("IndexTransactionAsync: indexed transaction {Id}", transactionId);
			}
			catch (Exception ex)
			{
				_logger.LogError(ex, "IndexTransactionAsync failed for transaction {Id}", transactionId);
				throw; // Let Hangfire retry according to your retry policy
			}
		}

		/// <summary>
		/// Backfill: iterate all transactions in batches and index them.
		/// Idempotent because UpsertDatapointAsync is used.
		/// This implementation uses conservative throttling, jitter and adaptive backoff to avoid 429 quota errors.
		/// </summary>
		public async Task IndexAllTransactionsAsync(CancellationToken cancellationToken = default)
		{
			var query = _dbContext.Transactions
				.AsNoTracking()
				.Where(t => t.DeletedAt == null)
				.OrderBy(t => t.CreatedAt)
				.Select(t => new { t.Id, t.Description, t.UserId });

			int offset = 0;
			int delayBetweenRequestsMs = _delayBetweenRequestsMsInitial;
			int consecutiveFailures = 0;

			var rnd = new Random();

			while (true)
			{
				cancellationToken.ThrowIfCancellationRequested();

				var batch = await query.Skip(offset).Take(_pageSize).ToListAsync(cancellationToken);
				if (batch == null || batch.Count == 0) break;

				_logger.LogInformation("IndexAllTransactionsAsync: processing batch offset={Offset} size={Size} with delay={Delay}ms", offset, batch.Count, delayBetweenRequestsMs);

				// Partition batch into embedding sub-batches to reduce #requests
				var groups = batch
					.Select((x, idx) => new { Index = idx, Item = x })
					.GroupBy(x => x.Index / _embeddingBatchSize)
					.Select(g => g.Select(p => p.Item).ToList())
					.ToList();

				foreach (var group in groups)
				{
					cancellationToken.ThrowIfCancellationRequested();

					// spacing with jitter to avoid bursts
					var jitter = rnd.Next(0, _jitterMaxMs + 1);
					await Task.Delay(delayBetweenRequestsMs + jitter, cancellationToken);

					var texts = group.Select(g => g.Description ?? string.Empty).ToList();

					List<List<float>?>? embeddings = null;
					try
					{
						var embeddingResponse = await _embeddingService.GetEmbeddingsAsync(texts, cancellationToken);
						embeddings = embeddingResponse.Payload;
					}
					catch (OperationCanceledException)
					{
						throw;
					}
					catch (Exception ex)
					{
						_logger.LogWarning(ex, "IndexAllTransactionsAsync: GetEmbeddingsAsync failed for an embedding group. Will mark as failures and continue.");
					}

					if (embeddings == null)
					{
						// Mark all items in this group as failed (increment consecutiveFailures)
						consecutiveFailures += group.Count;
						_logger.LogWarning("IndexAllTransactionsAsync: embedding group returned null. Consecutive failures now {Count}.", consecutiveFailures);
					}
					else
					{
						// Build datapoints to upsert for successful embeddings
						var datapoints = new List<VectorDatapoint>();
						for (int i = 0; i < group.Count; i++)
						{
							var tx = group[i];
							var emb = embeddings.ElementAtOrDefault(i);
							if (emb == null || emb.Count == 0)
							{
								_logger.LogWarning("IndexAllTransactionsAsync: embedding null/empty for {Id} within group. Skipping.", tx.Id);
								consecutiveFailures++;
								continue;
							}

							datapoints.Add(new VectorDatapoint { UserId = tx.UserId, Id = tx.Id.ToString(), Embedding = emb });
						}

						// Upsert datapoints in a single request (reduces number of upsert calls)
						if (datapoints.Count > 0)
						{
							try
							{
								await _vectorSearchService.UpsertDatapointsAsync(datapoints, cancellationToken);
								// on success, reset consecutive failure counter
								if (consecutiveFailures > 0) consecutiveFailures = 0;
							}
							catch (Exception ex)
							{
								_logger.LogWarning(ex, "IndexAllTransactionsAsync: UpsertDatapointsAsync failed for group. Incrementing consecutive failures.");
								consecutiveFailures += datapoints.Count;
							}
						}
					}

					// If too many consecutive failures, pause and increase global pacing
					if (consecutiveFailures >= _consecutiveFailureThreshold)
					{
						_logger.LogWarning("IndexAllTransactionsAsync: {Count} consecutive embedding failures - pausing for {Pause} and increasing global delay.", consecutiveFailures, _longPause);
						await Task.Delay(_longPause, cancellationToken);
						delayBetweenRequestsMs = Math.Min(delayBetweenRequestsMs * _delayIncreaseFactor, _delayCapMs);
						consecutiveFailures = 0;
					}
				}

				offset += batch.Count;

				// After each page, pause longer to avoid sustained high request rate
				var pagePauseMs = Math.Min(delayBetweenRequestsMs * 3, _delayCapMs);
				_logger.LogDebug("IndexAllTransactionsAsync: page completed, pausing {Ms}ms before next page.", pagePauseMs);
				await Task.Delay(pagePauseMs, cancellationToken);
			}

			_logger.LogInformation("IndexAllTransactionsAsync: completed indexing all transactions");
		}
	}
}
