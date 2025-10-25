using FluentValidation;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using vinho_backend.Application.DTOs.Requests.Users;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Users;
using vinho_backend.Application.Extensions;
using vinho_backend.Application.Interfaces.Repositories;
using vinho_backend.Application.Interfaces.Services;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Services
{
	public class UserService : IUserService
	{
		private readonly IGenericRepository<User> _userRepository;
		private readonly IMapper _mapper;
		private readonly IValidator<UpdateProfileRequest> _updateProfileValidator;

		public UserService(IGenericRepository<User> userRepository, IMapper mapper, IValidator<UpdateProfileRequest> updateProfileValidator)
		{
			_userRepository = userRepository;
			_mapper = mapper;
			_updateProfileValidator = updateProfileValidator;
		}

		public async Task<BaseResponse<string>> DeleteProfileAsync(Guid userId)
		{
			var user = await _userRepository.GetByIdAsync(userId);
			if (user == null)
			{
				return BaseResponse<string>.Fail("User not found");
			}
			_userRepository.Remove(user);
			var result = await _userRepository.SaveChangesAsync();
			return result
				? BaseResponse<string>.Success("Profile deleted successfully")
				: BaseResponse<string>.Fail("Failed to delete profile");
		}

		public async Task<BaseResponse<GetProfileResponse>> GetProfileAsync(Guid userId)
		{
			var response = await _userRepository.GetByIdAsync(userId);
			if (response == null)
			{
				return BaseResponse<GetProfileResponse>.Fail("User not found");
			}
			var user = _mapper.Map<GetProfileResponse>(response);
			return BaseResponse<GetProfileResponse>.Success(user);
		}

		public async Task<PagedResponse<GetProfileResponse>> GetProfilesAsync(GetPagedProfilesRequest request)
		{
			Expression<Func<User, bool>> filter = u => true;

			if (!string.IsNullOrWhiteSpace(request.FullName))
			{
				var keyword = request.FullName.Trim();

				// Compose a predicate that matches FullName or UserName using either Vietnamese or Latin1 collations.
				filter = filter.AndAlso(u =>
					u.FullName != null &&
					(
						EF.Functions.Collate(u.FullName, "Vietnamese_CI_AI").Contains(keyword) ||
						EF.Functions.Collate(u.FullName, "Latin1_General_CI_AI").Contains(keyword)
					)
				);
			}

			if (!string.IsNullOrWhiteSpace(request.Email))
			{
				filter = filter.AndAlso(u => u.Email != null && u.Email.Contains(request.Email.Trim()));
			}

			if (request.IsActive.HasValue)
			{
				filter = filter.AndAlso(u => u.IsActive == request.IsActive.Value);
			}

			if (request.CreatedFrom.HasValue)
			{
				var createdFrom = request.CreatedFrom.Value.ToDateTime(new TimeOnly(0, 0));
				filter = filter.AndAlso(u => u.CreatedAt >= createdFrom);
			}

			if (request.CreatedTo.HasValue)
			{
				var createdTo = request.CreatedTo.Value.ToDateTime(TimeOnly.MaxValue);
				filter = filter.AndAlso(u => u.CreatedAt <= createdTo);
			}

			var (users, totalCount) = await _userRepository.GetPagedAsync(
				filter: filter,
				include: null,
				orderBy: u => u.ApplySorting(request.SortBy, request.SortDescending),
				pageNumber: request.PageNumber,
				pageSize: request.PageSize,
				asNoTracking: true);

			if (users == null || !users.Any())
			{
				return PagedResponse<GetProfileResponse>.Success(new List<GetProfileResponse>(), 0, request.PageNumber, request.PageSize);
			}

			var responses = _mapper.Map<List<GetProfileResponse>>(users);
			return PagedResponse<GetProfileResponse>.Success(responses, totalCount, request.PageNumber, request.PageSize);

		}

		public async Task<BaseResponse<string>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request)
		{
			var validationResult = await _updateProfileValidator.ValidateAsync(request);
			if (!validationResult.IsValid)
			{
				var errors = validationResult.Errors.Select(e => e.ErrorMessage).ToList();
				return BaseResponse<string>.Fail("Validation failed", errors);
			}
			var user = await _userRepository.GetByIdAsync(userId);
			if (user == null)
			{
				return BaseResponse<string>.Fail("User not found");
			}
			_mapper.Map(request, user);
			_userRepository.Update(user);
			var result = await _userRepository.SaveChangesAsync();
			return result
				? BaseResponse<string>.Success("Profile updated successfully")
				: BaseResponse<string>.Fail("Failed to update profile");
		}

		public async Task<BaseResponse<string>> UpdateStatusAsyc(Guid userId, bool isActive)
		{
			var user = await _userRepository.GetByIdAsync(userId);
			if (user == null)
			{
				return BaseResponse<string>.Fail("User not found");
			}
			else
			{
				user.IsActive = isActive;
				_userRepository.Update(user);
				var result = await _userRepository.SaveChangesAsync();
				return result
					? BaseResponse<string>.Success("User status updated successfully")
					: BaseResponse<string>.Fail("Failed to update user status");
			}
		}
	}
}
