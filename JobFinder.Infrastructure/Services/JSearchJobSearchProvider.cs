using System.Net.Http.Json;
using System.Text.Json.Serialization;
using JobFinder.Application.DTOs;
using JobFinder.Application.Interfaces;
using Microsoft.Extensions.Logging;

namespace JobFinder.Infrastructure.Services
{
    /// <summary>
    /// Calls the JSearch API on RapidAPI (https://jsearch.p.rapidapi.com/search).
    /// HttpClient (base address + auth headers) is configured in
    /// DependencyInjection.AddInfrastructure via AddHttpClient.
    /// </summary>
    public class JSearchJobSearchProvider : IJobSearchProvider
    {
        private readonly HttpClient _httpClient;
        private readonly ILogger<JSearchJobSearchProvider> _logger;

        public JSearchJobSearchProvider(HttpClient httpClient, ILogger<JSearchJobSearchProvider> logger)
        {
            _httpClient = httpClient;
            _logger = logger;
        }

        public async Task<IReadOnlyList<JobListingDto>> SearchAsync(string keyword, string? location, int page)
        {
            var query = string.IsNullOrWhiteSpace(location) ? keyword : $"{keyword} in {location}";
            var requestUri = $"/search?query={Uri.EscapeDataString(query)}&page={page}&num_pages=1";

            using var response = await _httpClient.GetAsync(requestUri);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync();
                _logger.LogWarning(
                    "JSearch request failed with {StatusCode}: {Body}", response.StatusCode, body);
                throw new JobSearchProviderException(
                    $"Job search provider returned {(int)response.StatusCode} ({response.StatusCode}).");
            }

            var payload = await response.Content.ReadFromJsonAsync<JSearchResponse>();
            var data = payload?.Data ?? new List<JSearchJob>();

            return data.Select(MapToDto).ToList();
        }

        private static JobListingDto MapToDto(JSearchJob job)
        {
            var locationParts = new[] { job.JobCity, job.JobState, job.JobCountry }
                .Where(part => !string.IsNullOrWhiteSpace(part));

            return new JobListingDto
            {
                Title = job.JobTitle ?? string.Empty,
                CompanyName = job.EmployerName ?? string.Empty,
                Location = string.Join(", ", locationParts),
                IsRemote = job.JobIsRemote,
                EmploymentType = job.JobEmploymentType,
                Description = job.JobDescription,
                ApplyUrl = job.JobApplyLink,
                PostedAt = job.JobPostedAtDatetimeUtc,
                Source = job.JobPublisher
            };
        }

        private class JSearchResponse
        {
            [JsonPropertyName("data")]
            public List<JSearchJob>? Data { get; set; }
        }

        private class JSearchJob
        {
            [JsonPropertyName("job_title")]
            public string? JobTitle { get; set; }

            [JsonPropertyName("employer_name")]
            public string? EmployerName { get; set; }

            [JsonPropertyName("job_city")]
            public string? JobCity { get; set; }

            [JsonPropertyName("job_state")]
            public string? JobState { get; set; }

            [JsonPropertyName("job_country")]
            public string? JobCountry { get; set; }

            [JsonPropertyName("job_is_remote")]
            public bool JobIsRemote { get; set; }

            [JsonPropertyName("job_employment_type")]
            public string? JobEmploymentType { get; set; }

            [JsonPropertyName("job_description")]
            public string? JobDescription { get; set; }

            [JsonPropertyName("job_apply_link")]
            public string? JobApplyLink { get; set; }

            [JsonPropertyName("job_posted_at_datetime_utc")]
            public string? JobPostedAtDatetimeUtc { get; set; }

            [JsonPropertyName("job_publisher")]
            public string? JobPublisher { get; set; }
        }
    }

    public class JobSearchProviderException : Exception
    {
        public JobSearchProviderException(string message) : base(message)
        {
        }
    }
}
