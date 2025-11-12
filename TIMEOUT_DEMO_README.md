# Pattern 3: Timeout Demo 🕐

## What is the Timeout Pattern?

The **Timeout pattern** prevents your application from **waiting indefinitely** for slow or unresponsive services. Instead of hanging forever, it **fails fast** after a configured time limit.

### The Problem

```
Without Timeout:
Call slow service → Wait... → Wait... → Wait... → Wait 30 seconds → Finally get response or error
User Experience: "Why is this taking forever?" 😤

With Timeout:
Call slow service → Wait 2 seconds → TIMEOUT → Fail fast
User Experience: "At least I got an error quickly" 😊
```

## Why Use Timeouts?

| Without Timeout                 | With Timeout                        |
| ------------------------------- | ----------------------------------- |
| ❌ Waits forever (or very long) | ✅ Fails fast after configured time |
| ❌ Ties up threads/resources    | ✅ Releases resources quickly       |
| ❌ Poor user experience         | ✅ Better user experience           |
| ❌ Can cause cascading failures | ✅ Prevents resource exhaustion     |
| ❌ No control over wait time    | ✅ Predictable behavior             |

## Real-World Scenario

**E-commerce checkout:**

- Payment gateway is experiencing issues (very slow)
- **Without timeout:** User waits 60 seconds, then sees error
- **With timeout (5s):** User sees error after 5 seconds, can try again or use different payment method

**Better to fail fast than make users wait!**

---

## Demo Configuration

### Program.cs - Timeout Resilience Pipeline

```csharp
builder.Services.AddHttpClient<TimeoutDemoClient>(client =>
{
    client.BaseAddress = new Uri("https://localhost:7245");
})
.AddResilienceHandler("timeout-pipeline", (builder, context) =>
{
    var logger = context.ServiceProvider.GetRequiredService<ILogger<Program>>();

    builder.AddTimeout(new HttpTimeoutStrategyOptions
    {
        // Cancel request after 2 seconds
        Timeout = TimeSpan.FromSeconds(2),

        // Log when timeout occurs
        OnTimeout = args =>
        {
            logger.LogWarning(
                "⏱️ TIMEOUT! Request took longer than {Timeout}s and was cancelled",
                args.Timeout.TotalSeconds);
            return ValueTask.CompletedTask;
        }
    });
});
```

### Configuration Breakdown

| Parameter   | Value     | Meaning                           |
| ----------- | --------- | --------------------------------- |
| `Timeout`   | 2 seconds | Maximum time to wait for response |
| `OnTimeout` | Callback  | Log event when timeout occurs     |

**Mock Service:**

- `/api/MockExternalApi/slow` - Takes **10 seconds** to respond
- Simulates a very slow external service

**Test Setup:**

