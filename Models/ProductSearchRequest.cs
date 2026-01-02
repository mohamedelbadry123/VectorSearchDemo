namespace VectorSearchDemo.Models;

/// <summary>
/// Represents a request to search for products using vector similarity.
/// </summary>
public record ProductSearchRequest
{
    /// <summary>
    /// Gets or sets the search query text to find similar products.
    /// </summary>
    public required string Query { get; init; }

    /// <summary>
    /// Gets or sets the maximum number of results to return. Defaults to 5.
    /// </summary>
    public int Limit { get; init; } = 5;
}