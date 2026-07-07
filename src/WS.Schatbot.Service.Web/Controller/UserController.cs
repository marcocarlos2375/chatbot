using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WS.Schatbot.Service.Web.Logic.User;

namespace WS.Schatbot.Service.Web.Controller;

[ApiController]
[Route("api/user")]
[Authorize]
public class UserController : ControllerBase
{
    private readonly IUserLogic _userLogic;
    private readonly ILogger<UserController> _logger;

    public UserController(IUserLogic userLogic, ILogger<UserController> logger)
    {
        _userLogic = userLogic;
        _logger = logger;
    }

    [HttpGet("me")]
    public IActionResult GetCurrentUser()
    {
        _logger.LogDebug("GET /api/user/me called by {User}", User.Identity?.Name);
        var userInfo = _userLogic.GetCurrentUser(User);
        return Ok(userInfo);
    }

    [HttpGet("employees")]
    public async Task<IActionResult> GetEmployees(CancellationToken cancellationToken)
    {
        _logger.LogDebug("GET /api/user/employees called by {User}", User.Identity?.Name);
        var employees = await _userLogic.GetEmployeesAsync(cancellationToken);
        return Ok(employees);
    }

    [HttpGet("admins")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAdmins(CancellationToken cancellationToken)
    {
        _logger.LogDebug("GET /api/user/admins called by {User}", User.Identity?.Name);
        var admins = await _userLogic.GetAllAdminsAsync(cancellationToken);
        return Ok(admins);
    }

    [HttpPost("{userName}/admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> SetAdmin(string userName, CancellationToken cancellationToken)
    {
        var grantedBy = User.Identity?.Name ?? string.Empty;
        _logger.LogInformation("Admin role requested for {UserName} by {GrantedBy}", userName, grantedBy);
        await _userLogic.SetAdminAsync(userName, grantedBy, cancellationToken);
        return Ok();
    }

    [HttpDelete("{userName}/admin")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> RevokeAdmin(string userName, CancellationToken cancellationToken)
    {
        var revokedBy = User.Identity?.Name ?? string.Empty;
        _logger.LogInformation("Admin role revocation requested for {UserName} by {RevokedBy}", userName, revokedBy);
        await _userLogic.RevokeAdminAsync(userName, revokedBy, cancellationToken);
        return NoContent();
    }
}
