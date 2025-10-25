using FluentValidation;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using vinho_backend.Application.DTOs.Requests.Budgets;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Budgets;
using vinho_backend.Application.Extensions;
using vinho_backend.Application.Interfaces.Repositories;
using vinho_backend.Application.Interfaces.Services;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Services
{
	public class BudgetService : IBudgetService
	{
		private readonly IMapper _mapper;
		private readonly IGenericRepository<Budget> _budgetRepository;
		private readonly IValidator<CreateBudgetRequest> _createBudgetValidator;
		private readonly IValidator<UpdateBudgetRequest> _updateBudgetValidator;
		public BudgetService(IMapper mapper, IGenericRepository<Budget> budgetRepository, IValidator<CreateBudgetRequest> createBudgetValidator, IValidator<UpdateBudgetRequest> updateBudgetValidator)
		{
			_mapper = mapper;
			_budgetRepository = budgetRepository;
			_createBudgetValidator = createBudgetValidator;
			_updateBudgetValidator = updateBudgetValidator;
		}

		public async Task<BaseResponse<string>> CreateBudgetAsync(CreateBudgetRequest request)
		{
			var validationResult = await _createBudgetValidator.ValidateAsync(request);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return BaseResponse<string>.Fail("Validation failed", errors);
			}
			var budget = _mapper.Map<Budget>(request);
			await _budgetRepository.AddAsync(budget);
			var result = await _budgetRepository.SaveChangesAsync();
			return result
				? BaseResponse<string>.Success("Budget created successfully")
				: BaseResponse<string>.Fail("Failed to create budget");
		}

		public async Task<BaseResponse<string>> DeleteBudgetAsync(Guid id)
		{
			var budget = await _budgetRepository.GetByIdAsync(id);
			if (budget == null)
			{
				return BaseResponse<string>.Fail("Budget not found");
			}
			_budgetRepository.Remove(budget);
			var result = await _budgetRepository.SaveChangesAsync();
			return result
				? BaseResponse<string>.Success("Budget deleted successfully")
				: BaseResponse<string>.Fail("Failed to delete budget");
		}

		public async Task<BaseResponse<GetBudgetResponse>> GetBudgetByIdAsync(Guid id)
		{
			var budget = await _budgetRepository.GetByIdAsync(id);
			if (budget == null)
			{
				return BaseResponse<GetBudgetResponse>.Fail("Budget not found");
			}
			var response = _mapper.Map<GetBudgetResponse>(budget);
			return BaseResponse<GetBudgetResponse>.Success(response);
		}

		public async Task<PagedResponse<GetBudgetResponse>> GetBudgetsAsync(GetPagedBudgetsRequest request)
		{
			Expression<Func<Budget, bool>> filter = b => true;
			if (request.UserId.HasValue)
			{
				filter = filter.AndAlso(b => b.UserId == request.UserId.Value);
			}
			if (request.CategoryId.HasValue)
			{
				filter = filter.AndAlso(b => b.CategoryId == request.CategoryId.Value);
			}
			if (request.StartRangeAmount.HasValue)
			{
				filter = filter.AndAlso(b => b.LimitAmount >= request.StartRangeAmount.Value);
			}
			if (request.EndRangeAmount.HasValue)
			{
				filter = filter.AndAlso(b => b.LimitAmount <= request.EndRangeAmount.Value);
			}
			if (request.Month.HasValue)
			{
				filter = filter.AndAlso(b => b.Month == request.Month.Value);
			}
			if (request.FromMonth.HasValue)
			{
				filter = filter.AndAlso(b => b.Month >= request.FromMonth.Value);
			}
			if (request.ToMonth.HasValue)
			{
				filter = filter.AndAlso(b => b.Month <= request.ToMonth.Value);
			}
			if (request.CategoryType.HasValue)
			{
				filter = filter.AndAlso(b => b.Category != null && b.Category.Type == request.CategoryType.Value);
			}
			var (budgets, totalCount) = await _budgetRepository.GetPagedAsync(
				filter: filter,
				include: x => x.Include(b => b.Category),
				orderBy: b => b.ApplySorting(request.SortBy, request.SortDescending),
				pageNumber: request.PageNumber,
				pageSize: request.PageSize,
				asNoTracking: true);
			if (budgets == null || !budgets.Any())
			{
				return PagedResponse<GetBudgetResponse>.Success(new List<GetBudgetResponse>(), 0, request.PageNumber, request.PageSize, "No budgets found");
			}
			var budgetResponses = _mapper.Map<List<GetBudgetResponse>>(budgets);
			return PagedResponse<GetBudgetResponse>.Success(budgetResponses, totalCount, request.PageNumber, request.PageSize);
		}

		public async Task<BaseResponse<string>> UpdateBudgetAsync(Guid id, UpdateBudgetRequest request)
		{
			var validationResult = await _updateBudgetValidator.ValidateAsync(request);
			if (validationResult != null)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return BaseResponse<string>.Fail("Validation failed", errors);
			}
			var budget = await _budgetRepository.GetByIdAsync(id);
			if (budget == null)
			{
				return BaseResponse<string>.Fail("Budget not found.");
			}
			_mapper.Map(request, budget);
			_budgetRepository.Update(budget);
			var result = await _budgetRepository.SaveChangesAsync();
			return result
				? BaseResponse<string>.Success("Budget updated successfull")
				: BaseResponse<string>.Fail("Failed to update budget");
		}
	}
}
