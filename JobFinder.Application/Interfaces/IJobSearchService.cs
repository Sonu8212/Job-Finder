using JobFinder.Application.Common;
using JobFinder.Application.DTOs;

namespace JobFinder.Application.Interfaces
{
    /// <summary>
    /// Enforces search-credit accounting on top of IJobSearchProvider:
    /// rejects the search if the user has no points left, otherwise calls
    /// the provider and deducts a point only on success.
    /// </summary>
    public interface IJobSearchService
    {
        Task<Result<JobSearchResponseDto>> SearchJobsAsync(string userId, JobSearchRequestDto request);
    }
}
