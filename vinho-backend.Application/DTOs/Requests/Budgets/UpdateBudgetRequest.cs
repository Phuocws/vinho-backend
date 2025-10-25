namespace vinho_backend.Application.DTOs.Requests.Budgets
{
	public class UpdateBudgetRequest
	{
		public Guid CategoryId { get; set; }
		public decimal LimitAmount { get; set; }
	}
}
