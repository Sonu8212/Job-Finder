using System.ComponentModel.DataAnnotations;

namespace JobFinder.Application.DTOs
{
    public class JobSearchRequestDto
    {
        [Required]
        public string Keyword { get; set; } = string.Empty;

        public string? Location { get; set; }

        [Range(1, 100)]
        public int Page { get; set; } = 1;
    }
}
