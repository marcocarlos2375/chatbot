using Microsoft.EntityFrameworkCore;
using WS.Schatbot.Service.Web.DataAccess;
using WS.Schatbot.Service.Web.Model.User;

namespace WS.Schatbot.Service.Web.Repository.Database;

public class UserRoleRepository : IUserRoleRepository
{
    private readonly SchatbotDbContext _dbContext;
    private readonly ILogger<UserRoleRepository> _logger;

    public UserRoleRepository(SchatbotDbContext dbContext, ILogger<UserRoleRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<bool> IsAdminAsync(string userName, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TUserRole
            .AnyAsync(r => r.UserName == userName && r.Role == "Admin" && r.DeletedAt == null, cancellationToken);
    }

    public async Task<IEnumerable<UserRole>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.TUserRole
            .Where(r => r.DeletedAt == null)
            .OrderBy(r => r.UserName)
            .ToListAsync(cancellationToken);
    }

    public async Task<UserRole?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TUserRole
            .FirstOrDefaultAsync(r => r.UserName == userName && r.DeletedAt == null, cancellationToken);
    }

    public async Task<UserRole> CreateAsync(UserRole userRole, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Granting {Role} to {UserName}", userRole.Role, userRole.UserName);
        _dbContext.TUserRole.Add(userRole);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return userRole;
    }

    public async Task DeleteAsync(UserRole userRole, string deletedBy, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Revoking {Role} from {UserName}", userRole.Role, userRole.UserName);
        userRole.DeletedBy = deletedBy;
        userRole.DeletedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
