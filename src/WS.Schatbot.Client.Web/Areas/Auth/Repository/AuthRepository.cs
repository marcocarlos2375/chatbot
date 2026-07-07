using System.Net.Http.Json;
using WS.Schatbot.Client.Web.Services;
using WS.Schatbot.Interface.DTO.Auth;

namespace WS.Schatbot.Client.Web.Areas.Auth.Repository;

public class AuthRepository : IAuthRepository
{
    private readonly AuthorizedHttpClient _http;

    public AuthRepository(AuthorizedHttpClient http)
    {
        _http = http;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PostAsJsonAsync("api/auth/register", dto, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken))!;
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PostAsJsonAsync("api/auth/login", dto, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AuthResponseDto>(cancellationToken))!;
    }

    public async Task VerifyEmailAsync(VerifyEmailRequestDto dto, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PostAsJsonAsync("api/auth/verify-email", dto, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task ResendVerificationAsync(CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PostAsync("api/auth/resend-verification", null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequestDto dto, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PostAsJsonAsync("api/auth/forgot-password", dto, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task ResetPasswordAsync(ResetPasswordRequestDto dto, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PostAsJsonAsync("api/auth/reset-password", dto, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<ProfileDto> GetProfileAsync(CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().GetAsync("api/auth/profile", cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ProfileDto>(cancellationToken))!;
    }

    public async Task UpdateProfileAsync(UpdateProfileRequestDto dto, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PutAsJsonAsync("api/auth/profile", dto, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task ChangePasswordAsync(ChangePasswordRequestDto dto, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PostAsJsonAsync("api/auth/change-password", dto, cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