- Timeout configured: **2 seconds**
- Service response time: **10 seconds**
- Expected result: **Timeout after 2 seconds** (don't wait full 10 seconds)

---

## Step-by-Step Demo

### Prerequisites

1. Start the application: `dotnet run`
2. ELK stack running (for log visualization)
3. Open Swagger UI: `https://localhost:7245/swagger`

### Demo Flow

#### Step 1: Call WITHOUT Timeout (Baseline)

**Endpoint:** `GET /api/TimeoutDemo/without-timeout`

```bash
curl https://localhost:7245/api/TimeoutDemo/without-timeout
```

**What happens:**

- Application calls `/api/MockExternalApi/slow`
- **Waits full 10 seconds** for response
- Finally gets response
- User experience: Very slow! 🐌

**Expected Response (after 10 seconds):**

```json
{
  "status": "Success",
  "message": "Service responded (after 10 seconds!)",
  "durationMs": 10000,
  "note": "WITHOUT timeout, we wasted 10 seconds waiting"
}
```

**Console Logs:**

```
[12:30:00 INF] ⏳ Calling slow service WITHOUT timeout protection...
[12:30:00 WRN] MockExternalApi SLOW - Request #1 - This will take 10 seconds...
... (10 seconds pass) ...
[12:30:10 INF] MockExternalApi SLOW - Request #1 - Finally responding after 10 seconds
[12:30:10 INF] ✅ Request succeeded after 10000ms (waited full 10 seconds)
```

---

#### Step 2: Call WITH Timeout (Protected)

**Endpoint:** `GET /api/TimeoutDemo/with-timeout`

```bash
curl https://localhost:7245/api/TimeoutDemo/with-timeout
```

**What happens:**

- Application calls `/api/MockExternalApi/slow` with timeout protection
- **Timeout triggers after 2 seconds**
- Request is **cancelled** - doesn't wait for the full 10 seconds
- Returns timeout error immediately
- User experience: Fast failure! ⚡

**Expected Response (after 2 seconds):**

```json
{
  "status": "Timeout",
  "message": "Request timed out after 2 seconds",
  "durationMs": 2000,
  "configuredTimeout": "2 seconds",
  "serviceResponseTime": "10 seconds (never waited for it)",
  "note": "WITH timeout, we failed fast instead of waiting 10 seconds!"
}
```

**HTTP Status Code:** `408 Request Timeout`

**Console Logs:**

```
[12:31:00 INF] ⏳ Calling slow service WITH 2-second timeout...
[12:31:00 WRN] MockExternalApi SLOW - Request #2 - This will take 10 seconds...
[12:31:02 WRN] ⏱️ TIMEOUT! Request took longer than 2s and was cancelled
[12:31:02 WRN] ⏱️ TIMEOUT after 2000ms - Request cancelled
```

**Key Observation:** Request cancelled after **2 seconds**, not 10 seconds!

---

#### Step 3: Compare Results

| Scenario        | Duration  | User Wait Time | Result                |
| --------------- | --------- | -------------- | --------------------- |
| WITHOUT Timeout | ~10,000ms | 10 seconds     | ❌ Very slow response |
| WITH Timeout    | ~2,000ms  | 2 seconds      | ✅ Fast failure       |

**Time Saved:** 8 seconds per request!

---

## Visual Timeline

### Without Timeout (10 seconds wasted):

```
0s ─────────────────> 10s
│                       │
Start                  Response
│←──── User Waits ────→│
      (10 seconds) 😴
```

### With Timeout (2 seconds, then fail fast):

```
0s ───> 2s
│        │
Start   TIMEOUT! ⏱️
│←─────→│
(2 seconds) ⚡
```

**The slow service is STILL processing in the background (taking 10 seconds), but we don't wait for it!**

---

## Key Concepts

### 1. **Fail Fast**

Don't wait indefinitely - give up after a reasonable time and inform the user quickly.

### 2. **Resource Protection**

- Each waiting request **ties up a thread**
- With timeout: threads are **released after 2 seconds**
- Without timeout: threads are **blocked for 10+ seconds**

### 3. **Cascading Failures Prevention**

If many requests are waiting (without timeout), you can **run out of threads** → entire application becomes unresponsive.

### 4. **User Experience**

Users prefer **fast errors** over **slow responses**. Better to show an error quickly than make them wait.

---

## Kibana Log Queries

### Filter Timeout Events

```
fields.SourceContext: "ResilientApp.Controllers.TimeoutDemoController"
AND message: "TIMEOUT"
```

### Compare Durations

```
fields.SourceContext: "ResilientApp.Controllers.TimeoutDemoController"
AND (message: "without-timeout" OR message: "with-timeout")
```

### See Timeout Callbacks

```
message: "TIMEOUT! Request took longer than"
```

---

## Configuration Tuning

### Production Recommendations

```csharp
// API call timeout (typical)
Timeout = TimeSpan.FromSeconds(5)

// Database query timeout
Timeout = TimeSpan.FromSeconds(30)

// File upload timeout
Timeout = TimeSpan.FromMinutes(2)

// External payment gateway
Timeout = TimeSpan.FromSeconds(10)
```

### Choosing Timeout Values

| Service Type     | Typical Timeout | Reasoning                    |
| ---------------- | --------------- | ---------------------------- |
| Fast REST APIs   | 2-5 seconds     | Should respond quickly       |
| Database queries | 10-30 seconds   | Complex queries take time    |
| File operations  | 1-5 minutes     | Large files need time        |
| Third-party APIs | 5-15 seconds    | Network latency + processing |

**Rule of Thumb:**

- 95th percentile response time + buffer
- Example: If service usually responds in 500ms, set timeout to 2-3 seconds

---

## Common Issues & Solutions

### Issue 1: "Timeout is too short - legitimate requests fail"

**Problem:**

```csharp
Timeout = TimeSpan.FromSeconds(1)  // Too aggressive!
```

**Solution:** Increase timeout based on P95 response times:

```csharp
Timeout = TimeSpan.FromSeconds(5)  // More reasonable
```

### Issue 2: "Service is slow sometimes, fast other times"

**Problem:** Fixed timeout doesn't adapt to varying conditions.

**Solution:** Combine with **Retry pattern**:

```csharp
builder.AddTimeout(new() { Timeout = TimeSpan.FromSeconds(3) });
builder.AddRetry(new() { MaxRetryAttempts = 2 });
// First attempt times out → retry → might succeed faster
```

### Issue 3: "Want different timeouts for different operations"

**Solution:** Use multiple HttpClients with different configurations:

```csharp
// Fast operations
builder.Services.AddHttpClient<FastClient>()
    .AddResilienceHandler("fast", b => b.AddTimeout(TimeSpan.FromSeconds(2)));

// Slow operations
builder.Services.AddHttpClient<SlowClient>()
    .AddResilienceHandler("slow", b => b.AddTimeout(TimeSpan.FromSeconds(30)));
```

---

## Combining Patterns

### Timeout + Retry

```csharp
builder.AddTimeout(new() { Timeout = TimeSpan.FromSeconds(3) });
builder.AddRetry(new()
{
    MaxRetryAttempts = 2,
    Delay = TimeSpan.FromSeconds(1)
});

// Timeline:
// Attempt 1: Timeout after 3s → Retry
// Wait 1s
// Attempt 2: Timeout after 3s → Retry
// Wait 1s
// Attempt 3: Timeout after 3s → Give up
// Total: ~12 seconds (3 timeouts + 2 delays)
```

### Timeout + Circuit Breaker

```csharp
builder.AddTimeout(new() { Timeout = TimeSpan.FromSeconds(5) });
builder.AddCircuitBreaker(new()
{
    FailureRatio = 0.5,
    MinimumThroughput = 5,
    SamplingDuration = TimeSpan.FromSeconds(10)
});

// If many timeouts occur → Circuit opens → Fail fast without even trying
```

---

## Real-World Use Cases

### 1. **Microservices Communication**

**Scenario:** Service A calls Service B, which calls Service C (chain)
**Problem:** If Service C hangs, the entire chain hangs
**Solution:** Set timeouts at each level:

```csharp
// Service A → Service B: 5s timeout
// Service B → Service C: 3s timeout
// Total: If C is slow, B times out quickly, then A times out quickly
```

### 2. **Payment Processing**

**Scenario:** Payment gateway sometimes takes 30+ seconds
**Problem:** User sits on checkout page forever
**Solution:**

```csharp
Timeout = TimeSpan.FromSeconds(10)
// User sees error after 10s, can retry or use different payment method
```

### 3. **Third-Party API Integration**

**Scenario:** Weather API occasionally becomes very slow
**Problem:** Your app homepage hangs waiting for weather widget
**Solution:**

```csharp
Timeout = TimeSpan.FromSeconds(2)
// Show "Weather unavailable" instead of hanging entire page
```

---

## Testing Your Timeout

### Unit Test Example

```csharp
[Fact]
public async Task CallSlowService_ShouldTimeout_After2Seconds()
{
    // Arrange
    var client = CreateClientWithTimeout(TimeSpan.FromSeconds(2));

    // Act
    var stopwatch = Stopwatch.StartNew();
    var exception = await Assert.ThrowsAsync<TimeoutException>(
        () => client.CallSlowServiceAsync()
    );
    stopwatch.Stop();

    // Assert
    Assert.InRange(stopwatch.ElapsedMilliseconds, 1800, 2500); // ~2 seconds
}
```

---

## Q&A

### Q: What happens to the slow service call after timeout?

**A:** The HTTP request is **cancelled**, but the **server might still be processing**. The server doesn't know you gave up - it might complete the work anyway. This is why **idempotency** is important (don't charge payment twice if you retry after timeout).

