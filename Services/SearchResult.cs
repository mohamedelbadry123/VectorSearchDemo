namespace VectorSearchDemo.Services;

/// <summary>
/// Represents a search result from a vector database query.
/// </summary>
public record SearchResult
{
    /// <summary>
    /// Gets or sets the unique identifier of the search result.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Gets or sets the text content associated with the search result.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// Gets or sets the similarity score indicating how closely the result matches the query (0.0 to 1.0).
    /// </summary>
    public double Score { get; init; }
}
