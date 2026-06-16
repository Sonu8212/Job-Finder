using JobFinder.Application.Common;
using JobFinder.Application.DTOs;
using JobFinder.Application.Interfaces;
using JobFinder.Domain.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace JobFinder.Infrastructure.Services
{
    public class JobSearchService : IJobSearchService
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IJobSearchProvider _jobSearchProvider;
        private readonly ILogger<JobSearchService> _logger;

        public JobSearchService(
            UserManager<ApplicationUser> userManager,
            IJobSearchProvider jobSearchProvider,
            ILogger<JobSearchService> logger)
        {
            _userManager = userManager;
            _jobSearchProvider = jobSearchProvider;
            _logger = logger;
        }

        public async Task<Result<JobSearchResponseDto>> SearchJobsAsync(string userId, JobSearchRequestDto request)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return Result<JobSearchResponseDto>.Failure("User not found.");
            }

            if (user.SearchPoints <= 0)
            {
                return Result<JobSearchResponseDto>.Failure(
                    "You have used all your job search credits.");
            }

            IReadOnlyList<JobListingDto> results;
            try
            {
                results = await _jobSearchProvider.SearchAsync(request.Keyword, request.Location, request.Page);
            }
            catch (JobSearchProviderException ex)
            {
                _logger.LogError(ex, "Job search provider call failed for user {UserId}.", userId);
                return Result<JobSearchResponseDto>.Failure(
                    "The job search provider is currently unavailable. Please try again later.");
            }

            // Only spend a credit once the search actually succeeded.
            user.SearchPoints -= 1;
            await _userManager.UpdateAsync(user);

            return Result<JobSearchResponseDto>.Success(new JobSearchResponseDto
            {
                Results = results,
                RemainingSearchPoints = user.SearchPoints
            });
        }
    }
}
