using FluentValidation;
using vinho_backend.Application.DTOs.Requests.Users;

namespace vinho_backend.Application.Validators.Users
{
	public class UpdateProfileValidator : AbstractValidator<UpdateProfileRequest>
	{
		public UpdateProfileValidator()
		{
			RuleFor(x => x.FullName)
				.NotEmpty().WithMessage("Full name is required.")
				.MaximumLength(100).WithMessage("Full name must not exceed 100 characters.");
		}
	}
}
