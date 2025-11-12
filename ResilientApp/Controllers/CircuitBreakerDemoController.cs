using Microsoft.AspNetCore.Mvc;
using ResilientApp.Services;

namespace ResilientApp.Controllers;

/// <summary>
/// Demo controller to show Circuit Breaker pattern in action
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class CircuitBreakerDemoController : ControllerBase
{
    private readonly CircuitBreakerDemoClient _circuitBreakerClient;
    private readonly ILogger<CircuitBreakerDemoController> _logger;
    private readonly IHttpClientFactory _httpClientFactory;

    public CircuitBreakerDemoController(
        CircuitBreakerDemoClient circuitBreakerClient,
        ILogger<CircuitBreakerDemoController> logger,
        IHttpClientFactory httpClientFactory)
    {
        _circuitBreakerClient = circuitBreakerClient;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
    }

    /// <summary>
    /// WITHOUT Circuit Breaker - Keeps trying even when service is down
    /// Every request waits for timeout/failure
    /// </summary>
    [HttpGet("without-circuit-breaker")]
    public async Task<IActionResult> WithoutCircuitBreaker()
    {
        var startTime = DateTime.UtcNow;

        try
        {
            var httpClient = _httpClientFactory.CreateClient("NoRetry");
            var response = await httpClient.GetAsync("/api/MockExternalApi/down");

            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadAsStringAsync();
                return Ok(new
                {
                    status = "Success",
                    message = "Service responded (unexpected!)",
                    data = content,
                    durationMs = duration
                });
            }
            else
            {
                _logger.LogError("❌ Request failed after {Duration}ms - No circuit breaker protection", duration);
                return StatusCode((int)response.StatusCode, new
                {
                    status = "Failed",
                    message = "Service is down. WITHOUT circuit breaker, we waste time on every request",
                    durationMs = duration,
                    note = "Try calling this multiple times - each call wastes time!"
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
    /// WITH Circuit Breaker - Opens after failures, then fails fast
    /// Call this multiple times to see circuit breaker in action!
    /// 
    /// STEPS TO SEE CIRCUIT BREAKER:
    /// 1. Call this endpoint 5-6 times quickly
    /// 2. Watch logs - you'll see circuit breaker OPEN
    /// 3. Next calls fail instantly (circuit is OPEN)
    /// 4. Wait 5 seconds
    /// 5. Call again - circuit tries to close (HALF-OPEN)
    /// 6. If still failing, circuit stays OPEN
    /// </summary>
    [HttpGet("with-circuit-breaker")]
    public async Task<IActionResult> WithCircuitBreaker()
    {
        var startTime = DateTime.UtcNow;

        try
        {
            var result = await _circuitBreakerClient.CallDownServiceAsync();
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            _logger.LogInformation("✅ Service call succeeded after {Duration}ms", duration);
            return Ok(new
            {
                status = "Success",
                message = "Service responded",
                data = result,
                durationMs = duration
            });
        }
        catch (Exception ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            _logger.LogError("❌ Request failed after {Duration}ms - Circuit may open soon", duration);
            return StatusCode(503, new
            {
                status = "Failed",
                message = "Service is down. Keep calling to see circuit breaker open!",
                durationMs = duration,
                note = "Call this endpoint 5-6 times quickly to open the circuit"
            });
        }
    }

    /// <summary>
    /// Call HEALTHY endpoint - Use this to close the circuit after it's been open
    /// After circuit opens, wait 2 seconds, then call this to see:
    /// 1. Circuit goes to HALF-OPEN
    /// 2. Successful call closes the circuit
    /// 3. Circuit goes back to CLOSED state
    /// </summary>
    [HttpGet("call-healthy")]
    public async Task<IActionResult> CallHealthy()
    {
        var startTime = DateTime.UtcNow;

        try
        {
            var result = await _circuitBreakerClient.CallHealthyServiceAsync();
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            _logger.LogInformation("✅ Healthy service call succeeded after {Duration}ms - Circuit should CLOSE now", duration);
            return Ok(new
            {
                status = "Success",
                message = "Service is healthy! Circuit breaker should close now.",
                data = result,
                durationMs = duration,
                note = "Check logs - you should see 🟢 CIRCUIT BREAKER CLOSED message"
            });
        }
        catch (Exception ex)
        {
            var duration = (DateTime.UtcNow - startTime).TotalMilliseconds;

            if (duration < 100)
            {
                _logger.LogWarning("⚡ CIRCUIT BREAKER STILL OPEN - Request rejected instantly ({Duration}ms)", duration);
                return StatusCode(503, new
                {
                    status = "Circuit Open",
                    message = "Circuit breaker is still OPEN - wait 2 seconds from last failure",
                    durationMs = duration,
                    note = "Circuit needs 2 seconds break duration before entering Half-Open"
                });
            }
            else
            {
                _logger.LogError("❌ Unexpected failure after {Duration}ms", duration);
                return StatusCode(503, new
                {
                    status = "Failed",
                    message = ex.Message,
                    durationMs = duration
                });
            }
        }
    }

}
