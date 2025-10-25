using vinho_backend.Application.DTOs.Requests.Bases;
using vinho_backend.Domain.Enums;

namespace vinho_backend.Application.DTOs.Requests.Budgets
{
	public class GetPagedBudgetsRequest : PagedAndSortedRequest
	{
		public Guid? UserId { get; set; }
		public Guid? CategoryId { get; set; }
		public CategoryType? CategoryType { get; set; }
		public decimal? StartRangeAmount { get; set; }
		public decimal? EndRangeAmount { get; set; }
		public DateOnly? Month { get; set; }
		public DateOnly? FromMonth { get; set; }
		public DateOnly? ToMonth { get; set; }
	}
}
