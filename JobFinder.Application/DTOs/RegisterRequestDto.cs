using System.ComponentModel.DataAnnotations;

namespace JobFinder.Application.DTOs
{
    public class RegisterRequestDto
    {
        [Required, StringLength(100)]
        public string FirstName { get; set; } = string.Empty;

        [Required, StringLength(100)]
        public string LastName { get; set; } = string.Empty;

        [Required, EmailAddress]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(100, MinimumLength = 8)]
        public string Password { get; set; } = string.Empty;

        [Required, Compare(nameof(Password))]
        public string ConfirmPassword { get; set; } = string.Empty;

        /// <summary>
        /// Optional - defaults to JobSeeker if not provided. Admin role
        /// must never be assignable through self-registration.
        /// </summary>
        public string? Role { get; set; }
    }
}
