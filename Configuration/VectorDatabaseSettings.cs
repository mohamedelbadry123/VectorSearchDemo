namespace VectorSearchDemo.Configuration;

/// <summary>
/// Configuration settings for vector database operations using Qdrant.
/// </summary>
public class VectorDatabaseSettings
{
    /// <summary>
    /// Gets or sets the URL of the Qdrant server.
    /// </summary>
    public required string QdrantUrl { get; set; }

    /// <summary>
    /// Gets or sets the name of the collection to use in Qdrant.
    /// </summary>
    public required string CollectionName { get; set; }

    /// <summary>
    /// Gets or sets the OpenAI API key for generating embeddings.
    /// </summary>
    public required string OpenAIApiKey { get; set; }

    /// <summary>
    /// Gets or sets the dimension of the vectors. Defaults to 1536 (OpenAI text-embedding-3-small).
    /// </summary>
    public int VectorDimension { get; set; } = 1536;

    /// <summary>
    /// Gets or sets the distance metric to use for vector similarity search. Defaults to "Cosine".
    /// </summary>
    public string DistanceMetric { get; set; } = "Cosine";
}
