using FluentValidation;
using vinho_backend.Application.DTOs.Requests.Categories;

namespace vinho_backend.Application.Validators.Categories
{
	public class CreateCategoryValidator : AbstractValidator<CreateCategoryRequest>
	{
		public CreateCategoryValidator()
		{
			RuleFor(x => x.UserId)
				.NotEqual(Guid.Empty)
				.When(x => x.UserId.HasValue)
				.WithMessage("UserId must be a valid GUID when provided.");

			RuleFor(x => x.Name)
				.NotEmpty().WithMessage("Category name is required.")
				.MaximumLength(100).WithMessage("Category name must not exceed 100 characters.");
			RuleFor(x => x.Description)
				.MaximumLength(250).WithMessage("Category description must not exceed 250 characters.");
			RuleFor(x => x.Type)
				.IsInEnum().WithMessage("Category type must be a valid enum value.");
		}
	}
}
