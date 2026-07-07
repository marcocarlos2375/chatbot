using System.Net.Http.Json;
using WS.Schatbot.Interface.DTO.User;

namespace WS.Schatbot.Client.Web.Services;

public class UserStateService
{
    private readonly AuthorizedHttpClient _http;
    private readonly ILogger<UserStateService> _logger;
    private UserInfoDto? _userInfo;

    public UserStateService(AuthorizedHttpClient http, ILogger<UserStateService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public UserInfoDto? UserInfo => _userInfo;
    public bool IsAdmin => _userInfo?.IsAdmin ?? false;

    public void Reset() => _userInfo = null;

    public async Task EnsureLoadedAsync(CancellationToken cancellationToken = default)
    {
        if (_userInfo is not null) return;

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            cts.CancelAfter(TimeSpan.FromSeconds(5));
            _userInfo = await _http.Create().GetFromJsonAsync<UserInfoDto>("api/user/me", cts.Token);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to load user info");
            _userInfo = new UserInfoDto { UserName = "Unknown" };
        }
    }
}
