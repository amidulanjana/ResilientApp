# Resilience Demo Guide for Team Presentation

## Demo Overview

**Duration:** 60-90 minutes  
**Objective:** Demonstrate how resilience patterns protect applications from failures and improve reliability

---

## 1. Introduction (5-10 minutes)

### What is Resilience?

- **Definition**: The ability of an application to handle transient failures and recover gracefully
- **Why it matters**: In distributed systems, failures are inevitable, not exceptional
- **Business impact**: Reduce downtime, improve user experience, prevent cascading failures

### Real-World Problem Scenarios

- External API temporarily unavailable (payment gateways, third-party services)
- Network latency spikes or timeouts
- Database connection pools exhausted
- Rate limiting from external services (429 Too Many Requests)
- Service degradation under high load
- Intermittent DNS issues

### Cost of No Resilience

- Lost revenue during outages
- Poor user experience (hanging requests, error pages)
- Cascading failures across microservices
- Increased support tickets
- Reputation damage

---

## 2. Core Resilience Patterns (20 minutes)

### Pattern 1: Retry

**What**: Automatically retry failed operations  
**When to use**: Transient failures (network blips, temporary unavailability)  
**How it works**:

- Detects failure
- Waits for a period (backoff)
- Retries the operation
- Gives up after max attempts

**Key Concepts**:

- **Exponential Backoff**: Wait times increase exponentially (1s, 2s, 4s, 8s...)
- **Jitter**: Add randomness to prevent retry storms
- **Max Attempts**: Limit retries to avoid infinite loops

**Risks**:

- Can worsen problems if service is truly down
- Must consider idempotency (safe to retry?)
- Can cause duplicate operations if not careful

**Demo Point**: Show retry in action with intermittent failures

---

### Pattern 2: Circuit Breaker

**What**: Stop calling a failing service to give it time to recover  
**When to use**: Service is genuinely down or overwhelmed  
**How it works**:

- **Closed State** (Normal): Requests flow through normally
- **Open State** (Broken): Requests fail fast without calling service
- **Half-Open State** (Testing): Allow limited requests to test recovery

**Key Concepts**:

- **Failure Threshold**: % of failures before opening (e.g., 10%)
- **Sampling Duration**: Time window to measure failures (e.g., 30s)
- **Break Duration**: How long circuit stays open (e.g., 5s)
- **Minimum Throughput**: Minimum requests before calculating failure ratio

**Benefits**:

- Prevent resource exhaustion
- Fast-fail instead of waiting for timeouts
- Give failing service time to recover
- Prevent cascading failures

**Demo Point**: Show circuit breaker opening after repeated failures, then recovering

---

### Pattern 3: Timeout

**What**: Set maximum wait time for operations  
**When to use**: Prevent indefinite waits  
**How it works**:

- Set time limit for operation
- Cancel operation if exceeded
- Return timeout error

**Types**:

- **Per-Attempt Timeout**: Timeout for each individual attempt (e.g., 10s)
- **Total Timeout**: Overall timeout including retries (e.g., 30s)

**Benefits**:

