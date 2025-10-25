namespace vinho_backend.Application.DTOs.Requests.Auths
{
	public class ForgotPasswordRequest
	{
		public string? Email { get; set; }
		public string? ClientUri { get; set; }
	}
}
