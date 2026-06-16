namespace JobFinder.Infrastructure.Settings
{
    /// <summary>
    /// General application settings that don't belong to a specific
    /// subsystem (Jwt, Email, etc.).
    /// </summary>
    public class AppSettings
    {
        public const string SectionName = "App";

        /// <summary>
        /// Public base URL used to build links sent in emails
        /// (e.g. the email confirmation link). No trailing slash.
        /// </summary>
        public string ApiBaseUrl { get; set; } = string.Empty;
    }
}
