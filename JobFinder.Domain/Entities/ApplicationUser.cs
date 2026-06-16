using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace JobFinder.Domain.Entities
{
    public class ApplicationUser : IdentityUser
    {
        // Custom personal info
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;

        // Audit fields - track user activity
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? LastLoginAt { get; set; }
        public bool IsActive { get; set; } = true;

        // Refresh token fields (used in Sprint 7)
        public string? RefreshToken { get; set; }
        public DateTime? RefreshTokenExpiryTime { get; set; }

        // Job search credits. Granted at registration based on role
        // (see Domain.Enums.SearchPointsDefaults); decremented by 1 per
        // successful job search via the third-party search provider.
        public int SearchPoints { get; set; }

        // Computed convenience property
        public string FullName => $"{FirstName} {LastName}".Trim();
    }
}
