namespace vinho_backend.Application.DTOs.Responses.AIs
{
	public class RagQueryRespone
	{
		public string Answer { get; set; } = string.Empty;
		public Guid ConversationId { get; set; }
	}
}
