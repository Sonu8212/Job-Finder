using System.Text;
using JobFinder.Application.Common;
using JobFinder.Application.DTOs;
using JobFinder.Application.Interfaces;
using JobFinder.Domain.Entities;
using JobFinder.Domain.Enums;
using JobFinder.Infrastructure.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace JobFinder.Infrastructure.Services
{
    public class AuthService : IAuthService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly ITokenService _tokenService;
        private readonly INotificationService _notificationService;
        private readonly JwtSettings _jwtSettings;
        private readonly AppSettings _appSettings;

        public AuthService(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            ITokenService tokenService,
            INotificationService notificationService,
            IOptions<JwtSettings> jwtSettings,
            IOptions<AppSettings> appSettings)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _tokenService = tokenService;
            _notificationService = notificationService;
            _jwtSettings = jwtSettings.Value;
            _appSettings = appSettings.Value;
        }

        public async Task<Result<RegisterResponseDto>> RegisterAsync(RegisterRequestDto request)
        {
            var existing = await _userManager.FindByEmailAsync(request.Email);
            if (existing is not null)
            {
                return Result<RegisterResponseDto>.Failure("An account with this email already exists.");
            }

            // Never allow self-registration into the Admin role.
            var requestedRole = request.Role?.Trim();
            var role = UserRoles.All.Contains(requestedRole) && requestedRole != UserRoles.Admin
                ? requestedRole!
                : UserRoles.JobSeeker;

            var user = new ApplicationUser
            {
                UserName = request.Email,
                Email = request.Email,
                FirstName = request.FirstName,
                LastName = request.LastName,
                CreatedAt = DateTime.UtcNow
            };

            user.SearchPoints = SearchPointsDefaults.ForRole(role);

            var createResult = await _userManager.CreateAsync(user, request.Password);
            if (!createResult.Succeeded)
            {
                return Result<RegisterResponseDto>.Failure(createResult.Errors.Select(e => e.Description));
            }

            await EnsureRoleExistsAsync(role);
            await _userManager.AddToRoleAsync(user, role);

            await SendEmailConfirmationAsync(user);

            return Result<RegisterResponseDto>.Success(new RegisterResponseDto
            {
                UserId = user.Id,
                Email = user.Email!,
                SearchPoints = user.SearchPoints,
                Message = "Registration successful. Please check your email to confirm your account before logging in."
            });
        }

        public async Task<Result<AuthResponseDto>> LoginAsync(LoginRequestDto request)
        {
            var user = await _userManager.FindByEmailAsync(request.Email);
            if (user is null || !user.IsActive)
            {
                return Result<AuthResponseDto>.Failure("Invalid email or password.");
            }

            if (await _userManager.IsLockedOutAsync(user))
            {
                return Result<AuthResponseDto>.Failure("Account is locked due to multiple failed login attempts. Try again later.");
            }

            var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
            if (!passwordValid)
            {
                await _userManager.AccessFailedAsync(user);
                return Result<AuthResponseDto>.Failure("Invalid email or password.");
            }

            if (!user.EmailConfirmed)
            {
                return Result<AuthResponseDto>.Failure("Please confirm your email before logging in.");
            }

            await _userManager.ResetAccessFailedCountAsync(user);
            user.LastLoginAt = DateTime.UtcNow;
            await _userManager.UpdateAsync(user);

            return await IssueTokensAsync(user);
        }

        public async Task<Result<bool>> ConfirmEmailAsync(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return Result<bool>.Failure("Invalid confirmation link.");
            }

            if (user.EmailConfirmed)
            {
                return Result<bool>.Success(true);
            }

            string decodedToken;
            try
            {
                decodedToken = Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                return Result<bool>.Failure("Invalid confirmation link.");
            }

            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);
            if (!result.Succeeded)
            {
                return Result<bool>.Failure(result.Errors.Select(e => e.Description));
            }

            return Result<bool>.Success(true);
        }

        public async Task<Result<AuthResponseDto>> RefreshTokenAsync(RefreshTokenRequestDto request)
        {
            var principal = _tokenService.GetPrincipalFromExpiredToken(request.AccessToken);
            var userId = principal?.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            if (userId is null)
            {
                return Result<AuthResponseDto>.Failure("Invalid access token.");
            }

            var user = await _userManager.FindByIdAsync(userId);
            if (user is null ||
                user.RefreshToken != request.RefreshToken ||
                user.RefreshTokenExpiryTime is null ||
                user.RefreshTokenExpiryTime <= DateTime.UtcNow)
            {
                return Result<AuthResponseDto>.Failure("Invalid or expired refresh token.");
            }

            return await IssueTokensAsync(user);
        }

        public async Task<Result<bool>> RevokeRefreshTokenAsync(string userId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return Result<bool>.Failure("User not found.");
            }

            user.RefreshToken = null;
            user.RefreshTokenExpiryTime = null;
            await _userManager.UpdateAsync(user);

            return Result<bool>.Success(true);
        }

        private async Task<Result<AuthResponseDto>> IssueTokensAsync(ApplicationUser user)
        {
            var roles = await _userManager.GetRolesAsync(user);

            var (accessToken, expiresAt) = _tokenService.GenerateAccessToken(new TokenGenerationRequest
            {
                UserId = user.Id,
                Email = user.Email!,
                Roles = roles
            });

            var refreshToken = _tokenService.GenerateRefreshToken();
            user.RefreshToken = refreshToken;
            user.RefreshTokenExpiryTime = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpiryInDays);
            await _userManager.UpdateAsync(user);

            return Result<AuthResponseDto>.Success(new AuthResponseDto
            {
                UserId = user.Id,
                Email = user.Email!,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Roles = roles,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                AccessTokenExpiresAt = expiresAt,
                SearchPoints = user.SearchPoints
            });
        }

        private async Task SendEmailConfirmationAsync(ApplicationUser user)
        {
            var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            var encodedToken = WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(token));
            var confirmationLink =
                $"{_appSettings.ApiBaseUrl}/api/auth/confirm-email?userId={Uri.EscapeDataString(user.Id)}&token={Uri.EscapeDataString(encodedToken)}";

            await _notificationService.SendEmailConfirmationAsync(user.Email!, user.FullName, confirmationLink);
        }

        private async Task EnsureRoleExistsAsync(string role)
        {
            if (!await _roleManager.RoleExistsAsync(role))
            {
                await _roleManager.CreateAsync(new IdentityRole(role));
            }
        }
    }
}
