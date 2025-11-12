namespace ResilientApp.Services;

/// <summary>
/// Client to call the mock external API
/// </summary>
public class ExternalApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<ExternalApiClient> _logger;

    public ExternalApiClient(HttpClient httpClient, ILogger<ExternalApiClient> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    /// <summary>
    /// Call the unreliable external API
    /// </summary>
    public async Task<string> GetWeatherDataAsync()
    {
        _logger.LogInformation("Calling external API...");
        
        try
        {
            var response = await _httpClient.GetAsync("/api/MockExternalApi/unreliable");
            
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("External API call succeeded");
                return content;
            }
            else
            {
                _logger.LogWarning("External API call failed with status {StatusCode}", response.StatusCode);
                throw new HttpRequestException($"External API failed with status {response.StatusCode}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error calling external API");
            throw;
        }
    }
}
