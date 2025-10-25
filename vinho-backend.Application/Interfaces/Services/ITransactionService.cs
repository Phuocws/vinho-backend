using vinho_backend.Application.DTOs.Requests.Transactions;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Transactions;

namespace vinho_backend.Application.Interfaces.Services
{
	public interface ITransactionService
	{
		public Task<PagedResponse<GetTransactionResponse>> GetTransactionsAsync(GetPagedTransactionsRequest request);
		public Task<BaseResponse<GetTransactionResponse>> GetTransactionByIdAsync(Guid id);
		public Task<BaseResponse<string>> CreateTransactionAsync(CreateTransactionRequest request);
		public Task<BaseResponse<string>> UpdateTransactionAsync(Guid id, UpdateTransactionRequest request);
		public Task<BaseResponse<string>> DeleteTransactionAsync(Guid id);
	}
}