- Free up resources (threads, connections)
- Improve user experience (don't hang forever)
- Prevent resource starvation

**Demo Point**: Show request timing out vs hanging indefinitely

---

### Pattern 4: Fallback

**What**: Provide alternative response when primary fails  
**When to use**: Better to show something than nothing  
**Examples**:

- Return cached data
- Return default/degraded response
- Use alternative service/endpoint
- Show user-friendly error message

**Benefits**:

- Maintain partial functionality
- Better user experience
- Graceful degradation

**Demo Point**: Show fallback returning cached data when service fails

---

### Pattern 5: Rate Limiting

**What**: Control inbound request volume  
**When to use**: Protecting your service from overload  
**How it works**:

- Set maximum concurrent requests
- Queue or reject excess requests
- Prevent service overwhelm

**Benefits**:

- Fair resource allocation
- Prevent abuse
- Maintain service stability
- Control costs

**Demo Point**: Show rate limiter rejecting requests above threshold

---

### Pattern 6: Hedging

**What**: Send multiple parallel requests, use first successful response  
**When to use**: High availability required, acceptable to duplicate requests  
**How it works**:

- Send primary request
- If slow, send additional request(s) to alternative endpoints
- Use first successful response
- Cancel others

**Benefits**:

- Reduce latency for slow requests
- Handle tail latency
- Increase availability

**Use Cases**:

- A/B testing
- Multi-region deployments
- Backup endpoints

**Demo Point**: Show hedging reducing response time with slow endpoints

---

## 3. Microsoft Resilience Libraries (10 minutes)

### Two Main Packages

#### Microsoft.Extensions.Resilience

- **Purpose**: General-purpose resilience for any operation
- **Use for**: Database calls, file operations, message queues, any delegate
- **Approach**: Manual pipeline building

```csharp
services.AddResiliencePipeline("my-pipeline", builder =>
{
    builder.AddRetry(new RetryStrategyOptions());
    builder.AddCircuitBreaker(new CircuitBreakerStrategyOptions());
    builder.AddTimeout(TimeSpan.FromSeconds(30));
});
```

#### Microsoft.Extensions.Http.Resilience

- **Purpose**: HTTP/HttpClient specific resilience
- **Use for**: REST API calls, microservice communication, external HTTP services
- **Approach**: Pre-configured, opinionated handlers
- **Benefits**:
  - HTTP-aware (handles status codes: 500+, 408, 429)
  - Handles HTTP exceptions (HttpRequestException, TimeoutRejectedException)
  - Method-aware (can disable retries for POST/DELETE)
  - Integrated with IHttpClientFactory
  - Route selection for hedging

```csharp
services.AddHttpClient<MyApiClient>()
    .AddStandardResilienceHandler();
```

### Key Differences

| Feature           | Extensions.Resilience | Extensions.Http.Resilience     |
| ----------------- | --------------------- | ------------------------------ |
| **Scope**         | Any operation         | HTTP only                      |
| **Setup**         | Manual                | Pre-configured                 |
| **HTTP Features** | None                  | Status codes, methods, routing |
| **Complexity**    | More flexible         | Easier to use                  |

### Built on Polly

- Both libraries built on Polly (popular open-source resilience library)
- Battle-tested and widely adopted
- Rich feature set
- Active community

---

## 4. Live Demo Setup (5 minutes)

### Demo Environment

- **Application**: ASP.NET Core Web API (ResilientApp)
- **External Service**: Mock API that can simulate failures
- **Monitoring**: Kibana for log visualization

### Demo Scenarios Prepared

1. **No Resilience**: Show application failing without protection
2. **With Retry**: Show automatic retry on transient failures
3. **With Circuit Breaker**: Show fast-fail when service is down
4. **With Timeout**: Show timeout preventing hangs
5. **Combined Patterns**: Show all patterns working together
6. **Monitoring**: Show logs and metrics in Kibana

---

## 5. Demo 1: The Problem (No Resilience) (5 minutes)

### Setup

```csharp
// Basic HttpClient without resilience
services.AddHttpClient<WeatherApiClient>();
```

### Demonstrate

1. Call external API that randomly fails
2. Show application:
   - Throwing exceptions
   - Hanging on timeouts
   - Poor user experience
   - No automatic recovery

### Observe in Kibana

- Errors appearing
- No retry attempts
- Long request durations
- Exception stack traces

### Key Message

**"Without resilience, every external failure becomes our failure"**

---

## 6. Demo 2: Adding Standard Resilience Handler (10 minutes)

### Setup

```csharp
services.AddHttpClient<WeatherApiClient>()
    .AddStandardResilienceHandler();
```

### What It Includes (Default Configuration)

1. **Rate Limiter**: 1,000 concurrent requests max
2. **Total Timeout**: 30 seconds overall
3. **Retry Strategy**:
   - 3 attempts
   - Exponential backoff (2s base delay)
   - Jitter enabled
4. **Circuit Breaker**:
   - 10% failure ratio threshold
   - 100 minimum throughput
   - 30s sampling duration
   - 5s break duration
5. **Attempt Timeout**: 10 seconds per attempt

### Demonstrate

1. **Transient Failures**:

   - Service returns 500 error
   - Show automatic retry
   - Eventually succeeds

2. **Persistent Failures**:

   - Service completely down
   - Show circuit breaker opening
   - Fast-fail for subsequent requests
   - Circuit eventually tries to recover (half-open)

3. **Slow Responses**:
   - Service takes too long
   - Show timeout preventing hang
   - Request cancelled after 10s

### Observe in Kibana

- Log entries showing retry attempts
- Circuit breaker state changes (Closed → Open → Half-Open)
- Timeout events
- Much better success rate

### Key Message

**"One line of code adds comprehensive protection"**

---

## 7. Demo 3: Custom Configuration (10 minutes)

### When to Customize

- Your SLAs differ from defaults
- Specific business requirements
- Different endpoint characteristics
- Cost considerations

### Example: Custom Retry Configuration

```csharp
services.AddHttpClient<PaymentApiClient>()
    .AddResilienceHandler("payment-pipeline", builder =>
    {
        // Aggressive retry for critical payment service
        builder.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 5,
            BackoffType = DelayBackoffType.Exponential,
            UseJitter = true,
            Delay = TimeSpan.FromSeconds(1)
        });

        // Circuit breaker with lower threshold
        builder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
        {
            FailureRatio = 0.05, // 5% failure rate
            MinimumThroughput = 50,
            SamplingDuration = TimeSpan.FromSeconds(60),
            BreakDuration = TimeSpan.FromSeconds(30)
        });

        // Longer timeout for payment processing
        builder.AddTimeout(TimeSpan.FromSeconds(15));
    });
```

### Demonstrate

1. Show different configurations for different services
2. Critical services: More retries, longer timeouts
3. Non-critical services: Fewer retries, shorter timeouts

### Important: Idempotency Consideration

```csharp
// Disable retries for unsafe HTTP methods
builder.AddStandardResilienceHandler(options =>
{
    // Don't retry POST, DELETE, PUT (may not be idempotent)
    options.Retry.DisableForUnsafeHttpMethods();
});
```

### Key Message

**"One size doesn't fit all - customize based on your needs"**

---

## 8. Demo 4: Hedging for High Availability (10 minutes)

### When to Use Hedging

- Need lowest possible latency
- Multiple endpoints available
- Can afford duplicate requests
- A/B testing scenarios

### Setup

```csharp
services.AddHttpClient<WeatherApiClient>()
    .AddStandardHedgingHandler(builder =>
    {
        builder.ConfigureWeightedGroups(options =>
        {
            options.SelectionMode = WeightedGroupSelectionMode.EveryAttempt;

            options.Groups.Add(new WeightedUriEndpointGroup
            {
                Endpoints =
                {
                    new() { Uri = new("https://api-east.example.com"), Weight = 50 },
                    new() { Uri = new("https://api-west.example.com"), Weight = 50 }
                }
            });
        });
    });
```

### Demonstrate

1. **Primary endpoint slow**:

   - Send request to primary
   - If slow, send to secondary
   - Return first success

2. **A/B Testing**:

   - Route percentage of traffic to different endpoints
   - Weighted distribution (e.g., 90/10 split)

3. **Multi-region deployment**:
   - Route to nearest region
   - Fallback to other regions if needed

### Observe

- Reduced latency
- Higher success rate
- Multiple requests logged (but only one response used)

### Key Message

**"Hedging trades resources for reliability and speed"**

---

## 9. Monitoring and Observability (10 minutes)

### Why Monitoring Matters

- Understand resilience effectiveness
- Detect patterns and trends
- Alert on issues
- Optimize configurations

### Metrics to Track

#### Retry Metrics

- Total retry attempts
- Retry success rate
- Max retries reached
- Most retried endpoints

#### Circuit Breaker Metrics

- State changes (Open/Closed/Half-Open)
- Time spent in each state
- Failure ratio over time
- Endpoints most frequently broken

#### Timeout Metrics

- Timeout frequency
- Average request duration
- P95/P99 latency
- Slowest endpoints

#### Overall Health

- Success rate before vs after resilience
- Reduced error rate
- Improved response times
- User experience improvements

### Demo: Kibana Visualization

#### Create Data View

1. `resilientapp-dev-logs-*`

#### Useful Queries

```kql
// All retry attempts
fields.RetryAttempt: *

// Circuit breaker state changes
message: "Circuit breaker*"

// Timeouts
fields.Level: "Warning" AND message: "timeout"

// Error rate
fields.Level: "Error"

// Successful recoveries after retry
message: "succeeded after retry"
```

#### Create Dashboard

- **Line Chart**: Requests over time (success vs failure)
- **Pie Chart**: Log level distribution
- **Metric**: Current error rate
- **Table**: Top errors
- **Heat Map**: Response times

### Add Enrichment

```csharp
services.AddResilienceEnricher();
```

Benefits:

- Enhanced telemetry
- Error type categorization
- Request metadata
- Better debugging

### Key Message

**"You can't improve what you don't measure"**

---

## 10. Best Practices (10 minutes)

### Do's ✅

#### 1. Combine Patterns

```csharp
// Retry + Circuit Breaker + Timeout work together
builder.AddRetry(...)
       .AddCircuitBreaker(...)
       .AddTimeout(...);
```

- Retry handles transient failures
- Circuit breaker prevents overwhelming failing service
- Timeout prevents resource exhaustion

#### 2. Use Exponential Backoff with Jitter

```csharp
BackoffType = DelayBackoffType.Exponential,
UseJitter = true
```

- Prevents retry storms
- Spreads load over time

#### 3. Consider Idempotency

```csharp
options.Retry.DisableForUnsafeHttpMethods();
```

- Safe: GET, HEAD, OPTIONS
- Unsafe: POST, PUT, DELETE, PATCH
- Consider business logic

#### 4. Set Realistic Timeouts

```csharp
// Per-attempt: 10s (reasonable for single try)
// Total: 30s (including retries)
```

- Based on actual SLAs
- Consider user patience
- Balance between patience and responsiveness

#### 5. Monitor Everything

```csharp
services.AddResilienceEnricher();
_logger.LogInformation("Retry attempt {Attempt}", attempt);
```

- Track metrics
- Set up alerts
- Review regularly

#### 6. Test Failure Scenarios

- Use chaos engineering
- Simulate failures in test environments
- Load test with resilience enabled
- Verify circuit breaker behavior

---

### Don'ts ❌

#### 1. Don't Stack Multiple Resilience Handlers

```csharp
// ❌ BAD: Multiple handlers conflict
services.AddHttpClient<ApiClient>()
    .AddStandardResilienceHandler()
    .AddStandardHedgingHandler(); // CONFLICT!
```

Use ONE comprehensive handler instead.

#### 2. Don't Retry Everything Blindly

```csharp
// ❌ BAD: Retrying POST can duplicate orders
await client.PostAsync("/orders", content); // Retry might create 2+ orders
```

Check idempotency or disable retries for unsafe methods.

#### 3. Don't Use Aggressive Retry Without Backoff

```csharp
// ❌ BAD: Retry immediately 10 times
MaxRetryAttempts = 10,
Delay = TimeSpan.Zero // No wait between retries!
```

This can DDoS your own service. Use exponential backoff.

#### 4. Don't Ignore Circuit Breaker Alerts

```csharp
// If circuit breaker keeps opening, investigate!
// Don't just increase thresholds
```

Circuit breaker opening = real problem needs fixing.

#### 5. Don't Set Timeouts Too Short or Too Long

```csharp
// ❌ Too short: Timeout = 100ms for external API
// ❌ Too long: Timeout = 5 minutes for user request
```

Base on actual performance characteristics.

#### 6. Don't Forget About Downstream Impact

```csharp
// Your retries can overwhelm downstream services
// Consider their capacity and rate limits
```

Be a good citizen in distributed systems.

---

## 11. Common Pitfalls and Solutions (5 minutes)

### Pitfall 1: Retry Storms

**Problem**: Multiple instances all retry at same time, overwhelming service  
**Solution**: Use jitter, stagger retries, exponential backoff

### Pitfall 2: Circuit Breaker Never Opens

**Problem**: Thresholds too lenient  
**Solution**: Review and adjust based on actual traffic patterns

### Pitfall 3: Duplicate Transactions

**Problem**: Retrying non-idempotent operations  
**Solution**: Implement idempotency keys or disable retries for unsafe methods

### Pitfall 4: Hidden Costs

**Problem**: Hedging doubles requests and costs  
**Solution**: Use hedging selectively for critical paths only

### Pitfall 5: False Sense of Security

**Problem**: Adding resilience without monitoring  
**Solution**: Always monitor effectiveness and adjust

### Pitfall 6: Over-Engineering

**Problem**: Complex custom configurations when defaults would work  
**Solution**: Start with `AddStandardResilienceHandler()`, customize only if needed

---

## 12. Production Considerations (5 minutes)

### Security

- Use proper authentication (not disabled security like dev)
- Store credentials in secure vaults (Azure Key Vault, AWS Secrets Manager)
- Use HTTPS for all communication
- Regular security audits

### Scalability

- Configure based on expected load
- Consider connection pool limits
- Review timeout values under load
- Load test with resilience enabled

### Configuration Management

```csharp
// Use configuration, not hardcoded values
services.AddOptions<HttpRetryStrategyOptions>()
    .Configure<IConfiguration>((options, config) =>
    {
        config.GetSection("Resilience:Retry").Bind(options);
    });
```

### Deployment

- Feature flags for resilience patterns
- Gradual rollout (canary deployments)
- A/B testing resilience configurations
- Quick rollback capability

### Cost Management

- Monitor API call volumes (retries increase calls)
- Set appropriate rate limits
- Use hedging judiciously
- Consider provider rate limits and costs

### Compliance

- Log retention policies
- PII handling in logs
- Audit trails
- Regulatory requirements

---

## 13. Real-World Success Metrics (5 minutes)

### Before Resilience

- **Availability**: 95%
- **Error Rate**: 5%
- **P99 Latency**: 10 seconds (timeouts)
- **Mean Time To Recovery**: 30 minutes (manual intervention)
- **Customer Complaints**: 50/week

### After Resilience

- **Availability**: 99.9%
- **Error Rate**: 0.1%
- **P99 Latency**: 3 seconds (with timeouts and retries)
- **Mean Time To Recovery**: Automatic (< 1 minute)
- **Customer Complaints**: 2/week

### ROI Calculation Example

- **Prevented Downtime**: 4 hours/month × $10,000/hour = $40,000/month
- **Reduced Support**: 200 tickets/month × $25/ticket = $5,000/month
- **Implementation Cost**: 40 hours × $100/hour = $4,000 (one-time)
- **Monthly Savings**: $45,000
- **ROI**: 1,125% in first month

---

## 14. Q&A and Discussion (10 minutes)

### Common Questions to Prepare For

**Q: What's the performance overhead of resilience patterns?**  
A: Minimal (microseconds per request). The benefit far outweighs the cost.

**Q: Should we add resilience to database calls?**  
A: Yes, but use `Microsoft.Extensions.Resilience` (not HTTP version). Be careful with transactions.

**Q: How do we test circuit breakers?**  
A: Use chaos engineering tools, simulate failures in test environments, integration tests with mocks.

**Q: Can resilience patterns hide real problems?**  
A: Yes, if not monitored. Always track metrics and investigate frequent retries or circuit breaker openings.

**Q: What about microservices - do we add resilience everywhere?**  
A: Yes, but focus on external boundaries first (between services, to external APIs). Use service mesh for additional capabilities.

**Q: How does this work with Kubernetes/Docker?**  
A: Complements container orchestration. K8s handles infrastructure resilience, your app handles application resilience.

**Q: What's the difference from API Gateway retry logic?**  
A: Both are useful. Gateway handles routing-level resilience, application handles business-logic-aware resilience.

---

## 15. Next Steps and Action Items (5 minutes)

### Immediate Actions

1. **Identify critical services** that need resilience first

   - External APIs
   - Payment gateways
   - Authentication services
   - Core business services

2. **Start simple** with `AddStandardResilienceHandler()`

   - Apply to one service as pilot
   - Monitor results
   - Expand gradually

3. **Set up monitoring**

   - Configure Elasticsearch/Kibana
   - Create dashboards
   - Set up alerts

4. **Create runbook**
   - How to respond to circuit breaker alerts
   - When to adjust configurations
   - Escalation procedures

### Short-term (1-2 weeks)

- Add resilience to top 5 critical services
- Establish baseline metrics
- Create Kibana dashboards
- Team training sessions

### Medium-term (1-2 months)

- Expand to all external service calls
- Optimize configurations based on data
- Implement advanced patterns (hedging) where needed
- Chaos engineering experiments

### Long-term (3-6 months)

- Full microservices coverage
- Automated testing for resilience
- Service mesh integration evaluation
- Continuous improvement based on metrics

---

## 16. Resources and References

### Official Documentation

- [Microsoft Resilience Documentation](https://learn.microsoft.com/en-us/dotnet/core/resilience/)
- [Polly Documentation](https://www.pollydocs.org/)
- [Azure Architecture - Resilience Patterns](https://learn.microsoft.com/en-us/azure/architecture/patterns/category/resiliency)

### Books

- "Release It!" by Michael Nygard
- "Site Reliability Engineering" by Google
- "Building Microservices" by Sam Newman

### Tools

- **Polly**: Core resilience library
- **Polly.Extensions.Http**: HTTP-specific extensions
- **Application Insights**: Azure monitoring
- **Grafana/Prometheus**: Metrics visualization
- **Chaos Monkey**: Chaos engineering

### Community

- Polly GitHub: https://github.com/App-vNext/Polly
- Stack Overflow: #polly tag
- .NET Community Discord

---

## Demo Preparation Checklist

### Before the Demo

- [ ] Docker containers running (Elasticsearch + Kibana)
- [ ] Application builds and runs successfully
- [ ] Test all demo endpoints working
- [ ] Kibana data views created
- [ ] Sample logs generated
- [ ] Backup slides prepared (if live demo fails)
- [ ] Screen recording of working demo (backup)
- [ ] Code samples ready to show
- [ ] Metrics dashboard prepared

### During the Demo

- [ ] Close unnecessary applications
- [ ] Disable notifications
- [ ] Increase font size for visibility
- [ ] Have multiple browser tabs ready
- [ ] Keep terminal window visible
- [ ] Show code and logs side-by-side
- [ ] Explain as you go, don't just show

### Demo Tips

- **Explain, don't just show**: Narrate what's happening
- **Use real scenarios**: Payment failures, order processing, etc.
- **Show both success and failure**: Demonstrate edge cases
- **Keep pace moderate**: Don't rush through demos
- **Pause for questions**: Check understanding regularly
- **Have backup plan**: If live demo fails, use recordings

---

## Talking Points Summary

### Opening Hook

_"Imagine your payment gateway goes down during Black Friday. Without resilience, every customer sees an error. With resilience, they don't even notice. Today, I'll show you how."_

### Key Takeaways

1. **Failures are normal** in distributed systems - plan for them
2. **One line of code** can add comprehensive protection (`AddStandardResilienceHandler()`)
3. **Monitoring is essential** - measure effectiveness
4. **Start simple**, customize when needed
5. **Multiple patterns** work together for robust protection

### Closing Statement

_"Resilience isn't optional in modern applications - it's essential. The question isn't whether to add it, but when. And the answer is: before your first production failure, not after."_

---

## Appendix: Code Samples

### Basic Setup

```csharp
// Program.cs
builder.Services.AddHttpClient<WeatherApiClient>()
    .AddStandardResilienceHandler();
```

### Custom Configuration

```csharp
builder.Services.AddHttpClient<WeatherApiClient>()
    .AddResilienceHandler("weather-pipeline", pipelineBuilder =>
    {
        pipelineBuilder
            .AddRetry(new HttpRetryStrategyOptions
            {
                MaxRetryAttempts = 3,
                BackoffType = DelayBackoffType.Exponential,
                UseJitter = true,
                Delay = TimeSpan.FromSeconds(2)
            })
            .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
            {
                FailureRatio = 0.1,
                MinimumThroughput = 100,
                SamplingDuration = TimeSpan.FromSeconds(30),
                BreakDuration = TimeSpan.FromSeconds(5)
            })
            .AddTimeout(TimeSpan.FromSeconds(10));
    });
```

### With Logging

```csharp
builder.Services.AddHttpClient<WeatherApiClient>()
    .AddResilienceHandler("weather-pipeline", (pipelineBuilder, context) =>
    {
        var logger = context.ServiceProvider
            .GetRequiredService<ILogger<Program>>();

        pipelineBuilder
            .AddRetry(new HttpRetryStrategyOptions
            {
                OnRetry = args =>
                {
                    logger.LogWarning(
                        "Retry attempt {Attempt} after {Delay}ms delay",
                        args.AttemptNumber,
                        args.RetryDelay.TotalMilliseconds);
                    return ValueTask.CompletedTask;
                }
            });
    });
```

### Mock Failing Service (For Demo)

```csharp
[ApiController]
[Route("[controller]")]
public class MockExternalApiController : ControllerBase
{
    private static int _requestCount = 0;

    [HttpGet("unreliable")]
    public async Task<IActionResult> Unreliable()
    {
        _requestCount++;

        // Fail 70% of the time
        if (_requestCount % 10 < 7)
        {
            return StatusCode(500, "Service temporarily unavailable");
        }

        return Ok(new { message = "Success!", requestNumber = _requestCount });
    }

    [HttpGet("slow")]
    public async Task<IActionResult> Slow()
    {
        // Random delay 5-15 seconds
        await Task.Delay(Random.Shared.Next(5000, 15000));
        return Ok(new { message = "Slow but successful" });
    }

    [HttpGet("timeout")]
    public async Task<IActionResult> Timeout()
    {
        // Simulate timeout (30+ seconds)
        await Task.Delay(35000);
        return Ok(new { message = "Too slow" });
    }
}
```

---

**Good luck with your demo! 🚀**
