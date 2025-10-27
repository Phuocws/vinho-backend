using vinho_backend.Application.DTOs.Requests.Bases;

namespace vinho_backend.Application.DTOs.Requests.Messages
{
	public class GetPagedMessagesRequest : PagedAndSortedRequest
	{
		public Guid? ConversationId { get; set; }
	}
}
