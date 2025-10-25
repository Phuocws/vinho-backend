using Mapster;
using vinho_backend.Application.DTOs.Responses.Reports;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Mappings
{
	public class ReportRegister : IRegister
	{
		public void Register(TypeAdapterConfig config)
		{
			config.NewConfig<Report, GetReportResponse>()
				.Map(dest => dest.UserId, src => src.UserId)
				.Map(dest => dest.Month, src => src.Month)
				.Map(dest => dest.AISuggestion, src => src.AISuggestion)
				.Map(dest => dest.AISuggestion, src => src.AISuggestion)
				.Map(dest => dest.TotalExpense, src => src.TotalExpense)
				.Map(dest => dest.TotalIncome, src => src.TotalIncome);
		}
	}
}