### Q: Should I always use timeouts?

**A:** Yes! Every external call should have a timeout. Even if you trust the service, network issues can cause hangs.

### Q: What's a good default timeout value?

**A:**

- **Fast APIs:** 5 seconds
- **Slow operations:** 30 seconds
- **Never:** Infinite (always have a limit)

### Q: Does timeout cancel the actual HTTP request?

**A:** Yes, it sends a cancellation token to HttpClient, which attempts to cancel the underlying connection. However, if the server already started processing, it might complete anyway.

### Q: Can I have different timeouts for GET vs POST?

**A:** Yes! Create different HttpClient instances or use **per-request timeout** with CancellationTokenSource:

```csharp
var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
await httpClient.GetAsync("/endpoint", cts.Token);
```

---

## Summary

✅ **Timeout pattern prevents indefinite waiting**
✅ **Fails fast instead of hanging**
✅ **Better user experience (quick errors vs slow errors)**
✅ **Protects resources (threads, connections)**
✅ **Prevents cascading failures**

**Next Step:** Try combining Timeout with Retry and Circuit Breaker for comprehensive protection!

---

## Production Checklist

- [ ] Set appropriate timeout values based on P95 latency
- [ ] Log timeout events for monitoring
- [ ] Combine with retry for transient failures
- [ ] Combine with circuit breaker for sustained issues
- [ ] Test timeout behavior in staging environment
- [ ] Monitor timeout rates in production
- [ ] Have alerts for high timeout rates (might indicate service degradation)
- [ ] Document timeout values for operations team

**Remember:** Timeouts are your **safety net** - don't let slow services drag down your entire application! ⏱️🛡️
