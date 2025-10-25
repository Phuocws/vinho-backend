using Mapster;
using vinho_backend.Application.DTOs.Requests.Budgets;
using vinho_backend.Application.DTOs.Responses.Budgets;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Mappings
{
	public class BudgetRegister : IRegister
	{
		public void Register(TypeAdapterConfig config)
		{
			config.NewConfig<CreateBudgetRequest, Budget>()
				.Map(dest => dest.Id, src => Guid.NewGuid())
				.Map(dest => dest.UserId, src => src.UserId)
				.Map(dest => dest.CategoryId, src => src.CategoryId)
				.Map(dest => dest.LimitAmount, src => src.LimitAmount)
				.Map(dest => dest.Month, src => src.Month);
			config.NewConfig<UpdateBudgetRequest, Budget>()
				.Map(dest => dest.CategoryId, src => src.CategoryId)
				.Map(dest => dest.LimitAmount, src => src.LimitAmount);
			config.NewConfig<Budget, GetBudgetResponse>()
				.Map(dest => dest.Id, src => src.Id)
				.Map(dest => dest.UserId, src => src.UserId)
				.Map(dest => dest.CategoryId, src => src.CategoryId)
				.Map(dest => dest.LimitAmount, src => src.LimitAmount)
				.Map(dest => dest.Month, src => src.Month);
		}
	}
}
