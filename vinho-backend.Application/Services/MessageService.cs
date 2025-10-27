using FluentValidation;
using MapsterMapper;
using System.Linq.Expressions;
using vinho_backend.Application.DTOs.Requests.Messages;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Messages;
using vinho_backend.Application.Extensions;
using vinho_backend.Application.Interfaces.Repositories;
using vinho_backend.Application.Interfaces.Services;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Services
{
	public class MessageService : IMessageService
	{
		private readonly IGenericRepository<Message> _messageRepository;
		private readonly IMapper _mapper;
		private readonly IValidator<CreateMessageRequest> _createMessageValidator;

		public MessageService(IGenericRepository<Message> messageRepository, IMapper mapper, IValidator<CreateMessageRequest> createMessageValidator)
		{
			_messageRepository = messageRepository;
			_mapper = mapper;
			_createMessageValidator = createMessageValidator;
		}

		public async Task<bool> CreateMessageAsync(CreateMessageRequest request)
		{
			var validationResult = await _createMessageValidator.ValidateAsync(request);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return false;
			}
			var messageEntity = _mapper.Map<Message>(request);
			await _messageRepository.AddAsync(messageEntity);
			var result = await _messageRepository.SaveChangesAsync();
			return result;
		}

		public async Task<PagedResponse<GetMessageResponse>> GetAllMessagesAsync(GetPagedMessagesRequest request)
		{
			Expression<Func<Message, bool>> filter = m => true;
			if (request.ConversationId.HasValue)
			{
				filter = filter.AndAlso(m => m.ConversationId == request.ConversationId.Value);
			}
			var (messages, totalCount) = await _messageRepository.GetPagedAsync(
				filter: filter,
				orderBy: c => c.ApplySorting(request.SortBy, request.SortDescending),
				pageNumber: request.PageNumber,
				pageSize: request.PageSize
			);
			if (messages == null || !messages.Any())
			{
				return PagedResponse<GetMessageResponse>.Success(new List<GetMessageResponse>(), 0, request.PageNumber, request.PageSize);
			}
			var responses = _mapper.Map<List<GetMessageResponse>>(messages);
			return PagedResponse<GetMessageResponse>.Success(responses, totalCount, request.PageNumber, request.PageSize);
		}

		public async Task<BaseResponse<GetMessageResponse>> GetMessageByIdAsync(Guid messageId)
		{
			var message = await _messageRepository.GetByIdAsync(messageId);
			if (message == null)
			{
				return BaseResponse<GetMessageResponse>.Fail("Message not found");
			}
			else
			{
				var response = _mapper.Map<GetMessageResponse>(message);
				return BaseResponse<GetMessageResponse>.Success(response);
			}
		}
	}
}
