using FluentValidation;
using MapsterMapper;
using System.Linq.Expressions;
using vinho_backend.Application.DTOs.Requests.Conversations;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Conversations;
using vinho_backend.Application.Extensions;
using vinho_backend.Application.Interfaces.Repositories;
using vinho_backend.Application.Interfaces.Services;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Services
{
	public class ConversationService : IConversationService
	{
		private readonly IGenericRepository<Conversation> _conversationRepository;
		private readonly IMapper _mapper;
		private readonly IValidator<CreateConversationRequest> _createConversationValidator;

		public ConversationService(IGenericRepository<Conversation> conversationRepository, IMapper mapper, IValidator<CreateConversationRequest> createConversationValidator)
		{
			_conversationRepository = conversationRepository;
			_mapper = mapper;
			_createConversationValidator = createConversationValidator;
		}

		public async Task<Guid> CreateConversationAsync(CreateConversationRequest request)
		{
			var validationResult = await _createConversationValidator.ValidateAsync(request);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return Guid.Empty;
			}
			var conversationEntity = _mapper.Map<Conversation>(request);
			await _conversationRepository.AddAsync(conversationEntity);
			var result = await _conversationRepository.SaveChangesAsync();
			return result ? conversationEntity.Id : Guid.Empty;
		}

		public async Task<BaseResponse<bool>> DeleteConversationAsync(Guid conversationId)
		{
			var conversation = await _conversationRepository.GetByIdAsync(conversationId);
			if (conversation == null)
			{
				return BaseResponse<bool>.Fail("Conversation not found");
			}
			_conversationRepository.Remove(conversation);
			var result = await _conversationRepository.SaveChangesAsync();
			return result
				? BaseResponse<bool>.Success(true, "Conversation deleted successfully")
				: BaseResponse<bool>.Fail("Failed to delete conversation");
		}

		public async Task<PagedResponse<GetConversationResponse>> GetAllConversationsAsync(GetPagedConversationsRequest request)
		{
			Expression<Func<Conversation, bool>> filter = c => true;
			if (request.UserId.HasValue)
			{
				filter = filter.AndAlso(c => c.UserId == request.UserId.Value);
			}
			var (conversations, totalCount) = await _conversationRepository.GetPagedAsync(
				filter: filter,
				orderBy: c => c.ApplySorting(request.SortBy, request.SortDescending),
				pageNumber: request.PageNumber,
				pageSize: request.PageSize
			);
			if (conversations == null || !conversations.Any())
			{
				return PagedResponse<GetConversationResponse>.Success(new List<GetConversationResponse>(), 0, request.PageNumber, request.PageSize, "No conversations found");
			}
			var responses = _mapper.Map<List<GetConversationResponse>>(conversations);
			return PagedResponse<GetConversationResponse>.Success(responses, totalCount, request.PageNumber, request.PageSize);
		}

		public async Task<BaseResponse<GetConversationResponse>> GetConversationByIdAsync(Guid conversationId)
		{
			var conversation = await _conversationRepository.GetByIdAsync(conversationId);
			if (conversation == null)
			{
				return BaseResponse<GetConversationResponse>.Fail("Conversation not found");
			}
			else
			{
				var response = _mapper.Map<GetConversationResponse>(conversation);
				return BaseResponse<GetConversationResponse>.Success(response);
			}
		}
	}
}
