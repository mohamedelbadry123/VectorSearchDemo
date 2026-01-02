using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VectorSearchDemo.Configuration;

namespace VectorSearchDemo.Services;

/// <summary>
/// Service for interacting with Qdrant vector database over the HTTP REST API.
/// </summary>
/// <param name="options">Configuration options for vector database settings.</param>
/// <param name="httpClientFactory">Factory for creating <see cref="HttpClient"/> instances.</param>
/// <param name="logger">Logger instance for logging operations.</param>
public sealed class QdrantVectorService(
    IOptions<VectorDatabaseSettings> options,
    IHttpClientFactory httpClientFactory,
    ILogger<QdrantVectorService> logger) : IVectorDatabaseService
{
    private readonly VectorDatabaseSettings _settings = options.Value;
    private readonly IHttpClientFactory _httpClientFactory = httpClientFactory;
    private readonly ILogger<QdrantVectorService> _logger = logger;

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        PropertyNameCaseInsensitive = true
    };

    private HttpClient CreateClient()
    {
        var rawUrl = _settings.QdrantUrl;
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            throw new InvalidOperationException(
                "QdrantUrl is not configured. Please set VectorDatabase:QdrantUrl in configuration.");
        }

        var normalizedUrl = rawUrl.StartsWith("http", StringComparison.OrdinalIgnoreCase)
            ? rawUrl
            : $"http://{rawUrl}";

        var client = _httpClientFactory.CreateClient("Qdrant");
        if (client.BaseAddress is null)
        {
            client.BaseAddress = new Uri(normalizedUrl);
        }

        return client;
    }

    /// <inheritdoc />
    public async Task<bool> CollectionExistsAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var client = CreateClient();
            var url = $"collections/{_settings.CollectionName}";

            _logger.LogDebug("Checking if collection exists via REST: {Url}", url);

            using var response = await client.GetAsync(url, cancellationToken).ConfigureAwait(false);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                _logger.LogDebug("Collection {CollectionName} does not exist.", _settings.CollectionName);
                return false;
            }

            response.EnsureSuccessStatusCode();

            _logger.LogDebug("Collection {CollectionName} exists.", _settings.CollectionName);
            return true;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex,
                "HTTP error checking if collection exists: {CollectionName}", _settings.CollectionName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error checking if collection exists: {CollectionName}", _settings.CollectionName);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> InitializeCollectionAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            // Check if collection already exists
            if (await CollectionExistsAsync(cancellationToken).ConfigureAwait(false))
            {
                _logger.LogInformation(
                    "Collection {CollectionName} already exists, skipping initialization.",
                    _settings.CollectionName);
                return true;
            }

            var client = CreateClient();
            var url = $"collections/{_settings.CollectionName}";

            _logger.LogInformation(
                "Creating collection {CollectionName} with {Dimension} dimensions via REST.",
                _settings.CollectionName,
                _settings.VectorDimension);

            var request = new CreateCollectionRequest
            {
                vectors = new VectorParamsDto
                {
                    size = _settings.VectorDimension,
                    distance = _settings.DistanceMetric
                }
            };

            var json = JsonSerializer.Serialize(request, JsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await client.PutAsync(url, content, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                _logger.LogError(
                    "Failed to create collection {CollectionName}. Status: {StatusCode}, Body: {Body}",
                    _settings.CollectionName,
                    response.StatusCode,
                    body);
                return false;
            }

            _logger.LogInformation("Successfully created collection {CollectionName}.", _settings.CollectionName);
            return true;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex,
                "HTTP error initializing collection: {CollectionName}", _settings.CollectionName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error initializing collection: {CollectionName}", _settings.CollectionName);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<bool> UpsertProductAsync(int id, string text, float[] vector, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            _logger.LogWarning(
                "Attempted to upsert product with null or empty text for ID: {Id}", id);
            throw new ArgumentException("Text cannot be null or empty.", nameof(text));
        }

        if (vector == null || vector.Length != _settings.VectorDimension)
        {
            _logger.LogWarning(
                "Invalid vector dimension for ID {Id}. Expected {Expected}, got {Actual}",
                id,
                _settings.VectorDimension,
                vector?.Length ?? 0);
            throw new ArgumentException(
                $"Vector must have {_settings.VectorDimension} dimensions.",
                nameof(vector));
        }

        try
        {
            var client = CreateClient();
            var url = $"collections/{_settings.CollectionName}/points";

            _logger.LogDebug("Upserting product with ID: {Id} via REST.", id);

            var request = new UpsertPointsRequest
            {
                points =
                [
                    new PointDto
                    {
                        id = id,
                        vector = vector,
                        payload = new Dictionary<string, object?>
                        {
                            ["text"] = text
                        }
                    }
                ]
            };

            var json = JsonSerializer.Serialize(request, JsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await client.PutAsync(url, content, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
                _logger.LogError(
                    "Failed to upsert product with ID {Id}. Status: {StatusCode}, Body: {Body}",
                    id,
                    response.StatusCode,
                    body);
                return false;
            }

            _logger.LogDebug("Successfully upserted product with ID: {Id}", id);
            return true;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex,
                "HTTP error upserting product with ID: {Id}", id);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error upserting product with ID: {Id}", id);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<List<SearchResult>> SearchAsync(
        float[] queryVector,
        int limit = 5,
        CancellationToken cancellationToken = default)
    {
        if (queryVector == null || queryVector.Length != _settings.VectorDimension)
        {
            _logger.LogWarning(
                "Invalid query vector dimension. Expected {Expected}, got {Actual}",
                _settings.VectorDimension,
                queryVector?.Length ?? 0);
            throw new ArgumentException(
                $"Query vector must have {_settings.VectorDimension} dimensions.",
                nameof(queryVector));
        }

        if (limit <= 0)
        {
            _logger.LogWarning("Invalid limit: {Limit}. Using default value of 5", limit);
            limit = 5;
        }

        try
        {
            var client = CreateClient();
            var url = $"collections/{_settings.CollectionName}/points/search";

            _logger.LogDebug("Searching with limit: {Limit} via REST.", limit);

            var request = new SearchRequestDto
            {
                vector = queryVector,
                limit = limit,
                with_payload = true
            };

            var json = JsonSerializer.Serialize(request, JsonOptions);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            using var response = await client.PostAsync(url, content, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var searchResponse = await JsonSerializer.DeserializeAsync<SearchResponseDto>(
                stream, JsonOptions, cancellationToken).ConfigureAwait(false);

            var results = searchResponse?.result?
                .Select(point =>
                {
                    var text = point.payload is not null &&
                               point.payload.TryGetValue("text", out var textValue)
                        ? textValue?.ToString() ?? string.Empty
                        : string.Empty;

                    return new SearchResult
                    {
                        Id = point.id,
                        Text = text,
                        Score = point.score
                    };
                })
                .ToList() ?? new List<SearchResult>();

            _logger.LogDebug("Search completed. Found {Count} results.", results.Count);
            return results;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "HTTP error performing search.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error performing search.");
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<int> GetCollectionCountAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var client = CreateClient();
            var url = $"collections/{_settings.CollectionName}";

            _logger.LogDebug("Getting collection count via REST for: {CollectionName}", _settings.CollectionName);

            using var response = await client.GetAsync(url, cancellationToken).ConfigureAwait(false);
            response.EnsureSuccessStatusCode();

            var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            var collectionResponse = await JsonSerializer.DeserializeAsync<CollectionResponseDto>(
                stream, JsonOptions, cancellationToken).ConfigureAwait(false);

            var count = collectionResponse?.result?.points_count ?? 0;

            _logger.LogDebug("Collection {CollectionName} contains {Count} points.",
                _settings.CollectionName,
                count);
            return count;
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex,
                "HTTP error getting collection count for: {CollectionName}",
                _settings.CollectionName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error getting collection count for: {CollectionName}",
                _settings.CollectionName);
            throw;
        }
    }

    #region DTOs

    private sealed class CreateCollectionRequest
    {
        public required VectorParamsDto vectors { get; init; }
    }

    private sealed class VectorParamsDto
    {
        public int size { get; init; }
        public required string distance { get; init; }
    }

    private sealed class UpsertPointsRequest
    {
        public required List<PointDto> points { get; init; }
    }

    private sealed class PointDto
    {
        public int id { get; init; }
        public required float[] vector { get; init; }
        public required Dictionary<string, object?> payload { get; init; }
    }

    private sealed class SearchRequestDto
    {
        public required float[] vector { get; init; }
        public int limit { get; init; }
        public bool with_payload { get; init; }
    }

    private sealed class SearchResponseDto
    {
        public List<ScoredPointDto>? result { get; init; }
    }

    private sealed class ScoredPointDto
    {
        public int id { get; init; }
        public double score { get; init; }
        public Dictionary<string, object?>? payload { get; init; }
    }

    private sealed class CollectionResponseDto
    {
        public CollectionResultDto? result { get; init; }
    }

    private sealed class CollectionResultDto
    {
        public int points_count { get; init; }
    }

    #endregion
}


