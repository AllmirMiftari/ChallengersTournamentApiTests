using ChallengersTournamentApi.Controllers;
using ChallengersTournamentApi.Dtos.Match;
using ChallengersTournamentApi.Enums;
using ChallengersTournamentApi.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChallengersTournamentApi.Tests.Controllers;

public class MatchesControllerTests
{
    private readonly Mock<IMatchService> _service;
    private readonly MatchesController _controller;

    public MatchesControllerTests()
    {
        _service = new Mock<IMatchService>();
        _controller = new MatchesController(_service.Object);
    }

    [Fact]
    public async Task GetByTournament_ReturnsOkWithList()
    {
        var matches = new List<MatchDto> { MakeMatchDto() };
        _service.Setup(s => s.GetByTournamentIdAsync(It.IsAny<Guid>())).ReturnsAsync(matches);

        var result = await _controller.GetByTournament(Guid.NewGuid()) as OkObjectResult;

        result.Should().NotBeNull();
        result!.Value.Should().BeEquivalentTo(matches);
    }

    [Fact]
    public async Task GetById_ReturnsOk_WhenFound()
    {
        var match = MakeMatchDetail();
        _service.Setup(s => s.GetByIdAsync(match.Id)).ReturnsAsync(match);

        var result = await _controller.GetById(match.Id) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((MatchDetailDto?)null);

        var result = await _controller.GetById(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetUpcoming_ReturnsOkWithList()
    {
        _service.Setup(s => s.GetUpcomingAsync(10)).ReturnsAsync(new List<MatchDto>());

        var result = await _controller.GetUpcoming(10) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_ReturnsCreated_WhenSuccessful()
    {
        var detail = MakeMatchDetail();
        _service.Setup(s => s.CreateAsync(It.IsAny<CreateMatchDto>())).ReturnsAsync(detail);

        var result = await _controller.Create(new CreateMatchDto
        {
            TournamentId = Guid.NewGuid(),
            Competitor1Id = Guid.NewGuid(),
            Competitor2Id = Guid.NewGuid(),
            ScheduledTime = DateTime.UtcNow.AddHours(1)
        }) as CreatedAtActionResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_ReturnsBadRequest_WhenSameCompetitors()
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<CreateMatchDto>()))
            .ThrowsAsync(new InvalidOperationException("A competitor cannot play against themselves."));

        var result = await _controller.Create(new CreateMatchDto
        {
            TournamentId = Guid.NewGuid(),
            Competitor1Id = Guid.NewGuid(),
            Competitor2Id = Guid.NewGuid(),
            ScheduledTime = DateTime.UtcNow.AddHours(1)
        });

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task UpdateStatus_ReturnsOk_WhenSuccessful()
    {
        var id = Guid.NewGuid();
        _service.Setup(s => s.UpdateStatusAsync(id, It.IsAny<UpdateMatchStatusDto>()))
            .ReturnsAsync(MakeMatchDetail());

        var result = await _controller.UpdateStatus(id, new UpdateMatchStatusDto { Status = MatchStatus.Live }) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task UpdateStatus_ReturnsBadRequest_WhenInvalidTransition()
    {
        _service.Setup(s => s.UpdateStatusAsync(It.IsAny<Guid>(), It.IsAny<UpdateMatchStatusDto>()))
            .ThrowsAsync(new InvalidOperationException("Invalid transition."));

        var result = await _controller.UpdateStatus(Guid.NewGuid(), new UpdateMatchStatusDto { Status = MatchStatus.Finished });

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task RecordResult_ReturnsOk_WhenSuccessful()
    {
        _service.Setup(s => s.RecordResultAsync(It.IsAny<RecordMatchResultDto>()))
            .ReturnsAsync(MakeMatchDetail());

        var result = await _controller.RecordResult(new RecordMatchResultDto
        {
            MatchId = Guid.NewGuid(),
            Competitor1Score = 3,
            Competitor2Score = 1
        }) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task RecordResult_ReturnsNotFound_WhenMatchMissing()
    {
        _service.Setup(s => s.RecordResultAsync(It.IsAny<RecordMatchResultDto>()))
            .ThrowsAsync(new KeyNotFoundException("Match not found."));

        var result = await _controller.RecordResult(new RecordMatchResultDto
        {
            MatchId = Guid.NewGuid(),
            Competitor1Score = 1,
            Competitor2Score = 0
        });

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task RecordResult_ReturnsConflict_WhenAlreadyRecorded()
    {
        _service.Setup(s => s.RecordResultAsync(It.IsAny<RecordMatchResultDto>()))
            .ThrowsAsync(new InvalidOperationException("Result already recorded."));

        var result = await _controller.RecordResult(new RecordMatchResultDto
        {
            MatchId = Guid.NewGuid(),
            Competitor1Score = 1,
            Competitor2Score = 0
        });

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task DeclareWinner_ReturnsOk_WhenSuccessful()
    {
        var id = Guid.NewGuid();
        _service.Setup(s => s.DeclareWinnerAsync(id, It.IsAny<DeclareWinnerDto>()))
            .ReturnsAsync(MakeMatchDetail());

        var result = await _controller.DeclareWinner(id, new DeclareWinnerDto { WinnerCompetitorId = Guid.NewGuid() }) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task DeclareWinner_ReturnsNotFound_WhenMatchMissing()
    {
        _service.Setup(s => s.DeclareWinnerAsync(It.IsAny<Guid>(), It.IsAny<DeclareWinnerDto>()))
            .ThrowsAsync(new KeyNotFoundException("Match not found."));

        var result = await _controller.DeclareWinner(Guid.NewGuid(), new DeclareWinnerDto { WinnerCompetitorId = Guid.NewGuid() });

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    [Fact]
    public async Task DeclareWinner_ReturnsConflict_WhenWinnerAlreadyDeclared()
    {
        _service.Setup(s => s.DeclareWinnerAsync(It.IsAny<Guid>(), It.IsAny<DeclareWinnerDto>()))
            .ThrowsAsync(new InvalidOperationException("Winner already declared."));

        var result = await _controller.DeclareWinner(Guid.NewGuid(), new DeclareWinnerDto { WinnerCompetitorId = Guid.NewGuid() });

        result.Should().BeOfType<ConflictObjectResult>();
    }

    private static MatchDto MakeMatchDto() => new()
    {
        Id = Guid.NewGuid(),
        TournamentId = Guid.NewGuid(),
        Status = MatchStatus.Scheduled,
        ScheduledTime = DateTime.UtcNow.AddHours(1)
    };

    private static MatchDetailDto MakeMatchDetail() => new()
    {
        Id = Guid.NewGuid(),
        TournamentId = Guid.NewGuid(),
        Status = MatchStatus.Finished,
        ScheduledTime = DateTime.UtcNow
    };
}
