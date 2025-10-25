using FluentValidation;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using vinho_backend.Application.DTOs.Requests.Transactions;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Transactions;
using vinho_backend.Application.Extensions;
using vinho_backend.Application.Interfaces.Repositories;
using vinho_backend.Application.Interfaces.Services;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Services
{
	public class TransactionService : ITransactionService
	{
		private readonly IGenericRepository<Transaction> _transactionRepository;
		private readonly IMapper _mapper;
		private readonly IValidator<CreateTransactionRequest> _createValidator;
		private readonly IValidator<UpdateTransactionRequest> _updateValidator;
		private readonly ITransactionIndexingService _indexingService;

		public TransactionService(
			IGenericRepository<Transaction> transactionRepository,
			IMapper mapper,
			IValidator<CreateTransactionRequest> createValidator,
			IValidator<UpdateTransactionRequest> updateValidator,
			ITransactionIndexingService indexingService)
		{
			_transactionRepository = transactionRepository;
			_mapper = mapper;
			_createValidator = createValidator;
			_updateValidator = updateValidator;
			_indexingService = indexingService;
		}

		public async Task<BaseResponse<string>> CreateTransactionAsync(CreateTransactionRequest request)
		{
			var validationResult = await _createValidator.ValidateAsync(request);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return BaseResponse<string>.Fail("Validation failed", errors);
			}
			var transactionEntity = _mapper.Map<Transaction>(request);
			await _transactionRepository.AddAsync(transactionEntity);
			var result = await _transactionRepository.SaveChangesAsync();

			if (!result)
				return BaseResponse<string>.Fail("Failed to create transaction");

			// Try immediate indexing; if it fails, enqueue background job for retry
			try
			{
				// Enqueue indexing job (fire-and-forget). Implementation will call embedding+upsert.
				_indexingService.EnqueueIndexTransaction(transactionEntity.Id);
			}
			catch
			{
				// Do not fail transaction creation if indexing fails; logged inside indexing service.
			}

			return BaseResponse<string>.Success("Transaction created successfully");
		}

		public async Task<BaseResponse<string>> DeleteTransactionAsync(Guid id)
		{
			var transaction = await _transactionRepository.GetByIdAsync(id);
			if (transaction == null)
			{
				return BaseResponse<string>.Fail("Transaction not found");
			}
			else
			{
				_transactionRepository.Remove(transaction);
				var result = await _transactionRepository.SaveChangesAsync();
				return result
					? BaseResponse<string>.Success("Transaction deleted successfully")
					: BaseResponse<string>.Fail("Failed to delete transaction");
			}
		}

		public async Task<PagedResponse<GetTransactionResponse>> GetTransactionsAsync(GetPagedTransactionsRequest request)
		{
			Expression<Func<Transaction, bool>> filter = t => true;
			if (request.UserId.HasValue)
			{
				filter = filter.AndAlso(t => t.UserId == request.UserId.Value);
			}
			if (request.CategoryId.HasValue)
			{
				filter = filter.AndAlso(t => t.CategoryId == request.CategoryId.Value);
			}
			if (request.StartRangeAmount.HasValue)
			{
				filter = filter.AndAlso(t => t.Amount >= request.StartRangeAmount.Value);
			}
			if (request.EndRangeAmount.HasValue)
			{
				filter = filter.AndAlso(t => t.Amount <= request.EndRangeAmount.Value);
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
			if (request.Date.HasValue)
			{
				var date = request.Date.Value.ToDateTime(new TimeOnly(0, 0));
				filter = filter.AndAlso(t => t.TransactionDate == date);
			}
			if (request.FromDate.HasValue)
			{
				var from = request.FromDate.Value.ToDateTime(new TimeOnly(0, 0));
				filter = filter.AndAlso(t => t.TransactionDate >= from);
			}
			if (request.ToDate.HasValue)
			{
				var to = request.ToDate.Value.ToDateTime(TimeOnly.MaxValue);
				filter = filter.AndAlso(t => t.TransactionDate <= to);
			}
			if (request.CategoryType.HasValue)
			{
				filter = filter.AndAlso(t => t.Category != null && t.Category.Type == request.CategoryType.Value);
			}
			var (transactions, totalCount) = await _transactionRepository.GetPagedAsync(
				filter: filter,
				include: x => x.Include(t => t.Category),
				orderBy: t => t.ApplySorting(request.SortBy, request.SortDescending),
				pageNumber: request.PageNumber,
				pageSize: request.PageSize
				);
			if (transactions == null || !transactions.Any())
			{
				return PagedResponse<GetTransactionResponse>.Success(new List<GetTransactionResponse>(), 0, request.PageNumber, request.PageSize, "No transactions found");
			}
			var responses = _mapper.Map<List<GetTransactionResponse>>(transactions);
			return PagedResponse<GetTransactionResponse>.Success(responses, totalCount, request.PageNumber, request.PageSize);
		}

		public async Task<BaseResponse<GetTransactionResponse>> GetTransactionByIdAsync(Guid id)
		{
			var transaction = await _transactionRepository.GetByIdAsync(id);
			if (transaction == null)
			{
				return BaseResponse<GetTransactionResponse>.Fail("Transaction not found");
			}
			var response = _mapper.Map<GetTransactionResponse>(transaction);
			return BaseResponse<GetTransactionResponse>.Success(response);
		}

		public async Task<BaseResponse<string>> UpdateTransactionAsync(Guid id, UpdateTransactionRequest request)
		{
			var validationResult = await _updateValidator.ValidateAsync(request);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return BaseResponse<string>.Fail("Validation failed", errors);
			}
			var transaction = await _transactionRepository.GetByIdAsync(id);
			if (transaction == null)
			{
				return BaseResponse<string>.Fail("Transaction not found");
			}
			_mapper.Map(request, transaction);
			_transactionRepository.Update(transaction);
			var result = await _transactionRepository.SaveChangesAsync();

			if (!result)
				return BaseResponse<string>.Fail("Failed to update transaction");

			// Enqueue indexing so updated description is reflected in index
			try
			{
				_indexingService.EnqueueIndexTransaction(transaction.Id);
			}
			catch
			{
				// swallow; indexing errors handled/logged in indexing service
			}

			return result
				? BaseResponse<string>.Success("Transaction updated successfully")
				: BaseResponse<string>.Fail("Failed to update transaction");
		}
	}
}
