# Circuit Breaker Pattern Demo - Simple Guide

## What This Demo Shows

This demonstrates the **Circuit Breaker Pattern** in resilience. It shows:

- How applications waste time without circuit breaker when services are down
- How circuit breaker "opens" to fail fast and protect resources
- The three circuit states: **Closed**, **Open**, and **Half-Open**
- Real-world logging to see circuit state changes

## The Problem Circuit Breaker Solves

**Scenario:** External service goes completely down (not just intermittent failures)

**Without Circuit Breaker:**

- ❌ Every request waits for full timeout (slow failure)
- ❌ Wastes threads and resources
- ❌ Cascading failures to other services
- ❌ Poor user experience (hanging requests)

**With Circuit Breaker:**

- ✅ After detecting failures, circuit "opens"
- ✅ Subsequent requests fail instantly (fast-fail)
- ✅ Gives failing service time to recover
- ✅ Automatically retries after break duration

---

## Circuit Breaker States

### 🟢 **CLOSED** (Normal Operation)

- Requests flow through normally
- Circuit monitors success/failure rate
- If failures exceed threshold → Opens

### 🔴 **OPEN** (Service Down - Fail Fast)

- **No requests** sent to failing service
- Requests fail **immediately** (< 100ms)
- Stays open for **break duration** (5 seconds)
- After break duration → Half-Open

### 🟡 **HALF-OPEN** (Testing Recovery)

- Circuit allows **one test request**
- If succeeds → Circuit Closes (back to normal)
- If fails → Circuit reopens (another 5 seconds)

---

## The Setup

### 1. Mock External API (`/api/MockExternalApi/down`)

- Simulates a service that's **always down**
- Always returns 503 Service Unavailable
- Perfect for demonstrating circuit breaker

### 2. Two Demo Endpoints

#### Without Circuit Breaker (`/api/CircuitBreakerDemo/without-circuit-breaker`)

- Calls failing service every time
- Waits for full failure each call
- Wastes time and resources

#### With Circuit Breaker (`/api/CircuitBreakerDemo/with-circuit-breaker`)

- Has circuit breaker protection
- Opens after 5 failures
- Fails fast when open
- Automatically tests recovery

---

## How to Run the Demo

### Step 1: Start the Application

```powershell
cd ResilientApp
dotnet run
```

Note the URL (e.g., `https://localhost:7245`)

### Step 2: Understand the Configuration

Our circuit breaker is configured with:

```csharp
FailureRatio = 0.5            // Opens at 50% failure rate
MinimumThroughput = 5         // Need 5 requests before evaluating
SamplingDuration = 10 seconds // Monitor failures over 10s window
BreakDuration = 5 seconds     // Stay open for 5s before retrying
```

### Step 3: See WITHOUT Circuit Breaker (The Problem)

```powershell
# Call this multiple times - each call wastes time waiting for failure
curl https://localhost:7245/api/CircuitBreakerDemo/without-circuit-breaker
```

**What you'll see:**

- Every request takes time to fail
- No protection
- Resources wasted on every call

**Console output:**

```
[00:51:20] INF  ========== WITHOUT CIRCUIT BREAKER DEMO ==========
[00:51:20] ERR  ❌ Request failed after 150ms - No circuit breaker protection
```

### Step 4: See WITH Circuit Breaker (The Solution)

**Call it 6 times quickly to see the circuit open:**

```powershell
# Call 1-5: Circuit is CLOSED, requests fail normally
curl https://localhost:7245/api/CircuitBreakerDemo/with-circuit-breaker

# Call 6+: Circuit OPENS, requests fail INSTANTLY!
curl https://localhost:7245/api/CircuitBreakerDemo/with-circuit-breaker
```

**What you'll see:**

**Calls 1-5 (Circuit CLOSED):**

```
[00:52:01] INF  ========== WITH CIRCUIT BREAKER DEMO ==========
[00:52:01] ERR  ❌ Request failed after 145ms
```

**Call 5 or 6 (Circuit OPENS):**

```
[00:52:05] ERR  🔴 CIRCUIT BREAKER OPENED! Too many failures. Will stay open for 5s
```

**Calls 6+ (Circuit OPEN - Fail Fast):**

```
[00:52:06] WRN  ⚡ CIRCUIT BREAKER OPEN - Request rejected instantly (2ms)
[00:52:07] WRN  ⚡ CIRCUIT BREAKER OPEN - Request rejected instantly (1ms)
```

**After 5 seconds (Circuit HALF-OPEN):**

