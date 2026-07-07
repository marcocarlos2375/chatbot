using WS.Schatbot.Interface.DTO.Ticket;

namespace WS.Schatbot.Client.Web.Areas.Ticket.Repository;

public interface ITicketRepository
{
    Task<IEnumerable<TicketDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<TicketDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<TicketDto> CreateAsync(TicketCreateRequestDto request, CancellationToken cancellationToken = default);
    Task<TicketDto> UpdateAsync(Guid objectId, TicketUpdateRequestDto request, CancellationToken cancellationToken = default);
    Task<TicketDto> UpdateStatusAsync(Guid objectId, string status, CancellationToken cancellationToken = default);
    Task<TicketDto> UpdateAssignmentAsync(Guid objectId, string? department, string? assigneeEmail, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid objectId, CancellationToken cancellationToken = default);
}
