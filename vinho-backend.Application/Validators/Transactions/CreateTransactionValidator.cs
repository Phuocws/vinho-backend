using FluentValidation;
using vinho_backend.Application.DTOs.Requests.Transactions;

namespace vinho_backend.Application.Validators.Transactions
{
	public class CreateTransactionValidator : AbstractValidator<CreateTransactionRequest>
	{
		public CreateTransactionValidator()
		{
			RuleFor(x => x.UserId)
				.NotEmpty().WithMessage("UserId is required.")
				.NotEqual(Guid.Empty).WithMessage("UserId cannot be an empty GUID.");
			RuleFor(x => x.CategoryId)
				.NotEmpty().WithMessage("CategoryId is required.")
				.NotEqual(Guid.Empty).WithMessage("CategoryId cannot be an empty GUID.");
			RuleFor(x => x.Amount)
				.NotEmpty().WithMessage("Amount is required.")
				.GreaterThan(0).WithMessage("Amount must be greater than zero.");
			RuleFor(x => x.Description)
				.NotEmpty().WithMessage("Description is required.")
				.MaximumLength(500).WithMessage("Description cannot exceed 500 characters.");
			RuleFor(x => x.TransactionDate)
				.NotEmpty().WithMessage("TransactionDate is required.")
				.LessThanOrEqualTo(DateTime.MinValue).WithMessage("TransactionDate cannot be earlier than the minimum date.");
			RuleFor(x => x.NotificationSentAt)
				.Must((request, notificationSentAt) =>
				{
					if (notificationSentAt.HasValue)
					{
						return request.IsNotificationEnabled;
					}
					return true;
				})
				.WithMessage("NotificationSentAt can only be set if IsNotificationEnabled is true.")
				.GreaterThanOrEqualTo(DateTime.UtcNow.AddMinutes(5))
				.WithMessage("NotificationSentAt must be at least 5 minutes in the future when IsNotificationEnabled is true.");
		}
	}
}
