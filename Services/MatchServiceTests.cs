using ChallengersTournamentApi.Dtos.Match;
using ChallengersTournamentApi.Enums;
using ChallengersTournamentApi.Interfaces;
using ChallengersTournamentApi.Models;
using ChallengersTournamentApi.Services;
using Match = ChallengersTournamentApi.Models.Match;
using ChallengersTournamentApi.Tests.Helpers;
using FluentAssertions;
using Moq;

namespace ChallengersTournamentApi.Tests.Services;

public class MatchServiceTests
{
    private readonly Mock<IMatchRepository> _matchRepo;
    private readonly Mock<ILeaderboardRepository> _leaderboardRepo;
    private readonly MatchService _service;

    public MatchServiceTests()
    {
        _matchRepo = new Mock<IMatchRepository>();
        _leaderboardRepo = new Mock<ILeaderboardRepository>();
        _service = new MatchService(_matchRepo.Object, _leaderboardRepo.Object, MapperFactory.Create());
    }

    [Fact]
    public async Task CreateAsync_ThrowsInvalidOperation_WhenSameCompetitors()
    {
        var competitorId = Guid.NewGuid();
        var dto = new CreateMatchDto
        {
            TournamentId = Guid.NewGuid(),
            Competitor1Id = competitorId,
            Competitor2Id = competitorId,
            ScheduledTime = DateTime.UtcNow.AddHours(1)
        };

        var act = async () => await _service.CreateAsync(dto);

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*cannot play against themselves*");
    }

    [Fact]
    public async Task CreateAsync_CreatesMatch_WhenValid()
    {
        var dto = new CreateMatchDto
        {
            TournamentId = Guid.NewGuid(),
            Competitor1Id = Guid.NewGuid(),
            Competitor2Id = Guid.NewGuid(),
            ScheduledTime = DateTime.UtcNow.AddHours(1)
        };
        var match = MakeMatch(dto.Competitor1Id, dto.Competitor2Id);
        _matchRepo.Setup(r => r.CreateAsync(It.IsAny<Match>())).ReturnsAsync(match);
        _matchRepo.Setup(r => r.GetByIdAsync(match.Id)).ReturnsAsync(match);

        var result = await _service.CreateAsync(dto);

        result.Should().NotBeNull();
        _matchRepo.Verify(r => r.CreateAsync(It.IsAny<Match>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStatusAsync_ReturnsNull_WhenMatchNotFound()
    {
        _matchRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Match?)null);

        var result = await _service.UpdateStatusAsync(Guid.NewGuid(), new UpdateMatchStatusDto { Status = MatchStatus.Live });

        result.Should().BeNull();
    }

    [Fact]
    public async Task UpdateStatusAsync_ThrowsInvalidOperation_WhenInvalidTransition()
    {
        var match = MakeMatch();
        match.Status = MatchStatus.Scheduled;
        _matchRepo.Setup(r => r.GetByIdAsync(match.Id)).ReturnsAsync(match);

        var act = async () => await _service.UpdateStatusAsync(
            match.Id,
            new UpdateMatchStatusDto { Status = MatchStatus.Finished });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*Cannot transition*");
    }

    [Fact]
    public async Task UpdateStatusAsync_ValidTransition_ScheduledToLive()
    {
        var match = MakeMatch();
        match.Status = MatchStatus.Scheduled;
        var updatedMatch = MakeMatch();
        updatedMatch.Status = MatchStatus.Live;

        _matchRepo.Setup(r => r.GetByIdAsync(match.Id)).ReturnsAsync(match);
        _matchRepo.Setup(r => r.UpdateAsync(It.IsAny<Match>())).ReturnsAsync(updatedMatch);
        _matchRepo.SetupSequence(r => r.GetByIdAsync(match.Id))
            .ReturnsAsync(match)
            .ReturnsAsync(updatedMatch);

        var result = await _service.UpdateStatusAsync(match.Id, new UpdateMatchStatusDto { Status = MatchStatus.Live });

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task RecordResultAsync_ThrowsKeyNotFound_WhenMatchMissing()
    {
        _matchRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Match?)null);

        var act = async () => await _service.RecordResultAsync(new RecordMatchResultDto
        {
            MatchId = Guid.NewGuid(),
            Competitor1Score = 1,
            Competitor2Score = 0
        });

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Match not found*");
    }

    [Fact]
    public async Task RecordResultAsync_ThrowsInvalidOperation_WhenMatchNotFinished()
    {
        var match = MakeMatch();
        match.Status = MatchStatus.Live;
        _matchRepo.Setup(r => r.GetByIdAsync(match.Id)).ReturnsAsync(match);

        var act = async () => await _service.RecordResultAsync(new RecordMatchResultDto
        {
            MatchId = match.Id,
            Competitor1Score = 2,
            Competitor2Score = 1
        });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*finished*");
    }

