namespace vinho_backend.Application.DTOs.Responses.Budgets
{
	public class GetBudgetResponse
	{
		public Guid Id { get; set; }
		public Guid UserId { get; set; }
		public Guid CategoryId { get; set; }
		public decimal LimitAmount { get; set; }
		public DateOnly Month { get; set; }
	}
}
