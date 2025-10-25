using vinho_backend.Application.DTOs.Requests.Reports;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Reports;

namespace vinho_backend.Application.Interfaces.Services
{
	public interface IReportService
	{
		public Task<PagedResponse<GetReportResponse>> GetReportsAsync(GetPagedReportsRequest request);
		public Task<BaseResponse<GetReportResponse>> GetReportByIdAsync(Guid reportId);
		public Task<BaseResponse<string>> DeleteReportAsync(Guid reportId);
	}
}
