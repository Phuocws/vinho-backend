namespace vinho_backend.Application.DTOs.Requests.Bases
{
	public class PagedAndSortedRequest
	{
		public int PageNumber { get; set; } = 1;
		public int PageSize { get; set; } = 10;

		public string? SortBy { get; set; }
		public bool SortDescending { get; set; } = false;
	}
}
