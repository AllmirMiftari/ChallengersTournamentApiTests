using ChallengersTournamentApi.Dtos.Team;
using ChallengersTournamentApi.Interfaces;
using ChallengersTournamentApi.Models;
using ChallengersTournamentApi.Services;
using ChallengersTournamentApi.Tests.Helpers;
using FluentAssertions;
using Moq;

namespace ChallengersTournamentApi.Tests.Services;

public class TeamServiceTests
{
    private readonly Mock<ITeamRepository> _teamRepo;
    private readonly Mock<IPlayerRepository> _playerRepo;
    private readonly TeamService _service;

    public TeamServiceTests()
    {
        _teamRepo = new Mock<ITeamRepository>();
        _playerRepo = new Mock<IPlayerRepository>();
        _service = new TeamService(_teamRepo.Object, _playerRepo.Object, MapperFactory.Create());
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        _teamRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Team?)null);

        var result = await _service.GetByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetStatsAsync_ReturnsNull_WhenTeamNotFound()
    {
        _teamRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Team?)null);

        var result = await _service.GetStatsAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_ThrowsInvalidOperation_WhenNameTaken()
    {
        var tournamentId = Guid.NewGuid();
        _teamRepo.Setup(r => r.IsNameTakenAsync("Team A", tournamentId, null)).ReturnsAsync(true);

        var act = async () => await _service.CreateAsync(
            new CreateTeamDto { Name = "Team A", NumberOfPlayers = 5, TournamentId = tournamentId },
            Guid.NewGuid());

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*name*already exists*");
    }

    [Fact]
    public async Task CreateAsync_CreatesTeam_WhenNameAvailable()
    {
        var userId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var team = MakeTeam(tournamentId);
        _teamRepo.Setup(r => r.IsNameTakenAsync(It.IsAny<string>(), tournamentId, null)).ReturnsAsync(false);
        _teamRepo.Setup(r => r.CreateAsync(It.IsAny<Team>())).ReturnsAsync(team);
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);

        var result = await _service.CreateAsync(
            new CreateTeamDto { Name = "Team A", NumberOfPlayers = 5, TournamentId = tournamentId },
            userId);

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNull_WhenTeamNotFound()
    {
        _teamRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Team?)null);

        var result = await _service.UpdateAsync(Guid.NewGuid(), new UpdateTeamDto(), Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_ThrowsUnauthorized_WhenNotManager()
    {
        var team = MakeTeam();
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);

        var act = async () => await _service.UpdateAsync(team.Id, new UpdateTeamDto(), Guid.NewGuid());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task UpdateAsync_ThrowsInvalidOperation_WhenNewRosterSizeSmallerThanCurrentRoster()
    {
        var userId = Guid.NewGuid();
        var team = MakeTeam(managerId: userId);
        team.Players = new List<Player> { MakePlayer(), MakePlayer(), MakePlayer() };
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);

        var act = async () => await _service.UpdateAsync(
            team.Id,
            new UpdateTeamDto { NumberOfPlayers = 2 },
            userId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Cannot reduce roster size*");
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenTeamNotFound()
    {
        _teamRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Team?)null);

        var result = await _service.DeleteAsync(Guid.NewGuid(), Guid.NewGuid());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_ThrowsUnauthorized_WhenNotManager()
    {
        var team = MakeTeam();
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);

        var act = async () => await _service.DeleteAsync(team.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task DeleteAsync_Succeeds_WhenManager()
    {
        var userId = Guid.NewGuid();
        var team = MakeTeam(managerId: userId);
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _teamRepo.Setup(r => r.DeleteAsync(team)).Returns(Task.CompletedTask);

        var result = await _service.DeleteAsync(team.Id, userId);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task AddPlayerAsync_ThrowsKeyNotFound_WhenTeamNotFound()
    {
        _teamRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Team?)null);

        var act = async () => await _service.AddPlayerAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Team not found*");
    }

    [Fact]
    public async Task AddPlayerAsync_ThrowsUnauthorized_WhenNotManager()
    {
        var team = MakeTeam();
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);

        var act = async () => await _service.AddPlayerAsync(team.Id, Guid.NewGuid(), Guid.NewGuid());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task AddPlayerAsync_ThrowsKeyNotFound_WhenPlayerNotFound()
    {
        var userId = Guid.NewGuid();
        var team = MakeTeam(managerId: userId);
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _playerRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Player?)null);

        var act = async () => await _service.AddPlayerAsync(team.Id, Guid.NewGuid(), userId);

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Player not found*");
    }

    [Fact]
    public async Task AddPlayerAsync_ThrowsInvalidOperation_WhenDifferentTournament()
    {
        var userId = Guid.NewGuid();
        var team = MakeTeam(managerId: userId);
        var player = MakePlayer();
        player.TournamentId = Guid.NewGuid();
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _playerRepo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);

        var act = async () => await _service.AddPlayerAsync(team.Id, player.Id, userId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*same tournament*");
    }

    [Fact]
    public async Task AddPlayerAsync_ThrowsInvalidOperation_WhenAlreadyInTeam()
    {
        var userId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var team = MakeTeam(tournamentId, userId);
        var player = MakePlayer();
        player.TournamentId = tournamentId;
        player.TeamId = Guid.NewGuid();
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _playerRepo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);

        var act = async () => await _service.AddPlayerAsync(team.Id, player.Id, userId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already assigned to a team*");
    }

    [Fact]
    public async Task AddPlayerAsync_ThrowsInvalidOperation_WhenRosterFull()
    {
        var userId = Guid.NewGuid();
        var tournamentId = Guid.NewGuid();
        var team = MakeTeam(tournamentId, userId);
        team.NumberOfPlayers = 2;
        team.Players = new List<Player> { MakePlayer(), MakePlayer() };
        var player = MakePlayer();
        player.TournamentId = tournamentId;
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _playerRepo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);

        var act = async () => await _service.AddPlayerAsync(team.Id, player.Id, userId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*roster is full*");
    }

    [Fact]
    public async Task RemovePlayerAsync_ThrowsKeyNotFound_WhenTeamNotFound()
    {
        _teamRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Team?)null);

        var act = async () => await _service.RemovePlayerAsync(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Team not found*");
    }

    [Fact]
    public async Task RemovePlayerAsync_ThrowsInvalidOperation_WhenPlayerNotInTeam()
    {
        var userId = Guid.NewGuid();
        var team = MakeTeam(managerId: userId);
        var player = MakePlayer();
        player.TeamId = Guid.NewGuid();
        _teamRepo.Setup(r => r.GetByIdAsync(team.Id)).ReturnsAsync(team);
        _playerRepo.Setup(r => r.GetByIdAsync(player.Id)).ReturnsAsync(player);

        var act = async () => await _service.RemovePlayerAsync(team.Id, player.Id, userId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*not a member*");
    }

    [Fact]
    public async Task AddAchievementAsync_ThrowsKeyNotFound_WhenTeamNotFound()
    {
        _teamRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Team?)null);

        var act = async () => await _service.AddAchievementAsync(
            Guid.NewGuid(),
            new AddTeamAchievementDto { Title = "Champs", AchievedAt = DateTime.UtcNow });

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Team not found*");
    }

    private static Team MakeTeam(Guid? tournamentId = null, Guid? managerId = null) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Team A",
        NumberOfPlayers = 5,
        TournamentId = tournamentId ?? Guid.NewGuid(),
        ManagerUserId = managerId ?? Guid.NewGuid()
    };

    private static Player MakePlayer() => new()
    {
        Id = Guid.NewGuid(),
        Name = "Alice",
        GameName = "ace",
        Country = "US"
    };
}
