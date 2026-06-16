namespace JobFinder.Infrastructure.Settings
{
    public class RapidApiSettings
    {
        public const string SectionName = "RapidApi";

        /// <summary>Set via user-secrets locally or Azure Key Vault in other environments — never in appsettings.json.</summary>
        public string ApiKey { get; set; } = string.Empty;

        public string Host { get; set; } = "jsearch.p.rapidapi.com";
        public string BaseUrl { get; set; } = "https://jsearch.p.rapidapi.com";
    }
}
