using WS.Schatbot.Client.Web.Areas.Ticket.Model;
using WS.Schatbot.Client.Web.Areas.Ticket.Repository;
using WS.Schatbot.Interface.DTO.Ticket;

namespace WS.Schatbot.Client.Web.Areas.Ticket.Logic;

public class TicketPageLogic
{
    private readonly ITicketRepository _ticketRepository;
    private readonly ILogger<TicketPageLogic> _logger;

    public List<TicketViewModel> Tickets { get; } = new();
    public bool IsLoading { get; private set; }
    public event Action? StateChanged;

    public TicketPageLogic(ITicketRepository ticketRepository, ILogger<TicketPageLogic> logger)
    {
        _ticketRepository = ticketRepository;
        _logger = logger;
    }

    public async Task LoadTicketsAsync(CancellationToken cancellationToken = default)
    {
        IsLoading = true;
        StateChanged?.Invoke();

        try
        {
            var dtos = await _ticketRepository.GetAllAsync(cancellationToken);
            Tickets.Clear();
            Tickets.AddRange(dtos.Select(MapToViewModel));
        }
        finally
        {
            IsLoading = false;
            StateChanged?.Invoke();
        }
    }

    public async Task CreateTicketAsync(TicketCreateRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating ticket: {Title}", request.Title);
        var dto = await _ticketRepository.CreateAsync(request, cancellationToken);
        Tickets.Insert(0, MapToViewModel(dto));
        StateChanged?.Invoke();
    }

    public async Task UpdateAsync(Guid objectId, TicketUpdateRequestDto request, CancellationToken cancellationToken = default)
    {
        var dto = await _ticketRepository.UpdateAsync(objectId, request, cancellationToken);
        var vm = Tickets.FirstOrDefault(t => t.ObjectId == objectId);
        if (vm is not null)
        {
            vm.Title = dto.Title;
            vm.Description = dto.Description;
            vm.Category = dto.Category;
            vm.Priority = dto.Priority;
            vm.AssignedDepartment = dto.AssignedDepartment;
            StateChanged?.Invoke();
        }
    }

    public async Task UpdateStatusAsync(Guid objectId, string status, CancellationToken cancellationToken = default)
    {
        var dto = await _ticketRepository.UpdateStatusAsync(objectId, status, cancellationToken);
        var vm = Tickets.FirstOrDefault(t => t.ObjectId == objectId);
        if (vm is not null)
        {
            vm.Status = dto.Status;
            StateChanged?.Invoke();
        }
    }

    public async Task DeleteAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        await _ticketRepository.DeleteAsync(objectId, cancellationToken);
        Tickets.RemoveAll(t => t.ObjectId == objectId);
        StateChanged?.Invoke();
    }

    public async Task UpdateAssignmentAsync(Guid objectId, string? department, string? assigneeEmail, CancellationToken cancellationToken = default)
    {
        var dto = await _ticketRepository.UpdateAssignmentAsync(objectId, department, assigneeEmail, cancellationToken);
        var vm = Tickets.FirstOrDefault(t => t.ObjectId == objectId);
        if (vm is not null)
        {
            vm.AssignedDepartment = dto.AssignedDepartment;
            vm.AssignedToEmail = dto.AssignedToEmail;
            StateChanged?.Invoke();
        }
    }

    private static TicketViewModel MapToViewModel(TicketDto dto) => new()
    {
        ObjectId = dto.ObjectId,
        Title = dto.Title,
        Description = dto.Description,
        Category = dto.Category,
        Priority = dto.Priority,
        Status = dto.Status,
        AssignedDepartment = dto.AssignedDepartment,
        AssignedToEmail = dto.AssignedToEmail,
        OcqTicketId = dto.OcqTicketId,
        CreatedBy = dto.CreatedBy,
        CreatedAt = dto.CreatedAt
    };
}
