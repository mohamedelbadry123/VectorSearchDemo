using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.SemanticKernel.Connectors.OpenAI;

namespace VectorSearchDemo.Services;

/// <summary>
/// Service for generating text embeddings using OpenAI's text-embedding-3-small model via Semantic Kernel.
/// </summary>
/// <param name="configuration">Configuration provider to read OpenAI API key.</param>
/// <param name="logger">Logger instance for logging operations.</param>
public class OpenAIEmbeddingService(IConfiguration configuration, ILogger<OpenAIEmbeddingService> logger) : IEmbeddingService
{
    private readonly IConfiguration _configuration = configuration;
    private readonly ILogger<OpenAIEmbeddingService> _logger = logger;
    private const int EmbeddingDimension = 1536;
    private const string ModelName = "text-embedding-3-small";

    /// <inheritdoc />
    public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            _logger.LogWarning("Attempted to generate embedding for null or empty text");
            throw new ArgumentException("Text cannot be null or empty.", nameof(text));
        }

        try
        {
            _logger.LogDebug("Generating embedding for text of length {TextLength}", text.Length);

            var apiKey = _configuration["VectorDatabase:OpenAIApiKey"];
            if (string.IsNullOrWhiteSpace(apiKey))
            {
                _logger.LogError("OpenAI API key is not configured");
                throw new InvalidOperationException("OpenAI API key is not configured. Please set VectorDatabase:OpenAIApiKey in appsettings.json");
            }

            // Use OpenAI's embedding generation service directly, without relying on Kernel DI
            var embeddingService = new OpenAITextEmbeddingGenerationService(ModelName, apiKey);

            // Generate embeddings for a single input by using the batch API.
            // The GenerateEmbeddingsAsync signature is (IEnumerable<string>, Kernel? kernel = null, CancellationToken cancellationToken = default)
            var embeddings = await embeddingService
                .GenerateEmbeddingsAsync(new List<string> { text }, kernel: null, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            if (embeddings is null || embeddings.Count == 0)
            {
                _logger.LogError("Received null or empty embedding from OpenAI.");
                throw new InvalidOperationException("Failed to generate a valid embedding.");
            }

            var vector = embeddings[0].ToArray();

            if (vector.Length != EmbeddingDimension)
            {
                _logger.LogWarning("Embedding dimension mismatch. Expected {Expected}, got {Actual}", EmbeddingDimension, vector.Length);
            }

            _logger.LogDebug("Successfully generated embedding with dimension {Dimension}", vector.Length);

            return vector;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating embedding for text");
            throw;
        }
    }
}
