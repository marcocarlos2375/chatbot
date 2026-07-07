using System.Globalization;
using System.Net.Http.Headers;
using Microsoft.JSInterop;
using WS.Schatbot.Client.Web.Areas.Auth.Repository;
using WS.Schatbot.Interface.DTO.Auth;

namespace WS.Schatbot.Client.Web.Services;

/// <summary>
/// Tracks the current UI language for the circuit, persists it on the user's
/// profile (server-side) and in localStorage (client-side), and notifies the UI
/// of changes. All <c>L</c>/<c>UiStrings.Get</c> calls read <see cref="CurrentLanguage"/>.
/// </summary>
public class LanguageService
{
    private readonly AuthService _authService;
    private readonly IAuthRepository _authRepository;

    public LanguageService(AuthService authService, IAuthRepository authRepository)
    {
        _authService = authService;
        _authRepository = authRepository;
    }

    public string CurrentLanguage { get; private set; } = UiStrings.DefaultLanguage;

    public event Action? LanguageChanged;

    /// <summary>
    /// Looks up the user's language (profile → localStorage → default) and applies
    /// it to the current circuit's CultureInfo. Call this once after auth restore.
    /// </summary>
    public async Task InitializeAsync(IJSRuntime js)
    {
        string? language = null;

        if (_authService.IsAuthenticated)
        {
            try
            {
                var profile = await _authRepository.GetProfileAsync();
                language = profile.Language;
            }
            catch
            {
                // ignore — fall back to localStorage
            }
        }

        if (string.IsNullOrEmpty(language))
        {
            try
            {
                language = await js.InvokeAsync<string?>("localStorage.getItem", "ui_lang");
            }
            catch
            {
                // pre-render / JS unavailable
            }
        }

        ApplyCulture(UiStrings.Normalize(language));
    }

    /// <summary>
    /// Changes the current language: persists on the profile (if authenticated),
    /// updates localStorage, switches CultureInfo, and notifies subscribers so
    /// every subscribed component re-renders.
    /// </summary>
    public async Task SetAsync(string language, IJSRuntime js)
    {
        var lang = UiStrings.Normalize(language);
        if (lang == CurrentLanguage) return;

        ApplyCulture(lang);

        try { await js.InvokeVoidAsync("localStorage.setItem", "ui_lang", lang); } catch { }

        if (_authService.IsAuthenticated)
        {
            try
            {
                // Fetch the current profile so we don't clobber Role/Department/Bio
                // when we PUT — UpdateProfile treats null fields as "clear".
                var profile = await _authRepository.GetProfileAsync();
                await _authRepository.UpdateProfileAsync(new UpdateProfileRequestDto
                {
                    Name = profile.Name,
                    Role = profile.Role,
                    Department = profile.Department,
                    Bio = profile.Bio,
                    Language = lang
                });
            }
            catch
            {
                // best-effort — local change still applies even if the persist fails
            }
        }

        LanguageChanged?.Invoke();
    }

    private void ApplyCulture(string language)
    {
        CurrentLanguage = language;
        _authService.SetLanguage(language);

        var culture = new CultureInfo(language);
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
    }

    /// <summary>Shorthand for use in Razor: <c>@L["nav.chat"]</c>.</summary>
    public string this[string key] => UiStrings.Get(CurrentLanguage, key);

    public string T(string key, params object[] args) => UiStrings.Get(CurrentLanguage, key, args);
}
