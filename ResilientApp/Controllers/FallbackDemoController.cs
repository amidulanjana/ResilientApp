using Microsoft.AspNetCore.Mvc;
using ResilientApp.Services;

namespace ResilientApp.Controllers;

/// <summary>
/// Demo controller to show Fallback pattern in action
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class FallbackDemoController : ControllerBase
{
    private readonly FallbackDemoClient _fallbackClient;
    private readonly ILogger<FallbackDemoController> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public FallbackDemoController(
        FallbackDemoClient fallbackClient,
        ILogger<FallbackDemoController> logger,
        IHttpClientFactory httpClientFactory)
    {
        _fallbackClient = fallbackClient;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// WITHOUT Fallback - Returns error when service fails
    /// This shows the problem: User gets an error page
    /// </summary>
    [HttpGet("without-fallback")]
    public async Task<IActionResult> WithoutFallback()
    {
        var startTime = DateTime.UtcNow;
        
        try
        {
            _logger.LogInformation("Calling service WITHOUT fallback protection...");
            
            var httpClient = _httpClientFactory.CreateClient("NoRetry");
            var response = await httpClient.GetAsync("/api/MockExternalApi/down");

            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return Ok(new
                {
                    status = "Success",
                    message = "Service responded",
                    data = content,
                    durationMs = duration
                });
            }
            else
            {
                _logger.LogError("❌ Service failed - User sees ERROR (no fallback)", duration);
                return StatusCode((int)response.StatusCode, new
                {
                    status = "Error",
                    message = "Service is down. WITHOUT fallback, user sees this error.",
                    durationMs = duration,
                    userExperience = "😢 Broken page - user is frustrated"
                });
            }
        }
        catch (Exception ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            _logger.LogError(ex, "❌ Request failed");
            return StatusCode(500, new
            {
                status = "Error",
                message = ex.Message,
                durationMs = duration,
                userExperience = "😢 Error page - user leaves the site"
            });
        }
    }

    /// <summary>
    /// WITH Fallback - Returns hardcoded fallback data when service fails
    /// User sees SOMETHING instead of an error
    /// 
    /// DEMO FLOW:
    /// 1. Call /with-fallback when service is down
    /// 2. Fallback returns hardcoded data instead of error
    /// 3. Compare with /without-fallback to see the difference
    /// </summary>
    [HttpGet("with-fallback")]
    public async Task<IActionResult> WithFallback()
    {
        var startTime = DateTime.UtcNow;

        try
        {
            _logger.LogInformation("Calling service WITH fallback protection...");
            
            var result = await _fallbackClient.CallDownServiceAsync();
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            
            // If we get here, fallback returned data
            _logger.LogInformation("✅ Returned data (from fallback) after {Duration}ms", duration);
            return Ok(new
            {
                status = "Success (Fallback)",
                data = result,
                durationMs = duration,
            });
        }
        catch (Exception ex)
        {
            // This shouldn't happen if fallback is working
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            
            _logger.LogError(ex, "❌ Fallback also failed (unexpected)");
            return StatusCode(503, new
            {
                status = "Failed",
                message = "Both service and fallback failed (unexpected)",
                error = ex.Message,
                durationMs = duration
            });
        }
    }
}
