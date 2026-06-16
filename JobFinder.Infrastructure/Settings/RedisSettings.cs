namespace JobFinder.Infrastructure.Settings
{
    public class RedisSettings
    {
        public const string SectionName = "Redis";

        /// <summary>
        /// e.g. "localhost:6379" for local Docker, or the full Azure Cache for
        /// Redis connection string (includes an access key — set via user-secrets
        /// or Key Vault, never in appsettings.json). Leave empty to fall back to
        /// an in-process memory cache (fine for local dev, not for multi-instance
        /// deployments).
        /// </summary>
        public string ConnectionString { get; set; } = string.Empty;

        public string InstanceName { get; set; } = "JobFinder:";

        public int JobSearchCacheDurationMinutes { get; set; } = 20;
    }
}
