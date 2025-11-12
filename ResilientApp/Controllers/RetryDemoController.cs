using Microsoft.AspNetCore.Mvc;
using ResilientApp.Services;

namespace ResilientApp.Controllers;

/// <summary>
/// Demo controller to show retry pattern in action
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class RetryDemoController : ControllerBase
{
    private readonly ExternalApiClient _externalApiClient;
    private readonly ILogger<RetryDemoController> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public RetryDemoController(
        ExternalApiClient externalApiClient, 
        ILogger<RetryDemoController> logger,
        IHttpClientFactory httpClientFactory)
    {
        _externalApiClient = externalApiClient;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// WITHOUT Retry - Fails immediately if external API fails
    /// Call this first to see the problem
    /// </summary>
    [HttpGet("without-retry")]
    public async Task<IActionResult> WithoutRetry()
    {
        try
        {
            // Direct call without retry - uses plain HttpClient
            var httpClient = _httpClientFactory.CreateClient("NoRetry");
            var response = await httpClient.GetAsync("/api/MockExternalApi/unreliable");

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("✅ Request succeeded on first attempt");
                return Ok(new
                {
                    status = "Success",
                    message = "Got data on first try",
                    data = content,
                    attempts = 1
                });
            }
            else
            {
                _logger.LogError("❌ Request failed - No retry attempted");
                return StatusCode((int)response.StatusCode, new
                {
                    status = "Failed",
                    message = "External API failed and no retry was attempted",
                    statusCode = response.StatusCode
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Request failed with exception");
            return StatusCode(500, new
            {
                status = "Error",
                message = ex.Message
            });
        }
    }

    /// <summary>
    /// WITH Retry - Automatically retries on failure (up to 3 times)
    /// Call this to see retry in action
    /// </summary>
    [HttpGet("with-retry")]
    public async Task<IActionResult> WithRetry()
    {
        try
        {
            // This uses the HttpClient configured with retry resilience
            var result = await _externalApiClient.GetWeatherDataAsync();
            
            _logger.LogInformation("✅ Request eventually succeeded (check logs to see retry attempts)");
            return Ok(new
            {
                status = "Success",
                message = "Got data (possibly after retries - check logs)",
                data = result,
                note = "Check the console logs to see retry attempts"
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ Request failed after all retry attempts");
            return StatusCode(500, new
            {
                status = "Failed",
                message = "External API failed even after retries",
                error = ex.Message
            });
        }
    }

    /// <summary>
    /// Reset the mock API counter
    /// </summary>
    [HttpPost("reset")]
    public async Task<IActionResult> Reset()
    {
        var httpClient = _httpClientFactory.CreateClient("NoRetry");
        await httpClient.PostAsync("/api/MockExternalApi/reset", null);
        return Ok(new { message = "Counter reset. Try the demo endpoints again!" });
    }
}
