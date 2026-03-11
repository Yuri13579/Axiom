using HackerNewsApi.Models;

namespace HackerNewsApi.Services;

public interface IHackerNewsService
{
    /// <summary>
    /// Retrieves the best <paramref name="n"/> stories from Hacker News,
    /// sorted by score in descending order.
    /// </summary>
    Task<List<StoryResponse>> GetBestStoriesAsync(int n);
}
