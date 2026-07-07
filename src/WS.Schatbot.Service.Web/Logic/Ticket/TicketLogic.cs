using System.Text.Json;
using AutoMapper;
using WS.Schatbot.Interface.DTO.Common;
using WS.Schatbot.Interface.DTO.Ticket;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Repository.OpenAI;

namespace WS.Schatbot.Service.Web.Logic.Ticket;

public class TicketLogic : ITicketLogic
{
    private readonly ITicketRepository _ticketRepository;
    private readonly IOpenAiRepository _openAiRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<TicketLogic> _logger;

    public TicketLogic(
        ITicketRepository ticketRepository,
        IOpenAiRepository openAiRepository,
        IMapper mapper,
        ILogger<TicketLogic> logger)
    {
        _ticketRepository = ticketRepository;
        _openAiRepository = openAiRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public async Task<IEnumerable<TicketDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var tickets = await _ticketRepository.GetAllAsync(cancellationToken);
        return _mapper.Map<IEnumerable<TicketDto>>(tickets);
    }

    public async Task<PaginatedResultDto<TicketDto>> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _ticketRepository.GetAllPagedAsync(page, pageSize, cancellationToken);
        return new PaginatedResultDto<TicketDto>
        {
            Items = _mapper.Map<IReadOnlyList<TicketDto>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<IEnumerable<TicketDto>> GetByUserAsync(string userName, CancellationToken cancellationToken = default)
    {
        var tickets = await _ticketRepository.GetByUserAsync(userName, cancellationToken);
        return _mapper.Map<IEnumerable<TicketDto>>(tickets);
    }

    public async Task<TicketDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketRepository.GetByObjectIdAsync(objectId, cancellationToken);
        return ticket is null ? null : _mapper.Map<TicketDto>(ticket);
    }

    public async Task<TicketDto> CreateAsync(TicketCreateRequestDto request, string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating ticket for user {UserName}: {Title}", userName, request.Title);

        var ticket = new Model.Ticket.Ticket
        {
            Title = request.Title,
            Description = request.Description,
            Category = request.Category,
            Priority = request.Priority,
            Status = "Open",
            AssignedDepartment = NormalizeOptional(request.AssignedDepartment),
            AssignedToEmail = NormalizeOptional(request.AssignedToEmail),
            FK_ChatSessionId = request.FK_ChatSessionId,
            CreatedBy = userName
        };

        var savedTicket = await _ticketRepository.CreateAsync(ticket, cancellationToken);
        _logger.LogInformation("Ticket {ObjectId} created in local DB", savedTicket.ObjectId);

        return _mapper.Map<TicketDto>(savedTicket);
    }

    public async Task<TicketDto> UpdateAssignmentAsync(Guid objectId, string? department, string? assigneeEmail, string userName, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketRepository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"Ticket {objectId} not found.");

        ticket.AssignedDepartment = NormalizeOptional(department);
        ticket.AssignedToEmail = NormalizeOptional(assigneeEmail);
        ticket.ModifiedBy = userName;
        var updated = await _ticketRepository.UpdateAsync(ticket, cancellationToken);

        _logger.LogInformation("Ticket {ObjectId} assignment updated to dept={Department}, user={Email} by {UserName}",
            objectId, ticket.AssignedDepartment, ticket.AssignedToEmail, userName);
        return _mapper.Map<TicketDto>(updated);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    public async Task<TicketDto> UpdateAsync(Guid objectId, TicketUpdateRequestDto request, string userName, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketRepository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"Ticket {objectId} not found.");

        if (!CanModify(ticket, userName, isAdmin))
            throw new UnauthorizedAccessException("Only the ticket creator or an admin may edit this ticket.");

        ticket.Title = request.Title.Trim();
        ticket.Description = request.Description;
        ticket.Category = request.Category.Trim();
        ticket.Priority = request.Priority.Trim();
        ticket.AssignedDepartment = NormalizeOptional(request.AssignedDepartment);
        ticket.ModifiedBy = userName;
        var updated = await _ticketRepository.UpdateAsync(ticket, cancellationToken);

        _logger.LogInformation("Ticket {ObjectId} updated by {UserName}", objectId, userName);
        return _mapper.Map<TicketDto>(updated);
    }

    public async Task<TicketDto> UpdateStatusAsync(Guid objectId, string status, string userName, bool isAdmin, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketRepository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"Ticket {objectId} not found.");

        if (!CanModify(ticket, userName, isAdmin))
            throw new UnauthorizedAccessException("Only the ticket creator or an admin may change this ticket's status.");

        ticket.Status = status;
        ticket.ModifiedBy = userName;
        var updated = await _ticketRepository.UpdateAsync(ticket, cancellationToken);

        _logger.LogInformation("Ticket {ObjectId} status updated to {Status} by {UserName}", objectId, status, userName);
        return _mapper.Map<TicketDto>(updated);
    }

    private static bool CanModify(Model.Ticket.Ticket ticket, string userName, bool isAdmin) =>
        isAdmin || string.Equals(ticket.CreatedBy, userName, StringComparison.OrdinalIgnoreCase);

    public async Task DeleteAsync(Guid objectId, string userName, CancellationToken cancellationToken = default)
    {
        var ticket = await _ticketRepository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"Ticket {objectId} not found.");
        await _ticketRepository.DeleteAsync(ticket, userName, cancellationToken);
        _logger.LogInformation("Ticket {ObjectId} soft-deleted by {UserName}", objectId, userName);
    }

    public async Task<TicketClassificationDto> ClassifyAsync(string description, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Classifying ticket description via GPT-4");
        var json = await _openAiRepository.ClassifyTicketAsync(description, cancellationToken);

        try
        {
            var parsed = JsonSerializer.Deserialize<JsonElement>(json);
            return new TicketClassificationDto
            {
                SuggestedCategory = parsed.GetProperty("category").GetString() ?? string.Empty,
                SuggestedPriority = parsed.GetProperty("priority").GetString() ?? string.Empty,
                Reasoning = parsed.GetProperty("reasoning").GetString() ?? string.Empty
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to parse classification response: {Json}", json);
            return new TicketClassificationDto { Reasoning = json };
        }
    }
}
