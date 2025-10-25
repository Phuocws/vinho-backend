using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.DTOs.Requests.Budgets;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Budgets;
using vinho_backend.Application.Interfaces.Services;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class BudgetsController : ControllerBase
	{
		private readonly IBudgetService _budgetService;

		public BudgetsController(IBudgetService budgetService)
		{
			_budgetService = budgetService;
		}

		[HttpGet]
		public async Task<PagedResponse<GetBudgetResponse>> GetBudgets([FromQuery] GetPagedBudgetsRequest request) => await _budgetService.GetBudgetsAsync(request);

		[HttpGet("{id}")]
		public async Task<BaseResponse<GetBudgetResponse>> GetBudgetById(Guid id) => await _budgetService.GetBudgetByIdAsync(id);

		[HttpPost]
		public async Task<BaseResponse<string>> CreateBudget([FromBody] CreateBudgetRequest request) => await _budgetService.CreateBudgetAsync(request);

		[HttpPut("{id:guid}")]
		public async Task<BaseResponse<string>> UpdateBudget([FromRoute] Guid id, [FromBody] UpdateBudgetRequest request) => await _budgetService.UpdateBudgetAsync(id, request);

		[HttpDelete("{id:guid}")]
		public async Task<BaseResponse<string>> DeleteBudget([FromRoute] Guid id) => await _budgetService.DeleteBudgetAsync(id);
	}
}
