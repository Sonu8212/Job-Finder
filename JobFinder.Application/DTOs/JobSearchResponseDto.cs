namespace JobFinder.Application.DTOs
{
    public class JobSearchResponseDto
    {
        public IReadOnlyList<JobListingDto> Results { get; set; } = Array.Empty<JobListingDto>();

        /// <summary>Search credits left for the current user after this search.</summary>
        public int RemainingSearchPoints { get; set; }
    }
}
