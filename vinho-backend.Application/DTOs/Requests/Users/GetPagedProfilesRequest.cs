using vinho_backend.Application.DTOs.Requests.Bases;

namespace vinho_backend.Application.DTOs.Requests.Users
{
	public class GetPagedProfilesRequest : PagedAndSortedRequest
	{
		public string? FullName { get; set; }
		public string? Email { get; set; }
		public bool? IsActive { get; set; }
		public DateOnly? CreatedFrom { get; set; }
		public DateOnly? CreatedTo { get; set; }
	}
}
