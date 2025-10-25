using FluentValidation;
using Google.Apis.Auth;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using vinho_backend.Application.DTOs.Requests.Auths;
using vinho_backend.Application.DTOs.Responses.Auths;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.Interfaces.Repositories;
using vinho_backend.Application.Interfaces.Services;
using vinho_backend.Application.Interfaces.Services.ThirdPartyServices;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Services
{
	public class AuthService : IAuthService
	{
		private readonly IEmailTemplateService _templateService;
		private readonly UserManager<User> _userManager;
		private readonly IEmailService _emailService;
		private readonly IAuthRepository _authRepository;
		private readonly IValidator<ResetPasswordRequest> _validator;

		public AuthService(IEmailTemplateService templateService, UserManager<User> userManager, IEmailService emailService, IAuthRepository authRepository, IValidator<ResetPasswordRequest> validator)
		{
			_templateService = templateService;
			_userManager = userManager;
			_emailService = emailService;
			_authRepository = authRepository;
			_validator = validator;
		}

		public async Task<BaseResponse<string>> ForgotPasswordAsync(ForgotPasswordRequest request)
		{
			var user = await _userManager.FindByEmailAsync(request.Email!);
			if (user is null)
				return BaseResponse<string>.Fail("User not found");

			var token = await _userManager.GeneratePasswordResetTokenAsync(user);
			var param = new Dictionary<string, string?>
			{
				{"token", token },
				{"email", request.Email!}
			};

			var callback = QueryHelpers.AddQueryString(request.ClientUri!, param);
			var emailContent = _templateService.GetForgotPasswordTemplate(user.UserName ?? "User", callback);

			await _emailService.SendEmailAsync(user.Email!, "[Ví Nhỏ] Hướng dẫn đặt lại mật khẩu", emailContent);
			return BaseResponse<string>.Success(token);
		}

		public async Task<BaseResponse<TokenResponse>> LoginAsync(LoginRequest request)
		{
			var user = await _userManager.FindByEmailAsync(request.Email!);
			if (user == null)
				return BaseResponse<TokenResponse>.Fail("User not found");

			if (!user.IsActive)
				return BaseResponse<TokenResponse>.Fail("User is inactive");

			var isPasswordValid = await _userManager.CheckPasswordAsync(user, request.Password!);
			if (!isPasswordValid)
				return BaseResponse<TokenResponse>.Fail("Invalid password");

			var isEmailConfirmed = await _userManager.IsEmailConfirmedAsync(user);
			if (!isEmailConfirmed)
				return BaseResponse<TokenResponse>.Fail("Email not confirmed");

			var tokenResponse = await GenerateTokenResponseAsync(user);
			return BaseResponse<TokenResponse>.Success(tokenResponse);
		}

		private async Task<TokenResponse> GenerateTokenResponseAsync(User user)
		{
			var roles = await _userManager.GetRolesAsync(user);
			var role = roles.FirstOrDefault() ?? "User";
			return new TokenResponse()
			{
				AccessToken = await _authRepository.GenerateJwtToken(user, role),
				RefreshToken = await _authRepository.GenerateAndSaveRefreshToken(user)
			};
		}

		public async Task<BaseResponse<TokenResponse>> LoginWithGoogleAsync(GoogleLoginRequest request)
		{
			if (request is null || string.IsNullOrWhiteSpace(request.IdToken))
				return BaseResponse<TokenResponse>.Fail("Invalid request");

			GoogleJsonWebSignature.Payload payload;
			try
			{
				payload = await GoogleJsonWebSignature.ValidateAsync(request.IdToken);
			}
			catch
			{
				return BaseResponse<TokenResponse>.Fail("Invalid Google token");
			}

			var email = payload?.Email;
			if (string.IsNullOrWhiteSpace(email))
				return BaseResponse<TokenResponse>.Fail("Google token does not contain an email");

			User? user = null;
			try
			{
				user = await _userManager.FindByEmailAsync(email);
				if (user is null)
				{
					// Attempt registration via repository; repository returns a created user or null on failure.
					user = await _authRepository.RegisterViaGoogleAsync(payload);
					if (user is null)
						return BaseResponse<TokenResponse>.Fail("Failed to create user account from Google payload");
				}
			}
			catch (Exception ex)
			{
				// Surface repository errors as friendly responses
				return BaseResponse<TokenResponse>.Fail("Google registration failed: " + ex.Message);
			}

			if (!user.IsActive)
				return BaseResponse<TokenResponse>.Fail("Your account is inactive.");

			// Ensure email is confirmed (repository may have done this already for new users)
			if (!user.EmailConfirmed)
			{
				await _authRepository.ConfirmEmailAsync(user);
			}

			// No need for an unconditional double UpdateAsync; repository ConfirmEmailAsync already updates if needed.
			// Generate your own JWT + refresh token
			var tokenResponse = await GenerateTokenResponseAsync(user);

			var roles = await _userManager.GetRolesAsync(user);
			var message = roles.Any() ? "Google login successful" : "Google registration and login successful";

			return BaseResponse<TokenResponse>.Success(tokenResponse, message);
		}

		public async Task<BaseResponse<TokenResponse>> RefreshTokenAsync(RefreshTokenRequest request)
		{
			var user = await _authRepository.ValidateRefreshToken(request.UserId, request.RefreshToken);
			if (user is null)
				return BaseResponse<TokenResponse>.Fail("Invalid refresh token");

			var tokenResponse = await GenerateTokenResponseAsync(user);
			return BaseResponse<TokenResponse>.Success(tokenResponse);
		}

		public async Task<BaseResponse<string>> RegisterAsync(RegisterRequest request, string role)
		{
			var existingUser = await _userManager.FindByEmailAsync(request.Email);
			if (existingUser != null)
				return BaseResponse<string>.Fail("Email already exists");

			var user = new User
			{
				FullName = request.FullName,
				Email = request.Email,
				UserName = request.UserName,
				IsActive = true
			};

			var identityResult = await _userManager.CreateAsync(user, request.Password!);
			if (!identityResult.Succeeded)
				return BaseResponse<string>.Fail(
					"Failed to create user",
					identityResult.Errors.Select(e => e.Description).ToList()
				);

			var roleResult = await _userManager.AddToRoleAsync(user, role);
			if (!roleResult.Succeeded)
				return BaseResponse<string>.Fail(
					"Failed to assign role",
					roleResult.Errors.Select(e => e.Description).ToList()
				);

			var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);

			// Send verification email
			var verifyUrl = QueryHelpers.AddQueryString(
				request.ClientUri!,
				new Dictionary<string, string?>
				{
					{ "email", request.Email! },
					{ "token", token }
				}
			);

			var emailContent = _templateService.GetRegisterTemplate(
				request.FullName ?? request.Email,
				verifyUrl
			);

			await _emailService.SendEmailAsync(request.Email!, "[Ví Nhỏ] Vui lòng xác thực địa chỉ email của bạn", emailContent);

			return BaseResponse<string>.Success(token, "User registered successfully, Please check your email to verify!");

		}

		public async Task<BaseResponse<string>> ResetPasswordAsync(ResetPasswordRequest request)
		{
			var validationResult = await _validator.ValidateAsync(request);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return BaseResponse<string>.Fail("Validation failed", errors);
			}

			var user = await _userManager.FindByEmailAsync(request.Email!);
			if (user is null)
				return BaseResponse<string>.Fail("User not found");

			var resetResult = await _userManager.ResetPasswordAsync(user, request.Token!, request.Password!);
			if (!resetResult.Succeeded)
				return BaseResponse<string>.Fail(
					"Failed to reset password",
					resetResult.Errors.Select(e => e.Description).ToList());

			return BaseResponse<string>.Success("Password reset successfully");
		}

		public async Task<BaseResponse<string>> VerifyEmailAsync(string email, string token)
		{
			var user = await _userManager.FindByEmailAsync(email);
			if (user == null)
			{
				return BaseResponse<string>.Fail("User not found");
			}

			var result = await _userManager.ConfirmEmailAsync(user, token);
			if (!result.Succeeded)
			{
				return BaseResponse<string>.Fail("failed to verify");
			}

			return BaseResponse<string>.Success("Success");
		}
	}
}
