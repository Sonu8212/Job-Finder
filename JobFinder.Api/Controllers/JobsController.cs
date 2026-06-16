using System.Security.Claims;
using JobFinder.Application.DTOs;
using JobFinder.Application.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace JobFinder.Api.Controllers
{
    [ApiController]
    [Route("api/jobs")]
    [Authorize]
    public class JobsController : ControllerBase
    {
        private readonly IJobSearchService _jobSearchService;

        public JobsController(IJobSearchService jobSearchService)
        {
            _jobSearchService = jobSearchService;
        }

        /// <summary>
        /// Search jobs by keyword (and optional location) via the
        /// third-party job search provider. Costs 1 search credit;
        /// fails with 402 once the user's credits are exhausted.
        /// </summary>
        [HttpGet("search")]
        public async Task<IActionResult> Search([FromQuery] JobSearchRequestDto request)
        {
            if (!ModelState.IsValid)
            {
                return ValidationProblem(ModelState);
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (userId is null)
            {
                return Unauthorized();
            }

            var result = await _jobSearchService.SearchJobsAsync(userId, request);
            if (!result.Succeeded)
            {
                var outOfCredits = result.Errors.Any(e => e.Contains("credits", StringComparison.OrdinalIgnoreCase));
                return StatusCode(outOfCredits ? StatusCodes.Status402PaymentRequired : StatusCodes.Status400BadRequest,
                    new { errors = result.Errors });
            }

            return Ok(result.Data);
        }
    }
}
