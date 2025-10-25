namespace vinho_backend.Application.DTOs.Requests.Reports
{
	public class CreateReportRequest
	{
		public Guid UserId { get; set; }
		public DateOnly Month { get; set; }
		public string AISuggestion { get; set; } = string.Empty;
		public decimal TotalIncome { get; set; }
		public decimal TotalExpense { get; set; }

		// Prompt helper properties
		public List<TopCategoryDto> TopCategories { get; set; } = new();
		public decimal PreviousMonthIncome { get; set; }
		public decimal PreviousMonthExpense { get; set; }

		// Budgets for the month (per-category). Used to make AI suggestions aware of budget limits.
		public List<BudgetDto> Budgets { get; set; } = new();
	}

	public class TopCategoryDto
	{
		public string Category { get; set; } = string.Empty;
		public decimal Total { get; set; }
	}

	// Budget info included in prompt: category name, limit, spent and percent used.
	public class BudgetDto
	{
		public string Category { get; set; } = string.Empty;
		public decimal LimitAmount { get; set; }
		public decimal SpentAmount { get; set; }
		public decimal SpentPercent { get; set; }
	}
}
