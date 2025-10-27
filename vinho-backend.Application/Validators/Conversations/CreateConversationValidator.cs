using FluentValidation;
using vinho_backend.Application.DTOs.Requests.Conversations;

namespace vinho_backend.Application.Validators.Conversations
{
	public class CreateConversationValidator : AbstractValidator<CreateConversationRequest>
	{
		public CreateConversationValidator()
		{
			RuleFor(x => x.UserId)
				.NotEmpty().WithMessage("UserId is required.")
				.NotEqual(Guid.Empty).WithMessage("UserId cannot be an empty GUID.");
			RuleFor(x => x.Title)
				.NotEmpty().WithMessage("Title is required.")
				.MaximumLength(100).WithMessage("Title must not exceed 100 characters.");
		}
	}
}
