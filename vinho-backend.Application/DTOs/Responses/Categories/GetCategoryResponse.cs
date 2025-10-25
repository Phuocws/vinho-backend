using vinho_backend.Domain.Enums;

namespace vinho_backend.Application.DTOs.Responses.Categories
{
	public class GetCategoryResponse
	{
		public Guid Id { get; set; }
		public Guid? UserId { get; set; }
		public string Name { get; set; } = string.Empty;
		public string Description { get; set; } = string.Empty;
		public CategoryType Type { get; set; }
	}
}
