using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using OpenAI.Chat;
using WS.Schatbot.Interface.DTO.Rag;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Hubs;
using WS.Schatbot.Service.Web.Logic.Chat;
using WS.Schatbot.Service.Web.Logic.Chat.Tools;
using WS.Schatbot.Service.Web.Logic.Rag;
using WS.Schatbot.Service.Web.Mapper;
using WS.Schatbot.Service.Web.Model.User;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Repository.OpenAI;
using WS.Schatbot.Service.Web.Services;
using ChatMessage = WS.Schatbot.Service.Web.Model.Chat.ChatMessage;
using ChatSession = WS.Schatbot.Service.Web.Model.Chat.ChatSession;

namespace WS.Schatbot.Service.Web.Tests;

public class ChatLogicTests
{
    private readonly Mock<IChatRepository> _chatRepo = new();
    private readonly Mock<IOpenAiRepository> _openAiRepo = new();
    private readonly Mock<IKnowledgeBaseRepository> _kbRepo = new();
    private readonly Mock<ISystemPromptRepository> _promptRepo = new();
    private readonly Mock<IUserRepository> _userRepo = new();
    private readonly Mock<IUserRoleRepository> _userRoleRepo = new();
    private readonly Mock<IRagSearchLogic> _ragSearchLogic = new();
    private readonly Mock<IChatToolRegistry> _toolRegistry = new();
    private readonly Mock<IHubContext<ChatHub>> _hubContext = new();
    private readonly Mock<IHubClients> _hubClients = new();
    private readonly Mock<IClientProxy> _clientProxy = new();
    private readonly Mock<ILogger<ChatLogic>> _logger = new();
    private readonly IMapper _mapper;
    private readonly ChatLogic _sut;

    public ChatLogicTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();

        var options = Options.Create(new OpenAiSettings
        {
            SystemPromptDefault = "You are an IT assistant.",
            Model = "gpt-4o",
            MaxTokens = 2000,
            Temperature = 0.7
        });

