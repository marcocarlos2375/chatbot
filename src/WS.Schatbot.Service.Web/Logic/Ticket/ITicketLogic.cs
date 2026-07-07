using WS.Schatbot.Interface.DTO.Common;
using WS.Schatbot.Interface.DTO.Ticket;

namespace WS.Schatbot.Service.Web.Logic.Ticket;

public interface ITicketLogic
{
    Task<IEnumerable<TicketDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PaginatedResultDto<TicketDto>> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IEnumerable<TicketDto>> GetByUserAsync(string userName, CancellationToken cancellationToken = default);
    Task<TicketDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<TicketDto> CreateAsync(TicketCreateRequestDto request, string userName, CancellationToken cancellationToken = default);
    Task<TicketDto> UpdateAsync(Guid objectId, TicketUpdateRequestDto request, string userName, bool isAdmin, CancellationToken cancellationToken = default);
    Task<TicketDto> UpdateStatusAsync(Guid objectId, string status, string userName, bool isAdmin, CancellationToken cancellationToken = default);
    Task<TicketDto> UpdateAssignmentAsync(Guid objectId, string? department, string? assigneeEmail, string userName, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid objectId, string userName, CancellationToken cancellationToken = default);
    Task<TicketClassificationDto> ClassifyAsync(string description, CancellationToken cancellationToken = default);
}
