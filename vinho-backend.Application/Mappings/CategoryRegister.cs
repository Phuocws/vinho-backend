using Mapster;
using vinho_backend.Application.DTOs.Requests.Categories;
using vinho_backend.Application.DTOs.Responses.Categories;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Mappings
{
	public class CategoryRegister : IRegister
	{
		public void Register(TypeAdapterConfig config)
		{
			config.NewConfig<CreateCategoryRequest, Category>()
				.Map(dest => dest.Id, src => Guid.NewGuid())
				.Map(dest => dest.UserId, src => src.UserId)
				.Map(dest => dest.Name, src => src.Name)
				.Map(dest => dest.Description, src => src.Description)
				.Map(dest => dest.Type, src => src.Type);

			config.NewConfig<UpdateCategoryRequest, Category>()
				.Map(dest => dest.Name, src => src.Name)
				.Map(dest => dest.Description, src => src.Description)
				.Map(dest => dest.Type, src => src.Type);

			config.NewConfig<Category, GetCategoryResponse>()
				.Map(dest => dest.Id, src => src.Id)
				.Map(dest => dest.UserId, src => src.UserId)
				.Map(dest => dest.Name, src => src.Name)
				.Map(dest => dest.Description, src => src.Description)
				.Map(dest => dest.Type, src => src.Type);
		}
	}
}
