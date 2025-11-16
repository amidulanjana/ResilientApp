using Microsoft.Extensions.Http.Resilience;
using Polly;
using Polly.Fallback;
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

//###### RETRY #########//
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
        UseJitter = false,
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


//###### CIRCUIT BREAKER #########//
// Configure HttpClient WITH Circuit Breaker resilience
builder.Services.AddHttpClient<CircuitBreakerDemoClient>((serviceProvider, client) =>
{
    // Get the actual server URL from configuration
    var addresses = builder.Configuration["ASPNETCORE_URLS"] ?? "https://localhost:7245";
    var httpsUrl = addresses.Split(';').FirstOrDefault(a => a.StartsWith("https")) ?? "https://localhost:7245";
    client.BaseAddress = new Uri(httpsUrl);
})
.AddResilienceHandler("circuit-breaker-pipeline", (resiliencePipelineBuilder, context) =>
{
    var logger = context.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    resiliencePipelineBuilder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
    {
        // Circuit opens when 50% of requests fail
        FailureRatio = 0.5,
        // Need at least 5 requests before circuit can open
        MinimumThroughput = 5,
        // Monitor failures over 10 second window
        SamplingDuration = TimeSpan.FromSeconds(10),
        // Stay open for 5 seconds before trying again
        BreakDuration = TimeSpan.FromSeconds(5),
        // Log state changes
        OnOpened = args =>
        {
            logger.LogError(
                "🔴 CIRCUIT BREAKER OPENED! Too many failures. Will stay open for {BreakDuration}s",
                args.BreakDuration.TotalSeconds);
            return ValueTask.CompletedTask;
        },
        
        OnClosed = args =>
        {
            logger.LogInformation(
                "🟢 CIRCUIT BREAKER CLOSED! Service is healthy again");
            return ValueTask.CompletedTask;
        },
        
        OnHalfOpened = args =>
        {
            logger.LogWarning(
                "🟡 CIRCUIT BREAKER HALF-OPEN! Testing if service recovered...");
            return ValueTask.CompletedTask;
        }
    });
});


//###### TIMEOUT #########//
// Configure HttpClient WITH Timeout resilience
builder.Services.AddHttpClient<TimeoutDemoClient>((serviceProvider, client) =>
{
    // Get the actual server URL from configuration
    var addresses = builder.Configuration["ASPNETCORE_URLS"] ?? "https://localhost:7245";
    var httpsUrl = addresses.Split(';').FirstOrDefault(a => a.StartsWith("https")) ?? "https://localhost:7245";
    client.BaseAddress = new Uri(httpsUrl);
})
.AddResilienceHandler("timeout-pipeline", (resiliencePipelineBuilder, context) =>
{
    var logger = context.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    resiliencePipelineBuilder.AddTimeout(new HttpTimeoutStrategyOptions
    {
        // If response takes longer than 2 seconds, cancel it
        Timeout = TimeSpan.FromSeconds(2),
        // Log timeout events
        OnTimeout = args =>
        {
            logger.LogWarning(
                "⏱️ TIMEOUT! Request took longer than {Timeout}s and was cancelled",
                args.Timeout.TotalSeconds);
            return ValueTask.CompletedTask;
        }
    });
});


//###### FALLBACK #########//
// Configure HttpClient WITH Fallback resilience
builder.Services.AddHttpClient<FallbackDemoClient>((serviceProvider, client) =>
{
    // Get the actual server URL from configuration
    var addresses = builder.Configuration["ASPNETCORE_URLS"] ?? "https://localhost:7245";
    var httpsUrl = addresses.Split(';').FirstOrDefault(a => a.StartsWith("https")) ?? "https://localhost:7245";
    client.BaseAddress = new Uri(httpsUrl);
})
.AddResilienceHandler("fallback-pipeline", (resiliencePipelineBuilder, context) =>
{
    var logger = context.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    // Fallback strategy - return hardcoded fallback data when service fails
    resiliencePipelineBuilder.AddFallback(new FallbackStrategyOptions<HttpResponseMessage>
    {
        // When to trigger fallback
        ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
            .Handle<HttpRequestException>()
            .Handle<TaskCanceledException>()
            .HandleResult(response => !response.IsSuccessStatusCode),
        
        // What to return as fallback
        FallbackAction = args =>
        {
            logger.LogWarning("🔄 FALLBACK triggered! Returning hardcoded fallback data");
            
            // Return hardcoded fallback data
            var fallbackData = System.Text.Json.JsonSerializer.Serialize(new
            {
                Name= "Joe Doe",
                Age = 30,
                Address = "123 Main St, Anytown, USA",
            });
            
            logger.LogInformation("📋 Returning FALLBACK data");
            var response = new HttpResponseMessage(System.Net.HttpStatusCode.OK)
            {
                Content = new StringContent(fallbackData, System.Text.Encoding.UTF8, "application/json")
            };
            return ValueTask.FromResult(Outcome.FromResult(response));
        },
        
        OnFallback = args =>
        {
            logger.LogWarning("⚠️ Fallback executed - service unavailable, using fallback data");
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
