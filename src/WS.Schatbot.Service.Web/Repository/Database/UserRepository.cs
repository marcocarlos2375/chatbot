using Microsoft.EntityFrameworkCore;
using WS.Schatbot.Service.Web.DataAccess;
using WS.Schatbot.Service.Web.Model.User;

namespace WS.Schatbot.Service.Web.Repository.Database;

public class UserRepository : IUserRepository
{
    private readonly SchatbotDbContext _dbContext;
    private readonly ILogger<UserRepository> _logger;

    public UserRepository(SchatbotDbContext dbContext, ILogger<UserRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<User?> GetByEmailAsync(string email, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TUser
            .FirstOrDefaultAsync(u => u.Email == email && u.DeletedAt == null, cancellationToken);
    }

    public async Task<User?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TUser
            .FirstOrDefaultAsync(u => u.ObjectId == objectId && u.DeletedAt == null, cancellationToken);
    }

    public async Task<User> CreateAsync(User user, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating user {Email}", user.Email);
        _dbContext.TUser.Add(user);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task<User> UpdateAsync(User user, CancellationToken cancellationToken = default)
    {
        user.ModifiedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
        return user;
    }

    public async Task<bool> EmailExistsAsync(string email, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TUser
            .AnyAsync(u => u.Email == email && u.DeletedAt == null, cancellationToken);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.TUser
            .Where(u => u.DeletedAt == null)
            .OrderBy(u => u.Name)
            .ToListAsync(cancellationToken);
    }
}
