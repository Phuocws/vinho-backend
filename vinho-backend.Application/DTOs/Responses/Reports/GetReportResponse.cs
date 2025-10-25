namespace vinho_backend.Application.DTOs.Responses.Reports
{
	public class GetReportResponse
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }
		public DateOnly Month { get; set; }
		public string AISuggestion { get; set; } = string.Empty;
		public decimal TotalIncome { get; set; }
		public decimal TotalExpense { get; set; }
	}
}
