namespace VectorSearchDemo.Models;

/// <summary>
/// Represents a product search result with similarity score.
/// </summary>
public record ProductResult
{
    /// <summary>
    /// Gets or sets the unique identifier of the product.
    /// </summary>
    public int Id { get; init; }

    /// <summary>
    /// Gets or sets the name of the product.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    /// Gets or sets the description of the product.
    /// </summary>
    public required string Description { get; init; }

    /// <summary>
    /// Gets or sets the category of the product, if available.
    /// </summary>
    public string? Category { get; init; }

    /// <summary>
    /// Gets or sets the similarity score indicating how closely the product matches the search query (0.0 to 1.0).
    /// </summary>
    public double SimilarityScore { get; init; }
}