using WS.Schatbot.Interface.DTO.Auth;

namespace WS.Schatbot.Client.Web.Areas.Auth.Repository;

public interface IAuthRepository
{
    Task<AuthResponseDto> RegisterAsync(RegisterRequestDto dto, CancellationToken cancellationToken = default);
    Task<AuthResponseDto> LoginAsync(LoginRequestDto dto, CancellationToken cancellationToken = default);
    Task VerifyEmailAsync(VerifyEmailRequestDto dto, CancellationToken cancellationToken = default);
    Task ResendVerificationAsync(CancellationToken cancellationToken = default);
    Task ForgotPasswordAsync(ForgotPasswordRequestDto dto, CancellationToken cancellationToken = default);
    Task ResetPasswordAsync(ResetPasswordRequestDto dto, CancellationToken cancellationToken = default);
    Task<ProfileDto> GetProfileAsync(CancellationToken cancellationToken = default);
    Task UpdateProfileAsync(UpdateProfileRequestDto dto, CancellationToken cancellationToken = default);
    Task ChangePasswordAsync(ChangePasswordRequestDto dto, CancellationToken cancellationToken = default);
}
