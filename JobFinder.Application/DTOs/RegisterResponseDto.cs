namespace JobFinder.Application.DTOs
{
    public class RegisterResponseDto
    {
        public string UserId { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int SearchPoints { get; set; }
        public string Message { get; set; } = string.Empty;
    }
}