```
[00:52:11] WRN  🟡 CIRCUIT BREAKER HALF-OPEN! Testing if service recovered...
```

---

## Visual Timeline

```
Time:  0s    1s    2s    3s    4s    5s    10s   11s
       │     │     │     │     │     │     │     │
Call:  1     2     3     4     5     CB    Test  Open
       FAIL  FAIL  FAIL  FAIL  FAIL  OPENS |     Again
       150ms 145ms 148ms 152ms 149ms ↓     ↓     ↓
                                     FAST  1ms   1ms
                                     FAIL
                                     1-2ms

Legend:
- Calls 1-5: Circuit CLOSED, each fails after ~150ms
- After call 5: Circuit OPENS (50% failure threshold met)
- Next 5 seconds: All calls fail INSTANTLY (1-2ms)
- At 10s: Circuit goes HALF-OPEN, allows test request
- If test fails: Circuit reopens for another 5s
```

---

## Key Observations

### Without Circuit Breaker

- ❌ Every call waits ~150ms to fail
- ❌ Wastes threads and connections
- ❌ No protection for cascading failures
- ❌ 10 calls = 1,500ms wasted time

### With Circuit Breaker

- ✅ First 5 calls detect the problem (~750ms)
- ✅ Circuit opens after threshold reached
- ✅ Next calls fail in 1-2ms (99% faster!)
- ✅ 10 calls = ~760ms total (760ms saved!)
- ✅ Automatically tests recovery every 5s

---

## The Configuration Explained

### In Program.cs:

```csharp
resiliencePipelineBuilder.AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
{
    FailureRatio = 0.5,           // 50% failure rate triggers open
    MinimumThroughput = 5,        // Need at least 5 requests
    SamplingDuration = TimeSpan.FromSeconds(10),  // Over 10s window
    BreakDuration = TimeSpan.FromSeconds(5),      // Stay open 5s

    OnOpened = args => { /* Log when circuit opens */ },
    OnClosed = args => { /* Log when circuit closes */ },
    OnHalfOpened = args => { /* Log when testing recovery */ }
});
```

### What Each Setting Does:

**FailureRatio = 0.5**

- Circuit opens when **50% of requests fail**
- Example: 5 failures out of 10 requests = 50% → Opens
- Lower = more sensitive (opens faster)

**MinimumThroughput = 5**

- Need at least **5 requests** before calculating failure ratio
- Prevents opening on too few samples
- Example: 1 failure out of 2 calls won't open (not enough data)

**SamplingDuration = 10 seconds**

- Monitor failures over a **10 second window**
- Only count failures from last 10 seconds
- Older failures are ignored

**BreakDuration = 5 seconds**

- Stay open (fail fast) for **5 seconds**
- After 5s, try one test request (Half-Open)
- If test succeeds → Close, if fails → Open another 5s

---

## Step-by-Step Demo Instructions

### Experiment 1: Watch Circuit Open

1. Call `/with-circuit-breaker` **6 times quickly**
2. Watch console for: `🔴 CIRCUIT BREAKER OPENED`
3. Continue calling - see instant failures (< 5ms)

### Experiment 2: Watch Circuit Test Recovery

1. After circuit opens, **wait 5 seconds**
2. Call `/with-circuit-breaker` once
3. Watch for: `🟡 CIRCUIT BREAKER HALF-OPEN`
4. Since service is still down, circuit reopens

### Experiment 3: Compare Response Times

```powershell
# Without circuit breaker - always slow
Measure-Command { curl https://localhost:7245/api/CircuitBreakerDemo/without-circuit-breaker }
# Result: ~150-200ms every time

# With circuit breaker - fast fail after opening
Measure-Command { curl https://localhost:7245/api/CircuitBreakerDemo/with-circuit-breaker }
# Result: 1-5ms when circuit is OPEN
```

### Experiment 4: View in Kibana

1. Open Kibana: http://localhost:5601
2. Go to Discover
3. Search for: `CIRCUIT BREAKER`
4. See state transitions: CLOSED → OPEN → HALF-OPEN

**Kibana Queries:**

```kql
// All circuit breaker events
message: *CIRCUIT BREAKER*

// Only OPEN events
message: "CIRCUIT BREAKER OPENED"

// Fast failures (< 10ms)
message: "Request rejected instantly"

// State transitions
message: (*OPENED* OR *CLOSED* OR *HALF-OPEN*)
```

---

## Real-World Use Cases

Circuit breakers are essential for:

