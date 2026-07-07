using WS.Schatbot.Interface.DTO.Auth;

namespace WS.Schatbot.Service.Web.Logic.Auth;

public interface IAuthLogic
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default);
    Task VerifyEmailAsync(string email, string code, CancellationToken cancellationToken = default);
    Task ResendVerificationAsync(string email, CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(string email, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(string email, string code, string newPassword, CancellationToken cancellationToken = default);
    Task<ProfileDto> GetProfileAsync(string email, CancellationToken cancellationToken = default);
    Task UpdateProfileAsync(string email, UpdateProfileRequestDto dto, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(string email, string currentPassword, string newPassword, CancellationToken cancellationToken = default);
}
