using FluentValidation;
using vinho_backend.Application.DTOs.Requests.Auths;

namespace vinho_backend.Application.Validators.Auths
{
	public class ResetPasswordValidator : AbstractValidator<ResetPasswordRequest>
	{
		public ResetPasswordValidator()
		{
			RuleFor(x => x.Email)
				.NotEmpty().WithMessage("Email is required.")
				.EmailAddress().WithMessage("Invalid email format.");
			RuleFor(x => x.Token)
				.NotEmpty().WithMessage("Token is required.");
			RuleFor(x => x.Password)
				.NotEmpty().WithMessage("Password is required.")
				.MinimumLength(6).WithMessage("Password must be at least 6 characters long.");
			RuleFor(x => x.ConfirmPassword)
				.NotEmpty().WithMessage("Confirm Password is required.")
				.Equal(x => x.Password).WithMessage("Confirm Password must match Password.");
		}
	}
}
