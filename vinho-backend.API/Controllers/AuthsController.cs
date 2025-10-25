using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.DTOs.Requests.Auths;
using vinho_backend.Application.DTOs.Responses.Auths;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.Interfaces.Services;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class AuthsController : ControllerBase
	{
		private readonly IAuthService _authService;
		public AuthsController(IAuthService authService)
		{
			_authService = authService;
		}

		[HttpPost("register")]
		[AllowAnonymous]
		public async Task<BaseResponse<string>> Register([FromBody] RegisterRequest request)
			=> await _authService.RegisterAsync(request);

		[HttpPost("register/admin")]
		[Authorize(Roles = "Admin")]
		public async Task<BaseResponse<string>> RegisterByAdmin([FromBody] RegisterRequest request, [FromQuery] string role = "Admin")
			=> await _authService.RegisterAsync(request, role);

		[HttpGet("verify-email")]
		[AllowAnonymous]
		public async Task<BaseResponse<string>> VerifyEmail([FromQuery] string email, [FromQuery] string token)
			=> await _authService.VerifyEmailAsync(email, token);

		[HttpPost("login")]
		[AllowAnonymous]
		public async Task<BaseResponse<TokenResponse>> Login([FromBody] LoginRequest request)
			=> await _authService.LoginAsync(request);

		[HttpPost("google-login")]
		[AllowAnonymous]
		public async Task<BaseResponse<TokenResponse>> GoogleLogin([FromBody] GoogleLoginRequest request)
			=> await _authService.LoginWithGoogleAsync(request);

		[HttpPost("refresh-token")]
		[AllowAnonymous]
		public async Task<BaseResponse<TokenResponse>> RefreshToken([FromBody] RefreshTokenRequest request)
			=> await _authService.RefreshTokenAsync(request);

		[HttpPost("forgot-password")]
		[AllowAnonymous]
		public async Task<BaseResponse<string>> ForgotPassword([FromBody] ForgotPasswordRequest request)
			=> await _authService.ForgotPasswordAsync(request);

		[HttpPost("reset-password")]
		[AllowAnonymous]
		public async Task<BaseResponse<string>> ResetPassword([FromBody] ResetPasswordRequest request)
			=> await _authService.ResetPasswordAsync(request);

		[HttpGet("Test")]
		[Authorize]
		public IActionResult Test()
		{
			return Ok("API is working!");
		}
	}
}
