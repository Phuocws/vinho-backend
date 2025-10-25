using FluentValidation;
using vinho_backend.Application.DTOs.Requests.Budgets;

namespace vinho_backend.Application.Validators.Budgets
{
	public class UpdateBudgetValidator : AbstractValidator<UpdateBudgetRequest>
	{
		public UpdateBudgetValidator()
		{
			RuleFor(x => x.CategoryId)
				.NotEmpty().WithMessage("CategoryId is required.")
				.NotEqual(Guid.Empty).WithMessage("CategoryId cannot be an empty GUID.");
			RuleFor(x => x.LimitAmount)
				.NotEmpty().WithMessage("LimitAmount is required.")
				.GreaterThan(0).WithMessage("LimitAmount must be greater than zero.");
		}
	}
}
