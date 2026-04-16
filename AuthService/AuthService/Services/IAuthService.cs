using AuthService.DTOs;

namespace AuthService.Services
{
    public interface IAuthService
    {
        Task<string> RegisterAsync(RegisterDto dto);  // returns message now
        Task<AuthResponseDto> LoginAsync(LoginDto dto);
        Task<string> VerifyEmailAsync(string token);  // ← new
    }
}