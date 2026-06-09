using ChallengersTournamentApi.Interfaces;
using ChallengersTournamentApi.Models;
using ChallengersTournamentApi.Services;
using Match = ChallengersTournamentApi.Models.Match;
using ChallengersTournamentApi.Tests.Helpers;
using FluentAssertions;
using Moq;

namespace ChallengersTournamentApi.Tests.Services;

public class LeaderboardServiceTests
{
    private readonly Mock<ILeaderboardRepository> _leaderboardRepo;
    private readonly Mock<IMatchRepository> _matchRepo;
    private readonly LeaderboardService _service;

    public LeaderboardServiceTests()
    {
        _leaderboardRepo = new Mock<ILeaderboardRepository>();
        _matchRepo = new Mock<IMatchRepository>();
        _service = new LeaderboardService(_leaderboardRepo.Object, _matchRepo.Object, MapperFactory.Create());
    }

    [Fact]
    public async Task GetByTournamentIdAsync_ReturnsNull_WhenLeaderboardNotFound()
    {
        _leaderboardRepo.Setup(r => r.GetByTournamentIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Leaderboard?)null);

        var result = await _service.GetByTournamentIdAsync(Guid.NewGuid());

        result.Should().BeNull();
    }

    [Fact]
    public async Task GetByTournamentIdAsync_ReturnsMappedDto_WhenFound()
    {
        var leaderboard = MakeLeaderboard();
        _leaderboardRepo.Setup(r => r.GetByTournamentIdAsync(leaderboard.TournamentId))
            .ReturnsAsync(leaderboard);

        var result = await _service.GetByTournamentIdAsync(leaderboard.TournamentId);

        result.Should().NotBeNull();
        result!.TournamentId.Should().Be(leaderboard.TournamentId);
    }

    [Fact]
    public async Task GetTopAsync_ReturnsMappedEntries()
    {
        var tournamentId = Guid.NewGuid();
        var entries = new List<LeaderboardEntry>
        {
            new() { Rank = 1, Points = 9, Wins = 3, Losses = 0, CompetitorId = Guid.NewGuid() },
            new() { Rank = 2, Points = 6, Wins = 2, Losses = 1, CompetitorId = Guid.NewGuid() }
        };
        _leaderboardRepo.Setup(r => r.GetTopEntriesAsync(tournamentId, 2)).ReturnsAsync(entries);

        var result = await _service.GetTopAsync(tournamentId, 2);

        result.Should().HaveCount(2);
        result[0].Rank.Should().Be(1);
    }

    [Fact]
    public async Task GetTopAsync_ReturnsEmptyList_WhenNoEntries()
    {
        _leaderboardRepo.Setup(r => r.GetTopEntriesAsync(It.IsAny<Guid>(), It.IsAny<int>()))
            .ReturnsAsync(new List<LeaderboardEntry>());

        var result = await _service.GetTopAsync(Guid.NewGuid(), 10);

        result.Should().BeEmpty();
    }

    [Fact]
    public async Task InitializeAsync_ReturnsExisting_WhenAlreadyExists()
    {
        var existing = MakeLeaderboard();
        _leaderboardRepo.Setup(r => r.GetByTournamentIdAsync(existing.TournamentId))
            .ReturnsAsync(existing);

        var result = await _service.InitializeAsync(existing.TournamentId);

        result.Should().NotBeNull();
        _leaderboardRepo.Verify(r => r.CreateAsync(It.IsAny<Leaderboard>()), Times.Never);
    }

    [Fact]
    public async Task InitializeAsync_CreatesLeaderboard_WhenNotExists()
    {
        var tournamentId = Guid.NewGuid();
        var created = new Leaderboard { Id = Guid.NewGuid(), TournamentId = tournamentId };

        _leaderboardRepo.SetupSequence(r => r.GetByTournamentIdAsync(tournamentId))
            .ReturnsAsync((Leaderboard?)null)
            .ReturnsAsync(created);
        _leaderboardRepo.Setup(r => r.CreateAsync(It.IsAny<Leaderboard>())).ReturnsAsync(created);

        var result = await _service.InitializeAsync(tournamentId);

        result.Should().NotBeNull();
        _leaderboardRepo.Verify(r => r.CreateAsync(It.IsAny<Leaderboard>()), Times.Once);
    }

    [Fact]
    public async Task RecalculateAsync_ThrowsKeyNotFound_WhenLeaderboardNotFound()
    {
        _leaderboardRepo.Setup(r => r.GetByTournamentIdAsync(It.IsAny<Guid>()))
            .ReturnsAsync((Leaderboard?)null);

        var act = async () => await _service.RecalculateAsync(Guid.NewGuid());

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Leaderboard not found*");
    }

    [Fact]
    public async Task RecalculateAsync_ResetsAndRecalculates_WhenSuccessful()
    {
        var leaderboard = MakeLeaderboard();
        var tournamentId = leaderboard.TournamentId;
        var c1 = Guid.NewGuid();
        var c2 = Guid.NewGuid();
        var finishedMatches = new List<Match>
        {
            new()
            {
                Id = Guid.NewGuid(),
                TournamentId = tournamentId,
                Competitor1Id = c1,
                Competitor2Id = c2,
                WinnerCompetitorId = c1,
                Status = Enums.MatchStatus.Finished
            }
        };

        _leaderboardRepo.SetupSequence(r => r.GetByTournamentIdAsync(tournamentId))
            .ReturnsAsync(leaderboard)
            .ReturnsAsync(leaderboard);
        _leaderboardRepo.Setup(r => r.ResetEntriesAsync(leaderboard.Id)).Returns(Task.CompletedTask);
        _leaderboardRepo.Setup(r => r.GetEntryAsync(leaderboard.Id, It.IsAny<Guid>()))
            .ReturnsAsync((LeaderboardEntry?)null);
        _leaderboardRepo.Setup(r => r.AddEntryAsync(It.IsAny<LeaderboardEntry>()))
            .ReturnsAsync((LeaderboardEntry e) => e);
        _leaderboardRepo.Setup(r => r.RecalculateRanksAsync(leaderboard.Id)).Returns(Task.CompletedTask);
        _matchRepo.Setup(r => r.GetFinishedByTournamentIdAsync(tournamentId)).ReturnsAsync(finishedMatches);

        var result = await _service.RecalculateAsync(tournamentId);

        result.Should().NotBeNull();
        _leaderboardRepo.Verify(r => r.ResetEntriesAsync(leaderboard.Id), Times.Once);
        _leaderboardRepo.Verify(r => r.RecalculateRanksAsync(leaderboard.Id), Times.Once);
    }

    private static Leaderboard MakeLeaderboard() => new()
    {
        Id = Guid.NewGuid(),
        TournamentId = Guid.NewGuid(),
        Entries = new List<LeaderboardEntry>()
    };
}
