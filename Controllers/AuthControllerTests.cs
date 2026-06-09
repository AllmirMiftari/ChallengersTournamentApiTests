using ChallengersTournamentApi.Controllers;
using ChallengersTournamentApi.Dtos.Auth;
using ChallengersTournamentApi.Enums;
using ChallengersTournamentApi.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChallengersTournamentApi.Tests.Controllers;

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _service;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        _service = new Mock<IAuthService>();
        _controller = new AuthController(_service.Object);
    }

    [Fact]
    public async Task Register_ReturnsOk_WhenSuccessful()
    {
        var response = MakeAuthResponse();
        _service.Setup(s => s.RegisterAsync(It.IsAny<RegisterDto>())).ReturnsAsync(response);

        var result = await _controller.Register(new RegisterDto
        {
            Email = "test@test.com",
            Password = "pass123",
            Role = UserRoles.Player
        }) as OkObjectResult;

        result.Should().NotBeNull();
        result!.Value.Should().Be(response);
    }

    [Fact]
    public async Task Register_ReturnsConflict_WhenEmailTaken()
    {
        _service.Setup(s => s.RegisterAsync(It.IsAny<RegisterDto>()))
            .ThrowsAsync(new InvalidOperationException("Email already in use."));

        var result = await _controller.Register(new RegisterDto
        {
            Email = "dup@test.com",
            Password = "pass",
            Role = UserRoles.Player
        });

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task Login_ReturnsOk_WhenCredentialsValid()
    {
        var response = MakeAuthResponse();
        _service.Setup(s => s.LoginAsync(It.IsAny<LoginDto>())).ReturnsAsync(response);

        var result = await _controller.Login(new LoginDto
        {
            Email = "test@test.com",
            Password = "pass123"
        }) as OkObjectResult;

        result.Should().NotBeNull();
        result!.Value.Should().Be(response);
    }

    [Fact]
    public async Task Login_ReturnsUnauthorized_WhenInvalidCredentials()
    {
        _service.Setup(s => s.LoginAsync(It.IsAny<LoginDto>()))
            .ThrowsAsync(new UnauthorizedAccessException("Invalid credentials."));

        var result = await _controller.Login(new LoginDto { Email = "x@x.com", Password = "wrong" });

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Refresh_ReturnsOk_WhenTokenValid()
    {
        var response = MakeAuthResponse();
        _service.Setup(s => s.RefreshAsync(It.IsAny<string>())).ReturnsAsync(response);

        var result = await _controller.Refresh(new RefreshTokenRequestDto { RefreshToken = "valid-token" }) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Refresh_ReturnsUnauthorized_WhenTokenInvalid()
    {
        _service.Setup(s => s.RefreshAsync(It.IsAny<string>()))
            .ThrowsAsync(new UnauthorizedAccessException("Invalid token."));

        var result = await _controller.Refresh(new RefreshTokenRequestDto { RefreshToken = "bad-token" });

        result.Should().BeOfType<UnauthorizedObjectResult>();
    }

    [Fact]
    public async Task Revoke_ReturnsNoContent_WhenSuccessful()
    {
        _service.Setup(s => s.RevokeAsync(It.IsAny<string>())).Returns(Task.CompletedTask);

        var result = await _controller.Revoke(new RefreshTokenRequestDto { RefreshToken = "token" });

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Revoke_ReturnsBadRequest_WhenTokenNotFound()
    {
        _service.Setup(s => s.RevokeAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("Token not found."));

        var result = await _controller.Revoke(new RefreshTokenRequestDto { RefreshToken = "unknown" });

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    private static AuthResponseDto MakeAuthResponse() => new()
    {
        AccessToken = "jwt.token.here",
        RefreshToken = "refresh-token",
        AccessTokenExpiresAt = DateTime.UtcNow.AddHours(1),
        UserId = Guid.NewGuid(),
        Email = "test@test.com",
        Role = UserRoles.Player
    };
}
