namespace vinho_backend.Application.DTOs.Responses.Messages
{
	public class GetMessageResponse
	{
		public Guid Id { get; set; }
		public Guid ConversationId { get; set; }
		public string Sender { get; set; } = string.Empty;
		public string Content { get; set; } = string.Empty;
		public string CreatedAt { get; set; } = string.Empty;
		public string UpdatedAt { get; set; } = string.Empty;
	}
}
