# Resilient app development

### What is Resilience?

The ability of an application to recover from transient failures. This help you to reduce downtime, improve user experience, prevent cascading failures.

### Real-World Problems

- External API temporarily unavailable (payment gateways, third-party services)
- Network latency or timeouts
- Database connection pools exhausted
- Rate limiting from external services (429 Too Many Requests)
- high load

### Cost of No Resilience

- Lost revenue during outages
- Poor user experience (hanging requests, error pages)
- Cascading failures across microservices
- Increased support tickets
- Reputation damage

## 2. Microsoft Resilience Libraries

1. Microsoft.Extensions.Resilience
2. Microsoft.Extensions.Http.Resilience

## 3. Core Resilience Patterns

### Pattern 1: Retry

Automatically retry failed operations. Good for transient failures (network blips, temporary unavailability). Can worsen problems if service is truly down. Can cause duplicate operations if not careful.

### Pattern 2: Circuit Breaker

Stop calling a failing service and give time to recover. Good to use when service is genuinely down or overwhelmed.
This prevent cascading failures and resource exhaustion.

### Pattern 3: Timeout

Set maximum wait time for operations and prevent indefinite waits. This free up resources (threads, connections) and improve user experience (don't hang forever)

### Pattern 4: Fallback

Provide alternative response when primary fails

### Pattern 5: Rate Limiting

Control inbound request volume and protect your service from overload. Prevent service overwhelm and also control the costs

### Pattern 6: Hedging

Send multiple parallel requests, use first successful response. Good when Hhigh availability is required
