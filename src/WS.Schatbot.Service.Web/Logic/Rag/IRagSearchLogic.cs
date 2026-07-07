using WS.Schatbot.Interface.DTO.Rag;

namespace WS.Schatbot.Service.Web.Logic.Rag;

public interface IRagSearchLogic
{
    Task<IReadOnlyList<RagSearchResultDto>> SearchAsync(string query, CancellationToken cancellationToken = default);
}
