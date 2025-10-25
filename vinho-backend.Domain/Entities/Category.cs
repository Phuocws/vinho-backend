using vinho_backend.Domain.Bases;
using vinho_backend.Domain.Enums;

namespace vinho_backend.Domain.Entities
{
	public class Category : IAuditableEntity, ISoftDeleteEntity
	{
		public Guid Id { get; set; }
		public Guid? UserId { get; set; }
		public string Name { get; set; } = string.Empty;
		public string Description { get; set; } = string.Empty;
		public CategoryType Type { get; set; }

		// navigation properties
		public virtual User? User { get; set; }
		public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
		public virtual ICollection<Budget> Budgets { get; set; } = new List<Budget>();

		// implementation auditable and soft delete properties
		public DateTime? DeletedAt { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime UpdatedAt { get; set; }
	}
}
