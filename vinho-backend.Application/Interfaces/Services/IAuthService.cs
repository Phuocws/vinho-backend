using vinho_backend.Application.DTOs.Requests.Auths;
using vinho_backend.Application.DTOs.Responses.Auths;
using vinho_backend.Application.DTOs.Responses.Base;

namespace vinho_backend.Application.Interfaces.Services
{
	public interface IAuthService
	{
		public Task<BaseResponse<string>> RegisterAsync(RegisterRequest register, string role = "User");
		public Task<BaseResponse<string>> VerifyEmailAsync(string email, string token);
		public Task<BaseResponse<TokenResponse>> LoginAsync(LoginRequest login);
		public Task<BaseResponse<TokenResponse>> LoginWithGoogleAsync(GoogleLoginRequest request);
		public Task<BaseResponse<TokenResponse>> RefreshTokenAsync(RefreshTokenRequest request);
		public Task<BaseResponse<string>> ForgotPasswordAsync(ForgotPasswordRequest request);
		public Task<BaseResponse<string>> ResetPasswordAsync(ResetPasswordRequest request);
	}
}
