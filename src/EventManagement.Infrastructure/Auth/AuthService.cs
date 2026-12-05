using System.Security.Claims;
using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.Exceptions;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Constants;
using EventManagement.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EventManagement.Infrastructure.Auth;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    ITokenService tokenService,
    IOptions<JwtSettings> jwtOptions,
    IHostEnvironment environment,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtSettings _jwtSettings = jwtOptions.Value;

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        var existingUser = await userManager.FindByEmailAsync(request.Email);
        if (existingUser is not null)
            throw new ConflictException($"A user with email '{request.Email}' already exists.");

        var user = new ApplicationUser
        {
            UserName = request.Email.Trim().ToLowerInvariant(),
            Email = request.Email.Trim().ToLowerInvariant(),
            FullName = request.FullName.Trim(),
            Department = request.Department?.Trim(),
            PhoneNumber = request.PhoneNumber?.Trim(),
            EmailConfirmed = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw new BadRequestException(
                "User registration failed.",
                createResult.Errors.Select(e => e.Description));
        }

        await userManager.AddToRoleAsync(user, AppRoles.Participant);
        logger.LogInformation("New participant registered: {Email}", user.Email);

        return await IssueAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim().ToLowerInvariant());
        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
            throw new UnauthorizedException("Invalid email or password.");

        logger.LogInformation("User logged in: {Email}", user.Email);
        return await IssueAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default)
    {
        var principal = tokenService.GetPrincipalFromExpiredToken(request.AccessToken)
            ?? throw new UnauthorizedException("Invalid access token.");

        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedException("Invalid token claims.");

        var user = await userManager.FindByIdAsync(userId)
            ?? throw new UnauthorizedException("User not found.");

        if (user.RefreshToken != request.RefreshToken || user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            throw new UnauthorizedException("Invalid or expired refresh token.");

        return await IssueAuthResponseAsync(user);
    }

    public async Task<ForgotPasswordResponseDto> ForgotPasswordAsync(ForgotPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim().ToLowerInvariant());
        if (user is null)
        {
            return new ForgotPasswordResponseDto(
                "If an account with that email exists, a password reset token has been generated.",
                null);
        }

        var token = await userManager.GeneratePasswordResetTokenAsync(user);
        logger.LogInformation("[EMAIL STUB] Password reset requested for {Email}. Token generated.", user.Email);

        return new ForgotPasswordResponseDto(
            "Password reset token generated.",
            environment.IsDevelopment() ? token : null);
    }

    public async Task ResetPasswordAsync(ResetPasswordRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByEmailAsync(request.Email.Trim().ToLowerInvariant())
            ?? throw new BadRequestException("Invalid password reset request.");

        var result = await userManager.ResetPasswordAsync(user, request.Token, request.NewPassword);
        if (!result.Succeeded)
        {
            throw new BadRequestException(
                "Password reset failed.",
                result.Errors.Select(e => e.Description));
        }

        user.RefreshToken = null;
        user.RefreshTokenExpiryTime = null;
        user.UpdatedAt = DateTime.UtcNow;
        await userManager.UpdateAsync(user);

        logger.LogInformation("Password reset completed for {Email}", user.Email);
    }

    public async Task<UserProfileDto> GetProfileAsync(string userId, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("User not found.");

        var roles = await userManager.GetRolesAsync(user);
        return MapToProfileDto(user, roles);
    }

    public async Task<UserProfileDto> UpdateProfileAsync(
        string userId,
        UpdateProfileRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(userId)
            ?? throw new NotFoundException("User not found.");

        user.FullName = request.FullName.Trim();
        user.Department = request.Department?.Trim();
        user.Bio = request.Bio?.Trim();
        user.PhoneNumber = request.PhoneNumber?.Trim();
        user.UpdatedAt = DateTime.UtcNow;

        var result = await userManager.UpdateAsync(user);
        if (!result.Succeeded)
        {
            throw new BadRequestException(
                "Failed to update profile.",
                result.Errors.Select(e => e.Description));
        }

        var roles = await userManager.GetRolesAsync(user);
        return MapToProfileDto(user, roles);
    }

    private async Task<AuthResponseDto> IssueAuthResponseAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, expiresAt) = tokenService.GenerateAccessToken(user, roles);
        var refreshToken = tokenService.GenerateRefreshToken();

        user.RefreshToken = refreshToken;
        user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        await userManager.UpdateAsync(user);

        return new AuthResponseDto(
            accessToken,
            refreshToken,
            expiresAt,
            MapToProfileDto(user, roles));
    }

    private static UserProfileDto MapToProfileDto(ApplicationUser user, IList<string> roles) =>
        new(
            user.Id,
            user.FullName,
            user.Email ?? string.Empty,
            user.Department,
            user.Bio,
            user.PhoneNumber,
            roles,
            user.CreatedAt);
}
