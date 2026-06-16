namespace JobFinder.Application.DTOs
{
    public class JobListingDto
    {
        public string Title { get; set; } = string.Empty;
        public string CompanyName { get; set; } = string.Empty;
        public string? Location { get; set; }
        public bool IsRemote { get; set; }
        public string? EmploymentType { get; set; }
        public string? Description { get; set; }
        public string? ApplyUrl { get; set; }
        public string? PostedAt { get; set; }
        public string? Source { get; set; }
    }
}
