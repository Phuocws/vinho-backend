using vinho_backend.Application.DTOs.Requests.Bases;

namespace vinho_backend.Application.DTOs.Requests.Conversations
{
	public class GetPagedConversationsRequest : PagedAndSortedRequest
	{
		public Guid? UserId { get; set; }
	}
}
