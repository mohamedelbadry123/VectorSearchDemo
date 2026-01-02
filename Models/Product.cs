namespace VectorSearchDemo.Models;

/// <summary>
/// Represents a product entity with basic information and metadata.
/// </summary>
public class Product
{
    /// <summary>
    /// Gets or sets the unique identifier of the product.
    /// </summary>
    public int Id { get; set; }

    /// <summary>
    /// Gets or sets the name of the product.
    /// </summary>
    public required string Name { get; set; }

    /// <summary>
    /// Gets or sets the description of the product.
    /// </summary>
    public required string Description { get; set; }

    /// <summary>
    /// Gets or sets the category of the product, if available.
    /// </summary>
    public string? Category { get; set; }

    /// <summary>
    /// Gets or sets the date and time when the product was created, in UTC.
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
