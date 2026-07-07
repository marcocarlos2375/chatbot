using System.Net.Http.Json;
using WS.Schatbot.Client.Web.Services;
using WS.Schatbot.Interface.DTO.User;

namespace WS.Schatbot.Client.Web.Areas.Employee.Repository;

public class EmployeeRepository : IEmployeeRepository
{
    private readonly AuthorizedHttpClient _http;

    public EmployeeRepository(AuthorizedHttpClient http)
    {
        _http = http;
    }

    public async Task<IReadOnlyList<EmployeeDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var result = await _http.Create().GetFromJsonAsync<List<EmployeeDto>>("api/user/employees", cancellationToken);
        return result ?? new List<EmployeeDto>();
    }
}
