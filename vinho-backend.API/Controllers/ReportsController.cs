using Microsoft.AspNetCore.Mvc;
using vinho_backend.Application.DTOs.Requests.Reports;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Reports;
using vinho_backend.Application.Interfaces.Services;

namespace vinho_backend.API.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class ReportsController : ControllerBase
	{
		private readonly IReportService _reportService;

		public ReportsController(IReportService reportService)
		{
			_reportService = reportService;
		}

		[HttpGet]
		public async Task<PagedResponse<GetReportResponse>> GetReportsAsync([FromQuery] GetPagedReportsRequest request) => await _reportService.GetReportsAsync(request);

		[HttpGet("{id:guid}")]
		public async Task<BaseResponse<GetReportResponse>> GetReportAsync([FromRoute] Guid id) => await _reportService.GetReportByIdAsync(id);

		[HttpDelete("{id:guid}")]
		public async Task<BaseResponse<string>> DeleteReportAsync([FromRoute] Guid id) => await _reportService.DeleteReportAsync(id);
	}
}
