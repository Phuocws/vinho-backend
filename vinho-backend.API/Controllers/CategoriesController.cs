using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.DTOs.Requests.Categories;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Categories;
using vinho_backend.Application.Interfaces.Services;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class CategoriesController : ControllerBase
	{
		private readonly ICategoryService _categoryService;

		public CategoriesController(ICategoryService categoryService)
		{
			_categoryService = categoryService;
		}

		[HttpGet]
		public async Task<PagedResponse<GetCategoryResponse>> GetAllAsync([FromQuery] GetPagedCategoriesRequest request) => await _categoryService.GetCategoriesAsync(request);

		[HttpGet("{id:guid}")]
		public async Task<BaseResponse<GetCategoryResponse>> GetByIdAsync([FromRoute] Guid id) => await _categoryService.GetCategoryByIdAsync(id);

		[HttpPost]
		public async Task<BaseResponse<string>> CreateAsync([FromBody] CreateCategoryRequest request) => await _categoryService.CreateAsync(request);

		[HttpPut("{id:guid}")]
		public async Task<BaseResponse<string>> UpdateAsync([FromRoute] Guid id, [FromBody] UpdateCategoryRequest request) => await _categoryService.UpdateAsync(id, request);

		[HttpDelete("{id:guid}")]
		public async Task<BaseResponse<string>> DeleteAsync([FromRoute] Guid id) => await _categoryService.DeleteAsync(id);
	}
}
