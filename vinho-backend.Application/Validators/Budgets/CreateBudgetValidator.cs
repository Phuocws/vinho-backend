using FluentValidation;
using vinho_backend.Application.DTOs.Requests.Budgets;

namespace vinho_backend.Application.Validators.Budgets
{
	public class CreateBudgetValidator : AbstractValidator<CreateBudgetRequest>
	{
		public CreateBudgetValidator()
		{
			RuleFor(x => x.UserId)
				.NotEmpty().WithMessage("UserId is required.")
				.NotEqual(Guid.Empty).WithMessage("UserId cannot be an empty GUID.");
			RuleFor(x => x.CategoryId)
				.NotEmpty().WithMessage("CategoryId is required.")
				.NotEqual(Guid.Empty).WithMessage("CategoryId cannot be an empty GUID.");
			RuleFor(x => x.LimitAmount)
				.NotEmpty().WithMessage("LimitAmount is required.")
				.GreaterThan(0).WithMessage("LimitAmount must be greater than zero.");
			RuleFor(x => x.Month)
				.NotEmpty().WithMessage("Month is required.");
		}
	}
}
