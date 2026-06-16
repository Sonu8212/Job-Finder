using JobFinder.Application.DTOs;

namespace JobFinder.Application.Interfaces
{
    /// <summary>
    /// Low-level "how to fetch listings" abstraction over the third-party
    /// job search API (currently RapidAPI's JSearch). Knows nothing about
    /// users or search-credit accounting — see IJobSearchService for that.
    /// </summary>
    public interface IJobSearchProvider
    {
        Task<IReadOnlyList<JobListingDto>> SearchAsync(string keyword, string? location, int page);
    }
}
