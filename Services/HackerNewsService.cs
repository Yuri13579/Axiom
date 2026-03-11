using System.Net.Http.Json;
using Microsoft.Extensions.Caching.Memory;
using HackerNewsApi.Models;

namespace HackerNewsApi.Services;

/// <summary>
/// Service that retrieves stories from the Hacker News API with
/// in-memory caching and concurrency throttling.
/// </summary>
public class HackerNewsService : IHackerNewsService
{
    private const string BestStoriesCacheKey = "BestStoryIds";
    private const string StoryDetailCacheKeyPrefix = "Story_";
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
    private const int MaxConcurrentRequests = 20;

    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IMemoryCache _cache;
    private readonly SemaphoreSlim _semaphore = new(MaxConcurrentRequests, MaxConcurrentRequests);
    private readonly ILogger<HackerNewsService> _logger;

    public HackerNewsService(
        IHttpClientFactory httpClientFactory,
        IMemoryCache cache,
        ILogger<HackerNewsService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _cache = cache;
        _logger = logger;
    }

    public async Task<List<StoryResponse>> GetBestStoriesAsync(int n)
    {
        // 1. Get the list of best story IDs (cached)
        var storyIds = await GetBestStoryIdsAsync();

        // 2. Take only the IDs we need, then fetch details concurrently
        var idsToFetch = storyIds.Take(n).ToList();

        var tasks = idsToFetch.Select(id => GetStoryDetailsAsync(id));
        var stories = await Task.WhenAll(tasks);

        // 3. Sort by score descending and return
        return stories
            .Where(s => s != null)
            .OrderByDescending(s => s!.Score)
            .ToList()!;
    }

    private async Task<List<int>> GetBestStoryIdsAsync()
    {
        if (_cache.TryGetValue(BestStoriesCacheKey, out List<int>? cachedIds) && cachedIds != null)
        {
            return cachedIds;
        }

        var client = _httpClientFactory.CreateClient("HackerNews");
        var ids = await client.GetFromJsonAsync<List<int>>("/v0/beststories.json");

        if (ids == null || ids.Count == 0)
        {
            _logger.LogWarning("Received empty or null best stories list from HN API.");
            return new List<int>();
        }

        _cache.Set(BestStoriesCacheKey, ids, CacheDuration);
        _logger.LogInformation("Cached {Count} best story IDs.", ids.Count);

        return ids;
    }

    private async Task<StoryResponse?> GetStoryDetailsAsync(int storyId)
    {
        var cacheKey = $"{StoryDetailCacheKeyPrefix}{storyId}";

        if (_cache.TryGetValue(cacheKey, out StoryResponse? cached) && cached != null)
        {
            return cached;
        }

        await _semaphore.WaitAsync();
        try
        {
            // Double-check cache after acquiring semaphore
            if (_cache.TryGetValue(cacheKey, out cached) && cached != null)
            {
                return cached;
            }

            var client = _httpClientFactory.CreateClient("HackerNews");
            var item = await client.GetFromJsonAsync<HackerNewsItem>($"/v0/item/{storyId}.json");

            if (item == null)
            {
                _logger.LogWarning("Failed to retrieve story {StoryId}.", storyId);
                return null;
            }

            var response = MapToResponse(item);
            _cache.Set(cacheKey, response, CacheDuration);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching story {StoryId}.", storyId);
            return null;
        }
        finally
        {
            _semaphore.Release();
        }
    }

    private static StoryResponse MapToResponse(HackerNewsItem item)
    {
        return new StoryResponse
        {
            Title = item.Title,
            Uri = item.Url,
            PostedBy = item.By,
            Time = DateTimeOffset.FromUnixTimeSeconds(item.Time)
                       .ToString("yyyy-MM-ddTHH:mm:sszzz"),
            Score = item.Score,
            CommentCount = item.Descendants
        };
    }
}
