namespace vinho_backend.Application.DTOs.Responses.Base
{
	public class PagedResponse<T> : BaseResponse<List<T>>
	{
		public int TotalCount { get; set; }
		public int Page { get; set; }
		public int PageSize { get; set; }
		public int TotalPages =>
			PageSize <= 0
				? 1
				: Math.Max(1, (int)Math.Ceiling((double)TotalCount / PageSize));

		public static PagedResponse<T> Success(List<T> data, int total, int page, int pageSize, string message = "Success")
		{
			return new PagedResponse<T>
			{
				IsSuccess = true,
				Message = message,
				Payload = data,
				TotalCount = total,
				Page = page,
				PageSize = pageSize
			};
		}

		public static PagedResponse<T> Fail(
			string message,
			List<string>? errors = null,
			int page = 1,
			int pageSize = 10)
		{
			return new PagedResponse<T>
			{
				IsSuccess = false,
				Message = message,
				Errors = errors,
				Payload = new List<T>(),
				TotalCount = 0,
				Page = page,
				PageSize = pageSize
			};
		}
	}
}
