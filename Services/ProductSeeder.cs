namespace VectorSearchDemo.Services;

using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using VectorSearchDemo.Models;

/// <summary>
/// Seeds a predefined set of <see cref="Product"/> items into the vector database.
/// </summary>
public sealed class ProductSeeder(
    IEmbeddingService embeddingService,
    IVectorDatabaseService vectorDatabaseService,
    ILogger<ProductSeeder> logger)
{
    private readonly IEmbeddingService _embeddingService = embeddingService
        ?? throw new ArgumentNullException(nameof(embeddingService));

    private readonly IVectorDatabaseService _vectorDatabaseService = vectorDatabaseService
        ?? throw new ArgumentNullException(nameof(vectorDatabaseService));

    private readonly ILogger<ProductSeeder> _logger = logger
        ?? throw new ArgumentNullException(nameof(logger));

    /// <summary>
    /// Gets the predefined list of laptop products to seed.
    /// </summary>
    /// <remarks>
    /// The IDs are stable and can be used as primary keys in the vector database.
    /// </remarks>
    private static readonly IReadOnlyList<Product> Products =
    [
        // Budget Laptops
        new()
        {
            Id = 1,
            Name = "Dell Inspiron 15",
            Description = "Affordable laptop perfect for students with AMD Ryzen 5 processor, 8GB RAM, ideal for everyday tasks and online classes",
            Category = "Budget Laptop"
        },
        new()
        {
            Id = 2,
            Name = "HP Pavilion 14",
            Description = "Budget-friendly notebook with Intel Core i5, great for college work, lightweight and portable design",
            Category = "Budget Laptop"
        },
        new()
        {
            Id = 3,
            Name = "Lenovo IdeaPad 3",
            Description = "Cheap computer for basic computing needs, perfect for students on tight budget, decent battery life",
            Category = "Budget Laptop"
        },
        new()
        {
            Id = 4,
            Name = "Acer Aspire 5",
            Description = "Entry-level laptop with good value, suitable for homework and web browsing, affordable price point",
            Category = "Budget Laptop"
        },
        new()
        {
            Id = 5,
            Name = "ASUS VivoBook 15",
            Description = "Student-friendly laptop with slim design, good for note-taking and research projects",
            Category = "Budget Laptop"
        },

        // Gaming Laptops
        new()
        {
            Id = 6,
            Name = "ASUS ROG Strix G16",
            Description = "High-performance gaming laptop with RTX 4070 GPU, 16GB RAM, RGB keyboard, perfect for AAA games",
            Category = "Gaming Laptop"
        },
        new()
        {
            Id = 7,
            Name = "MSI Katana 15",
            Description = "Gaming computer with powerful NVIDIA RTX 4060 graphics, 144Hz display for competitive gaming",
            Category = "Gaming Laptop"
        },
        new()
        {
            Id = 8,
            Name = "Alienware m15 R7",
            Description = "Premium gaming machine with Intel i9 processor, liquid cooling, designed for serious gamers",
            Category = "Gaming Laptop"
        },
        new()
        {
            Id = 9,
            Name = "Lenovo Legion 5 Pro",
            Description = "Mid-range gaming laptop with excellent cooling, AMD Ryzen 7, great for streaming",
            Category = "Gaming Laptop"
        },
        new()
        {
            Id = 10,
            Name = "Razer Blade 15",
            Description = "Sleek gaming ultrabook with high refresh rate, portable yet powerful for gaming on the go",
            Category = "Gaming Laptop"
        },

        // Business Laptops
        new()
        {
            Id = 11,
            Name = "ThinkPad X1 Carbon",
            Description = "Professional ultrabook for business travelers, 14-inch display, enterprise security features, long battery life",
            Category = "Business Laptop"
        },
        new()
        {
            Id = 12,
            Name = "Dell Latitude 7430",
            Description = "Enterprise laptop with military-grade durability, TPM security chip for corporate environments",
            Category = "Business Laptop"
        },
        new()
        {
            Id = 13,
            Name = "HP EliteBook 840",
            Description = "Business computer with advanced security, video conferencing features, premium build quality",
            Category = "Business Laptop"
        },
        new()
        {
            Id = 14,
            Name = "Microsoft Surface Laptop 5",
            Description = "Professional device for executives, touchscreen display, elegant design for meetings",
            Category = "Business Laptop"
        },
        new()
        {
            Id = 15,
            Name = "Lenovo ThinkBook 14",
            Description = "Small business laptop with modern features, affordable yet professional appearance",
            Category = "Business Laptop"
        }
    ];

    /// <summary>
    /// Seeds the predefined set of products into the vector database.
    /// </summary>
    /// <param name="cancellationToken">A cancellation token to cancel the operation.</param>
    /// <returns>
    /// A task that represents the asynchronous operation.
    /// The task result contains the number of products that were successfully seeded.
    /// </returns>
    public async Task<int> SeedProductsAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting product seeding. Total products to seed: {Count}.", Products.Count);

        // Ensure the collection exists before seeding.
        if (!await EnsureCollectionExistsAsync(cancellationToken).ConfigureAwait(false))
        {
            _logger.LogWarning("Vector collection could not be initialized. Aborting product seeding.");
            return 0;
        }

        var successCount = 0;

        foreach (var product in Products)
        {
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                var combinedText = $"{product.Name} - {product.Description}";

                _logger.LogInformation(
                    "Generating embedding for product {ProductId}: {ProductName}.",
                    product.Id,
                    product.Name);

                var embedding = await _embeddingService
                    .GetEmbeddingAsync(combinedText, cancellationToken)
                    .ConfigureAwait(false);

                if (!ValidateEmbedding(embedding))
                {
                    _logger.LogError(
                        "Embedding for product {ProductId} ({ProductName}) is null or empty. Skipping.",
                        product.Id,
                        product.Name);
                    continue;
                }

                _logger.LogInformation(
                    "Upserting product {ProductId}: {ProductName} into vector database.",
                    product.Id,
                    product.Name);

                var upserted = await _vectorDatabaseService
                    .UpsertProductAsync(product.Id, combinedText, embedding, cancellationToken)
                    .ConfigureAwait(false);

                if (!upserted)
                {
                    _logger.LogError(
                        "Vector database upsert failed for product {ProductId}: {ProductName}.",
                        product.Id,
                        product.Name);
                    continue;
                }

                successCount++;
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning(
                    "Product seeding was canceled while processing product {ProductId}: {ProductName}.",
                    product.Id,
                    product.Name);
                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error while seeding product {ProductId}: {ProductName}. Continuing with remaining products.",
                    product.Id,
                    product.Name);
            }
        }

        _logger.LogInformation(
            "Completed product seeding. Successfully seeded {SuccessCount} out of {TotalCount} products.",
            successCount,
            Products.Count);

        return successCount;
    }

    private async Task<bool> EnsureCollectionExistsAsync(CancellationToken cancellationToken)
    {
        try
        {
            var exists = await _vectorDatabaseService
                .CollectionExistsAsync(cancellationToken)
                .ConfigureAwait(false);

            if (exists)
            {
                _logger.LogDebug("Vector collection already exists.");
                return true;
            }

            _logger.LogInformation("Vector collection does not exist. Attempting initialization.");

            var created = await _vectorDatabaseService
                .InitializeCollectionAsync(cancellationToken)
                .ConfigureAwait(false);

            if (!created)
            {
                _logger.LogError("Failed to initialize vector collection.");
            }
            else
            {
                _logger.LogInformation("Vector collection initialized successfully.");
            }

            return created;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Collection existence/initialization check was canceled.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while ensuring vector collection exists.");
            return false;
        }
    }

    private static bool ValidateEmbedding([NotNullWhen(true)] float[]? embedding) =>
        embedding is { Length: > 0 };
}


