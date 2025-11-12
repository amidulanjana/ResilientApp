using Microsoft.AspNetCore.Mvc;
using ResilientApp.Services;

namespace ResilientApp.Controllers;

/// <summary>
/// Demo controller to show Timeout pattern in action
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class TimeoutDemoController : ControllerBase
{
    private readonly TimeoutDemoClient _timeoutClient;
    private readonly ILogger<TimeoutDemoController> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public TimeoutDemoController(
        TimeoutDemoClient timeoutClient,
        ILogger<TimeoutDemoController> logger,
        IHttpClientFactory httpClientFactory)
    {
        _timeoutClient = timeoutClient;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// WITHOUT Timeout - Waits forever (or until default HttpClient timeout ~100 seconds)
    /// This will wait the full 10 seconds for the slow service
    /// </summary>
    [HttpGet("without-timeout")]
    public async Task<IActionResult> WithoutTimeout()
    {
        var startTime = DateTime.UtcNow;
        
        try
        {
            _logger.LogInformation("⏳ Calling slow service WITHOUT timeout protection...");
            
            var httpClient = _httpClientFactory.CreateClient("NoRetry");
            var response = await httpClient.GetAsync("/api/MockExternalApi/slow");

            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                _logger.LogInformation("✅ Request succeeded after {Duration}ms (waited full 10 seconds)", duration);
                return Ok(new
                {
                    status = "Success",
                    message = "Service responded (after 10 seconds!)",
                    data = content,
                    durationMs = duration,
                    note = "WITHOUT timeout, we wasted 10 seconds waiting"
                });
            }
            else
            {
                _logger.LogError("❌ Request failed after {Duration}ms", duration);
                return StatusCode((int)response.StatusCode, new
                {
                    status = "Failed",
                    message = "Service failed",
                    durationMs = duration
                });
            }
        }
        catch (Exception ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            _logger.LogError(ex, "❌ Request failed after {Duration}ms", duration);
            return StatusCode(500, new
            {
                status = "Error",
                message = ex.Message,
                durationMs = duration
            });
        }
    }

    /// <summary>
    /// WITH Timeout - Fails fast after 2 seconds
    /// Won't wait the full 10 seconds - cancels after 2 seconds
    /// 
    /// DEMO FLOW:
    /// 1. Call this endpoint
    /// 2. Watch logs - you'll see timeout after 2 seconds
    /// 3. Compare duration: ~2000ms vs 10000ms without timeout
    /// 4. Service is slow (10s), but we don't wait - we fail fast!
    /// </summary>
    [HttpGet("with-timeout")]
    public async Task<IActionResult> WithTimeout()
    {
        var startTime = DateTime.UtcNow;

        try
        {
            _logger.LogInformation("⏳ Calling slow service WITH 2-second timeout...");
            
            var result = await _timeoutClient.CallSlowServiceAsync();
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            
            // This won't happen because service takes 10s, timeout is 2s
            _logger.LogInformation("✅ Service call succeeded after {Duration}ms (unexpected!)", duration);
            return Ok(new
            {
                status = "Success",
                message = "Service responded within timeout",
                data = result,
                durationMs = duration
            });
        }
        catch (TimeoutException ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            
            _logger.LogWarning("⏱️ TIMEOUT after {Duration}ms - Request cancelled", duration);
            return StatusCode(408, new
            {
                status = "Timeout",
                message = "Request timed out after 2 seconds",
                durationMs = duration,
                configuredTimeout = "2 seconds",
                serviceResponseTime = "10 seconds (never waited for it)",
                note = "WITH timeout, we failed fast instead of waiting 10 seconds!"
            });
        }
        catch (Exception ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;
            
            _logger.LogError(ex, "❌ Request failed after {Duration}ms", duration);
            return StatusCode(503, new
            {
                status = "Failed",
                message = ex.Message,
                durationMs = duration
            });
        }
    }
}