1. **External APIs Going Down**

   - Payment gateways
   - Third-party services
   - Cloud services

2. **Database Overload**

   - Database down for maintenance
   - Connection pool exhausted
   - Slow queries causing timeouts

3. **Microservices Architecture**

   - Prevent cascading failures
   - One service down doesn't kill others
   - Fast-fail to upstream services

4. **Resource Protection**
   - Prevent thread exhaustion
   - Stop wasting connections
   - Maintain responsiveness

---

## Common Questions

### Q: Why not just use Retry?

**A:** Retry helps with **transient** (temporary) failures. Circuit breaker helps when service is **completely down**.

- If service is down, retrying just makes it worse!
- Circuit breaker stops trying and gives service time to recover
- **Best practice:** Use BOTH together

### Q: What if I need some requests to go through?

**A:** Consider these options:

- Adjust `FailureRatio` (higher = less sensitive)
- Implement **fallback pattern** (return cached data)
- Use **bulkhead pattern** (isolate critical requests)

### Q: How do I know the right thresholds?

**A:** Monitor your service and adjust:

- Start with: 50% failure ratio, 100 minimum throughput, 30s sampling
- Too many false opens? Increase failure ratio or minimum throughput
- Circuit not opening fast enough? Decrease thresholds
- **Monitor and tune based on real traffic**

### Q: What happens in Half-Open state?

**A:**

1. Circuit allows **one test request** through
2. **If succeeds:** Circuit CLOSES (back to normal)
3. **If fails:** Circuit reopens for another break duration
4. This continues until service recovers

### Q: Can I manually open/close the circuit?

**A:** Not directly with this configuration, but you can:

- Create health check endpoints
- Implement manual circuit control
- Use feature flags to disable services

---

## Configuration Examples

### More Sensitive (Opens Faster)

```csharp
FailureRatio = 0.3,           // Opens at 30% failures
MinimumThroughput = 3,        // Only needs 3 requests
SamplingDuration = TimeSpan.FromSeconds(5),
BreakDuration = TimeSpan.FromSeconds(10)
```

### Less Sensitive (More Tolerant)

```csharp
FailureRatio = 0.7,           // Opens at 70% failures
MinimumThroughput = 20,       // Needs 20 requests
SamplingDuration = TimeSpan.FromSeconds(30),
BreakDuration = TimeSpan.FromSeconds(3)
```

### Production Defaults (Recommended Starting Point)

```csharp
FailureRatio = 0.1,           // Opens at 10% failures
MinimumThroughput = 100,      // Needs 100 requests
SamplingDuration = TimeSpan.FromSeconds(30),
BreakDuration = TimeSpan.FromSeconds(5)
```

---

## Combining with Retry (Best Practice)

Circuit breaker works great WITH retry:

```csharp
resiliencePipelineBuilder
    .AddRetry(new HttpRetryStrategyOptions
    {
        MaxRetryAttempts = 3,
        BackoffType = DelayBackoffType.Exponential
    })
    .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions
    {
        FailureRatio = 0.5,
        MinimumThroughput = 5
    });
```

**How they work together:**

1. **First failure:** Retry tries 3 times
2. **Retry fails:** Circuit breaker counts it as 1 failure
3. **After 5 total failures:** Circuit opens
4. **Circuit open:** Retry doesn't even try (fails immediately)

**Result:** Best of both worlds!

---

## Next Steps

After understanding Circuit Breaker, explore:

1. **Timeout Pattern** - Prevent infinite waits
2. **Fallback Pattern** - Return cached/default data
3. **Bulkhead Pattern** - Isolate resources
4. **Combining All Patterns** - Production-ready resilience

---

## Quick Reference

### Circuit States

- 🟢 **CLOSED**: Normal operation
- 🔴 **OPEN**: Failing fast (< 5ms)
- 🟡 **HALF-OPEN**: Testing recovery

### Key Metrics

- **Response Time without CB**: ~150ms per failure
- **Response Time with CB (Open)**: ~1-2ms
- **Time to Open**: After 5 failures
- **Time to Test Recovery**: Every 5 seconds

### Endpoints

```
GET  /api/CircuitBreakerDemo/without-circuit-breaker  - No protection
GET  /api/CircuitBreakerDemo/with-circuit-breaker     - With protection
GET  /api/CircuitBreakerDemo/status                   - Get info
POST /api/CircuitBreakerDemo/reset                    - Reset demo
```

---

**That's it!** You now understand the Circuit Breaker pattern - one of the most important patterns for preventing cascading failures in distributed systems!
