namespace vinho_backend.Application.DTOs.Responses.Transactions
{
	public class GetTransactionResponse
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }
		public Guid CategoryId { get; set; }
		public decimal Amount { get; set; }
		public string Description { get; set; } = string.Empty;
		public DateTime TransactionDate { get; set; }
		public bool IsNotificationEnabled { get; set; }
		public DateTime NotificationSentAt { get; set; }
		public bool IsAddedToReports { get; set; }
	}
}
