using Microsoft.AspNetCore.Mvc;

namespace ResilientApp.Controllers;

/// <summary>
/// Simulates an unreliable external API for demo purposes
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class MockExternalApiController : ControllerBase
{
    private static int _requestCount = 0;
    private readonly ILogger<MockExternalApiController> _logger;

    public MockExternalApiController(ILogger<MockExternalApiController> logger)
    {
        _logger = logger;
    }

    /// <summary>
    /// Unreliable endpoint that fails 60% of the time
    /// </summary>
    [HttpGet("unreliable")]
    public IActionResult Unreliable()
    {
        _requestCount++;
        var random = Random.Shared.Next(1, 11);

        _logger.LogInformation("MockExternalApi called - Request #{RequestNumber}, Random: {Random}", 
            _requestCount, random);

        // Fail 60% of the time (random 1-6 out of 10)
        if (random <= 6)
        {
            _logger.LogWarning("MockExternalApi FAILED - Request #{RequestNumber}", _requestCount);
            return StatusCode(503, new 
            { 
                error = "Service temporarily unavailable", 
                requestNumber = _requestCount,
                message = "Simulated failure - this would be a real external API failure"
            });
        }

        _logger.LogInformation("MockExternalApi SUCCESS - Request #{RequestNumber}", _requestCount);
        return Ok(new 
        { 
            message = "Success!", 
            requestNumber = _requestCount,
            data = new 
            {
                temperature = Random.Shared.Next(-10, 35),
                condition = "Sunny",
                timestamp = DateTime.UtcNow
            }
        });
    }

    /// <summary>
    /// Endpoint that ALWAYS fails (simulates service completely down)
    /// Use this for Circuit Breaker demo
    /// </summary>
    [HttpGet("down")]
    public IActionResult Down()
    {
        _requestCount++;
        _logger.LogError("MockExternalApi DOWN - Request #{RequestNumber} - Service completely unavailable", _requestCount);
        
        return StatusCode(503, new 
        { 
            error = "Service is down", 
            requestNumber = _requestCount,
            message = "Simulated complete service failure - circuit breaker should open"
        });
    }

    /// <summary>
    /// Endpoint that ALWAYS succeeds (simulates healthy service)
    /// Use this to demonstrate circuit breaker CLOSING after recovery
    /// </summary>
    [HttpGet("healthy")]
    public IActionResult Healthy()
    {
        _requestCount++;
        _logger.LogInformation("MockExternalApi HEALTHY - Request #{RequestNumber} - Service operational", _requestCount);
        
        return Ok(new 
        { 
            message = "Service is healthy!", 
            requestNumber = _requestCount,
            data = new 
            {
                temperature = Random.Shared.Next(-10, 35),
                condition = "Sunny",
                timestamp = DateTime.UtcNow
            }
        });
    }

    /// <summary>
    /// Endpoint that takes a LONG time to respond (simulates slow service)
    /// Use this for Timeout demo - takes 10 seconds to respond
    /// </summary>
    [HttpGet("slow")]
    public async Task<IActionResult> Slow()
    {
        _requestCount++;
        _logger.LogWarning("MockExternalApi SLOW - Request #{RequestNumber} - This will take 10 seconds...", _requestCount);
        
        // Simulate slow processing
        await Task.Delay(TimeSpan.FromSeconds(10));
        
        _logger.LogInformation("MockExternalApi SLOW - Request #{RequestNumber} - Finally responding after 10 seconds", _requestCount);
        
        return Ok(new 
        { 
            message = "Finally! This took 10 seconds.", 
            requestNumber = _requestCount,
            processingTime = "10 seconds",
            data = new 
            {
                temperature = Random.Shared.Next(-10, 35),
                condition = "Sunny",
                timestamp = DateTime.UtcNow
            }
        });
    }
}
