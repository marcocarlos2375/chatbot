using WS.Schatbot.Service.Web.Model.Ticket;

namespace WS.Schatbot.Service.Web.Repository.Database;

public interface ITicketRepository
{
    Task<Ticket?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<IEnumerable<Ticket>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Ticket> Items, int TotalCount)> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<IEnumerable<Ticket>> GetByUserAsync(string userName, CancellationToken cancellationToken = default);
    Task<Ticket> CreateAsync(Ticket ticket, CancellationToken cancellationToken = default);
    Task<Ticket> UpdateAsync(Ticket ticket, CancellationToken cancellationToken = default);
    Task DeleteAsync(Ticket ticket, string deletedBy, CancellationToken cancellationToken = default);
}
