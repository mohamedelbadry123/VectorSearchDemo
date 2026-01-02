namespace VectorSearchDemo.Services;

/// <summary>
/// Provides methods for generating text embeddings.
/// </summary>
public interface IEmbeddingService
{
    /// <summary>
    /// Generates an embedding vector for the given text.
    /// </summary>
    /// <param name="text">The input text to generate an embedding for.</param>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the embedding vector as a float array.</returns>
    Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default);
}
