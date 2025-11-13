# Pattern 4: Fallback Demo 🔄

## What is the Fallback Pattern?

The **Fallback pattern** provides an **alternative response** when the primary operation fails. Instead of showing an error to users, you return **cached data**, **default values**, or **degraded functionality**.

### The Problem

```
Without Fallback:
Service Down → User sees ERROR → Poor experience 😢

With Fallback:
Service Down → Return cached data → User happy 😊
```

## Why Use Fallback?

| Without Fallback        | With Fallback                     |
| ----------------------- | --------------------------------- |
| ❌ User sees error page | ✅ User sees cached/default data  |
| ❌ Zero functionality   | ✅ Partial/degraded functionality |
| ❌ Users leave the site | ✅ Users stay engaged             |
| ❌ Lost revenue         | ✅ Maintain revenue               |
| ❌ Bad user experience  | ✅ Graceful degradation           |

## Real-World Scenario

**E-commerce Product Catalog:**

- Product service is down (maintenance/outage)
- **Without fallback:** "Products unavailable" error page → Users leave
- **With fallback:** Show cached products (may be 1 hour old) → Users can browse and buy

**Better to show stale data than no data!**

---

## Demo Configuration

### Program.cs - Fallback Resilience Pipeline

```csharp
// Register cache service
builder.Services.AddMemoryCache();
builder.Services.AddSingleton<WeatherCacheService>();

// Configure HttpClient with Fallback
builder.Services.AddHttpClient<FallbackDemoClient>(client =>
{
    client.BaseAddress = new Uri("https://localhost:7245");
})
.AddResilienceHandler("fallback-pipeline", (builder, context) =>
{
    var logger = context.ServiceProvider.GetRequiredService<ILogger<Program>>();
    var cacheService = context.ServiceProvider.GetRequiredService<WeatherCacheService>();

    builder.AddFallback(new FallbackStrategyOptions<HttpResponseMessage>
    {
        // WHEN to trigger fallback
        ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
            .Handle<HttpRequestException>()           // Network errors
            .Handle<TaskCanceledException>()          // Timeouts
            .HandleResult(r => !r.IsSuccessStatusCode), // HTTP errors (4xx, 5xx)

        // WHAT to return as fallback
        FallbackAction = args =>
        {
            logger.LogWarning("🔄 FALLBACK triggered!");

            // Strategy 1: Try cached data first
            var cachedData = cacheService.GetCachedWeatherData();
            if (cachedData != null)
            {
                logger.LogInformation("📦 Returning CACHED data");
                return Outcome.FromResult(CreateResponse(cachedData));
            }

            // Strategy 2: Return default data if no cache
            logger.LogInformation("📋 Returning DEFAULT data");
            var defaultData = cacheService.GetDefaultWeatherData();
            return Outcome.FromResult(CreateResponse(defaultData));
        },

        OnFallback = args =>
        {
            logger.LogWarning("⚠️ Fallback executed - using alternative data");
            return ValueTask.CompletedTask;
        }
    });
});
```

### Cache Service - WeatherCacheService.cs

```csharp
public class WeatherCacheService
{
    private readonly IMemoryCache _cache;

    // Store successful responses
    public void StoreWeatherData(string data)
    {
        var options = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5),
            SlidingExpiration = TimeSpan.FromMinutes(2)
        };
        _cache.Set("last-weather-data", data, options);
    }

    // Retrieve cached data
    public string? GetCachedWeatherData()
    {
        return _cache.TryGetValue("last-weather-data", out string? data)
            ? data
            : null;
    }

    // Return safe default when cache is empty
    public string GetDefaultWeatherData()
    {
        return JsonSerializer.Serialize(new
        {
            message = "Default weather data",
            temperature = 20,
            condition = "Unknown"
        });
    }
}
```

---

## Step-by-Step Demo

### Prerequisites

1. Start the application: `dotnet run`
2. Open Swagger UI: `https://localhost:7245/swagger`

### Demo Flow

#### Step 1: Prime the Cache (Store Good Data)

**Endpoint:** `GET /api/FallbackDemo/prime-cache`

```bash
curl https://localhost:7245/api/FallbackDemo/prime-cache
```

**What happens:**

- Calls `/api/MockExternalApi/healthy` (always succeeds)
- Gets fresh weather data
- **Caches it** for future fallback use
- Cache expires after 5 minutes (absolute) or 2 minutes (sliding)

**Expected Response:**

```json
{
  "status": "Success",
  "message": "Cache primed with fresh data",
  "data": {
    "message": "Service is healthy!",
    "temperature": 25,
    "condition": "Sunny"
  },
  "durationMs": 50,
  "note": "Now call /with-fallback - it will return this cached data when service is down"
}
```

**Console Logs:**

