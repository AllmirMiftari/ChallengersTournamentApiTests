using ChallengersTournamentApi.Dtos.Tournament;
using ChallengersTournamentApi.Enums;
using ChallengersTournamentApi.Interfaces;
using ChallengersTournamentApi.Models;
using ChallengersTournamentApi.Services;
using ChallengersTournamentApi.Tests.Helpers;
using FluentAssertions;
using Moq;

namespace ChallengersTournamentApi.Tests.Services;

public class TournamentServiceTests
{
    private readonly Mock<ITournamentRepository> _tournamentRepo;
    private readonly Mock<ILeaderboardRepository> _leaderboardRepo;
    private readonly TournamentService _service;

    public TournamentServiceTests()
    {
        _tournamentRepo = new Mock<ITournamentRepository>();
        _leaderboardRepo = new Mock<ILeaderboardRepository>();
        _service = new TournamentService(
            _tournamentRepo.Object,
            _leaderboardRepo.Object,
            MapperFactory.Create());
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedPagedResult()
    {
        var tournament = MakeTournament();
        _tournamentRepo.Setup(r => r.GetAllAsync(It.IsAny<TournamentQueryDto>()))
            .ReturnsAsync((new List<Tournament> { tournament }, 1));

        var result = await _service.GetAllAsync(new TournamentQueryDto { Page = 1, PageSize = 10 });

        result.TotalCount.Should().Be(1);
        result.Items.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsNull_WhenNotFound()
    {
        _tournamentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Tournament?)null);

        var result = await _service.GetByIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task CreateAsync_ThrowsInvalidOperation_WhenEndDateBeforeStartDate()
    {
        var dto = new CreateTournamentDto
        {
            Name = "Test",
            Description = "Desc",
            MaxTeams = 8,
            MaxPlayers = 16,
            StartDate = DateTime.UtcNow.AddDays(5),
            EndDate = DateTime.UtcNow.AddDays(1),
            GameId = Guid.NewGuid(),
            Type = GameType.Team
        };

        var act = async () => await _service.CreateAsync(dto, Guid.NewGuid());

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*End date*after*start date*");
    }

    [Fact]
    public async Task CreateAsync_CreatesLeaderboard_AndReturnsTournament()
    {
        var userId = Guid.NewGuid();
        var tournament = MakeTournament();
        var dto = MakeCreateDto();

        _tournamentRepo.Setup(r => r.CreateAsync(It.IsAny<Tournament>())).ReturnsAsync(tournament);
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _leaderboardRepo.Setup(r => r.CreateAsync(It.IsAny<Leaderboard>()))
            .ReturnsAsync(new Leaderboard { TournamentId = tournament.Id });

        var result = await _service.CreateAsync(dto, userId);

        result.Should().NotBeNull();
        _leaderboardRepo.Verify(r => r.CreateAsync(It.IsAny<Leaderboard>()), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_ReturnsNull_WhenTournamentNotFound()
    {
        _tournamentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Tournament?)null);

        var result = await _service.UpdateAsync(Guid.NewGuid(), new UpdateTournamentDto(), Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateAsync_ThrowsUnauthorized_WhenNotCreator()
    {
        var tournament = MakeTournament();
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);

        var act = async () => await _service.UpdateAsync(tournament.Id, new UpdateTournamentDto(), Guid.NewGuid());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task UpdateAsync_ThrowsInvalidOperation_WhenEndDateBeforeStartDate()
    {
        var userId = Guid.NewGuid();
        var tournament = MakeTournament(userId);
        tournament.StartDate = DateTime.UtcNow.AddDays(1);
        tournament.EndDate = DateTime.UtcNow.AddDays(10);
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);

        var dto = new UpdateTournamentDto { EndDate = DateTime.UtcNow.AddDays(-1) };

        var act = async () => await _service.UpdateAsync(tournament.Id, dto, userId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*End date*");
    }

    [Fact]
    public async Task UpdateStatusAsync_ThrowsUnauthorized_WhenNotCreator()
    {
        var tournament = MakeTournament();
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);

        var act = async () => await _service.UpdateStatusAsync(
            tournament.Id,
            new UpdateTournamentStatusDto { Status = TournamentStatus.Ongoing },
            Guid.NewGuid());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task UpdateStatusAsync_ThrowsInvalidOperation_WhenInvalidTransition()
    {
        var userId = Guid.NewGuid();
        var tournament = MakeTournament(userId);
        tournament.Status = TournamentStatus.Completed;
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);

        var act = async () => await _service.UpdateStatusAsync(
            tournament.Id,
            new UpdateTournamentStatusDto { Status = TournamentStatus.Upcoming },
            userId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Cannot transition*");
    }

    [Fact]
    public async Task UpdateStatusAsync_ReturnsNull_WhenTournamentNotFound()
    {
        _tournamentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Tournament?)null);

        var result = await _service.UpdateStatusAsync(
            Guid.NewGuid(),
            new UpdateTournamentStatusDto { Status = TournamentStatus.Ongoing },
            Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task DeleteAsync_ReturnsFalse_WhenNotFound()
    {
        _tournamentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Tournament?)null);

        var result = await _service.DeleteAsync(Guid.NewGuid(), Guid.NewGuid());

        result.Should().BeFalse();
    }

    [Fact]
    public async Task DeleteAsync_ThrowsUnauthorized_WhenNotCreator()
    {
        var tournament = MakeTournament();
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);

        var act = async () => await _service.DeleteAsync(tournament.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<UnauthorizedAccessException>();
    }

    [Fact]
    public async Task DeleteAsync_ThrowsInvalidOperation_WhenOngoing()
    {
        var userId = Guid.NewGuid();
        var tournament = MakeTournament(userId);
        tournament.Status = TournamentStatus.Ongoing;
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);

        var act = async () => await _service.DeleteAsync(tournament.Id, userId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*ongoing*");
    }

    [Fact]
    public async Task AddParticipantAsync_ThrowsKeyNotFound_WhenTournamentMissing()
    {
        _tournamentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Tournament?)null);

