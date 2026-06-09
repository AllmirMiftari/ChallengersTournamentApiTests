using System.Security.Claims;
using ChallengersTournamentApi.Controllers;
using ChallengersTournamentApi.Dtos.Player;
using ChallengersTournamentApi.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChallengersTournamentApi.Tests.Controllers;

public class PlayersControllerTests
{
    private readonly Mock<IPlayerService> _service;
    private readonly PlayersController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public PlayersControllerTests()
    {
        _service = new Mock<IPlayerService>();
        _controller = new PlayersController(_service.Object);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = MakeUser(_userId)
            }
        };
    }

    [Fact]
    public async Task GetByTournament_ReturnsOkWithList()
    {
        _service.Setup(s => s.GetByTournamentIdAsync(It.IsAny<Guid>())).ReturnsAsync(new List<PlayerDto>());

        var result = await _controller.GetByTournament(Guid.NewGuid()) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetById_ReturnsOk_WhenFound()
    {
        var player = MakePlayerDetail();
        _service.Setup(s => s.GetByIdAsync(player.Id)).ReturnsAsync(player);

        var result = await _controller.GetById(player.Id) as OkObjectResult;

        result.Should().NotBeNull();
        result!.Value.Should().Be(player);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((PlayerDetailDto?)null);

        var result = await _controller.GetById(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetStats_ReturnsOk_WhenFound()
    {
        var stats = new PlayerStatsDto { PlayerId = Guid.NewGuid() };
        _service.Setup(s => s.GetStatsAsync(It.IsAny<Guid>())).ReturnsAsync(stats);

        var result = await _controller.GetStats(Guid.NewGuid()) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetStats_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.GetStatsAsync(It.IsAny<Guid>())).ReturnsAsync((PlayerStatsDto?)null);

        var result = await _controller.GetStats(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Create_ReturnsCreated_WhenSuccessful()
    {
        var detail = MakePlayerDetail();
        _service.Setup(s => s.CreateAsync(It.IsAny<CreatePlayerDto>(), _userId)).ReturnsAsync(detail);

        var result = await _controller.Create(new CreatePlayerDto
        {
            Name = "Alice",
            GameName = "ace",
            Country = "US"
        }) as CreatedAtActionResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_ReturnsConflict_WhenGameNameTaken()
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<CreatePlayerDto>(), It.IsAny<Guid>()))
            .ThrowsAsync(new InvalidOperationException("Game name already taken."));

        var result = await _controller.Create(new CreatePlayerDto { Name = "A", GameName = "dup", Country = "US" });

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task Update_ReturnsOk_WhenSuccessful()
    {
        var id = Guid.NewGuid();
        var detail = MakePlayerDetail();
        _service.Setup(s => s.UpdateAsync(id, It.IsAny<UpdatePlayerDto>(), _userId)).ReturnsAsync(detail);

        var result = await _controller.Update(id, new UpdatePlayerDto()) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Update_ReturnsForbid_WhenUnauthorized()
    {
        _service.Setup(s => s.UpdateAsync(It.IsAny<Guid>(), It.IsAny<UpdatePlayerDto>(), It.IsAny<Guid>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        var result = await _controller.Update(Guid.NewGuid(), new UpdatePlayerDto());

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task Delete_ReturnsNoContent_WhenSuccessful()
    {
        var id = Guid.NewGuid();
        _service.Setup(s => s.DeleteAsync(id, _userId)).ReturnsAsync(true);

        var result = await _controller.Delete(id);

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.DeleteAsync(It.IsAny<Guid>(), It.IsAny<Guid>())).ReturnsAsync(false);

        var result = await _controller.Delete(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Delete_ReturnsForbid_WhenUnauthorized()
    {
        _service.Setup(s => s.DeleteAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        var result = await _controller.Delete(Guid.NewGuid());

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task AddAchievement_ReturnsOk_WhenSuccessful()
    {
        var achievement = new PlayerAchievementDto { Title = "MVP" };
        _service.Setup(s => s.AddAchievementAsync(It.IsAny<Guid>(), It.IsAny<AddPlayerAchievementDto>()))
            .ReturnsAsync(achievement);

        var result = await _controller.AddAchievement(Guid.NewGuid(),
            new AddPlayerAchievementDto { Title = "MVP", AchievedAt = DateTime.UtcNow }) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task AddAchievement_ReturnsNotFound_WhenPlayerMissing()
    {
        _service.Setup(s => s.AddAchievementAsync(It.IsAny<Guid>(), It.IsAny<AddPlayerAchievementDto>()))
            .ThrowsAsync(new KeyNotFoundException("Player not found."));

        var result = await _controller.AddAchievement(Guid.NewGuid(),
            new AddPlayerAchievementDto { Title = "MVP", AchievedAt = DateTime.UtcNow });

        result.Should().BeOfType<NotFoundResult>();
    }

    private static ClaimsPrincipal MakeUser(Guid userId) =>
        new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }));

    private static PlayerDetailDto MakePlayerDetail() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Alice",
        GameName = "ace",
        Country = "US",
        Active = true
    };
}
