using vinho_backend.Application.DTOs.Requests.Bases;
using vinho_backend.Domain.Enums;

namespace vinho_backend.Application.DTOs.Requests.Categories
{
	public class GetPagedCategoriesRequest : PagedAndSortedRequest
	{
		public Guid? UserId { get; set; }
		public string? Name { get; set; }
		public string? Description { get; set; }
		public CategoryType? Type { get; set; }
	}
}
