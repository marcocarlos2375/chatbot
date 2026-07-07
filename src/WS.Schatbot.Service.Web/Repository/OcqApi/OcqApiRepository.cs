using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WS.Schatbot.Interface.DTO.Ticket;
using WS.Schatbot.Service.Web.Config;

namespace WS.Schatbot.Service.Web.Repository.OcqApi;

public class OcqApiRepository : IOcqApiRepository
{
    private readonly HttpClient _httpClient;
    private readonly OcqApiSettings _settings;
    private readonly ILogger<OcqApiRepository> _logger;

    public OcqApiRepository(HttpClient httpClient, IOptions<OcqApiSettings> options, ILogger<OcqApiRepository> logger)
    {
        _httpClient = httpClient;
        _settings = options.Value;
        _logger = logger;
    }

    public async Task<string> CreateTicketAsync(TicketCreateRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating ticket in OCQ system: {Title}", request.Title);

        var json = JsonSerializer.Serialize(request);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync("tickets", content, cancellationToken);
        response.EnsureSuccessStatusCode();

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var result = JsonSerializer.Deserialize<JsonElement>(body);

        _logger.LogInformation("OCQ ticket created successfully");
        return result.GetProperty("id").GetString() ?? string.Empty;
    }

    public async Task UpdateTicketStatusAsync(string ocqTicketId, string status, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating OCQ ticket {OcqTicketId} to status {Status}", ocqTicketId, status);

        var payload = JsonSerializer.Serialize(new { status });
        var content = new StringContent(payload, Encoding.UTF8, "application/json");
        var response = await _httpClient.PatchAsync($"tickets/{ocqTicketId}", content, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
