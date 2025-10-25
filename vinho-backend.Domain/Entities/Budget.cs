using vinho_backend.Domain.Bases;

namespace vinho_backend.Domain.Entities
{
	public class Budget : IAuditableEntity, ISoftDeleteEntity
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }
		public Guid CategoryId { get; set; }
		public decimal LimitAmount { get; set; }
		public DateOnly Month { get; set; }

		// navigation properties
		public virtual User User { get; set; } = null!;
		public virtual Category Category { get; set; } = null!;

		// implement auditable and soft delete properties
		public DateTime? DeletedAt { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime UpdatedAt { get; set; }
	}
}
