using JobFinder.Application.Common;
using JobFinder.Application.DTOs;

namespace JobFinder.Application.Interfaces
{
    public interface IAuthService
    {
        Task<Result<RegisterResponseDto>> RegisterAsync(RegisterRequestDto request);
        Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request);
        Task<Result<AuthResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request);
        Task<Result<bool>> RevokeRefreshTokenAsync(string userId);
        Task<Result<bool>> ConfirmEmailAsync(string userId, string token);
    }
}
