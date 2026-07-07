using System.Security.Claims;
using WS.Schatbot.Interface.DTO.User;

namespace WS.Schatbot.Service.Web.Logic.User;

public interface IUserLogic
{
    UserInfoDto GetCurrentUser(ClaimsPrincipal principal);
    Task<IEnumerable<EmployeeDto>> GetEmployeesAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<UserRoleDto>> GetAllAdminsAsync(CancellationToken cancellationToken = default);
    Task SetAdminAsync(string userName, string grantedBy, CancellationToken cancellationToken = default);
    Task RevokeAdminAsync(string userName, string revokedBy, CancellationToken cancellationToken = default);
}
