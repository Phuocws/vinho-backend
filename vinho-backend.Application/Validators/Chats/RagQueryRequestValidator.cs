using FluentValidation;
using vinho_backend.Application.DTOs.Requests.AIs;

namespace vinho_backend.Application.Validators.Chats
{
	public class RagQueryRequestValidator : AbstractValidator<RagQueryRequest>
	{
		public RagQueryRequestValidator()
		{
			RuleFor(x => x.Question)
				.NotEmpty().WithMessage("Question must not be empty.")
				.MaximumLength(2000).WithMessage("Question must not exceed 2000 characters.");
		}
	}
}
