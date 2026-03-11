# Hacker News Best Stories API

A RESTful API built with ASP.NET Core that retrieves the best *n* stories from the [Hacker News API](https://github.com/HackerNews/API), sorted by score in descending order.

## How to Run

### Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0) installed

### Steps

```bash
# Clone the repository
git clone <repository-url>
cd Axiom

# Restore dependencies
dotnet restore

# Run the application
dotnet run
```

The API will start on `http://localhost:5000` by default.

### Usage

**Get the best n stories:**

```
GET /api/beststories?n=10
```

| Parameter | Type | Description |
|-----------|------|-------------|
| `n` | int | Number of stories to retrieve (1–200) |

**Example response:**

```json
[
  {
    "title": "A uBlock Origin update was rejected from the Chrome Web Store",
    "uri": "https://github.com/uBlockOrigin/uBlock-issues/issues/745",
    "postedBy": "ismaildonmez",
    "time": "2019-10-12T13:43:01+00:00",
    "score": 1716,
    "commentCount": 572
  }
]
```

### Swagger UI

When running in Development mode, Swagger UI is available at:

```
http://localhost:5000/swagger
```

## Assumptions

1. **Best stories endpoint**: The Hacker News `/v0/beststories.json` endpoint returns story IDs roughly ordered by "best" ranking. Our API fetches details for the top *n* IDs from that list and then sorts by score descending.
2. **Maximum n = 200**: The API caps the number of requested stories at 200 to prevent excessively large responses and upstream load.
3. **Stories without a URL**: Some HN items (e.g., Ask HN posts) may not have a `url` field — the `uri` property will be `null` for these.
4. **Comment count**: The `descendants` field from the HN API is used as the comment count (it represents the total number of comments in the discussion tree).

## Efficiency & Scalability

To handle large numbers of concurrent requests without overloading the Hacker News API:

- **In-memory caching** (`IMemoryCache`) — Both the best story ID list and individual story details are cached for **5 minutes**. Repeat requests within the TTL window make zero upstream calls.
- **Concurrency throttling** (`SemaphoreSlim`) — A maximum of **20 concurrent outbound HTTP requests** are allowed to the HN API, preventing rate-limiting.
- **Connection pooling** (`IHttpClientFactory`) — Avoids socket exhaustion by reusing HTTP connections properly.
- **Singleton service** — The `HackerNewsService` is registered as a singleton so the cache and semaphore are shared across all incoming requests.
- **Double-check cache pattern** — After acquiring the semaphore, the cache is re-checked to prevent duplicate fetches for the same story.

## Enhancements (Given More Time)

1. **Distributed caching** — Replace `IMemoryCache` with Redis for multi-instance deployments.
2. **Background refresh** — Use `IHostedService` to periodically refresh the cache in the background, so users never experience a cold-cache delay.
3. **Rate limiting middleware** — Add ASP.NET Core rate limiting to protect the API itself from abuse.
4. **Health checks** — Add a `/health` endpoint to monitor upstream connectivity.
5. **Unit & integration tests** — Add xUnit tests with mocked `HttpMessageHandler` for the service, and `WebApplicationFactory`-based integration tests for the controller.
6. **Response compression** — Enable gzip/brotli compression for large JSON responses.
7. **Pagination** — Support `offset`/`limit` parameters for paginated access to stories.
8. **HTTPS** — Enable HTTPS in production with proper certificate configuration.
