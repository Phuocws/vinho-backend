using FluentValidation;
using vinho_backend.Application.DTOs.Requests.Messages;

namespace vinho_backend.Application.Validators.Messages
{
	public class CreateMessageValidator : AbstractValidator<CreateMessageRequest>
	{
		public CreateMessageValidator()
		{
			RuleFor(x => x.ConversationId)
				.NotEmpty().WithMessage("ConversationId is required.");
			RuleFor(x => x.Sender)
				.IsInEnum().WithMessage("Sender must be a valid SenderType.");
			RuleFor(x => x.Content)
				.NotEmpty().WithMessage("Content is required.")
				.MaximumLength(1000).WithMessage("Content must not exceed 1000 characters.");
		}
	}
}
