namespace VectorSearchDemo.Controllers;

using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using VectorSearchDemo.Configuration;
using VectorSearchDemo.Models;
using VectorSearchDemo.Services;

/// <summary>
/// Provides endpoints for working with products and vector-based search.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public sealed class ProductsController(
    IEmbeddingService embeddingService,
    IVectorDatabaseService vectorDatabaseService,
    ProductSeeder productSeeder,
    ILogger<ProductsController> logger,
    IOptions<VectorDatabaseSettings> vectorDatabaseOptions)
    : ControllerBase
{
    private readonly IEmbeddingService _embeddingService = embeddingService;
    private readonly IVectorDatabaseService _vectorDatabaseService = vectorDatabaseService;
    private readonly ProductSeeder _productSeeder = productSeeder;
    private readonly ILogger<ProductsController> _logger = logger;
    private readonly VectorDatabaseSettings _vectorDatabaseSettings = vectorDatabaseOptions.Value;

    /// <summary>
    /// Gets the health status of the Vector Search API and basic collection information.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>
    /// A 200 OK response with a message and current collection count, or a 500 error if the check fails.
    /// </returns>
    [HttpGet("health")]
    public async Task<ActionResult<object>> GetHealthAsync(CancellationToken cancellationToken)
    {
        try
        {
            var count = await _vectorDatabaseService.GetCollectionCountAsync(cancellationToken)
                .ConfigureAwait(false);

            return Ok(new
            {
                message = "Vector Search API is running",
                collectionCount = count
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Health check request was canceled.");
            return BadRequest(new
            {
                message = "Health check was canceled by the client."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while checking Vector Search API health.");
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                message = "An error occurred while checking API health.",
                error = ex.Message
            });
        }
    }

    /// <summary>
    /// Seeds the predefined set of products into the vector database.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>
    /// A 200 OK response with seeding result details, or a 500 error if seeding fails.
    /// </returns>
    [HttpPost("seed")]
    public async Task<ActionResult<object>> SeedProductsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var count = await _productSeeder.SeedProductsAsync(cancellationToken)
                .ConfigureAwait(false);

            return Ok(new
            {
                success = true,
                count,
                message = $"Successfully seeded {count} products"
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Product seeding request was canceled.");
            return BadRequest(new
            {
                success = false,
                message = "Product seeding was canceled by the client."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while seeding products.");
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                success = false,
                message = "Failed to seed products.",
                error = ex.Message
            });
        }
    }

    /// <summary>
    /// Searches for products using vector similarity based on the provided query.
    /// </summary>
    /// <param name="request">The search request containing the query text and optional result limit.</param>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>
    /// A 200 OK response with search results, 400 for validation errors, or 500 for unexpected errors.
    /// </returns>
    [HttpPost("search")]
    public async Task<ActionResult<ProductSearchResponse>> SearchProductsAsync(
        [FromBody] ProductSearchRequest request,
        CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return ValidationProblem(ModelState);
        }

        try
        {
            var embedding = await _embeddingService
                .GetEmbeddingAsync(request.Query, cancellationToken)
                .ConfigureAwait(false);

            var searchResults = await _vectorDatabaseService
                .SearchAsync(embedding, request.Limit, cancellationToken)
                .ConfigureAwait(false);

            var products = searchResults
                .Select(MapToProductResult)
                .ToList();

            var response = new ProductSearchResponse
            {
                Results = products,
                TotalResults = products.Count,
                Query = request.Query
            };

            return Ok(response);
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid search request for query: {Query}", request.Query);
            return BadRequest(new
            {
                message = "Invalid search request.",
                error = ex.Message
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Product search request was canceled for query: {Query}", request.Query);
            return BadRequest(new
            {
                message = "Product search was canceled by the client."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error while searching for products with query: {Query}", request.Query);
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                message = "An error occurred while searching for products.",
                error = ex.Message
            });
        }
    }

    /// <summary>
    /// Gets information about the underlying vector collection used for product search.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>
    /// A 200 OK response with collection name and point count, or a 500 error if retrieval fails.
    /// </returns>
    [HttpGet("collection/info")]
    public async Task<ActionResult<object>> GetCollectionInfoAsync(CancellationToken cancellationToken)
    {
        try
        {
            var count = await _vectorDatabaseService
                .GetCollectionCountAsync(cancellationToken)
                .ConfigureAwait(false);

            return Ok(new
            {
                collectionName = _vectorDatabaseSettings.CollectionName,
                collectionCount = count
            });
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Collection info request was canceled.");
            return BadRequest(new
            {
                message = "Collection info request was canceled by the client."
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while retrieving collection info.");
            return StatusCode(StatusCodes.Status500InternalServerError, new
            {
                message = "An error occurred while retrieving collection information.",
                error = ex.Message
            });
        }
    }

    private static ProductResult MapToProductResult(SearchResult result)
    {
        const string Separator = " - ";
        var text = result.Text ?? string.Empty;

        string name;
        string description;

        var index = text.IndexOf(Separator, StringComparison.Ordinal);
        if (index > 0)
        {
            name = text[..index];
            description = text[(index + Separator.Length)..];
        }
        else
        {
            name = text;
            description = string.Empty;
        }

        return new ProductResult
        {
            Id = result.Id,
            Name = name,
            Description = description,
            Category = null,
            SimilarityScore = result.Score
        };
    }
}


