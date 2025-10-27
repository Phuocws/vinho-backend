using Microsoft.AspNetCore.Identity;
using vinho_backend.Domain.Bases;

namespace vinho_backend.Domain.Entities
{
	public class User : IdentityUser<Guid>, IAuditableEntity, ISoftDeleteEntity
	{
		public string FullName { get; set; } = string.Empty;
		public bool IsActive { get; set; } = true;
		public string RefreshToken { get; set; } = string.Empty;
		public DateTime RefreshTokenExpiryTime { get; set; } = DateTime.UtcNow.AddDays(7);

		// navigation properties
		public virtual ICollection<Category> Categories { get; set; } = new List<Category>();
		public virtual ICollection<Transaction> Transactions { get; set; } = new List<Transaction>();
		public virtual ICollection<Budget> Budgets { get; set; } = new List<Budget>();
		public virtual ICollection<Report> Reports { get; set; } = new List<Report>();
		public virtual ICollection<Conversation> Conversations { get; set; } = new List<Conversation>();

		// implementationsoft audit and soft delete
		public DateTime? DeletedAt { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime UpdatedAt { get; set; }
	}
}
