using vinho_backend.Application.DTOs.Requests.Bases;

namespace vinho_backend.Application.DTOs.Requests.Reports
{
	public class GetPagedReportsRequest : PagedAndSortedRequest
	{
		public Guid? UserId { get; set; }
		public DateOnly? BeginMonth { get; set; }
		public DateOnly? EndMonth { get; set; }
		public string? AISuggestion { get; set; } = string.Empty;
		public decimal? MinTotalIncome { get; set; }
		public decimal? MaxTotalIncome { get; set; }
		public decimal? MinTotalExpense { get; set; }
		public decimal? MaxTotalExpense { get; set; }
	}
}
