using vinho_backend.Domain.Enums;

namespace vinho_backend.Application.DTOs.Requests.Messages
{
	public class CreateMessageRequest
	{
		public Guid ConversationId { get; set; }
		public SenderType Sender { get; set; }
		public string Content { get; set; } = string.Empty;
	}
}
