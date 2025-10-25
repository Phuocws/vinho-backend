namespace vinho_backend.Application.DTOs.Requests.Budgets
{
	public class CreateBudgetRequest
	{
		public Guid UserId { get; set; }
		public Guid CategoryId { get; set; }
		public decimal LimitAmount { get; set; }
		public DateOnly Month { get; set; }
	}
}
