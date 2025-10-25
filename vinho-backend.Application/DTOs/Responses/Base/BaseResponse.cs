namespace vinho_backend.Application.DTOs.Responses.Base
{
	public class BaseResponse
	{
		public bool IsSuccess { get; set; } = true;
		public string Message { get; set; } = "OK";
		public List<string>? Errors { get; set; }

		public static BaseResponse Success(string message = "Success")
			=> new() { IsSuccess = true, Message = message };

		public static BaseResponse Fail(string message, List<string>? errors = null)
			=> new() { IsSuccess = false, Message = message, Errors = errors };
	}

	public class BaseResponse<T> : BaseResponse
	{
		public T? Payload { get; set; }

		public static BaseResponse<T> Success(T data, string message = "Success")
			=> new() { IsSuccess = true, Message = message, Payload = data };

		public static new BaseResponse<T> Fail(string message, List<string>? errors = null)
			=> new() { IsSuccess = false, Message = message, Errors = errors };
	}
}
