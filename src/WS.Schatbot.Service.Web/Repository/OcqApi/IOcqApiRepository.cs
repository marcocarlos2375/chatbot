using WS.Schatbot.Interface.DTO.Ticket;

namespace WS.Schatbot.Service.Web.Repository.OcqApi;

public interface IOcqApiRepository
{
    Task<string> CreateTicketAsync(TicketCreateRequestDto request, CancellationToken cancellationToken = default);
    Task UpdateTicketStatusAsync(string ocqTicketId, string status, CancellationToken cancellationToken = default);
}
