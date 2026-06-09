using ChallengersTournamentApi.Controllers;
using ChallengersTournamentApi.Dtos.Game;
using ChallengersTournamentApi.Enums;
using ChallengersTournamentApi.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChallengersTournamentApi.Tests.Controllers;

public class GamesControllerTests
{
    private readonly Mock<IGameService> _service;
    private readonly GamesController _controller;

    public GamesControllerTests()
    {
        _service = new Mock<IGameService>();
        _controller = new GamesController(_service.Object);
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithList()
    {
        var games = new List<GameDto> { MakeGame(), MakeGame() };
        _service.Setup(s => s.GetAllGamesAsync()).ReturnsAsync(games);

        var result = await _controller.GetAll();

        var ok = result.Result as OkObjectResult;
        ok.Should().NotBeNull();
        ok!.Value.Should().BeEquivalentTo(games);
    }

    [Fact]
    public async Task GetById_ReturnsOk_WhenFound()
    {
        var game = MakeGame();
        _service.Setup(s => s.GetGameByIdAsync(game.Id)).ReturnsAsync(game);

        var result = await _controller.GetById(game.Id);

        var ok = result.Result as OkObjectResult;
        ok.Should().NotBeNull();
        ok!.Value.Should().BeEquivalentTo(game);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.GetGameByIdAsync(It.IsAny<Guid>())).ReturnsAsync((GameDto?)null);

        var result = await _controller.GetById(Guid.NewGuid());

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Create_ReturnsCreated_WithGame()
    {
        var dto = new UpsertGameDto { Name = "CS2", Type = GameType.Team, Genre = GameGenres.Fps };
        var game = MakeGame();
        _service.Setup(s => s.CreateGameAsync(dto)).ReturnsAsync(game);

        var result = await _controller.Create(dto);

        var created = result.Result as CreatedAtActionResult;
        created.Should().NotBeNull();
        created!.Value.Should().BeEquivalentTo(game);
    }

    [Fact]
    public async Task Update_ReturnsOk_WhenFound()
    {
        var id = Guid.NewGuid();
        var dto = new UpsertGameDto { Name = "Updated", Type = GameType.Solo, Genre = GameGenres.Moba };
        var game = MakeGame();
        _service.Setup(s => s.UpdateGameAsync(id, dto)).ReturnsAsync(game);

        var result = await _controller.Update(id, dto);

        var ok = result.Result as OkObjectResult;
        ok.Should().NotBeNull();
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.UpdateGameAsync(It.IsAny<Guid>(), It.IsAny<UpsertGameDto>()))
            .ReturnsAsync((GameDto?)null);

        var result = await _controller.Update(Guid.NewGuid(), new UpsertGameDto { Name = "X", Type = GameType.Solo, Genre = GameGenres.Fps });

        result.Result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Delete_ReturnsNoContent_WhenFound()
    {
        var id = Guid.NewGuid();
        _service.Setup(s => s.DeleteGameAsync(id)).ReturnsAsync(true);

        var result = await _controller.Delete(id);

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task Delete_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.DeleteGameAsync(It.IsAny<Guid>())).ReturnsAsync(false);

        var result = await _controller.Delete(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Delete_ReturnsConflict_WhenHasActiveTournaments()
    {
        _service.Setup(s => s.DeleteGameAsync(It.IsAny<Guid>()))
            .ThrowsAsync(new InvalidOperationException("Cannot delete a game that has active tournaments."));

        var result = await _controller.Delete(Guid.NewGuid());

        result.Should().BeOfType<ConflictObjectResult>();
    }

    private static GameDto MakeGame() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Test Game",
        Type = GameType.Team,
        Genre = GameGenres.Fps,
        CreatedAt = DateTime.UtcNow
    };
}
