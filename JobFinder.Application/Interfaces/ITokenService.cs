using System.Security.Claims;

namespace JobFinder.Application.Interfaces
{
    public class TokenGenerationRequest
    {
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public IEnumerable<string> Roles { get; set; } = Array.Empty<string>();
    }

    public interface ITokenService
    {
        /// <summary>Creates a signed, short-lived JWT access token.</summary>
        (string Token, DateTime ExpiresAt) GenerateAccessToken(TokenGenerationRequest request);

        /// <summary>Creates a cryptographically random opaque refresh token.</summary>
        string GenerateRefreshToken();

        /// <summary>
        /// Extracts the principal from an access token even if it has expired
        /// (signature is still validated). Used to identify who is refreshing.
        /// </summary>
        ClaimsPrincipal? GetPrincipalFromExpiredToken(string accessToken);
    }
}
