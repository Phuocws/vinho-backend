namespace vinho_backend.Application.Interfaces.Services.ThirdPartyServices
{
	/// <summary>
	/// Background / on-demand transaction -> vector indexing operations.
	/// Implemented in Infrastructure so application layer can request indexing without depending on infra details.
	/// </summary>
	public interface ITransactionIndexingService
	{
		/// <summary>
		/// Enqueue a fire-and-forget job to index a single transaction (uses Hangfire).
		/// </summary>
		public void EnqueueIndexTransaction(Guid transactionId);

		/// <summary>
		/// Index a single transaction immediately (used by Hangfire or direct calls).
		/// </summary>
		public Task IndexTransactionAsync(Guid transactionId, CancellationToken cancellationToken = default);

		/// <summary>
		/// Index all transactions (batch). Useful for initial backfill.
		/// </summary>
		public Task IndexAllTransactionsAsync(CancellationToken cancellationToken = default);
	}
}
