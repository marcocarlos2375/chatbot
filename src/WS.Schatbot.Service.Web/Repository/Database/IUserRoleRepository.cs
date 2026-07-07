using WS.Schatbot.Service.Web.Model.User;

namespace WS.Schatbot.Service.Web.Repository.Database;

public interface IUserRoleRepository
{
    Task<bool> IsAdminAsync(string userName, CancellationToken cancellationToken = default);
    Task<IEnumerable<UserRole>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<UserRole?> GetByUserNameAsync(string userName, CancellationToken cancellationToken = default);
    Task<UserRole> CreateAsync(UserRole userRole, CancellationToken cancellationToken = default);
    Task DeleteAsync(UserRole userRole, string deletedBy, CancellationToken cancellationToken = default);
}
