namespace ResilientApp.Services;

/// <summary>
/// Client for circuit breaker demo - calls the failing endpoint
/// </summary>
public class CircuitBreakerDemoClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CircuitBreakerDemoClient> _logger;

    public CircuitBreakerDemoClient(HttpClient httpClient, ILogger<CircuitBreakerDemoClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Call the endpoint that's always down (for circuit breaker demo)
    /// </summary>
    public async Task<string> CallDownServiceAsync()
    {
        _logger.LogInformation("Attempting to call DOWN service...");
        
        try
        {
            var response = await _httpClient.GetAsync("/api/MockExternalApi/down");
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("Service call succeeded (unexpected!)");
                return content;
            }
            else
            {
                _logger.LogWarning("Service call failed with status {StatusCode}", response.StatusCode);
                throw new HttpRequestException($"Service failed with status {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling DOWN service");
            throw;
        }
    }

    /// <summary>
    /// Call the healthy endpoint (to demonstrate circuit closing)
    /// </summary>
    public async Task<string> CallHealthyServiceAsync()
    {
        _logger.LogInformation("Attempting to call HEALTHY service...");
        
        try
        {
            var response = await _httpClient.GetAsync("/api/MockExternalApi/healthy");
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("✅ Healthy service call succeeded");
                return content;
            }
            else
            {
                _logger.LogWarning("Healthy service call failed with status {StatusCode}", response.StatusCode);
                throw new HttpRequestException($"Service failed with status {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling HEALTHY service");
            throw;
        }
    }
}
