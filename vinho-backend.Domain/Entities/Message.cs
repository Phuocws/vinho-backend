using vinho_backend.Domain.Bases;
using vinho_backend.Domain.Enums;

namespace vinho_backend.Domain.Entities
{
	public class Message : IAuditableEntity, ISoftDeleteEntity
	{
		public Guid Id { get; set; }
		public Guid ConversationId { get; set; }
		public SenderType Sender { get; set; }
		public string Content { get; set; } = string.Empty;

		// navigation property
		public virtual Conversation Conversation { get; set; } = null!;

		// implement auditable and soft delete properties
		public DateTime? DeletedAt { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime UpdatedAt { get; set; }
	}
}
