using FluentValidation;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using vinho_backend.Application.DTOs.Requests.Categories;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Categories;
using vinho_backend.Application.Extensions;
using vinho_backend.Application.Interfaces.Repositories;
using vinho_backend.Application.Interfaces.Services;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Services
{
	public class CategoryService : ICategoryService
	{
		private readonly IValidator<CreateCategoryRequest> _createValidator;
		private readonly IValidator<UpdateCategoryRequest> _updateValidator;
		private readonly IMapper _mapper;
		private readonly IGenericRepository<Category> _categoryRepository;
		private readonly IGenericRepository<Transaction> _transactionRepository;
		private readonly IGenericRepository<Budget> _budgetRepository;

		public CategoryService(IValidator<CreateCategoryRequest> createValidator, IValidator<UpdateCategoryRequest> updateValidator, IMapper mapper, IGenericRepository<Category> categoryRepository, IGenericRepository<Transaction> transactionRepository, IGenericRepository<Budget> budgetRepository)
		{
			_createValidator = createValidator;
			_updateValidator = updateValidator;
			_mapper = mapper;
			_categoryRepository = categoryRepository;
			_transactionRepository = transactionRepository;
			_budgetRepository = budgetRepository;
		}

		public async Task<BaseResponse<string>> CreateAsync(CreateCategoryRequest request)
		{
			var validationResult = await _createValidator.ValidateAsync(request);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return BaseResponse<string>.Fail("Validation failed", errors);
			}
			var categoryEntity = _mapper.Map<Category>(request);
			await _categoryRepository.AddAsync(categoryEntity);
			var result = await _categoryRepository.SaveChangesAsync();
			return result
				? BaseResponse<string>.Success("Category created successfully")
				: BaseResponse<string>.Fail("Failed to create category");
		}

		public async Task<BaseResponse<string>> DeleteAsync(Guid id)
		{
			var category = await _categoryRepository.GetByIdAsync(id);
			if (category == null)
			{
				return BaseResponse<string>.Fail("Category not found");
			}

			var hasTransactions = await _transactionRepository.AnyAsync(t => t.CategoryId == id && t.DeletedAt == null);
			if (hasTransactions)
			{
				return BaseResponse<string>.Fail("Cannot delete category because it has related transactions");
			}

			var hasBudgets = await _budgetRepository.AnyAsync(b => b.CategoryId == id && b.DeletedAt == null);
			if (hasBudgets)
			{
				return BaseResponse<string>.Fail("Cannot delete category because it has related budgets");
			}

			_categoryRepository.Remove(category);
			var result = await _categoryRepository.SaveChangesAsync();
			return result
				? BaseResponse<string>.Success("Category deleted successfully")
				: BaseResponse<string>.Fail("Failed to delete category");
		}

		public async Task<PagedResponse<GetCategoryResponse>> GetCategoriesAsync(GetPagedCategoriesRequest request)
		{
			Expression<Func<Category, bool>> filter = c => true;
			if (request.UserId.HasValue)
			{
				filter = filter.AndAlso(c => c.UserId == request.UserId.Value);
			}
			if (!string.IsNullOrEmpty(request.Name))
			{
				var keyword = request.Name.Trim();
				filter = filter.AndAlso(u =>
					u.Name != null &&
					(
						EF.Functions.Collate(u.Name, "Vietnamese_CI_AI").Contains(keyword) ||
						EF.Functions.Collate(u.Name, "Latin1_General_CI_AI").Contains(keyword)
					)
				);
			}
			if (!string.IsNullOrEmpty(request.Description))
			{
				var keyword = request.Description.Trim();
				filter = filter.AndAlso(u =>
					u.Description != null &&
					(
						EF.Functions.Collate(u.Description, "Vietnamese_CI_AI").Contains(keyword) ||
						EF.Functions.Collate(u.Description, "Latin1_General_CI_AI").Contains(keyword)
					)
				);
			}
			if (request.Type.HasValue)
			{
				filter = filter.AndAlso(c => c.Type == request.Type.Value);
			}

			var (categories, totalCount) = await _categoryRepository.GetPagedAsync(
				filter: filter,
				orderBy: c => c.ApplySorting(request.SortBy, request.SortDescending),
				pageNumber: request.PageNumber,
				pageSize: request.PageSize
			);
			if (categories == null || !categories.Any())
			{
				return PagedResponse<GetCategoryResponse>.Success(new List<GetCategoryResponse>(), 0, request.PageNumber, request.PageSize);
			}
			var responses = _mapper.Map<List<GetCategoryResponse>>(categories);
			return PagedResponse<GetCategoryResponse>.Success(responses, totalCount, request.PageNumber, request.PageSize);
		}

		public async Task<BaseResponse<GetCategoryResponse>> GetCategoryByIdAsync(Guid id)
		{
			var category = await _categoryRepository.GetByIdAsync(id);
			if (category == null)
			{
				return BaseResponse<GetCategoryResponse>.Fail("Category not found");
			}
			var categoryResponse = _mapper.Map<GetCategoryResponse>(category);
			return BaseResponse<GetCategoryResponse>.Success(categoryResponse);
		}

		public async Task<BaseResponse<string>> UpdateAsync(Guid id, UpdateCategoryRequest request)
		{
			var validationResult = await _updateValidator.ValidateAsync(request);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return BaseResponse<string>.Fail("Validation failed", errors);
			}
			var category = await _categoryRepository.GetByIdAsync(id);
			if (category == null)
			{
				return BaseResponse<string>.Fail("Category not found");
			}
			_mapper.Map(request, category);
			_categoryRepository.Update(category);
			var result = await _categoryRepository.SaveChangesAsync();
			return result
				? BaseResponse<string>.Success("Category updated successfully")
				: BaseResponse<string>.Fail("Failed to update category");
		}
	}
}
