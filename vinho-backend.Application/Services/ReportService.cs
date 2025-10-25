using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using vinho_backend.Application.DTOs.Requests.Reports;
using vinho_backend.Application.DTOs.Responses.Base;
using vinho_backend.Application.DTOs.Responses.Reports;
using vinho_backend.Application.Extensions;
using vinho_backend.Application.Interfaces.Repositories;
using vinho_backend.Application.Interfaces.Services;
using vinho_backend.Domain.Entities;

namespace vinho_backend.Application.Services
{
	public class ReportService : IReportService
	{
		private readonly IGenericRepository<Report> _reportRepository;
		private readonly IMapper _mapper;

		public ReportService(IGenericRepository<Report> genericRepository, IMapper mapper)
		{
			_reportRepository = genericRepository;
			_mapper = mapper;
		}

		public async Task<BaseResponse<string>> DeleteReportAsync(Guid reportId)
		{
			var report = await _reportRepository.GetByIdAsync(reportId);
			if (report == null)
			{
				return BaseResponse<string>.Fail("Report not found");
			}
			_reportRepository.Remove(report);
			var result = await _reportRepository.SaveChangesAsync();
			return result
				? BaseResponse<string>.Success("Report deleted successfully")
				: BaseResponse<string>.Fail("Failed to delete report");
		}

		public async Task<BaseResponse<GetReportResponse>> GetReportByIdAsync(Guid reportId)
		{
			var report = await _reportRepository.GetByIdAsync(reportId);
			if (report == null)
			{
				return BaseResponse<GetReportResponse>.Fail("Report not found");
			}
			var response = _mapper.Map<GetReportResponse>(report);
			return BaseResponse<GetReportResponse>.Success(response);
		}

		public async Task<PagedResponse<GetReportResponse>> GetReportsAsync(GetPagedReportsRequest request)
		{
			Expression<Func<Report, bool>> filter = r => true;
			if (request.UserId.HasValue)
			{
				filter = filter.AndAlso(r => r.UserId == request.UserId);
			}
			if (request.BeginMonth.HasValue)
			{
				filter = filter.AndAlso(r => r.Month >= request.BeginMonth);
			}
			if (request.EndMonth.HasValue)
			{
				filter = filter.AndAlso(r => r.Month <= request.EndMonth);
			}
			if (!string.IsNullOrEmpty(request.AISuggestion))
			{
				var keyword = request.AISuggestion.Trim();
				filter = filter.AndAlso(u =>
					u.AISuggestion != null &&
					(
						EF.Functions.Collate(u.AISuggestion, "Vietnamese_CI_AI").Contains(keyword) ||
						EF.Functions.Collate(u.AISuggestion, "Latin1_General_CI_AI").Contains(keyword)
					)
				);
			}
			if (request.MinTotalIncome.HasValue)
			{
				filter = filter.AndAlso(r => r.TotalIncome >= request.MinTotalIncome);
			}
			if (request.MaxTotalIncome.HasValue)
			{
				filter = filter.AndAlso(r => r.TotalIncome <= request.MaxTotalIncome);
			}
			if (request.MinTotalExpense.HasValue)
			{
				filter = filter.AndAlso(r => r.TotalExpense >= request.MinTotalExpense);
			}
			if (request.MaxTotalExpense.HasValue)
			{
				filter = filter.AndAlso(r => r.TotalExpense <= request.MaxTotalExpense);
			}
			var (reports, totalCount) = await _reportRepository.GetPagedAsync(
				filter: filter,
				include: null,
				orderBy: r => r.ApplySorting(request.SortBy, request.SortDescending),
				pageNumber: request.PageNumber,
				pageSize: request.PageSize
				);
			if (reports == null || !reports.Any())
			{
				return PagedResponse<GetReportResponse>.Success(new List<GetReportResponse>(), 0, request.PageNumber, request.PageSize, "No transactions found");
			}
			var responses = _mapper.Map<List<GetReportResponse>>(reports);
			return PagedResponse<GetReportResponse>.Success(responses, totalCount, request.PageNumber, request.PageSize);
		}
	}
}
