using AutoMapper;
using Microsoft.Extensions.Logging;
using Moq;
using WS.Schatbot.Interface.DTO.Ticket;
using WS.Schatbot.Service.Web.Logic.Ticket;
using WS.Schatbot.Service.Web.Mapper;
using WS.Schatbot.Service.Web.Model.Ticket;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Repository.OpenAI;

namespace WS.Schatbot.Service.Web.Tests;

public class TicketLogicTests
{
    private readonly Mock<ITicketRepository> _ticketRepo = new();
    private readonly Mock<IOpenAiRepository> _openAiRepo = new();
    private readonly Mock<ILogger<TicketLogic>> _logger = new();
    private readonly IMapper _mapper;
    private readonly TicketLogic _sut;

    public TicketLogicTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();
        _sut = new TicketLogic(_ticketRepo.Object, _openAiRepo.Object, _mapper, _logger.Object);
    }

    [Fact]
    public async Task CreateAsync_SavesTicketToDb_ReturnsDto()
    {
        var request = new TicketCreateRequestDto
        {
            Title = "VPN not working",
            Description = "Cannot connect to VPN",
            Category = "Network",
            Priority = "High"
        };

        var savedTicket = new Ticket
        {
            Id = 1,
            ObjectId = Guid.NewGuid(),
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            Priority = request.Priority,
            Status = "Open",
            CreatedBy = "testuser"
        };

        _ticketRepo
            .Setup(r => r.CreateAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(savedTicket);

        var result = await _sut.CreateAsync(request, "testuser");

        Assert.NotNull(result);
        Assert.Equal("VPN not working", result.Title);
        Assert.Equal("Open", result.Status);
        _ticketRepo.Verify(r => r.CreateAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UpdateStatusAsync_UpdatesStatusAndReturnsDto()
    {
        var objectId = Guid.NewGuid();
        var ticket = new Ticket
        {
            Id = 1,
            ObjectId = objectId,
            Title = "Test",
            Description = "Desc",
            Category = "Hardware",
            Priority = "Low",
            Status = "Open",
            CreatedBy = "user1"
        };

        _ticketRepo.Setup(r => r.GetByObjectIdAsync(objectId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(ticket);
        _ticketRepo.Setup(r => r.UpdateAsync(It.IsAny<Ticket>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Ticket t, CancellationToken _) => t);

        var result = await _sut.UpdateStatusAsync(objectId, "Closed", "admin", isAdmin: true);

        Assert.Equal("Closed", result.Status);
    }

    [Fact]
    public async Task UpdateStatusAsync_ThrowsWhenTicketNotFound()
    {
        _ticketRepo.Setup(r => r.GetByObjectIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Ticket?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _sut.UpdateStatusAsync(Guid.NewGuid(), "Closed", "admin", isAdmin: true));
    }

    [Fact]
    public async Task GetAllAsync_ReturnsMappedDtos()
    {
        var tickets = new List<Ticket>
        {
            new() { Id = 1, ObjectId = Guid.NewGuid(), Title = "T1", Description = "D1", Category = "C1", Priority = "High", Status = "Open", CreatedBy = "u1" },
            new() { Id = 2, ObjectId = Guid.NewGuid(), Title = "T2", Description = "D2", Category = "C2", Priority = "Low",  Status = "Closed", CreatedBy = "u2" }
        };

        _ticketRepo.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(tickets);

        var result = (await _sut.GetAllAsync()).ToList();

        Assert.Equal(2, result.Count);
        Assert.Equal("T1", result[0].Title);
        Assert.Equal("T2", result[1].Title);
    }

    [Fact]
    public async Task ClassifyAsync_ReturnsParsedClassification()
    {
        var json = """{"category":"Network","priority":"High","reasoning":"VPN issue"}""";
        _openAiRepo.Setup(r => r.ClassifyTicketAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(json);

        var result = await _sut.ClassifyAsync("Cannot connect to VPN");

        Assert.Equal("Network", result.SuggestedCategory);
        Assert.Equal("High", result.SuggestedPriority);
        Assert.Equal("VPN issue", result.Reasoning);
    }
}
