namespace vinho_backend.Application.DTOs.Responses.Conversations
{
	public class GetConversationResponse
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }
		public string Title { get; set; } = string.Empty;
		public string CreatedAt { get; set; } = string.Empty;
		public string UpdatedAt { get; set; } = string.Empty;
	}
}
