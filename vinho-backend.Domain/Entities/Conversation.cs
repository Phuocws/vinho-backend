using vinho_backend.Domain.Bases;

namespace vinho_backend.Domain.Entities
{
	public class Conversation : IAuditableEntity, ISoftDeleteEntity
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }
		public string Title { get; set; } = string.Empty;

		// navigation properties
		public virtual User User { get; set; } = null!;
		public virtual ICollection<Message> Messages { get; set; } = new List<Message>();

		// implement auditable and soft delete properties
		public DateTime? DeletedAt { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime UpdatedAt { get; set; }
	}
}