        var act = async () => await _service.AddParticipantAsync(Guid.NewGuid(), Guid.NewGuid());

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Tournament not found*");
    }

    [Fact]
    public async Task AddParticipantAsync_ThrowsInvalidOperation_WhenNotUpcoming()
    {
        var userId = Guid.NewGuid();
        var tournament = MakeTournament(userId);
        tournament.Status = TournamentStatus.Ongoing;
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);

        var act = async () => await _service.AddParticipantAsync(tournament.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*upcoming*");
    }

    [Fact]
    public async Task AddParticipantAsync_ThrowsInvalidOperation_WhenAlreadyRegistered()
    {
        var tournament = MakeTournament();
        var competitorId = Guid.NewGuid();
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _tournamentRepo.Setup(r => r.GetParticipantAsync(tournament.Id, competitorId))
            .ReturnsAsync(new TournamentParticipant { TournamentId = tournament.Id, CompetitorId = competitorId });

        var act = async () => await _service.AddParticipantAsync(tournament.Id, competitorId);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already registered*");
    }

    [Fact]
    public async Task AddParticipantAsync_ThrowsInvalidOperation_WhenAtCapacity()
    {
        var tournament = MakeTournament();
        tournament.MaxTeams = 2;
        tournament.Type = GameType.Team;
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _tournamentRepo.Setup(r => r.GetParticipantAsync(tournament.Id, It.IsAny<Guid>()))
            .ReturnsAsync((TournamentParticipant?)null);
        _tournamentRepo.Setup(r => r.GetParticipantCountAsync(tournament.Id)).ReturnsAsync(2);

        var act = async () => await _service.AddParticipantAsync(tournament.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*maximum capacity*");
    }

    [Fact]
    public async Task RemoveParticipantAsync_ThrowsKeyNotFound_WhenTournamentMissing()
    {
        _tournamentRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Tournament?)null);

        var act = async () => await _service.RemoveParticipantAsync(Guid.NewGuid(), Guid.NewGuid());

        await act.Should().ThrowAsync<KeyNotFoundException>();
    }

    [Fact]
    public async Task RemoveParticipantAsync_ThrowsInvalidOperation_WhenNotUpcoming()
    {
        var userId = Guid.NewGuid();
        var tournament = MakeTournament(userId);
        tournament.Status = TournamentStatus.Completed;
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);

        var act = async () => await _service.RemoveParticipantAsync(tournament.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*upcoming*");
    }

    [Fact]
    public async Task RemoveParticipantAsync_ThrowsKeyNotFound_WhenNotRegistered()
    {
        var tournament = MakeTournament();
        _tournamentRepo.Setup(r => r.GetByIdAsync(tournament.Id)).ReturnsAsync(tournament);
        _tournamentRepo.Setup(r => r.GetParticipantAsync(tournament.Id, It.IsAny<Guid>()))
            .ReturnsAsync((TournamentParticipant?)null);

        var act = async () => await _service.RemoveParticipantAsync(tournament.Id, Guid.NewGuid());

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*not registered*");
    }

    private static Tournament MakeTournament(Guid? creatorId = null) => new()
    {
        Id = Guid.NewGuid(),
        Name = "Test Tournament",
        Description = "Desc",
        Status = TournamentStatus.Upcoming,
        Type = GameType.Team,
        MaxTeams = 8,
        MaxPlayers = 16,
        StartDate = DateTime.UtcNow.AddDays(1),
        EndDate = DateTime.UtcNow.AddDays(7),
        GameId = Guid.NewGuid(),
        CreatedByUserId = creatorId ?? Guid.NewGuid()
    };

    private static CreateTournamentDto MakeCreateDto() => new()
    {
        Name = "New Tournament",
        Description = "Desc",
        MaxTeams = 8,
        MaxPlayers = 16,
        StartDate = DateTime.UtcNow.AddDays(1),
        EndDate = DateTime.UtcNow.AddDays(7),
        GameId = Guid.NewGuid(),
        Type = GameType.Team
    };
}
