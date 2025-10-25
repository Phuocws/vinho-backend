using vinho_backend.Application.DTOs.Requests.Categories;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Categories;

namespace vinho_backend.Application.Interfaces.Services
{
	public interface ICategoryService
	{
		public Task<BaseResponse<GetCategoryResponse>> GetCategoryByIdAsync(Guid id);
		public Task<PagedResponse<GetCategoryResponse>> GetCategoriesAsync(GetPagedCategoriesRequest request);
		public Task<BaseResponse<string>> CreateAsync(CreateCategoryRequest request);
		public Task<BaseResponse<string>> UpdateAsync(Guid id, UpdateCategoryRequest request);
		public Task<BaseResponse<string>> DeleteAsync(Guid id);
	}
}
