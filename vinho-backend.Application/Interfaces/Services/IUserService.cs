using vinho_backend.Application.DTOs.Requests.Users;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Users;

namespace vinho_backend.Application.Interfaces.Services
{
	public interface IUserService
	{
		public Task<PagedResponse<GetProfileResponse>> GetProfilesAsync(GetPagedProfilesRequest request);
		public Task<BaseResponse<GetProfileResponse>> GetProfileAsync(Guid userId);
		public Task<BaseResponse<string>> UpdateProfileAsync(Guid userId, UpdateProfileRequest request);
		public Task<BaseResponse<string>> UpdateStatusAsyc(Guid userId, bool isActive);
		public Task<BaseResponse<string>> DeleteProfileAsync(Guid userId);
	}
}
