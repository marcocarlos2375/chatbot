using System.Net.Http.Json;
using WS.Schatbot.Client.Web.Services;
using WS.Schatbot.Interface.DTO.Ticket;

namespace WS.Schatbot.Client.Web.Areas.Ticket.Repository;

public class TicketRepository : ITicketRepository
{
    private readonly AuthorizedHttpClient _http;
    private readonly ILogger<TicketRepository> _logger;

    public TicketRepository(AuthorizedHttpClient http, ILogger<TicketRepository> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IEnumerable<TicketDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var result = await _http.Create().GetFromJsonAsync<IEnumerable<TicketDto>>("api/ticket", cancellationToken);
        return result ?? Enumerable.Empty<TicketDto>();
    }

    public async Task<TicketDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().GetAsync($"api/ticket/{objectId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<TicketDto>(cancellationToken: cancellationToken);
    }

    public async Task<TicketDto> CreateAsync(TicketCreateRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating ticket: {Title}", request.Title);
        var response = await _http.Create().PostAsJsonAsync("api/ticket", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TicketDto>(cancellationToken: cancellationToken))!;
    }

    public async Task<TicketDto> UpdateAsync(Guid objectId, TicketUpdateRequestDto request, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PutAsJsonAsync($"api/ticket/{objectId}", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TicketDto>(cancellationToken: cancellationToken))!;
    }

    public async Task<TicketDto> UpdateStatusAsync(Guid objectId, string status, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PatchAsJsonAsync($"api/ticket/{objectId}/status", new TicketUpdateStatusRequestDto { Status = status }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TicketDto>(cancellationToken: cancellationToken))!;
    }

    public async Task<TicketDto> UpdateAssignmentAsync(Guid objectId, string? department, string? assigneeEmail, CancellationToken cancellationToken = default)
    {
        var body = new TicketUpdateAssignmentRequestDto { AssignedDepartment = department, AssignedToEmail = assigneeEmail };
        var response = await _http.Create().PatchAsJsonAsync($"api/ticket/{objectId}/assignment", body, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TicketDto>(cancellationToken: cancellationToken))!;
    }

    public async Task DeleteAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().DeleteAsync($"api/ticket/{objectId}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