```
[12:30:00 INF] Priming cache with fresh data...
[12:30:00 INF] ✅ Service call succeeded - caching response
[12:30:00 INF] 💾 Cached weather data for fallback
[12:30:00 INF] ✅ Cache primed successfully
```

---

#### Step 2: Call WITHOUT Fallback (See the Problem)

**Endpoint:** `GET /api/FallbackDemo/without-fallback`

```bash
curl https://localhost:7245/api/FallbackDemo/without-fallback
```

**What happens:**

- Calls `/api/MockExternalApi/down` (always fails with 503)
- No fallback configured
- **Returns error to user** 😢
- Poor user experience

**Expected Response:**

```json
{
  "status": "Error",
  "message": "Service is down. WITHOUT fallback, user sees this error.",
  "durationMs": 30,
  "userExperience": "😢 Broken page - user is frustrated"
}
```

**HTTP Status Code:** `503 Service Unavailable`

**Console Logs:**

```
[12:31:00 INF] Calling service WITHOUT fallback protection...
[12:31:00 ERR] MockExternalApi DOWN - Service completely unavailable
[12:31:00 ERR] ❌ Service failed - User sees ERROR (no fallback)
```

---

#### Step 3: Call WITH Fallback (See the Solution)

**Endpoint:** `GET /api/FallbackDemo/with-fallback`

```bash
curl https://localhost:7245/api/FallbackDemo/with-fallback
```

**What happens:**

- Attempts to call `/api/MockExternalApi/down` (fails)
- **Fallback is triggered** 🔄
- Returns **cached data** from Step 1 (still fresh)
- User sees data instead of error! 😊

**Expected Response:**

```json
{
  "status": "Success (Fallback)",
  "message": "Service is down, but fallback returned cached/default data",
  "data": {
    "message": "Service is healthy!",
    "temperature": 25,
    "condition": "Sunny"
  },
  "durationMs": 5,
  "userExperience": "😊 User sees data (even if stale) - better than error!",
  "note": "This is cached data - real service is unavailable"
}
```

**HTTP Status Code:** `200 OK` (Success!)

**Console Logs:**

```
[12:32:00 INF] Calling service WITH fallback protection...
[12:32:00 ERR] MockExternalApi DOWN - Service completely unavailable
[12:32:00 ERR] Error calling service - fallback will handle this
[12:32:00 WRN] 🔄 FALLBACK triggered! Returning cached/default data
[12:32:00 INF] ✅ Retrieved weather data from cache
[12:32:00 INF] 📦 Returning CACHED data
[12:32:00 WRN] ⚠️ Fallback executed - service unavailable, using alternative data
[12:32:00 INF] ✅ Returned data (from fallback) after 5ms
```

**Key Observation:** User gets **200 OK** with cached data instead of **503 Error**!

---

#### Step 4: Test Default Fallback (No Cache)

Wait 5+ minutes for cache to expire, or restart application, then:

**Endpoint:** `GET /api/FallbackDemo/with-fallback` (without priming cache)

```bash
curl https://localhost:7245/api/FallbackDemo/with-fallback
```

**What happens:**

- Service fails
- Fallback looks for cached data → **Not found** (expired/never cached)
- Returns **default data** instead

**Expected Response:**

```json
{
  "status": "Success (Fallback)",
  "message": "Service is down, but fallback returned cached/default data",
  "data": {
    "message": "Default weather data (cache unavailable)",
    "temperature": 20,
    "condition": "Unknown",
    "note": "This is fallback data - actual service is unavailable"
  },
  "durationMs": 5,
  "userExperience": "😊 User sees data (even if stale) - better than error!",
  "note": "This is default data - real service is unavailable"
}
```

**Console Logs:**

```
[12:35:00 WRN] 🔄 FALLBACK triggered! Returning cached/default data
[12:35:00 WRN] ❌ No cached weather data available
[12:35:00 INF] 📋 Returning DEFAULT data (no cache available)
[12:35:00 WRN] ⚠️ Fallback executed - service unavailable, using alternative data
```

---

## Visual Comparison

### Without Fallback:

```
User Request → Service DOWN → ❌ 503 Error → 😢 User sees error page
```

### With Fallback (Cached Data Available):

```
User Request → Service DOWN → 🔄 Fallback → 📦 Return Cache → ✅ 200 OK → 😊 User sees data
```

### With Fallback (No Cache):

```
User Request → Service DOWN → 🔄 Fallback → 📋 Return Default → ✅ 200 OK → 😊 User sees something
```

---

## Key Concepts

### 1. **Graceful Degradation**

Better to show **something** (cached/default data) than **nothing** (error page).

### 2. **Cache-First Strategy**

```
Primary Service → Fails → Try Cache → Still Fails → Return Default
```

### 3. **Transparency**

