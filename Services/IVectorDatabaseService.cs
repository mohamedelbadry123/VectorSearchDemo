namespace VectorSearchDemo.Services;

/// <summary>
/// Provides methods for interacting with a vector database for storing and searching vector embeddings.
/// </summary>
public interface IVectorDatabaseService
{
    /// <summary>
    /// Initializes the collection in the vector database if it doesn't exist.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result indicates whether the collection was successfully initialized.</returns>
    Task<bool> InitializeCollectionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks if the collection exists in the vector database.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result indicates whether the collection exists.</returns>
    Task<bool> CollectionExistsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Upserts (inserts or updates) a product with its associated vector embedding into the vector database.
    /// </summary>
    /// <param name="id">The unique identifier of the product.</param>
    /// <param name="text">The text content associated with the product.</param>
    /// <param name="vector">The vector embedding for the product.</param>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result indicates whether the operation was successful.</returns>
    Task<bool> UpsertProductAsync(int id, string text, float[] vector, CancellationToken cancellationToken = default);

    /// <summary>
    /// Searches for similar vectors in the database using the provided query vector.
    /// </summary>
    /// <param name="queryVector">The query vector to search for similar items.</param>
    /// <param name="limit">The maximum number of results to return. Defaults to 5.</param>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains a list of search results sorted by similarity score.</returns>
    Task<List<SearchResult>> SearchAsync(float[] queryVector, int limit = 5, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the total number of items in the collection.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation. The task result contains the count of items in the collection.</returns>
    Task<int> GetCollectionCountAsync(CancellationToken cancellationToken = default);
}
