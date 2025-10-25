namespace vinho_backend.Domain.Bases
{
	public interface IAuditableEntity
	{
		public DateTime CreatedAt { get; set; }
		public DateTime UpdatedAt { get; set; }
	}
}