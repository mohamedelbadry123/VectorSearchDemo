namespace VectorSearchDemo.Services;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

/// <summary>
/// Background service responsible for initializing the vector database collection
/// when the application starts.
/// </summary>
/// <param name="serviceProvider">The root service provider used to create scopes.</param>
/// <param name="logger">The logger used for diagnostic messages.</param>
/// <param name="configuration">The application configuration.</param>
public sealed class VectorDbInitializer(
    IServiceProvider serviceProvider,
    ILogger<VectorDbInitializer> logger,
    IConfiguration configuration)
    : BackgroundService
{
    private readonly IServiceProvider _serviceProvider = serviceProvider;
    private readonly ILogger<VectorDbInitializer> _logger = logger;
    private readonly IConfiguration _configuration = configuration;

    /// <summary>
    /// Executes the background initialization of the vector database collection.
    /// </summary>
    /// <param name="stoppingToken">Token used to signal service shutdown.</param>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("VectorDbInitializer starting. Waiting for application to fully start.");

        try
        {
            // Give the application a short time to finish starting up.
            await Task.Delay(TimeSpan.FromSeconds(3), stoppingToken).ConfigureAwait(false);
        }
        catch (TaskCanceledException)
        {
            _logger.LogWarning("VectorDbInitializer start delay was canceled.");
            return;
        }

        const int maxAttempts = 3;
        var attempt = 0;

        while (!stoppingToken.IsCancellationRequested && attempt < maxAttempts)
        {
            attempt++;

            try
            {
                _logger.LogInformation("VectorDbInitializer attempt {Attempt} of {MaxAttempts} to ensure collection exists.", attempt, maxAttempts);

                using var scope = _serviceProvider.CreateScope();
                var vectorDbService = scope.ServiceProvider.GetRequiredService<IVectorDatabaseService>();

                // Check if the collection already exists.
                var exists = await vectorDbService.CollectionExistsAsync(stoppingToken).ConfigureAwait(false);
                if (exists)
                {
                    _logger.LogInformation("Vector database collection already exists. Initialization is not required.");
                    return;
                }

                _logger.LogInformation("Vector database collection does not exist. Attempting initialization.");

                var initialized = await vectorDbService.InitializeCollectionAsync(stoppingToken).ConfigureAwait(false);
                if (initialized)
                {
                    _logger.LogInformation("Vector database collection initialized successfully.");
                    return;
                }

                _logger.LogWarning("Vector database collection initialization attempt {Attempt} failed without exception.", attempt);
            }
            catch (OperationCanceledException)
            {
                _logger.LogWarning("VectorDbInitializer was canceled during attempt {Attempt}.", attempt);
                return;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error during vector database initialization attempt {Attempt}.", attempt);
            }

            if (attempt < maxAttempts && !stoppingToken.IsCancellationRequested)
            {
                _logger.LogInformation("Waiting 2 seconds before retrying vector database initialization.");
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken).ConfigureAwait(false);
                }
                catch (TaskCanceledException)
                {
                    _logger.LogWarning("VectorDbInitializer retry delay was canceled.");
                    return;
                }
            }
        }

        if (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError("VectorDbInitializer failed to initialize the vector database collection after {MaxAttempts} attempts. The application will continue running.", maxAttempts);
        }
    }
}


