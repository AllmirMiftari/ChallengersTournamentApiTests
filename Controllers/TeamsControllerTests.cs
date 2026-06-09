using System.Security.Claims;
using ChallengersTournamentApi.Controllers;
using ChallengersTournamentApi.Dtos.Team;
using ChallengersTournamentApi.Enums;
using ChallengersTournamentApi.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChallengersTournamentApi.Tests.Controllers;

public class TeamsControllerTests
{
    private readonly Mock<ITeamService> _service;
    private readonly TeamsController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public TeamsControllerTests()
    {
        _service = new Mock<ITeamService>();
        _controller = new TeamsController(_service.Object);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = MakeUser(_userId) }
        };
    }

    [Fact]
    public async Task GetByTournament_ReturnsOkWithList()
    {
        _service.Setup(s => s.GetByTournamentIdAsync(It.IsAny<Guid>())).ReturnsAsync(new List<TeamDto>());

        var result = await _controller.GetByTournament(Guid.NewGuid()) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetById_ReturnsOk_WhenFound()
    {
        var team = MakeTeamDetail();
        _service.Setup(s => s.GetByIdAsync(team.Id)).ReturnsAsync(team);

        var result = await _controller.GetById(team.Id) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TeamDetailDto?)null);

        var result = await _controller.GetById(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetStats_ReturnsOk_WhenFound()
    {
        _service.Setup(s => s.GetStatsAsync(It.IsAny<Guid>())).ReturnsAsync(new TeamStatsDto());

        var result = await _controller.GetStats(Guid.NewGuid()) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetStats_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.GetStatsAsync(It.IsAny<Guid>())).ReturnsAsync((TeamStatsDto?)null);

        var result = await _controller.GetStats(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Create_ReturnsCreated_WhenSuccessful()
    {
        var team = MakeTeamDetail();
        _service.Setup(s => s.CreateAsync(It.IsAny<CreateTeamDto>(), _userId)).ReturnsAsync(team);

        var result = await _controller.Create(new CreateTeamDto
        {
            Name = "Team Alpha",
            NumberOfPlayers = 5,
            TournamentId = Guid.NewGuid()
        }) as CreatedAtActionResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_ReturnsConflict_WhenNameTaken()
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<CreateTeamDto>(), It.IsAny<Guid>()))
            .ThrowsAsync(new InvalidOperationException("Name taken."));

        var result = await _controller.Create(new CreateTeamDto
        {
            Name = "Dup",
            NumberOfPlayers = 5,
            TournamentId = Guid.NewGuid()
        });

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task Update_ReturnsOk_WhenSuccessful()
    {
        var id = Guid.NewGuid();
        _service.Setup(s => s.UpdateAsync(id, It.IsAny<UpdateTeamDto>(), _userId))
            .ReturnsAsync(MakeTeamDetail());

        var result = await _controller.Update(id, new UpdateTeamDto()) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Update_ReturnsForbid_WhenUnauthorized()
    {
        _service.Setup(s => s.UpdateAsync(It.IsAny<Guid>(), It.IsAny<UpdateTeamDto>(), It.IsAny<Guid>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        var result = await _controller.Update(Guid.NewGuid(), new UpdateTeamDto());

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
    public async Task Delete_ReturnsForbid_WhenUnauthorized()
    {
        _service.Setup(s => s.DeleteAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        var result = await _controller.Delete(Guid.NewGuid());

        result.Should().BeOfType<ForbidResult>();
    }

    [Fact]
    public async Task AddPlayer_ReturnsOk_WhenSuccessful()
    {
        var teamId = Guid.NewGuid();
        var playerId = Guid.NewGuid();
        _service.Setup(s => s.AddPlayerAsync(teamId, playerId, _userId)).ReturnsAsync(MakeTeamDetail());

        var result = await _controller.AddPlayer(teamId, new AddPlayerToTeamDto { PlayerId = playerId }) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task AddPlayer_ReturnsNotFound_WhenTeamMissing()
    {
        _service.Setup(s => s.AddPlayerAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ThrowsAsync(new KeyNotFoundException("Team not found."));

        var result = await _controller.AddPlayer(Guid.NewGuid(), new AddPlayerToTeamDto { PlayerId = Guid.NewGuid() });

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task AddPlayer_ReturnsConflict_WhenRosterFull()
    {
        _service.Setup(s => s.AddPlayerAsync(It.IsAny<Guid>(), It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ThrowsAsync(new InvalidOperationException("Roster full."));

        var result = await _controller.AddPlayer(Guid.NewGuid(), new AddPlayerToTeamDto { PlayerId = Guid.NewGuid() });

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task RemovePlayer_ReturnsOk_WhenSuccessful()
    {
        var teamId = Guid.NewGuid();
        var playerId = Guid.NewGuid();
        _service.Setup(s => s.RemovePlayerAsync(teamId, playerId, _userId)).ReturnsAsync(MakeTeamDetail());

        var result = await _controller.RemovePlayer(teamId, playerId) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task AddAchievement_ReturnsOk_WhenSuccessful()
    {
        _service.Setup(s => s.AddAchievementAsync(It.IsAny<Guid>(), It.IsAny<AddTeamAchievementDto>()))
            .ReturnsAsync(new TeamAchievementDto { Title = "Champions" });

        var result = await _controller.AddAchievement(Guid.NewGuid(),
            new AddTeamAchievementDto { Title = "Champions", AchievedAt = DateTime.UtcNow }) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task AddAchievement_ReturnsNotFound_WhenTeamMissing()
    {
        _service.Setup(s => s.AddAchievementAsync(It.IsAny<Guid>(), It.IsAny<AddTeamAchievementDto>()))
            .ThrowsAsync(new KeyNotFoundException("Team not found."));

        var result = await _controller.AddAchievement(Guid.NewGuid(),
            new AddTeamAchievementDto { Title = "Champions", AchievedAt = DateTime.UtcNow });

        result.Should().BeOfType<NotFoundResult>();
    }

    private static ClaimsPrincipal MakeUser(Guid userId) =>
        new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }));

    private static TeamDetailDto MakeTeamDetail() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Team Alpha",
        NumberOfPlayers = 5,
        TournamentId = Guid.NewGuid()
    };
}
