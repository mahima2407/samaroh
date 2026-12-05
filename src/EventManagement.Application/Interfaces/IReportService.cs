using EventManagement.Application.DTOs.Reports;

namespace EventManagement.Application.Interfaces;

public interface IReportService
{
    Task<DashboardSummaryDto> GetDashboardSummaryAsync(string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<AttendanceReportItemDto>> GetAttendanceReportAsync(string currentUserId, bool isAdmin, CancellationToken cancellationToken = default);
}
