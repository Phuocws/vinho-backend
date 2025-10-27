namespace vinho_backend.Application.DTOs.Requests.Conversations
{
	public class CreateConversationRequest
	{
		public Guid UserId { get; set; }
		public string Title { get; set; } = string.Empty;
	}
}
