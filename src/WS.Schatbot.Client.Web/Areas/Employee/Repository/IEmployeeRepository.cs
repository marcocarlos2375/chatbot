using WS.Schatbot.Interface.DTO.User;

namespace WS.Schatbot.Client.Web.Areas.Employee.Repository;

public interface IEmployeeRepository
{
    Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default);
}
