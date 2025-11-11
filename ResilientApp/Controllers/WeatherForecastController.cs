using Microsoft.AspNetCore.Mvc;

namespace ResilientApp.Controllers;

[ApiController]
[Route("[controller]")]
public class WeatherForecastController : ControllerBase
{
    private static readonly string[] Summaries = new[]
    {
        "Freezing", "Bracing", "Chilly", "Cool", "Mild", "Warm", "Balmy", "Hot", "Sweltering", "Scorching"
    };

    private readonly ILogger<WeatherForecastController> _logger;

    public WeatherForecastController(ILogger<WeatherForecastController> logger)
    {
        _logger = logger;
    }

    [HttpGet(Name = "GetWeatherForecast")]
    public IEnumerable<WeatherForecast> Get()
    {
        _logger.LogInformation("WeatherForecast endpoint called at {Time}", DateTime.UtcNow);

        try
        {
            var forecasts = Enumerable.Range(1, 5).Select(index => new WeatherForecast
            {
                Date = DateOnly.FromDateTime(DateTime.Now.AddDays(index)),
                TemperatureC = Random.Shared.Next(-20, 55),
                Summary = Summaries[Random.Shared.Next(Summaries.Length)]
            })
            .ToArray();

            _logger.LogInformation("Successfully generated {Count} weather forecasts", forecasts.Length);

            // Simulate some scenarios for demo purposes
            if (Random.Shared.Next(0, 10) > 7)
            {
                _logger.LogWarning("High temperature detected in forecast data");
            }

            return forecasts;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while generating weather forecast");
            throw;
        }
    }

    [HttpGet("simulate-error")]
    public IActionResult SimulateError()
    {
        _logger.LogWarning("Simulated error endpoint called");

        try
        {
            throw new InvalidOperationException("This is a simulated error for Kibana demo");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Simulated error occurred with additional context: {Context}", "Demo Context");
            return StatusCode(500, new { error = ex.Message });
        }
    }

    [HttpGet("health")]
    public IActionResult Health()
    {
        _logger.LogInformation("Health check endpoint called");
        return Ok(new { status = "Healthy", timestamp = DateTime.UtcNow });
    }
}
