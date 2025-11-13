namespace ResilientApp.Services;

/// <summary>
/// Client for fallback demo - calls service with fallback protection
/// </summary>
public class FallbackDemoClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<FallbackDemoClient> _logger;

    public FallbackDemoClient(
        HttpClient httpClient, 
        ILogger<FallbackDemoClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Call healthy endpoint
    /// </summary>
    public async Task<string> CallHealthyServiceAsync()
    {
        _logger.LogInformation("Attempting to call healthy service...");
        
        try
        {
            var response = await _httpClient.GetAsync("/api/MockExternalApi/healthy");
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("✅ Service call succeeded");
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
            _logger.LogError(ex, "Error calling service");
            throw;
        }
    }

    /// <summary>
    /// Call service that's down - will trigger fallback
    /// </summary>
    public async Task<string> CallDownServiceAsync()
    {
        _logger.LogInformation("Attempting to call down service (will fail)...");
        
        try
        {
            var response = await _httpClient.GetAsync("/api/MockExternalApi/down");
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("✅ Service call succeeded (unexpected!)");
                return content;
            }
            else
            {
                _logger.LogWarning("Service call failed with status {StatusCode} - fallback will handle this", response.StatusCode);
                throw new HttpRequestException($"Service failed with status {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling service - fallback will handle this");
            throw;
        }
    }
}
