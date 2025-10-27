namespace vinho_backend.Application.DTOs.Requests.AIs
{
	public class RagQueryRequest
	{
		public Guid UserId { get; set; }
		public Guid? ConversationId { get; set; }
		public string Question { get; set; } = string.Empty;
	}
}
