using Microsoft.EntityFrameworkCore;
using WS.Schatbot.Service.Web.DataAccess;
using WS.Schatbot.Service.Web.Model.Ticket;

namespace WS.Schatbot.Service.Web.Repository.Database;

public class TicketRepository : ITicketRepository
{
    private readonly SchatbotDbContext _dbContext;
    private readonly ILogger<TicketRepository> _logger;

    public TicketRepository(SchatbotDbContext dbContext, ILogger<TicketRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<Ticket?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Loading ticket with ObjectId {ObjectId}", objectId);
        return await _dbContext.TTicket
            .FirstOrDefaultAsync(t => t.ObjectId == objectId && t.DeletedAt == null, cancellationToken);
    }

    public async Task<IEnumerable<Ticket>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Loading all tickets");
        return await _dbContext.TTicket
            .Where(t => t.DeletedAt == null)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<Ticket> Items, int TotalCount)> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.TTicket.Where(t => t.DeletedAt == null).OrderByDescending(t => t.CreatedAt);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public async Task<IEnumerable<Ticket>> GetByUserAsync(string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Loading tickets for user {UserName}", userName);
        return await _dbContext.TTicket
            .Where(t => t.CreatedBy == userName && t.DeletedAt == null)
            .OrderByDescending(t => t.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Ticket> CreateAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating ticket with title '{Title}' for user {UserName}", ticket.Title, ticket.CreatedBy);
        _dbContext.TTicket.Add(ticket);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ticket;
    }

    public async Task<Ticket> UpdateAsync(Ticket ticket, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating ticket {ObjectId}", ticket.ObjectId);
        ticket.ModifiedAt = DateTime.UtcNow;
        _dbContext.TTicket.Update(ticket);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return ticket;
    }

    public async Task DeleteAsync(Ticket ticket, string deletedBy, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Soft-deleting ticket {ObjectId}", ticket.ObjectId);
        ticket.DeletedBy = deletedBy;
        ticket.DeletedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
