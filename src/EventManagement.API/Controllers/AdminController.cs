using EventManagement.Application.DTOs.Common;
using EventManagement.Application.DTOs.Reports;
using EventManagement.Application.Exceptions;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using FluentValidation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventManagement.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = AppRoles.Admin)]
public class AdminController(
    UserManager<ApplicationUser> userManager,
    IValidator<UpdateUserRoleRequestDto> roleValidator) : ControllerBase
{
    [HttpGet("users")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AdminUserDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetUsers(CancellationToken cancellationToken)
    {
        var users = await userManager.Users
            .OrderBy(u => u.FullName)
            .ToListAsync(cancellationToken);

        var result = new List<AdminUserDto>(users.Count);
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            result.Add(new AdminUserDto(
                user.Id,
                user.FullName,
                user.Email ?? string.Empty,
                user.Department,
                roles,
                user.CreatedAt));
        }

        return Ok(ApiResponse<IReadOnlyList<AdminUserDto>>.Ok(result));
    }

    [HttpPut("users/{id}/role")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> UpdateUserRole(
        string id,
        [FromBody] UpdateUserRoleRequestDto request,
        CancellationToken cancellationToken)
    {
        await roleValidator.ValidateAndThrowAsync(request, cancellationToken);

        var user = await userManager.FindByIdAsync(id)
            ?? throw new NotFoundException($"User {id} not found.");

        var currentRoles = await userManager.GetRolesAsync(user);
        if (currentRoles.Count > 0)
            await userManager.RemoveFromRolesAsync(user, currentRoles);

        var addResult = await userManager.AddToRoleAsync(user, request.Role);
        if (!addResult.Succeeded)
            throw new BadRequestException("Failed to assign role.", addResult.Errors.Select(e => e.Description));

        var updatedRoles = await userManager.GetRolesAsync(user);
        var dto = new AdminUserDto(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            user.Department,
            updatedRoles,
            user.CreatedAt);

        return Ok(ApiResponse<AdminUserDto>.Ok(dto, $"User role updated to {request.Role}."));
    }
}
