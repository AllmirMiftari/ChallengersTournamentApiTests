using System.Security.Claims;
using ChallengersTournamentApi.Controllers;
using ChallengersTournamentApi.Dtos.Common;
using ChallengersTournamentApi.Dtos.Tournament;
using ChallengersTournamentApi.Enums;
using ChallengersTournamentApi.Interfaces;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Moq;

namespace ChallengersTournamentApi.Tests.Controllers;

public class TournamentsControllerTests
{
    private readonly Mock<ITournamentService> _service;
    private readonly TournamentsController _controller;
    private readonly Guid _userId = Guid.NewGuid();

    public TournamentsControllerTests()
    {
        _service = new Mock<ITournamentService>();
        _controller = new TournamentsController(_service.Object);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = MakeUser(_userId)
            }
        };
    }

    [Fact]
    public async Task GetAll_ReturnsOkWithPagedResult()
    {
        var paged = new PagedResultDto<TournamentDto> { Items = new(), TotalCount = 0, Page = 1, PageSize = 10 };
        _service.Setup(s => s.GetAllAsync(It.IsAny<TournamentQueryDto>())).ReturnsAsync(paged);

        var result = await _controller.GetAll(new TournamentQueryDto()) as OkObjectResult;

        result.Should().NotBeNull();
        result!.Value.Should().Be(paged);
    }

    [Fact]
    public async Task GetById_ReturnsOk_WhenFound()
    {
        var id = Guid.NewGuid();
        var dto = MakeTournamentDetail(id);
        _service.Setup(s => s.GetByIdAsync(id)).ReturnsAsync(dto);

        var result = await _controller.GetById(id) as OkObjectResult;

        result.Should().NotBeNull();
        result!.Value.Should().Be(dto);
    }

    [Fact]
    public async Task GetById_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.GetByIdAsync(It.IsAny<Guid>())).ReturnsAsync((TournamentDetailDto?)null);

        var result = await _controller.GetById(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task GetMy_ReturnsOkWithList()
    {
        var list = new List<TournamentDto>();
        _service.Setup(s => s.GetByUserIdAsync(_userId)).ReturnsAsync(list);

        var result = await _controller.GetMy() as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Create_ReturnsCreated_WhenSuccessful()
    {
        var dto = MakeCreateDto();
        var detail = MakeTournamentDetail(Guid.NewGuid());
        _service.Setup(s => s.CreateAsync(dto, _userId)).ReturnsAsync(detail);

        var result = await _controller.Create(dto) as CreatedAtActionResult;

        result.Should().NotBeNull();
        result!.Value.Should().Be(detail);
    }

    [Fact]
    public async Task Create_ReturnsBadRequest_WhenInvalidOperation()
    {
        _service.Setup(s => s.CreateAsync(It.IsAny<CreateTournamentDto>(), It.IsAny<Guid>()))
            .ThrowsAsync(new InvalidOperationException("End date must be after start date."));

        var result = await _controller.Create(MakeCreateDto());

        result.Should().BeOfType<BadRequestObjectResult>();
    }

    [Fact]
    public async Task Update_ReturnsOk_WhenSuccessful()
    {
        var id = Guid.NewGuid();
        var detail = MakeTournamentDetail(id);
        _service.Setup(s => s.UpdateAsync(id, It.IsAny<UpdateTournamentDto>(), _userId)).ReturnsAsync(detail);

        var result = await _controller.Update(id, new UpdateTournamentDto()) as OkObjectResult;

        result.Should().NotBeNull();
    }

    [Fact]
    public async Task Update_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.UpdateAsync(It.IsAny<Guid>(), It.IsAny<UpdateTournamentDto>(), It.IsAny<Guid>()))
            .ReturnsAsync((TournamentDetailDto?)null);

        var result = await _controller.Update(Guid.NewGuid(), new UpdateTournamentDto());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Update_ReturnsForbid_WhenUnauthorized()
    {
        _service.Setup(s => s.UpdateAsync(It.IsAny<Guid>(), It.IsAny<UpdateTournamentDto>(), It.IsAny<Guid>()))
            .ThrowsAsync(new UnauthorizedAccessException());

        var result = await _controller.Update(Guid.NewGuid(), new UpdateTournamentDto());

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
    public async Task Delete_ReturnsNotFound_WhenMissing()
    {
        _service.Setup(s => s.DeleteAsync(It.IsAny<Guid>(), It.IsAny<Guid>())).ReturnsAsync(false);

        var result = await _controller.Delete(Guid.NewGuid());

        result.Should().BeOfType<NotFoundResult>();
    }

    [Fact]
    public async Task Delete_ReturnsConflict_WhenOngoing()
    {
        _service.Setup(s => s.DeleteAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ThrowsAsync(new InvalidOperationException("Cannot delete ongoing tournament."));

        var result = await _controller.Delete(Guid.NewGuid());

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task AddParticipant_ReturnsNoContent_WhenSuccessful()
    {
        _service.Setup(s => s.AddParticipantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .Returns(Task.CompletedTask);

        var result = await _controller.AddParticipant(Guid.NewGuid(), Guid.NewGuid());

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task AddParticipant_ReturnsConflict_WhenAlreadyRegistered()
    {
        _service.Setup(s => s.AddParticipantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ThrowsAsync(new InvalidOperationException("Already registered."));

        var result = await _controller.AddParticipant(Guid.NewGuid(), Guid.NewGuid());

        result.Should().BeOfType<ConflictObjectResult>();
    }

    [Fact]
    public async Task RemoveParticipant_ReturnsNoContent_WhenSuccessful()
    {
        _service.Setup(s => s.RemoveParticipantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .Returns(Task.CompletedTask);

        var result = await _controller.RemoveParticipant(Guid.NewGuid(), Guid.NewGuid());

        result.Should().BeOfType<NoContentResult>();
    }

    [Fact]
    public async Task RemoveParticipant_ReturnsNotFound_WhenNotRegistered()
    {
        _service.Setup(s => s.RemoveParticipantAsync(It.IsAny<Guid>(), It.IsAny<Guid>()))
            .ThrowsAsync(new KeyNotFoundException("Not registered."));

        var result = await _controller.RemoveParticipant(Guid.NewGuid(), Guid.NewGuid());

        result.Should().BeOfType<NotFoundObjectResult>();
    }

    private static ClaimsPrincipal MakeUser(Guid userId) =>
        new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, userId.ToString()) }));

    private static TournamentDetailDto MakeTournamentDetail(Guid id) => new()
    {
        Id = id,
        Name = "Test Tournament",
        Description = "Desc",
        Status = TournamentStatus.Upcoming,
        Type = GameType.Team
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
