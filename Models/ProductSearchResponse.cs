namespace VectorSearchDemo.Models;

/// <summary>
/// Represents the response from a product search operation.
/// </summary>
public record ProductSearchResponse
{
    /// <summary>
    /// Gets or sets the list of product search results.
    /// </summary>
    public required List<ProductResult> Results { get; init; }

    /// <summary>
    /// Gets or sets the total number of results found.
    /// </summary>
    public int TotalResults { get; init; }

    /// <summary>
    /// Gets or sets the original search query that was used.
    /// </summary>
    public required string Query { get; init; }
}