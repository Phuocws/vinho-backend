using FluentValidation;
using vinho_backend.Application.DTOs.Requests.Categories;

namespace vinho_backend.Application.Validators.Categories
{
	public class UpdateCategoryValidator : AbstractValidator<UpdateCategoryRequest>
	{
		public UpdateCategoryValidator()
		{
			RuleFor(x => x.Name)
				.NotEmpty().WithMessage("Category name is required.")
				.MaximumLength(100).WithMessage("Category name must not exceed 100 characters.");
			RuleFor(x => x.Description)
				.MaximumLength(250).WithMessage("Category description must not exceed 250 characters.");
			RuleFor(x => x.Type)
				.IsInEnum().WithMessage("Category type is invalid.");
		}
	}
}
