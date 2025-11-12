using Microsoft.Extensions.Http.Resilience;
using Polly;
using ResilientApp.Services;
using Serilog;
using Serilog.Sinks.Elasticsearch;

var builder = WebApplication.CreateBuilder(args);

// Configure Serilog
ConfigureSerilog();
builder.Host.UseSerilog();

// Add services to the container.

// Configure HttpClient WITHOUT retry (for comparison)
builder.Services.AddHttpClient("NoRetry", (serviceProvider, client) =>
{
    // Get the actual server URL from configuration
    var addresses = builder.Configuration["ASPNETCORE_URLS"] ?? "https://localhost:7245";
    var httpsUrl = addresses.Split(';').FirstOrDefault(a => a.StartsWith("https")) ?? "https://localhost:7245";
    client.BaseAddress = new Uri(httpsUrl);
});

// Configure HttpClient WITH retry resilience
builder.Services.AddHttpClient<ExternalApiClient>((serviceProvider, client) =>
{
    // Get the actual server URL from configuration
    var addresses = builder.Configuration["ASPNETCORE_URLS"] ?? "https://localhost:7245";
    var httpsUrl = addresses.Split(';').FirstOrDefault(a => a.StartsWith("https")) ?? "https://localhost:7245";
    client.BaseAddress = new Uri(httpsUrl);
})
.AddResilienceHandler("retry-pipeline", (resiliencePipelineBuilder, context) =>
{
    var logger = context.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    resiliencePipelineBuilder.AddRetry(new HttpRetryStrategyOptions
    {
        MaxRetryAttempts = 3,
        BackoffType = DelayBackoffType.Exponential,
        UseJitter = true,
        Delay = TimeSpan.FromSeconds(1),
        OnRetry = args =>
        {
            logger.LogWarning(
                "🔄 RETRY Attempt {Attempt} after {Delay}ms delay. Reason: {Outcome}",
                args.AttemptNumber,
                args.RetryDelay.TotalSeconds,
                args.Outcome.Result?.StatusCode);
            return ValueTask.CompletedTask;
        }
    });
});

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();

void ConfigureSerilog()
{
    var environment = Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production";
    var configuration = new ConfigurationBuilder()
        .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
        .AddJsonFile($"appsettings.{environment}.json", optional: true)
        .Build();

    var elasticsearchUri = configuration["Elasticsearch:Uri"] ?? "http://localhost:9200";
    var indexFormat = configuration["Elasticsearch:IndexFormat"] ?? "resilientapp-logs-{0:yyyy.MM.dd}";

    Log.Logger = new LoggerConfiguration()
        .Enrich.FromLogContext()
        .Enrich.WithMachineName()
        .Enrich.WithEnvironmentName()
        .Enrich.WithProperty("Application", "ResilientApp")
        .WriteTo.Console(outputTemplate: "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} {Properties:j}{NewLine}{Exception}")
        .WriteTo.Elasticsearch(new ElasticsearchSinkOptions(new Uri(elasticsearchUri))
        {
            AutoRegisterTemplate = true,
            IndexFormat = indexFormat,
            NumberOfShards = 2,
            NumberOfReplicas = 1,
            EmitEventFailure = EmitEventFailureHandling.WriteToSelfLog,
            FailureCallback = (logEvent, ex) => Console.WriteLine($"Unable to submit event: {logEvent.MessageTemplate}, Exception: {ex?.Message}"),
            MinimumLogEventLevel = Serilog.Events.LogEventLevel.Information
        })
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", Serilog.Events.LogEventLevel.Warning)
        .MinimumLevel.Override("System", Serilog.Events.LogEventLevel.Warning)
        .CreateLogger();

    Log.Information("Application starting up...");
}
