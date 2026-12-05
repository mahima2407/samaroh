using EventManagement.Application.DTOs.Auth;
using EventManagement.Application.Exceptions;
using EventManagement.Application.Interfaces;
using EventManagement.Domain.Entities;
using EventManagement.Infrastructure.Auth;
using FluentAssertions;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using Xunit;

namespace EventManagement.UnitTests;

public class AuthServiceTests
{
    private readonly Mock<UserManager<ApplicationUser>> _userManagerMock;
    private readonly Mock<ITokenService> _tokenServiceMock = new();
    private readonly AuthService _sut;

    public AuthServiceTests()
    {
        var store = new Mock<IUserStore<ApplicationUser>>();
        _userManagerMock = new Mock<UserManager<ApplicationUser>>(
            store.Object, null!, null!, null!, null!, null!, null!, null!, null!);

        var jwtOptions = Options.Create(new JwtSettings
        {
            SecretKey = "SuperSecretUnitTestKeyAtLeast32CharsLong!",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            AccessTokenExpirationMinutes = 60,
            RefreshTokenExpirationDays = 7
        });

        var envMock = new Mock<IHostEnvironment>();
        envMock.Setup(e => e.EnvironmentName).Returns(Environments.Development);

        _sut = new AuthService(
            _userManagerMock.Object,
            _tokenServiceMock.Object,
            jwtOptions,
            envMock.Object,
            Mock.Of<ILogger<AuthService>>());
    }

    [Fact]
    public async Task RegisterAsync_ShouldThrowConflict_WhenEmailAlreadyExists()
    {
        _userManagerMock.Setup(u => u.FindByEmailAsync("dup@samaroh.com"))
            .ReturnsAsync(new ApplicationUser { Email = "dup@samaroh.com" });

        Func<Task> act = () => _sut.RegisterAsync(new RegisterRequestDto(
            "Duplicate User", "dup@samaroh.com", "Password@123!", "IT", null));

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task LoginAsync_ShouldThrowUnauthorized_WhenPasswordIsInvalid()
    {
        var user = new ApplicationUser { Email = "user@samaroh.com" };
        _userManagerMock.Setup(u => u.FindByEmailAsync("user@samaroh.com")).ReturnsAsync(user);
        _userManagerMock.Setup(u => u.CheckPasswordAsync(user, "WrongPass")).ReturnsAsync(false);

        Func<Task> act = () => _sut.LoginAsync(new LoginRequestDto("user@samaroh.com", "WrongPass"));

        await act.Should().ThrowAsync<UnauthorizedException>();
    }
}
