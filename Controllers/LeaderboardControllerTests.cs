using ChallengersTournamentApi.Controllers;
using ChallengersTournamentApi.Dtos.Leaderboard;
using ChallengersTournamentApi.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChallengersTournamentApi.Tests.Controllers;

public class LeaderboardControllerTests
{
    private readonly Mock<ILeaderboardService> _service;
    private readonly LeaderboardController _controller;

    public LeaderboardControllerTests()
    {
        _service = new Mock<ILeaderboardService>();
        _controller = new LeaderboardController(_service.Object);
    }

    [Fact]
    public async Task GetByTournament_ReturnsOk_WhenFound()
    {
        var dto = new LeaderboardDto { Id = Guid.NewGuid(), TournamentId = Guid.NewGuid() };
        _service.Setup(s => s.GetByTournamentIdAsync(It.IsAny<Guid>())).ReturnsAsync(dto);

        var result = await _controller.GetByTournament(Guid.NewGuid()) as OkObjectResult;

        result.Should().NotBeNull();
        result!.Value.Should().Be(dto);
    }

    [Fact]
    public async Task GetByTournament_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.GetByTournamentIdAsync(It.IsAny<Guid>())).ReturnsAsync((LeaderboardDto?)null);

        var result = await _controller.GetByTournament(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetTop_ReturnsOkWithEntries()
    {
        var entries = new List<LeaderboardEntryDto> { new() { Rank = 1, Points = 9 } };
        _service.Setup(s => s.GetTopAsync(It.IsAny<Guid>(), 10)).ReturnsAsync(entries);

        var result = await _controller.GetTop(Guid.NewGuid(), 10) as OkObjectResult;

        result.Should().NotBeNull();
        result!.Value.Should().BeEquivalentTo(entries);
    }

    [Fact]
    public async Task Initialize_ReturnsOk_WithLeaderboard()
    {
        var dto = new LeaderboardDto { Id = Guid.NewGuid(), TournamentId = Guid.NewGuid() };
        _service.Setup(s => s.InitializeAsync(It.IsAny<Guid>())).ReturnsAsync(dto);

        var result = await _controller.Initialize(Guid.NewGuid()) as OkObjectResult;

        result.Should().NotBeNull();
        result!.Value.Should().Be(dto);
    }

    [Fact]
    public async Task Recalculate_ReturnsOk_WhenSuccessful()
    {
        var dto = new LeaderboardDto { Id = Guid.NewGuid(), TournamentId = Guid.NewGuid() };
        _service.Setup(s => s.RecalculateAsync(It.IsAny<Guid>())).ReturnsAsync(dto);

        var result = await _controller.Recalculate(Guid.NewGuid()) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Recalculate_ReturnsNotFound_WhenLeaderboardMissing()
    {
        _service.Setup(s => s.RecalculateAsync(It.IsAny<Guid>()))
            .ThrowsAsync(new KeyNotFoundException("Leaderboard not found."));

        var result = await _controller.Recalculate(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }
}