        _hubContext.Setup(h => h.Clients).Returns(_hubClients.Object);
        _hubClients.Setup(c => c.Group(It.IsAny<string>())).Returns(_clientProxy.Object);
        _clientProxy.Setup(c => c.SendCoreAsync(It.IsAny<string>(), It.IsAny<object[]>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        _ragSearchLogic.Setup(r => r.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<RagSearchResultDto>());

        _toolRegistry.Setup(r => r.BuildOpenAiTools()).Returns(Array.Empty<ChatTool>());

        _sut = new ChatLogic(
            _chatRepo.Object,
            _openAiRepo.Object,
            _kbRepo.Object,
            _promptRepo.Object,
            _userRepo.Object,
            _userRoleRepo.Object,
            _ragSearchLogic.Object,
            _toolRegistry.Object,
            _hubContext.Object,
            new StreamCancellationService(),
            _mapper,
            options,
            _logger.Object);
    }

    [Fact]
    public async Task GetOrCreateSessionAsync_ReturnsExistingSession_WhenIdProvided()
    {
        var sessionId = Guid.NewGuid();
        var existingSession = new ChatSession
        {
            Id = 1,
            ObjectId = sessionId,
            Title = "Existing session",
            CreatedBy = "user1"
        };

        _chatRepo.Setup(r => r.GetSessionByObjectIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingSession);

        var result = await _sut.GetOrCreateSessionAsync(sessionId, "user1");

        Assert.Equal(sessionId, result.ObjectId);
        _chatRepo.Verify(r => r.CreateSessionAsync(It.IsAny<ChatSession>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task GetOrCreateSessionAsync_CreatesNewSession_WhenNoIdProvided()
    {
        var newSession = new ChatSession
        {
            Id = 1,
            ObjectId = Guid.NewGuid(),
            Title = "Session 2024-01-01 10:00",
            CreatedBy = "user1"
        };

        _chatRepo.Setup(r => r.CreateSessionAsync(It.IsAny<ChatSession>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(newSession);

        var result = await _sut.GetOrCreateSessionAsync(null, "user1");

        Assert.NotNull(result);
        _chatRepo.Verify(r => r.CreateSessionAsync(It.IsAny<ChatSession>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessMessageAsync_UsesActiveSystemPrompt_WhenAvailable()
    {
        var sessionId = Guid.NewGuid();
        var session = new ChatSession
        {
            Id = 1,
            ObjectId = sessionId,
            Title = "Test",
            CreatedBy = "user1",
            Messages = new List<ChatMessage>()
        };

        var activePrompt = new SystemPrompt
        {
            Id = 1,
            ObjectId = Guid.NewGuid(),
            Name = "Custom Prompt",
            Content = "Custom IT support assistant prompt.",
            IsActive = true,
            CreatedBy = "admin"
        };

        _chatRepo.Setup(r => r.GetSessionByObjectIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        _chatRepo.Setup(r => r.AddMessageAsync(It.IsAny<ChatMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ChatMessage m, CancellationToken _) => m);
        _kbRepo.Setup(r => r.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Empty<Model.KnowledgeBase.KnowledgeArticle>());
        _promptRepo.Setup(r => r.GetActiveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(activePrompt);

        _openAiRepo.Setup(r => r.StreamChatCompletionAsync(
                It.IsAny<IEnumerable<ChatTurnMessage>>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<ChatTool>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(TextStream("Hello user"));

        await _sut.ProcessMessageAsync(sessionId, "My PC won't start", "user1");

        _promptRepo.Verify(r => r.GetActiveAsync(It.IsAny<CancellationToken>()), Times.Once);
        _openAiRepo.Verify(r => r.StreamChatCompletionAsync(
            It.IsAny<IEnumerable<ChatTurnMessage>>(),
            It.Is<string>(s => s.Contains("Custom IT support")),
            It.IsAny<IReadOnlyList<ChatTool>?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessMessageAsync_FallsBackToConfigPrompt_WhenNoActivePrompt()
    {
        var sessionId = Guid.NewGuid();
        var session = new ChatSession
        {
            Id = 1,
            ObjectId = sessionId,
            Title = "Test",
            CreatedBy = "user1",
            Messages = new List<ChatMessage>()
        };

        _chatRepo.Setup(r => r.GetSessionByObjectIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        _chatRepo.Setup(r => r.AddMessageAsync(It.IsAny<ChatMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ChatMessage m, CancellationToken _) => m);
        _kbRepo.Setup(r => r.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Empty<Model.KnowledgeBase.KnowledgeArticle>());
        _promptRepo.Setup(r => r.GetActiveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((SystemPrompt?)null);

        _openAiRepo.Setup(r => r.StreamChatCompletionAsync(
                It.IsAny<IEnumerable<ChatTurnMessage>>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<ChatTool>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(TextStream("OK"));

        await _sut.ProcessMessageAsync(sessionId, "Help", "user1");

        _openAiRepo.Verify(r => r.StreamChatCompletionAsync(
            It.IsAny<IEnumerable<ChatTurnMessage>>(),
            It.Is<string>(s => s.Contains("You are an IT assistant")),
            It.IsAny<IReadOnlyList<ChatTool>?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ProcessMessageAsync_ThrowsWhenSessionNotFound()
    {
        _chatRepo.Setup(r => r.GetSessionByObjectIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ChatSession?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _sut.ProcessMessageAsync(Guid.NewGuid(), "Hello", "user1"));
    }

    [Fact]
    public async Task ProcessMessageAsync_IncludesRagContext_WhenResultsFound()
    {
        var sessionId = Guid.NewGuid();
        var session = new ChatSession
        {
            Id = 1,
            ObjectId = sessionId,
            Title = "Test",
            CreatedBy = "user1",
            Messages = new List<ChatMessage>()
        };

        _chatRepo.Setup(r => r.GetSessionByObjectIdAsync(sessionId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(session);
        _chatRepo.Setup(r => r.AddMessageAsync(It.IsAny<ChatMessage>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((ChatMessage m, CancellationToken _) => m);
        _kbRepo.Setup(r => r.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Enumerable.Empty<Model.KnowledgeBase.KnowledgeArticle>());
        _promptRepo.Setup(r => r.GetActiveAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync((SystemPrompt?)null);
        _ragSearchLogic.Setup(r => r.SearchAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RagSearchResultDto>
            {
                new() { ChunkObjectId = Guid.NewGuid(), Content = "VPN setup: go to settings", SourceFileName = "vpn-guide.pdf", Score = 0.9f }
            });

        _openAiRepo.Setup(r => r.StreamChatCompletionAsync(
                It.IsAny<IEnumerable<ChatTurnMessage>>(),
                It.IsAny<string>(),
                It.IsAny<IReadOnlyList<ChatTool>?>(),
                It.IsAny<CancellationToken>()))
            .Returns(TextStream("OK"));

        await _sut.ProcessMessageAsync(sessionId, "How to setup VPN?", "user1");

        _openAiRepo.Verify(r => r.StreamChatCompletionAsync(
            It.IsAny<IEnumerable<ChatTurnMessage>>(),
            It.Is<string>(s => s.Contains("Relevant document excerpts") && s.Contains("vpn-guide.pdf")),
            It.IsAny<IReadOnlyList<ChatTool>?>(),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    /// <summary>
    /// Helper: emits a single TextDelta event for the whole string, then a Finished event with
    /// FinishReason.Stop, matching the contract ChatLogic expects from the repository.
    /// </summary>
    private static async IAsyncEnumerable<ChatStreamEvent> TextStream(string text)
    {
        yield return new ChatStreamEvent { Kind = ChatStreamEventKind.TextDelta, Text = text };
        yield return new ChatStreamEvent { Kind = ChatStreamEventKind.Finished, FinishReason = ChatFinishReason.Stop };
        await Task.CompletedTask;
    }
}
