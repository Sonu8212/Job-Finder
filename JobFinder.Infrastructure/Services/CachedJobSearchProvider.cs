using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using JobFinder.Application.DTOs;
using JobFinder.Application.Interfaces;
using JobFinder.Infrastructure.Settings;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace JobFinder.Infrastructure.Services
{
    /// <summary>
    /// Caches IJobSearchProvider results (Redis in production, falls back to an
    /// in-process memory cache when Redis isn't configured — see
    /// DependencyInjection.AddInfrastructure). Sits between JobSearchService and
    /// the real provider, so credit accounting in JobSearchService is unaffected:
    /// a cache hit still costs the user a search credit, it just avoids burning
    /// the third-party API's (rate-limited) quota for repeat/popular queries.
    /// </summary>
    public class CachedJobSearchProvider : IJobSearchProvider
    {
        private readonly JSearchJobSearchProvider _inner;
        private readonly IDistributedCache _cache;
        private readonly RedisSettings _settings;
        private readonly ILogger<CachedJobSearchProvider> _logger;

        public CachedJobSearchProvider(
            JSearchJobSearchProvider inner,
            IDistributedCache cache,
            IOptions<RedisSettings> settings,
            ILogger<CachedJobSearchProvider> logger)
        {
            _inner = inner;
            _cache = cache;
            _settings = settings.Value;
            _logger = logger;
        }

        public async Task<IReadOnlyList<JobListingDto>> SearchAsync(string keyword, string? location, int page)
        {
            var cacheKey = BuildCacheKey(keyword, location, page);

            var cached = await _cache.GetStringAsync(cacheKey);
            if (cached is not null)
            {
                _logger.LogDebug("Job search cache hit for key {CacheKey}.", cacheKey);
                return JsonSerializer.Deserialize<List<JobListingDto>>(cached) ?? new List<JobListingDto>();
            }

            _logger.LogDebug("Job search cache miss for key {CacheKey}.", cacheKey);
            var results = await _inner.SearchAsync(keyword, location, page);

            await _cache.SetStringAsync(cacheKey, JsonSerializer.Serialize(results), new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(_settings.JobSearchCacheDurationMinutes)
            });

            return results;
        }

        private static string BuildCacheKey(string keyword, string? location, int page)
        {
            var normalizedKeyword = Normalize(keyword);
            var normalizedLocation = Normalize(location ?? string.Empty);
            return $"jobsearch:{normalizedKeyword}:{normalizedLocation}:{page}";
        }

        private static string Normalize(string value) =>
            Regex.Replace(value.Trim().ToLowerInvariant(), @"\s+", " ");
    }
}
