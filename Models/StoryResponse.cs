namespace HackerNewsApi.Models;

/// <summary>
/// Public DTO representing a story returned by our API.
/// </summary>
public class StoryResponse
{
    public string Title { get; set; } = string.Empty;

    public string? Uri { get; set; }

    public string PostedBy { get; set; } = string.Empty;

    public string Time { get; set; } = string.Empty;

    public int Score { get; set; }

    public int CommentCount { get; set; }
}