Always indicate to users when showing cached/default data:

```json
{
  "note": "This is cached data from 2 minutes ago",
  "isFallback": true,
  "cachedAt": "2024-11-13T12:30:00Z"
}
```

### 4. **Cache Expiration**

- **Absolute:** Data expires after fixed time (5 minutes)
- **Sliding:** Data expires if not accessed (2 minutes)

---

## Fallback Strategies

### Strategy 1: Cached Data (Most Common)

```csharp
// Return last successful response
var cached = _cache.Get("last-response");
if (cached != null) return cached;
```

**Use when:** Data doesn't change frequently (products, prices, weather)

---

### Strategy 2: Default/Static Data

```csharp
// Return hardcoded safe default
return new Response
{
    Message = "Service unavailable",
    Value = 0
};
```

**Use when:** Better to show placeholder than nothing (search results, recommendations)

---

### Strategy 3: Alternative Service

```csharp
// Call backup/mirror service
try {
    return await _primaryService.GetAsync();
} catch {
    return await _backupService.GetAsync();
}
```

**Use when:** Multiple providers available (payment gateways, shipping providers)

---

### Strategy 4: Degraded Functionality

```csharp
// Disable non-critical features
return new Response
{
    Products = cachedProducts,
    Recommendations = null,  // Disable this feature
    Reviews = null           // Disable this feature
};
```

**Use when:** Core functionality must work, extras can be disabled

---

## Combining Patterns

### Fallback + Retry

```csharp
builder.AddRetry(new() { MaxRetryAttempts = 3 });
builder.AddFallback(new() { FallbackAction = ReturnCached });

// Timeline:
// Attempt 1 fails → Retry
// Attempt 2 fails → Retry
// Attempt 3 fails → Fallback returns cached data
```

**Best practice:** Try to recover first (retry), then degrade gracefully (fallback)

---

### Fallback + Circuit Breaker

```csharp
builder.AddCircuitBreaker(new() { FailureRatio = 0.5 });
builder.AddFallback(new() { FallbackAction = ReturnCached });

// When circuit OPEN:
// Request → Circuit rejects → Fallback returns cached data
// Benefit: Fast fail + graceful degradation
```

---

### Fallback + Timeout

```csharp
builder.AddTimeout(TimeSpan.FromSeconds(5));
builder.AddFallback(new() { FallbackAction = ReturnCached });

// If service is slow (> 5s):
// Request → Timeout → Fallback returns cached data
// Benefit: Don't wait forever, return something quickly
```

---

## Real-World Use Cases

### 1. **Product Catalog**

**Scenario:** Product service down during Black Friday sale  
**Fallback:** Show cached products (may be 1 hour old)  
**Benefit:** Users can still browse and buy, revenue maintained

### 2. **Weather Widget**

**Scenario:** Weather API rate limit exceeded  
**Fallback:** Show last known weather + "Updated 30 minutes ago"  
**Benefit:** Page loads normally, widget shows stale data instead of error

### 3. **Recommendation Engine**

**Scenario:** ML service unavailable  
**Fallback:** Show "Popular items" instead of personalized recommendations  
**Benefit:** Users still see products, conversion rate maintained

### 4. **Payment Gateway**

**Scenario:** Primary payment gateway down  
**Fallback:** Switch to backup gateway (Stripe → PayPal)  
**Benefit:** Checkout still works, no lost sales

### 5. **User Profile Images**

**Scenario:** CDN serving avatars is down  
**Fallback:** Show default avatar placeholder  
**Benefit:** Page still renders, users can still use the app

---

## Kibana Log Queries

### Filter Fallback Events

```
message: "FALLBACK triggered"
```

### See Cached vs Default Returns

```
message: "Returning CACHED data" OR message: "Returning DEFAULT data"
```

### Fallback Execution Logs

```
fields.SourceContext: "ResilientApp.Controllers.FallbackDemoController"
AND message: "Fallback executed"
```

### Compare With vs Without Fallback

```
fields.RequestPath: "/api/FallbackDemo/without-fallback" OR
fields.RequestPath: "/api/FallbackDemo/with-fallback"
```

---

## Configuration Tuning

### Production Recommendations

#### Cache Duration

```csharp
// Frequently changing data (stock prices)
AbsoluteExpiration = TimeSpan.FromMinutes(1)

// Rarely changing data (product catalog)
AbsoluteExpiration = TimeSpan.FromHours(24)

// User-specific data (profile)
SlidingExpiration = TimeSpan.FromMinutes(15)
```

#### Fallback Triggers

```csharp
// Be specific about what triggers fallback
ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
    .Handle<HttpRequestException>()     // Network errors
    .Handle<TimeoutException>()         // Timeouts
    .HandleResult(r => r.StatusCode == HttpStatusCode.ServiceUnavailable)  // 503 only
    // Don't fallback on 401/403 (auth errors should be shown to user)
```

