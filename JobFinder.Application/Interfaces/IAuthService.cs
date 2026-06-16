using JobFinder.Application.Common;
using JobFinder.Application.DTOs;

namespace JobFinder.Application.Interfaces
{
    public interface IAuthService
    {
        Task<Result<AuthResponseDto>> RegisterAsync(RegisterRequestDto request);
        Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request);
        Task<Result<AuthResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request);
        Task<Result<bool>> RevokeRefreshTokenAsync(string userId);
    }
}
