using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using WS.Schatbot.Interface.DTO.Auth;
using WS.Schatbot.Service.Web.Config;
using UserModel = WS.Schatbot.Service.Web.Model.User.User;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Services.Email;
using WS.Schatbot.Service.Web.Services.Localization;

namespace WS.Schatbot.Service.Web.Logic.Auth;

public class AuthLogic : IAuthLogic
{
    private static readonly TimeSpan ResendCooldown = TimeSpan.FromSeconds(60);

    private readonly IUserRepository _userRepository;
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly IEmailService _emailService;
    private readonly IMemoryCache _cache;
    private readonly JwtSettings _jwtSettings;
    private readonly ILogger<AuthLogic> _logger;

    public AuthLogic(
        IUserRepository userRepository,
        IUserRoleRepository userRoleRepository,
        IEmailService emailService,
        IMemoryCache cache,
        IOptions<JwtSettings> jwtSettings,
        ILogger<AuthLogic> logger)
    {
        _userRepository = userRepository;
        _userRoleRepository = userRoleRepository;
        _emailService = emailService;
        _cache = cache;
        _jwtSettings = jwtSettings.Value;
        _logger = logger;
    }

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto, CancellationToken cancellationToken = default)
    {
        if (await _userRepository.EmailExistsAsync(dto.Email, cancellationToken))
            throw new InvalidOperationException(T("auth.email_already_registered"));

        var code = GenerateOtp();
        var user = new UserModel
        {
            Name = dto.Name,
            Email = dto.Email.ToLowerInvariant(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password, workFactor: 12),
            IsEmailVerified = false,
            EmailVerificationCode = code,
            EmailVerificationCodeExpiry = DateTime.UtcNow.AddMinutes(15),
            // Inherit the request's current UI language so the welcome/verify emails
            // and future server-side messages match what the user sees in the UI.
            Language = ServerStrings.Normalize(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName)
        };

        await _userRepository.CreateAsync(user, cancellationToken);
        _logger.LogInformation("User registered: {Email}", user.Email);

        var isAdmin = await _userRoleRepository.IsAdminAsync(user.Email, cancellationToken);

        _ = SendRegistrationEmailsAsync(user, code);

        return BuildResponse(user, isAdmin);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(dto.Email.ToLowerInvariant(), cancellationToken);

        if (user is null || user.DeletedAt != null || !BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash))
            throw new UnauthorizedAccessException(T("auth.invalid_credentials"));

        var isAdmin = await _userRoleRepository.IsAdminAsync(user.Email, cancellationToken);
        _logger.LogInformation("User logged in: {Email}", user.Email);

        return BuildResponse(user, isAdmin);
    }

    public async Task VerifyEmailAsync(string email, string code, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email, cancellationToken)
            ?? throw new InvalidOperationException(T("auth.user_not_found"));

        if (user.IsEmailVerified)
            return;

        if (user.EmailVerificationCode != code || user.EmailVerificationCodeExpiry < DateTime.UtcNow)
            throw new InvalidOperationException(T("auth.invalid_or_expired_code"));

        user.IsEmailVerified = true;
        user.EmailVerificationCode = null;
        user.EmailVerificationCodeExpiry = null;
        await _userRepository.UpdateAsync(user, cancellationToken);
        _logger.LogInformation("Email verified for user: {Email}", user.Email);
    }

    public async Task ResendVerificationAsync(string email, CancellationToken cancellationToken = default)
    {
        var normalized = email.ToLowerInvariant();
        var cacheKey = $"resend-verify:{normalized}";

        if (_cache.TryGetValue<DateTimeOffset>(cacheKey, out var nextAllowedAt))
        {
            var retryAfter = nextAllowedAt - DateTimeOffset.UtcNow;
            if (retryAfter > TimeSpan.Zero)
                throw new RateLimitedException(retryAfter);
        }

        var user = await _userRepository.GetByEmailAsync(normalized, cancellationToken)
            ?? throw new InvalidOperationException(T("auth.user_not_found"));

        if (user.IsEmailVerified)
            throw new InvalidOperationException(T("auth.email_already_verified"));

        var code = GenerateOtp();
        user.EmailVerificationCode = code;
        user.EmailVerificationCodeExpiry = DateTime.UtcNow.AddMinutes(15);
        await _userRepository.UpdateAsync(user, cancellationToken);

        _cache.Set(cacheKey, DateTimeOffset.UtcNow.Add(ResendCooldown), ResendCooldown);

        _ = SendVerificationEmailAsync(user, code);
        _logger.LogInformation("Verification code resent for {Email}", user.Email);
    }

    public async Task ForgotPasswordAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email.ToLowerInvariant(), cancellationToken);

        // Always return success to avoid user enumeration
        if (user is null || user.DeletedAt != null) return;

        var code = GenerateOtp();
        user.PasswordResetCode = code;
        user.PasswordResetCodeExpiry = DateTime.UtcNow.AddMinutes(15);
        await _userRepository.UpdateAsync(user, cancellationToken);

        _ = SendPasswordResetEmailAsync(user, code);
        _logger.LogInformation("Password reset requested for {Email}", user.Email);
    }

    public async Task ResetPasswordAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email.ToLowerInvariant(), cancellationToken)
            ?? throw new InvalidOperationException("Invalid or expired code.");

        if (user.PasswordResetCode != code || user.PasswordResetCodeExpiry < DateTime.UtcNow)
            throw new InvalidOperationException(T("auth.invalid_or_expired_code"));

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: 12);
        user.PasswordResetCode = null;
        user.PasswordResetCodeExpiry = null;
        await _userRepository.UpdateAsync(user, cancellationToken);
        _logger.LogInformation("Password reset completed for {Email}", user.Email);
    }

    public async Task<ProfileDto> GetProfileAsync(string email, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email.ToLowerInvariant(), cancellationToken)
            ?? throw new InvalidOperationException(T("auth.user_not_found"));

        var isAdmin = await _userRoleRepository.IsAdminAsync(user.Email, cancellationToken);

        return new ProfileDto
        {
            Name = user.Name,
            Email = user.Email,
            Role = user.Role,
            Department = user.Department,
            Bio = user.Bio,
            Language = user.Language,
            IsEmailVerified = user.IsEmailVerified,
            IsAdmin = isAdmin
        };
    }

    public async Task UpdateProfileAsync(string email, UpdateProfileRequestDto dto, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email.ToLowerInvariant(), cancellationToken)
            ?? throw new InvalidOperationException(T("auth.user_not_found"));

        user.Name = dto.Name.Trim();
        user.Role = string.IsNullOrWhiteSpace(dto.Role) ? null : dto.Role.Trim();
        user.Department = string.IsNullOrWhiteSpace(dto.Department) ? null : dto.Department.Trim();
        user.Bio = string.IsNullOrWhiteSpace(dto.Bio) ? null : dto.Bio.Trim();
        user.Language = NormalizeLanguage(dto.Language);
        user.ModifiedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user, cancellationToken);
        _logger.LogInformation("Profile updated for {Email}", user.Email);
    }

    private static string? NormalizeLanguage(string? language)
    {
        if (string.IsNullOrWhiteSpace(language)) return null;
        var code = language.Trim().ToLowerInvariant();
        return code is "de" or "en" ? code : null;
    }

    public async Task ChangePasswordAsync(string email, string currentPassword, string newPassword, CancellationToken cancellationToken = default)
    {
        var user = await _userRepository.GetByEmailAsync(email.ToLowerInvariant(), cancellationToken)
            ?? throw new InvalidOperationException(T("auth.user_not_found"));

        if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash))
            throw new InvalidOperationException(T("auth.current_password_incorrect"));

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(newPassword, workFactor: 12);
        user.ModifiedAt = DateTime.UtcNow;
        await _userRepository.UpdateAsync(user, cancellationToken);
        _logger.LogInformation("Password changed for {Email}", user.Email);
    }

    private AuthResponseDto BuildResponse(UserModel user, bool isAdmin)
    {
        var expiry = DateTime.UtcNow.AddDays(_jwtSettings.ExpiryDays);
        return new AuthResponseDto
        {
            Token = GenerateJwt(user, expiry),
            Email = user.Email,
            Name = user.Name,
            IsEmailVerified = user.IsEmailVerified,
            IsAdmin = isAdmin,
            ExpiresAt = expiry
        };
    }

    private string GenerateJwt(UserModel user, DateTime expiry)
    {
        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.ObjectId.ToString()),
            new Claim(ClaimTypes.Email, user.Email),
            new Claim(ClaimTypes.Name, user.Name),
        };
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Secret));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            issuer: _jwtSettings.Issuer,
            audience: _jwtSettings.Audience,
            claims: claims,
            expires: expiry,
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private async Task SendRegistrationEmailsAsync(UserModel user, string code)
    {
        try
        {
            var (welcomeSubject, welcomeBody) = EmailTemplates.Welcome(user.Name, user.Language);
            await _emailService.SendAsync(user.Email, user.Name, welcomeSubject, welcomeBody);

            var (otpSubject, otpBody) = EmailTemplates.EmailVerification(user.Name, code, user.Language);
            await _emailService.SendAsync(user.Email, user.Name, otpSubject, otpBody);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send registration emails to {Email}", user.Email);
        }
    }

    private async Task SendVerificationEmailAsync(UserModel user, string code)
    {
        try
        {
            var (subject, body) = EmailTemplates.EmailVerification(user.Name, code, user.Language);
            await _emailService.SendAsync(user.Email, user.Name, subject, body);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send verification email to {Email}", user.Email);
        }
    }

    private async Task SendPasswordResetEmailAsync(UserModel user, string code)
    {
        try
        {
            var (subject, body) = EmailTemplates.PasswordReset(user.Name, code, user.Language);
            await _emailService.SendAsync(user.Email, user.Name, subject, body);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send password reset email to {Email}", user.Email);
        }
    }

    private static string GenerateOtp() =>
        Random.Shared.Next(100_000, 999_999).ToString();

    private static string T(string key, params object[] args) =>
        ServerStrings.Get(key, System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName, args);
}
