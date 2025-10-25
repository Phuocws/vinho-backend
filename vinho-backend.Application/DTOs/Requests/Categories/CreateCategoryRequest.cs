using vinho_backend.Domain.Enums;

namespace vinho_backend.Application.DTOs.Requests.Categories
{
	public class CreateCategoryRequest
	{
		public Guid? UserId { get; set; }
		public string Name { get; set; } = string.Empty;
		public string Description { get; set; } = string.Empty;
		public CategoryType Type { get; set; }
	}
}