    [Fact]
    public async Task RecordResultAsync_ThrowsInvalidOperation_WhenResultAlreadyRecorded()
    {
        var match = MakeMatch();
        match.Status = MatchStatus.Finished;
        match.Result = new MatchResult { MatchId = match.Id, Competitor1Score = 1, Competitor2Score = 0 };
        _matchRepo.Setup(r => r.GetByIdAsync(match.Id)).ReturnsAsync(match);

        var act = async () => await _service.RecordResultAsync(new RecordMatchResultDto
        {
            MatchId = match.Id,
            Competitor1Score = 2,
            Competitor2Score = 1
        });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already been recorded*");
    }

    [Fact]
    public async Task DeclareWinnerAsync_ThrowsKeyNotFound_WhenMatchMissing()
    {
        _matchRepo.Setup(r => r.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((Match?)null);

        var act = async () => await _service.DeclareWinnerAsync(
            Guid.NewGuid(),
            new DeclareWinnerDto { WinnerCompetitorId = Guid.NewGuid() });

        await act.Should().ThrowAsync<KeyNotFoundException>()
            .WithMessage("*Match not found*");
    }

    [Fact]
    public async Task DeclareWinnerAsync_ThrowsInvalidOperation_WhenMatchNotFinished()
    {
        var match = MakeMatch();
        match.Status = MatchStatus.Live;
        _matchRepo.Setup(r => r.GetByIdAsync(match.Id)).ReturnsAsync(match);

        var act = async () => await _service.DeclareWinnerAsync(
            match.Id,
            new DeclareWinnerDto { WinnerCompetitorId = match.Competitor1Id });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*finished*");
    }

    [Fact]
    public async Task DeclareWinnerAsync_ThrowsInvalidOperation_WhenWinnerNotACompetitor()
    {
        var match = MakeMatch();
        match.Status = MatchStatus.Finished;
        _matchRepo.Setup(r => r.GetByIdAsync(match.Id)).ReturnsAsync(match);

        var act = async () => await _service.DeclareWinnerAsync(
            match.Id,
            new DeclareWinnerDto { WinnerCompetitorId = Guid.NewGuid() });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*one of the two competitors*");
    }

    [Fact]
    public async Task DeclareWinnerAsync_ThrowsInvalidOperation_WhenWinnerAlreadyDeclared()
    {
        var match = MakeMatch();
        match.Status = MatchStatus.Finished;
        match.WinnerCompetitorId = match.Competitor1Id;
        _matchRepo.Setup(r => r.GetByIdAsync(match.Id)).ReturnsAsync(match);

        var act = async () => await _service.DeclareWinnerAsync(
            match.Id,
            new DeclareWinnerDto { WinnerCompetitorId = match.Competitor1Id });

        await act.Should().ThrowAsync<InvalidOperationException>()
            .WithMessage("*already been declared*");
    }

    [Fact]
    public async Task DeclareWinnerAsync_UpdatesLeaderboard_WhenSuccessful()
    {
        var competitor1Id = Guid.NewGuid();
        var competitor2Id = Guid.NewGuid();
        var match = MakeMatch(competitor1Id, competitor2Id);
        match.Status = MatchStatus.Finished;

        var updatedMatch = MakeMatch(competitor1Id, competitor2Id);
        updatedMatch.WinnerCompetitorId = competitor1Id;

        var leaderboard = new Leaderboard { Id = Guid.NewGuid(), TournamentId = match.TournamentId };

        _matchRepo.SetupSequence(r => r.GetByIdAsync(match.Id))
            .ReturnsAsync(match)
            .ReturnsAsync(updatedMatch);
        _matchRepo.Setup(r => r.UpdateAsync(It.IsAny<Match>())).ReturnsAsync(updatedMatch);
        _leaderboardRepo.Setup(r => r.GetByTournamentIdAsync(match.TournamentId)).ReturnsAsync(leaderboard);
        _leaderboardRepo.Setup(r => r.GetEntryAsync(leaderboard.Id, It.IsAny<Guid>()))
            .ReturnsAsync((LeaderboardEntry?)null);
        _leaderboardRepo.Setup(r => r.AddEntryAsync(It.IsAny<LeaderboardEntry>()))
            .ReturnsAsync((LeaderboardEntry e) => e);

        await _service.DeclareWinnerAsync(match.Id, new DeclareWinnerDto { WinnerCompetitorId = competitor1Id });

        _leaderboardRepo.Verify(r => r.RecalculateRanksAsync(leaderboard.Id), Times.Once);
    }

    private static Match MakeMatch(Guid? c1 = null, Guid? c2 = null) => new()
    {
        Id = Guid.NewGuid(),
        TournamentId = Guid.NewGuid(),
        Competitor1Id = c1 ?? Guid.NewGuid(),
        Competitor2Id = c2 ?? Guid.NewGuid(),
        Status = MatchStatus.Scheduled,
        ScheduledTime = DateTime.UtcNow.AddHours(1)
    };
}
