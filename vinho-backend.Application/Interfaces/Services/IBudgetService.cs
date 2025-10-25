using vinho_backend.Application.DTOs.Requests.Budgets;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Budgets;

namespace vinho_backend.Application.Interfaces.Services
{
	public interface IBudgetService
	{
		public Task<PagedResponse<GetBudgetResponse>> GetBudgetsAsync(GetPagedBudgetsRequest request);
		public Task<BaseResponse<GetBudgetResponse>> GetBudgetByIdAsync(Guid id);
		public Task<BaseResponse<string>> CreateBudgetAsync(CreateBudgetRequest request);
		public Task<BaseResponse<string>> UpdateBudgetAsync(Guid id, UpdateBudgetRequest request);
		public Task<BaseResponse<string>> DeleteBudgetAsync(Guid id);
	}
}
