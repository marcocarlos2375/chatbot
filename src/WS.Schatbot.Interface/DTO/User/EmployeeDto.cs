namespace WS.Schatbot.Interface.DTO.User;

/// <summary>
/// One row in the employee directory. Aggregates the basic profile info plus
/// the admin flag derived from TUserRole.
/// </summary>
public class EmployeeDto
{
    public Guid ObjectId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Role { get; set; }
    public string? Department { get; set; }
    public bool IsAdmin { get; set; }
}
