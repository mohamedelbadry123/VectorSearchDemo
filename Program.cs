using VectorSearchDemo.Configuration;
using VectorSearchDemo.Services;

var builder = WebApplication.CreateBuilder(args);

// -----------------------------------------------------------
// Configure options
// -----------------------------------------------------------
builder.Services.Configure<VectorDatabaseSettings>(builder.Configuration.GetSection("VectorDatabase"));

// -----------------------------------------------------------
// Add services to the container
// -----------------------------------------------------------
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// Register HTTP clients
builder.Services.AddHttpClient();

// Register application services
builder.Services.AddSingleton<IEmbeddingService, OpenAIEmbeddingService>();
builder.Services.AddSingleton<IVectorDatabaseService, QdrantVectorService>();
builder.Services.AddScoped<ProductSeeder>();
builder.Services.AddHostedService<VectorDbInitializer>();

// -----------------------------------------------------------
// Configure CORS (development)
// -----------------------------------------------------------
const string DevCorsPolicy = "DevCorsPolicy";
builder.Services.AddCors(options =>
{
    options.AddPolicy(DevCorsPolicy, policy =>
    {
        policy
            .AllowAnyOrigin()
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

// -----------------------------------------------------------
// Configure the HTTP request pipeline
// -----------------------------------------------------------
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();

    app.UseCors(DevCorsPolicy);
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
