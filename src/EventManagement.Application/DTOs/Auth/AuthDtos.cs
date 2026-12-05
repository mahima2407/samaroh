namespace EventManagement.Application.DTOs.Auth;

public record RegisterRequestDto(
    string FullName,
    string Email,
    string Password,
    string? Department,
    string? PhoneNumber);

public record LoginRequestDto(
    string Email,
    string Password);

public record RefreshTokenRequestDto(
    string AccessToken,
    string RefreshToken);

public record ForgotPasswordRequestDto(
    string Email);

public record ResetPasswordRequestDto(
    string Email,
    string Token,
    string NewPassword);

public record UpdateProfileRequestDto(
    string FullName,
    string? Department,
    string? Bio,
    string? PhoneNumber);

public record UserProfileDto(
    string Id,
    string FullName,
    string Email,
    string? Department,
    string? Bio,
    string? PhoneNumber,
    IList<string> Roles,
    DateTime CreatedAt);

public record AuthResponseDto(
    string AccessToken,
    string RefreshToken,
    DateTime ExpiresAt,
    UserProfileDto User);

public record ForgotPasswordResponseDto(
    string Message,
    string? ResetToken);
