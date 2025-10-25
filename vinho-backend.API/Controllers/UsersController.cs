using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.DTOs.Requests.Users;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Users;
using vinho_backend.Application.Interfaces.Services;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class UsersController : ControllerBase
	{
		private readonly IUserService _userService;
		public UsersController(IUserService userService)
		{
			_userService = userService;
		}

		[HttpGet("profiles")]
		public async Task<PagedResponse<GetProfileResponse>> GetAllProfiles([FromQuery] GetPagedProfilesRequest request)
			=> await _userService.GetProfilesAsync(request);

		[HttpGet("{userId:guid}/profile")]
		public async Task<BaseResponse<GetProfileResponse>> GetProfile([FromRoute] Guid userId)
			=> await _userService.GetProfileAsync(userId);

		[HttpPut("{userId:guid}/profile")]
		public async Task<BaseResponse<string>> UpdateProfile([FromRoute] Guid userId, [FromBody] UpdateProfileRequest request)
			=> await _userService.UpdateProfileAsync(userId, request);

		[HttpPatch("{userId:guid}/status")]
		[Authorize(Roles = "Admin")]
		public async Task<BaseResponse<string>> UpdateStatus([FromRoute] Guid userId, [FromQuery] bool isActive)
			=> await _userService.UpdateStatusAsyc(userId, isActive);

		[HttpDelete("{userId:guid}/profile")]
		public async Task<BaseResponse<string>> DeleteProfile([FromRoute] Guid userId)
			=> await _userService.DeleteProfileAsync(userId);
	}
}
