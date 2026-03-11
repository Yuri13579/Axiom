using Microsoft.AspNetCore.Mvc;
using HackerNewsApi.Services;

namespace HackerNewsApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class BestStoriesController : ControllerBase
{
    private readonly IHackerNewsService _hackerNewsService;

    public BestStoriesController(IHackerNewsService hackerNewsService)
    {
        _hackerNewsService = hackerNewsService;
    }

    /// <summary>
    /// Retrieves the best n stories from Hacker News, sorted by score descending.
    /// </summary>
    /// <param name="n">Number of stories to retrieve (1–200).</param>
    /// <returns>An array of stories sorted by score in descending order.</returns>
    [HttpGet]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetBestStories([FromQuery] int n)
    {
        if (n < 1 || n > 200)
        {
            return BadRequest(new { error = "Parameter 'n' must be between 1 and 200." });
        }

        var stories = await _hackerNewsService.GetBestStoriesAsync(n);
        return Ok(stories);
    }
}
