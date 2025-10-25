using vinho_backend.Application.DTOs.Requests.Bases;
using vinho_backend.Domain.Enums;

namespace vinho_backend.Application.DTOs.Requests.Transactions
{
	public class GetPagedTransactionsRequest : PagedAndSortedRequest
	{
		public Guid? UserId { get; set; }
		public Guid? CategoryId { get; set; }
		public CategoryType? CategoryType { get; set; }
		public decimal? StartRangeAmount { get; set; }
		public decimal? EndRangeAmount { get; set; }
		public string? Description { get; set; } = string.Empty;
		public DateOnly? Date { get; set; }
		public DateOnly? FromDate { get; set; }
		public DateOnly? ToDate { get; set; }
	}
}
