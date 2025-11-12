namespace ResilientApp.Services;

/// <summary>
/// Client for timeout demo - calls the slow endpoint
/// </summary>
public class TimeoutDemoClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<TimeoutDemoClient> _logger;

    public TimeoutDemoClient(HttpClient httpClient, ILogger<TimeoutDemoClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Call the slow endpoint (takes 10 seconds to respond)
    /// </summary>
    public async Task<string> CallSlowServiceAsync()
    {
        _logger.LogInformation("Attempting to call SLOW service (10 second response time)...");
        
        try
        {
            var response = await _httpClient.GetAsync("/api/MockExternalApi/slow");
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("✅ Slow service call succeeded (took full 10 seconds)");
                return content;
            }
            else
            {
                _logger.LogWarning("Slow service call failed with status {StatusCode}", response.StatusCode);
                throw new HttpRequestException($"Service failed with status {response.StatusCode}");
            }
        }
        catch (TaskCanceledException ex)
        {
            _logger.LogWarning("⏱️ TIMEOUT! Request was cancelled after configured timeout period");
            throw new TimeoutException("Request timed out - service took too long to respond", ex);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling SLOW service");
            throw;
        }
    }
}
