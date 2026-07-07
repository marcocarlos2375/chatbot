using System.Security.Claims;
using AutoMapper;
using WS.Schatbot.Interface.DTO.User;
using WS.Schatbot.Service.Web.Model.User;
using WS.Schatbot.Service.Web.Repository.Database;

namespace WS.Schatbot.Service.Web.Logic.User;

public class UserLogic : IUserLogic
{
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly IUserRepository _userRepository;
    private readonly IMapper _mapper;
    private readonly ILogger<UserLogic> _logger;

    public UserLogic(
        IUserRoleRepository userRoleRepository,
        IUserRepository userRepository,
        IMapper mapper,
        ILogger<UserLogic> logger)
    {
        _userRoleRepository = userRoleRepository;
        _userRepository = userRepository;
        _mapper = mapper;
        _logger = logger;
    }

    public UserInfoDto GetCurrentUser(ClaimsPrincipal principal)
    {
        var email = principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty;
        var name = principal.FindFirstValue(ClaimTypes.Name) ?? email;
        _logger.LogDebug("Resolving user info for {Email}", email);

        return new UserInfoDto
        {
            UserName = email,
            Name = name,
            Email = email,
            IsAdmin = principal.IsInRole("Admin")
        };
    }

    public async Task<IEnumerable<EmployeeDto>> GetEmployeesAsync(CancellationToken cancellationToken = default)
    {
        var users = await _userRepository.GetAllAsync(cancellationToken);
        var adminRoles = await _userRoleRepository.GetAllAsync(cancellationToken);
        var adminEmails = adminRoles
            .Where(r => string.Equals(r.Role, "Admin", StringComparison.OrdinalIgnoreCase))
            .Select(r => r.UserName)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return users.Select(u => new EmployeeDto
        {
            ObjectId = u.ObjectId,
            Name = u.Name,
            Email = u.Email,
            Role = u.Role,
            Department = u.Department,
            IsAdmin = adminEmails.Contains(u.Email)
        }).ToList();
    }

    public async Task<IEnumerable<UserRoleDto>> GetAllAdminsAsync(CancellationToken cancellationToken = default)
    {
        var roles = await _userRoleRepository.GetAllAsync(cancellationToken);
        return _mapper.Map<IEnumerable<UserRoleDto>>(roles);
    }

    public async Task SetAdminAsync(string userName, string grantedBy, CancellationToken cancellationToken = default)
    {
        var existing = await _userRoleRepository.GetByUserNameAsync(userName, cancellationToken);
        if (existing is not null)
        {
            _logger.LogInformation("User {UserName} already has Admin role", userName);
            return;
        }

        var userRole = new UserRole
        {
            UserName = userName,
            Role = "Admin",
            CreatedBy = grantedBy
        };
        await _userRoleRepository.CreateAsync(userRole, cancellationToken);
        _logger.LogInformation("Admin role granted to {UserName} by {GrantedBy}", userName, grantedBy);
    }

    public async Task RevokeAdminAsync(string userName, string revokedBy, CancellationToken cancellationToken = default)
    {
        var existing = await _userRoleRepository.GetByUserNameAsync(userName, cancellationToken);
        if (existing is null)
        {
            _logger.LogWarning("Cannot revoke admin from {UserName}: role not found", userName);
            return;
        }

        await _userRoleRepository.DeleteAsync(existing, revokedBy, cancellationToken);
        _logger.LogInformation("Admin role revoked from {UserName} by {RevokedBy}", userName, revokedBy);
    }
}
