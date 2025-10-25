using vinho_backend.Domain.Bases;

namespace vinho_backend.Domain.Entities
{
	public class Report : IAuditableEntity, ISoftDeleteEntity
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }
		public DateOnly Month { get; set; }
		public string AISuggestion { get; set; } = string.Empty;
		public decimal TotalIncome { get; set; }
		public decimal TotalExpense { get; set; }

		// navigation property
		public virtual User User { get; set; } = null!;

		// implement auditable and soft delete properties
		public DateTime? DeletedAt { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime UpdatedAt { get; set; }
	}
}
