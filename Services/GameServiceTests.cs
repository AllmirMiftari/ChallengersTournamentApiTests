using ChallengersTournamentApi.Dtos.Game;
using ChallengersTournamentApi.Enums;
using ChallengersTournamentApi.Interfaces;
using ChallengersTournamentApi.Models;
using ChallengersTournamentApi.Services;
using ChallengersTournamentApi.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Caching.Memory;
using Moq;

namespace ChallengersTournamentApi.Tests.Services;

public class GameServiceTests
{
    private readonly Mock<IGameRepository> _repo;
    private readonly IMemoryCache _cache;
    private readonly GameService _service;

    public GameServiceTests()
    {
        _repo = new Mock<IGameRepository>();
        _cache = new MemoryCache(new MemoryCacheOptions());
        _service = new GameService(_repo.Object, MapperFactory.Create(), _cache);
    }

    [Fact]
    public async Task GetAllGamesAsync_FetchesFromRepo_OnFirstCall()
    {
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Game> { MakeGame() });

        var result = await _service.GetAllGamesAsync();

        result.Should().HaveCount(1);
        _repo.Verify(r => r.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetAllGamesAsync_ReturnsFromCache_OnSecondCall()
    {
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Game> { MakeGame() });

        await _service.GetAllGamesAsync();
        await _service.GetAllGamesAsync();

        _repo.Verify(r => r.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetGameByIdAsync_ReturnsNull_WhenNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Game?)null);

        var result = await _service.GetGameByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetGameByIdAsync_FetchesFromRepo_OnFirstCall()
    {
        var game = MakeGame();
        _repo.Setup(r => r.GetByIdAsync(game.Id)).ReturnsAsync(game);

        var result = await _service.GetGameByIdAsync(game.Id);

        result.Should().NotBeNull();
        result!.Name.Should().Be(game.Name);
        _repo.Verify(r => r.GetByIdAsync(game.Id), Times.Once);
    }

    [Fact]
    public async Task GetGameByIdAsync_ReturnsFromCache_OnSecondCall()
    {
        var game = MakeGame();
        _repo.Setup(r => r.GetByIdAsync(game.Id)).ReturnsAsync(game);

        await _service.GetGameByIdAsync(game.Id);
        await _service.GetGameByIdAsync(game.Id);

        _repo.Verify(r => r.GetByIdAsync(game.Id), Times.Once);
    }

    [Fact]
    public async Task CreateGameAsync_CreatesAndInvalidatesAllCache()
    {
        var game = MakeGame();
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Game> { game });
        _repo.Setup(r => r.CreateAsync(It.IsAny<Game>())).ReturnsAsync(game);

        await _service.GetAllGamesAsync();
        await _service.CreateGameAsync(new UpsertGameDto { Name = game.Name, Type = game.Type, Genre = game.Genre });
        await _service.GetAllGamesAsync();

        _repo.Verify(r => r.GetAllAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task UpdateGameAsync_ReturnsNull_WhenGameNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Game?)null);

        var result = await _service.UpdateGameAsync(Guid.NewGuid(), new UpsertGameDto
        {
            Name = "X",
            Type = GameType.Solo,
            Genre = GameGenres.Fps
        });

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateGameAsync_InvalidatesCache_WhenSuccessful()
    {
        var game = MakeGame();
        _repo.Setup(r => r.GetByIdAsync(game.Id)).ReturnsAsync(game);
        _repo.Setup(r => r.UpdateAsync(It.IsAny<Game>())).ReturnsAsync(game);
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Game> { game });

        await _service.GetAllGamesAsync();
        await _service.UpdateGameAsync(game.Id, new UpsertGameDto { Name = "New", Type = game.Type, Genre = game.Genre });
        await _service.GetAllGamesAsync();

        _repo.Verify(r => r.GetAllAsync(), Times.Exactly(2));
    }

    [Fact]
    public async Task DeleteGameAsync_ReturnsFalse_WhenNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Game?)null);

        var result = await _service.DeleteGameAsync(Guid.NewGuid());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteGameAsync_ThrowsInvalidOperation_WhenHasActiveTournaments()
    {
        var game = MakeGame();
        _repo.Setup(r => r.GetByIdAsync(game.Id)).ReturnsAsync(game);
        _repo.Setup(r => r.HasActiveTournamentsAsync(game.Id)).ReturnsAsync(true);

        var act = async () => await _service.DeleteGameAsync(game.Id);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*active tournaments*");
    }

    [Fact]
    public async Task DeleteGameAsync_DeletesAndInvalidatesCache_WhenSuccessful()
    {
        var game = MakeGame();
        _repo.Setup(r => r.GetByIdAsync(game.Id)).ReturnsAsync(game);
        _repo.Setup(r => r.HasActiveTournamentsAsync(game.Id)).ReturnsAsync(false);
        _repo.Setup(r => r.DeleteAsync(game)).Returns(Task.CompletedTask);
        _repo.Setup(r => r.GetAllAsync()).ReturnsAsync(new List<Game>());

        await _service.GetAllGamesAsync();
        var result = await _service.DeleteGameAsync(game.Id);
        await _service.GetAllGamesAsync();

        result.Should().BeTrue();
        _repo.Verify(r => r.GetAllAsync(), Times.Exactly(2));
    }

    private static Game MakeGame() => new()
    {
        Id = Guid.NewGuid(),
        Name = "CS2",
        Type = GameType.Team,
        Genre = GameGenres.Fps
    };
}
