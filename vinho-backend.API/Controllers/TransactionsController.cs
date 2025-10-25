using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.DTOs.Requests.Transactions;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Transactions;
using vinho_backend.Application.Interfaces.Services;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class TransactionsController : ControllerBase
	{
		private readonly ITransactionService _transactionService;
		public TransactionsController(ITransactionService transactionService)
		{
			_transactionService = transactionService;
		}

		[HttpGet]
		public async Task<PagedResponse<GetTransactionResponse>> GetAllAsync([FromQuery] GetPagedTransactionsRequest request) => await _transactionService.GetTransactionsAsync(request);

		[HttpGet("{id:guid}")]
		public async Task<BaseResponse<GetTransactionResponse>> GetByIdAsync([FromRoute] Guid id) => await _transactionService.GetTransactionByIdAsync(id);

		[HttpPost("user/{id:guid}")]
		public async Task<BaseResponse<string>> CreateAsync([FromBody] CreateTransactionRequest request) => await _transactionService.CreateTransactionAsync(request);

		[HttpPut("{id:guid}")]
		public async Task<BaseResponse<string>> UpdateAsync([FromRoute] Guid id, [FromBody] UpdateTransactionRequest request) => await _transactionService.UpdateTransactionAsync(id, request);

		[HttpDelete("{id:guid}")]
		public async Task<BaseResponse<string>> DeleteAsync([FromRoute] Guid id) => await _transactionService.DeleteTransactionAsync(id);
	}
}