---

## Common Issues & Solutions

### Issue 1: "Cache never has data"

**Problem:** Forgot to cache successful responses  
**Solution:**

```csharp
if (response.IsSuccessStatusCode)
{
    var content = await response.Content.ReadAsStringAsync();
    _cache.Set("key", content);  // ← Don't forget this!
    return content;
}
```

---

### Issue 2: "Fallback returns stale data forever"

**Problem:** Cache never expires  
**Solution:**

```csharp
var options = new MemoryCacheEntryOptions
{
    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)  // ← Always set expiration
};
_cache.Set("key", data, options);
```

---

### Issue 3: "Fallback hides real problems"

**Problem:** Service is broken, but users don't report it (fallback masks it)  
**Solution:**

```csharp
// Always log and alert when fallback is used
OnFallback = args =>
{
    _logger.LogError("⚠️ FALLBACK ACTIVE - Service may be down!");
    _metrics.IncrementFallbackCounter();  // Track this!
    _alertService.NotifyOnCall();         // Alert ops team
    return ValueTask.CompletedTask;
}
```

**Set up monitoring:** If fallback rate > 10%, investigate immediately!

---

### Issue 4: "Users see very stale data"

**Problem:** Cache is valid but data is 24 hours old  
**Solution:**

```csharp
// Include freshness indicator in response
return new Response
{
    Data = cachedData,
    CachedAt = cacheTimestamp,
    IsFallback = true,
    Message = "Data may be up to 5 minutes old"
};
```

---

## Testing Your Fallback

### Unit Test Example

```csharp
[Fact]
public async Task WhenServiceFails_ShouldReturnCachedData()
{
    // Arrange
    _cache.Set("weather", "cached data");
    _mockService.Setup(s => s.GetAsync()).ThrowsAsync(new HttpRequestException());

    // Act
    var result = await _client.GetWeatherAsync();

    // Assert
    Assert.Equal("cached data", result);
    _logger.Verify(l => l.LogWarning(It.Is<string>(s => s.Contains("FALLBACK"))));
}

[Fact]
public async Task WhenNoCacheAvailable_ShouldReturnDefault()
{
    // Arrange - cache is empty
    _mockService.Setup(s => s.GetAsync()).ThrowsAsync(new HttpRequestException());

    // Act
    var result = await _client.GetWeatherAsync();

    // Assert
    Assert.Contains("Default weather data", result);
}
```

---

## Q&A

### Q: Should I always use fallback?

**A:** Not always. Use fallback when:

- ✅ Partial data is better than no data
- ✅ Stale data is acceptable
- ✅ User can still accomplish their goal
- ❌ Don't use for critical operations (payments, security checks)

### Q: How do I prevent showing very stale data?

**A:** Use cache expiration + include freshness indicator in UI:

```csharp
AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
// And in response:
{ "note": "Data updated 3 minutes ago" }
```

### Q: What if fallback also fails?

**A:** Have multiple fallback layers:

```csharp
1. Try primary service
2. Fallback to cache
3. Fallback to default data
4. Fallback to error page (last resort)
```

### Q: Does fallback hide monitoring issues?

**A:** Yes, if not monitored! Always:

- Log every fallback execution
- Track fallback rate as metric
- Alert if fallback rate > threshold
- Investigate why service is failing

### Q: Can I use fallback with POST/PUT requests?

**A:** Be careful! Only if idempotent:

- ✅ Safe: Retrying idempotent POST (order with idempotency key)
- ❌ Risky: Non-idempotent POST (might duplicate orders)
- Better: Return cached "request queued" response

---

## Summary

✅ **Fallback provides alternative when primary fails**  
✅ **Better to show stale data than error page**  
✅ **Multiple fallback strategies: cached, default, alternative service**  
✅ **Always indicate to users when showing fallback data**  
✅ **Monitor fallback rate - if high, investigate root cause**  
✅ **Combine with retry and circuit breaker for comprehensive protection**

**Remember:** Fallback is about **user experience** - gracefully degrade instead of failing catastrophically! 😊

---

## Production Checklist

- [ ] Identify which operations should have fallback
- [ ] Implement caching for successful responses
- [ ] Set appropriate cache expiration times
- [ ] Return default/safe data when cache is empty
- [ ] Include freshness indicators in UI ("Updated 5 min ago")
- [ ] Log all fallback executions
- [ ] Monitor fallback rate (alert if > 10%)
- [ ] Test cache expiration behavior
- [ ] Document what data is cached and for how long
- [ ] Consider user transparency (show "cached data" indicator)

**Next Step:** Combine Fallback with Retry and Circuit Breaker for defense in depth! 🛡️
