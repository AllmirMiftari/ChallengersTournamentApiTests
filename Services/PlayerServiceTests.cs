using ChallengersTournamentApi.Dtos.Player;
using ChallengersTournamentApi.Interfaces;
using ChallengersTournamentApi.Models;
using ChallengersTournamentApi.Services;
using ChallengersTournamentApi.Tests.Helpers;
using FluentAssertions;
using Moq;

namespace ChallengersTournamentApi.Tests.Services;

public class PlayerServiceTests
{
    private readonly Mock<IPlayerRepository> _repo;
    private readonly PlayerService _service;

    public PlayerServiceTests()
    {
        _repo = new Mock<IPlayerRepository>();
        _service = new PlayerService(_repo.Object, MapperFactory.Create());
    }

    [Fact]
    public async Task GetByTournamentIdAsync_ReturnsMappedList()
    {
        _repo.Setup(r => r.GetByTournamentIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync(new List<Player> { MakePlayer() });

        var result = await _service.GetByTournamentIdAsync(Guid.NewGuid());

        result.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Player?)null);

        var result = await _service.GetByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetStatsAsync_ReturnsNull_WhenPlayerNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Player?)null);

        var result = await _service.GetStatsAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetStatsAsync_ReturnsStats_WhenFound()
    {
        var player = MakePlayer();
        player.Stats = new PlayerStats { PlayerId = player.Id };
        _repo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);

        var result = await _service.GetStatsAsync(player.Id);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task CreateAsync_ThrowsInvalidOperation_WhenGameNameTaken()
    {
        var tournamentId = Guid.NewGuid();
        _repo.Setup(r => r.IsGameNameTakenAsync("taken", tournamentId, null)).ReturnsAsync(true);

        var act = async () => await _service.CreateAsync(new CreatePlayerDto
        {
            Name = "Alice",
            GameName = "taken",
            Country = "US",
            TournamentId = tournamentId
        }, Guid.NewGuid());

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*game name*already exists*");
    }

    [Fact]
    public async Task CreateAsync_CreatesPlayer_WhenGameNameAvailable()
    {
        var tournamentId = Guid.NewGuid();
        var player = MakePlayer();
        _repo.Setup(r => r.IsGameNameTakenAsync(It.IsAny<string>(), tournamentId, null)).ReturnsAsync(false);
        _repo.Setup(r => r.CreateAsync(It.IsAny<Player>())).ReturnsAsync(player);
        _repo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);

        var result = await _service.CreateAsync(new CreatePlayerDto
        {
            Name = "Alice",
            GameName = "ace",
            Country = "US",
            TournamentId = tournamentId
        }, Guid.NewGuid());

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNull_WhenPlayerNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Player?)null);

        var result = await _service.UpdateAsync(Guid.NewGuid(), new UpdatePlayerDto(), Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_ThrowsUnauthorized_WhenNotOwner()
    {
        var player = MakePlayer();
        _repo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);

        var act = async () => await _service.UpdateAsync(player.Id, new UpdatePlayerDto(), Guid.NewGuid());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task UpdateAsync_ThrowsInvalidOperation_WhenGameNameTakenInTournament()
    {
        var userId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var player = MakePlayer(userId);
        player.TournamentId = tournamentId;
        player.GameName = "old";

        _repo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        _repo.Setup(r => r.IsGameNameTakenAsync("taken", tournamentId, player.Id)).ReturnsAsync(true);

        var act = async () => await _service.UpdateAsync(
            player.Id,
            new UpdatePlayerDto { GameName = "taken" },
            userId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*game name*already exists*");
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenPlayerNotFound()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Player?)null);

        var result = await _service.DeleteAsync(Guid.NewGuid(), Guid.NewGuid());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_ThrowsUnauthorized_WhenNotOwner()
    {
        var player = MakePlayer();
        _repo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);

        var act = async () => await _service.DeleteAsync(player.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task DeleteAsync_Succeeds_WhenOwner()
    {
        var userId = Guid.NewGuid();
        var player = MakePlayer(userId);
        _repo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        _repo.Setup(r => r.DeleteAsync(player)).Returns(Task.CompletedTask);

        var result = await _service.DeleteAsync(player.Id, userId);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task AddAchievementAsync_ThrowsKeyNotFound_WhenPlayerMissing()
    {
        _repo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Player?)null);

        var act = async () => await _service.AddAchievementAsync(
            Guid.NewGuid(),
            new AddPlayerAchievementDto { Title = "MVP", AchievedAt = DateTime.UtcNow });

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Player not found*");
    }

    [Fact]
    public async Task AddAchievementAsync_ReturnsDto_WhenSuccessful()
    {
        var player = MakePlayer();
        var achievement = new PlayerAchievement { Id = Guid.NewGuid(), PlayerId = player.Id, Title = "MVP" };
        _repo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);
        _repo.Setup(r => r.AddAchievementAsync(It.IsAny<PlayerAchievement>())).ReturnsAsync(achievement);

        var result = await _service.AddAchievementAsync(
            player.Id,
            new AddPlayerAchievementDto { Title = "MVP", AchievedAt = DateTime.UtcNow });

        result.Title.Should().Be("MVP");
    }

    private static Player MakePlayer(Guid? userId = null) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Alice",
        GameName = "ace",
        Country = "US",
        UserId = userId ?? Guid.NewGuid()
    };
}
