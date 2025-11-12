# Retry Pattern Demo - Simple Guide

## What This Demo Shows

This is a simple demonstration of the **Retry Pattern** in resilience. It shows:

- How applications fail without retry
- How retry automatically recovers from transient failures
- Real-world logging to see retry in action

## The Setup

### 1. Mock External API (`/api/MockExternalApi/unreliable`)

- Simulates an unreliable external service
- **Fails 60% of the time** (returns 503 Service Unavailable)
- **Succeeds 40% of the time** (returns weather data)

### 2. Two Demo Endpoints

#### Without Retry (`/api/RetryDemo/without-retry`)

- Calls the unreliable API **once**
- If it fails, you get an error immediately
- **No automatic recovery**

#### With Retry (`/api/RetryDemo/with-retry`)

- Calls the unreliable API
- If it fails, **automatically retries up to 3 times**
- Uses exponential backoff (waits 1s, 2s, 4s between retries)
- **Much higher success rate**

## How to Run the Demo

### Step 1: Start the Application

```powershell
cd ResilientApp
dotnet run
```

### Step 2: Note the URL

The app will display something like:

```
Now listening on: https://localhost:7123
```

Remember this port number!

### Step 3: Test WITHOUT Retry (See the Problem)

Open your browser or use curl:

```powershell
# Browser: https://localhost:7123/api/RetryDemo/without-retry

# Or PowerShell:
curl https://localhost:7123/api/RetryDemo/without-retry
```

**Expected Result:**

- 60% chance you'll see an error (503)
- 40% chance you'll see success
- Try it **multiple times** - you'll see failures often

**Watch the Console:**

```
[19:30:15 INF] ========== WITHOUT RETRY DEMO ==========
[19:30:15 INF] MockExternalApi called - Request #1, Random: 3
[19:30:15 WRN] MockExternalApi FAILED - Request #1
[19:30:15 ERR] ❌ Request failed - No retry attempted
```

### Step 4: Test WITH Retry (See the Solution)

```powershell
# Browser: https://localhost:7123/api/RetryDemo/with-retry

# Or PowerShell:
curl https://localhost:7123/api/RetryDemo/with-retry
```

**Expected Result:**

- **Much higher success rate** (even though external API still fails 60%)
- If first attempt fails, it automatically retries
- Usually succeeds within 1-3 attempts

**Watch the Console:**

```
[19:31:20 INF] ========== WITH RETRY DEMO ==========
[19:31:20 INF] Calling external API...
[19:31:20 INF] MockExternalApi called - Request #1, Random: 2
[19:31:20 WRN] MockExternalApi FAILED - Request #1
[19:31:20 WRN] 🔄 RETRY Attempt 1 after 1000ms delay. Reason: ServiceUnavailable
[19:31:21 INF] MockExternalApi called - Request #2, Random: 8
[19:31:21 INF] MockExternalApi SUCCESS - Request #2
[19:31:21 INF] ✅ Request eventually succeeded
```

## Key Observations

### Without Retry

- ❌ Fails immediately if external API fails
- ❌ No automatic recovery
- ❌ Poor user experience
- ❌ Only ~40% success rate

### With Retry

- ✅ Automatically retries on failure
- ✅ Exponential backoff prevents overwhelming the service
- ✅ Jitter prevents retry storms
- ✅ Much higher success rate (~90%+)
- ✅ Better user experience

## The Code

### Configuration (in Program.cs)

```csharp
// HttpClient WITH retry
builder.Services.AddHttpClient<ExternalApiClient>()
    .AddResilienceHandler("retry-pipeline", builder =>
    {
        builder.AddRetry(new HttpRetryStrategyOptions
        {
            MaxRetryAttempts = 3,           // Try up to 3 times
            BackoffType = DelayBackoffType.Exponential,  // 1s, 2s, 4s
            UseJitter = true,               // Add randomness
            Delay = TimeSpan.FromSeconds(1) // Base delay
        });
    });
```

### What Each Setting Does

- **MaxRetryAttempts = 3**: Total of 4 attempts (1 original + 3 retries)
- **BackoffType = Exponential**: Wait times double each retry (1s → 2s → 4s)
- **UseJitter = true**: Adds randomness to prevent "retry storms"
- **Delay = 1 second**: Base delay before first retry

## Try This

### Experiment 1: See Multiple Retries

Keep calling `/api/RetryDemo/with-retry` until you see all 3 retries in action:

```
🔄 RETRY Attempt 1 after 1000ms delay
🔄 RETRY Attempt 2 after 2000ms delay
🔄 RETRY Attempt 3 after 4000ms delay
```

### Experiment 2: Compare Success Rates

1. Call `/api/RetryDemo/without-retry` 10 times
2. Count failures (probably 6 out of 10)
3. Call `/api/RetryDemo/with-retry` 10 times
4. Count failures (probably 0-1 out of 10)

### Experiment 3: View in Kibana

1. Open Kibana: http://localhost:5601
2. Go to Discover
3. Search for: `RETRY`
4. See all retry attempts logged with details

### Experiment 4: Reset Counter

```powershell
curl -X POST https://localhost:7123/api/RetryDemo/reset
```

This resets the mock API counter so you can start fresh.

## Real-World Use Cases

This pattern is useful for:

- **Payment gateways** - Temporary failures during checkout
- **Third-party APIs** - Rate limiting, network blips
- **Database connections** - Connection pool exhaustion
- **Microservices** - Service temporarily restarting
- **Cloud services** - Transient availability issues

## Common Questions

### Q: Won't retries make things worse if the service is down?

**A:** Yes! That's why we need **Circuit Breaker** pattern too (covered in next demo). Circuit Breaker stops retrying if service is genuinely down.

### Q: What about duplicate requests (POST, DELETE)?

**A:** Good catch! For non-idempotent operations, you should:

```csharp
options.Retry.DisableForUnsafeHttpMethods();
```

This disables retry for POST, PUT, DELETE, PATCH.

### Q: How do I know the right number of retries?

**A:** Start with 3. Monitor your logs and adjust based on:

- Success rate after retries
- Average time to recover
- User patience threshold

### Q: What's exponential backoff?

**A:** Wait times increase exponentially:

- Retry 1: Wait 1 second
- Retry 2: Wait 2 seconds (2^1)
- Retry 3: Wait 4 seconds (2^2)
- Retry 4: Wait 8 seconds (2^3)

This gives the failing service time to recover without overwhelming it.

### Q: What's jitter?

**A:** Adds randomness to retry timing. Instead of exactly 1s, might be 0.8s or 1.2s. This prevents all clients from retrying at the exact same time (retry storm).

## Next Steps

After understanding Retry, explore:

1. **Circuit Breaker** - Stop retrying if service is down
2. **Timeout** - Don't wait forever
3. **Fallback** - Return cached/default data
4. **Combining Patterns** - Retry + Circuit Breaker + Timeout together

## Clean Up

When done:

```powershell
# Stop the application: Ctrl+C

# Stop Docker containers (if you started them):
docker-compose down
```

---

**That's it!** You now understand the basic Retry pattern. It's simple but powerful - one of the most important resilience patterns for production applications.
