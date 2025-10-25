namespace vinho_backend.Application.DTOs.Responses.Users
{
	public class GetProfileResponse
	{
		public Guid Id { get; set; }
		public string Email { get; set; } = string.Empty;
		public string FullName { get; set; } = string.Empty;
		public DateTime CreatedAt { get; set; }
		public bool IsActive { get; set; }
	}
}
