using vinho_backend.Domain.Bases;

namespace vinho_backend.Domain.Entities
{
	public class Transaction : IAuditableEntity, ISoftDeleteEntity
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }
		public Guid CategoryId { get; set; }
		public decimal Amount { get; set; }
		public string Description { get; set; } = string.Empty;
		public DateTime TransactionDate { get; set; }
		public bool IsNotificationEnabled { get; set; }
		public DateTime? NotificationSentAt { get; set; }
		public bool IsAddedToReports { get; set; }

		// navigation properties
		public virtual User User { get; set; } = null!;
		public virtual Category Category { get; set; } = null!;

		// implement auditable and soft delete properties
		public DateTime? DeletedAt { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime UpdatedAt { get; set; }
	}
}
