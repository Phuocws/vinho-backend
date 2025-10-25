using Mapster;
using vinho_backend.Application.DTOs.Requests.Users;
using vinho_backend.Application.DTOs.Responses.Users;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Mappings
{
	public class UserRegister : IRegister
	{
		public void Register(TypeAdapterConfig config)
		{
			config.NewConfig<UpdateProfileRequest, User>()
				.Map(dest => dest.FullName, src => src.FullName);

			config.NewConfig<User, GetProfileResponse>()
				.Map(dest => dest.Id, src => src.Id)
				.Map(dest => dest.FullName, src => src.FullName)
				.Map(dest => dest.Email, src => src.Email)
				.Map(dest => dest.CreatedAt, src => src.CreatedAt)
				.Map(dest => dest.IsActive, src => src.IsActive);
		}
	}
}
