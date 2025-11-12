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
    /// Reset the request counter (for demo purposes)
    /// </summary>
    [HttpPost("reset")]
    public IActionResult Reset()
    {
        _requestCount = 0;
        _logger.LogInformation("Request counter reset");
        return Ok(new { message = "Counter reset", requestCount = _requestCount });
    }
}
