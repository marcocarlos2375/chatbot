using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.JSInterop;
using WS.Schatbot.Interface.DTO.Auth;
using WS.Schatbot.Interface.DTO.User;

namespace WS.Schatbot.Client.Web.Services;

public class AuthService : AuthenticationStateProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private string? _jwt;
    private UserInfoDto? _userInfo;

    public AuthService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public bool IsAuthenticated => _jwt is not null;
    public bool IsEmailVerified => _userInfo?.IsEmailVerified ?? false;
    public bool IsAdmin => _userInfo?.IsAdmin ?? false;
    public UserInfoDto? UserInfo => _userInfo;
    public string? GetToken() => _jwt;

    /// <summary>Two-letter UI language code. Shared via AuthService so layers that
    /// can't depend on LanguageService (e.g. AuthorizedHttpClient — would cycle)
    /// still know which Accept-Language to send.</summary>
    public string CurrentLanguage { get; private set; } = "de";
    public void SetLanguage(string language) => CurrentLanguage = language;

    public async Task SetTokenAsync(AuthResponseDto dto, IJSRuntime js)
    {
        _jwt = dto.Token;
        _userInfo = new UserInfoDto
        {
            UserName = dto.Email,
            Name = dto.Name,
            Email = dto.Email,
            IsEmailVerified = dto.IsEmailVerified,
            IsAdmin = dto.IsAdmin
        };
        await js.InvokeVoidAsync("authStorage.set", dto.Token);
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task TryRestoreFromLocalStorageAsync(IJSRuntime js)
    {
        if (_jwt is not null) return;

        string token;
        JwtSecurityToken jwtToken;
        try
        {
            var stored = await js.InvokeAsync<string?>("authStorage.get");
            if (string.IsNullOrEmpty(stored)) return;

            jwtToken = new JwtSecurityTokenHandler().ReadJwtToken(stored);
            if (jwtToken.ValidTo < DateTime.UtcNow) return;

            token = stored;
        }
        catch
        {
            // Token unreadable — stay logged out
            return;
        }

        _jwt = token;
        _userInfo = new UserInfoDto
        {
            UserName = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value ?? string.Empty,
            Name = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Name)?.Value ?? string.Empty,
            Email = jwtToken.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Email)?.Value ?? string.Empty,
            IsEmailVerified = false
        };

        // The JWT carries only identity claims (Sub/Email/Name). Verification status and admin
        // role are mutable in the DB after the token is issued, so fetch the authoritative state.
        await RefreshProfileFromServerAsync();

        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    private async Task RefreshProfileFromServerAsync()
    {
        if (_jwt is null || _userInfo is null) return;

        try
        {
            var client = _httpClientFactory.CreateClient("SchatbotApi");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _jwt);
            var response = await client.GetAsync("api/auth/profile");

            if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                // Token rejected by the server — treat as logged out.
                _jwt = null;
                _userInfo = null;
                return;
            }

            if (!response.IsSuccessStatusCode) return;

            var profile = await response.Content.ReadFromJsonAsync<ProfileDto>();
            if (profile is null) return;

            _userInfo.Name = profile.Name;
            _userInfo.Email = profile.Email;
            _userInfo.UserName = profile.Email;
            _userInfo.IsEmailVerified = profile.IsEmailVerified;
            _userInfo.IsAdmin = profile.IsAdmin;
        }
        catch
        {
            // Network/transient failure — keep the JWT and fall back to the JWT-claim placeholder
            // state. The user can refresh once connectivity returns.
        }
    }

    // Called from places where JS interop is unavailable.
    // localStorage is cleaned on next full page load or explicit logout.
    public void ClearInMemoryState()
    {
        _jwt = null;
        _userInfo = null;
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public async Task LogoutAsync(IJSRuntime js)
    {
        _jwt = null;
        _userInfo = null;
        await js.InvokeVoidAsync("authStorage.remove");
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public void MarkEmailVerified()
    {
        if (_userInfo is null) return;
        _userInfo.IsEmailVerified = true;
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public void UpdateName(string name)
    {
        if (_userInfo is null) return;
        _userInfo.Name = name;
        NotifyAuthenticationStateChanged(GetAuthenticationStateAsync());
    }

    public override Task<AuthenticationState> GetAuthenticationStateAsync()
    {
        if (_jwt is null)
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));

        var handler = new JwtSecurityTokenHandler();
        JwtSecurityToken jwtToken;
        try
        {
            jwtToken = handler.ReadJwtToken(_jwt);
        }
        catch
        {
            return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(new ClaimsIdentity())));
        }

        var claims = jwtToken.Claims.ToList();

        if (_userInfo?.IsAdmin == true && !claims.Any(c => c.Type == ClaimTypes.Role && c.Value == "Admin"))
            claims.Add(new Claim(ClaimTypes.Role, "Admin"));

        var identity = new ClaimsIdentity(claims, "jwt");
        return Task.FromResult(new AuthenticationState(new ClaimsPrincipal(identity)));
    }
}
