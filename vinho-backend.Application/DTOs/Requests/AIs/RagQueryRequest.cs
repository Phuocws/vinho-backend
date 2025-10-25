namespace vinho_backend.Application.DTOs.Requests.AIs
{
	public class RagQueryRequest
	{
		// Use string for flexibility; convert to Guid inside service if required.
		public string? UserId { get; set; }
		public string? Question { get; set; }
	}
}
