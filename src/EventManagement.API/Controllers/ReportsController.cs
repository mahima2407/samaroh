using System.Security.Claims;
using EventManagement.Application.DTOs.Common;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = $"{AppRoles.Admin},{AppRoles.Organiser}")]
public class ReportsController(IReportService reportService) : ControllerBase
{
    [HttpGet("dashboard")]
    [ProducesResponseType(typeof(ApiResponse<DashboardSummaryDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetDashboard(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var summary = await reportService.GetDashboardSummaryAsync(userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<DashboardSummaryDto>.Ok(summary));
    }

    [HttpGet("attendance")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AttendanceReportItemDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAttendanceReport(CancellationToken cancellationToken)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var isAdmin = User.IsInRole(AppRoles.Admin);
        var report = await reportService.GetAttendanceReportAsync(userId, isAdmin, cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<AttendanceReportItemDto>>.Ok(report));
    }
}
