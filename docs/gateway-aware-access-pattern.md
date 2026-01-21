# Gateway-Aware Access Control Pattern

## Overview

This document describes a pattern for controlling direct access to backend microservices based on API Gateway availability. The pattern ensures that when the API Gateway is operational, all traffic must flow through it. However, when the gateway is unavailable, direct access to backend services is permitted as a fallback mechanism.

## Problem Statement

In a microservices architecture with an API Gateway, there are competing concerns:

1. **Security & Consistency**: All traffic should flow through the API Gateway to ensure consistent authentication, rate limiting, logging, and routing
2. **Availability**: If the API Gateway fails, backend services should remain accessible to prevent complete system outage

Traditional approaches force a choice between these concerns. This pattern addresses both.

## Desired Behavior

| Gateway Status | Employee Service Status | Direct Request to Employee | Result |
|----------------|------------------------|---------------------------|--------|
| UP             | UP                     | Yes                       | **REJECTED (403)** |
| UP             | UP                     | No (via Gateway)          | ALLOWED |
| DOWN           | UP                     | Yes                       | **ALLOWED (fallback)** |
| DOWN           | DOWN                   | Yes                       | Service unavailable |

## Solution Architecture

```
                                    ┌─────────────────────────┐
                                    │        Client           │
                                    └───────────┬─────────────┘
                                                │
                        ┌───────────────────────┼───────────────────────┐
                        │                       │                       │
                        ▼                       │                       ▼
               ┌─────────────────┐              │              ┌─────────────────┐
               │   API Gateway   │              │              │  Direct Access  │
               │   (Port 5000)   │              │              │  (Port 5001)    │
               └────────┬────────┘              │              └────────┬────────┘
                        │                       │                       │
                        │ Adds Header:          │                       │
                        │ X-Gateway-Secret      │                       │
                        │                       │                       │
                        ▼                       │                       ▼
               ┌────────────────────────────────┴───────────────────────────────┐
               │                      Employee Service                          │
               │  ┌──────────────────────────────────────────────────────────┐  │
               │  │                Gateway-Aware Middleware                   │  │
               │  │                                                           │  │
               │  │  1. Check X-Gateway-Secret header                        │  │
               │  │     └─► Valid? ──────────────────────────────► ALLOW     │  │
               │  │                                                           │  │
               │  │  2. No valid header?                                     │  │
               │  │     └─► Check cached gateway status                      │  │
               │  │         ├─► Gateway UP? ─────────────────────► REJECT    │  │
               │  │         └─► Gateway DOWN? ───────────────────► ALLOW     │  │
               │  └──────────────────────────────────────────────────────────┘  │
               │                                                                 │
               │  ┌──────────────────────────────────────────────────────────┐  │
               │  │              Health Check Poller (Background)             │  │
               │  │                                                           │  │
               │  │  Every 5 seconds:                                        │  │
               │  │    GET http://api-gateway:5000/health                    │  │
               │  │    Update cached gateway status                          │  │
               │  └──────────────────────────────────────────────────────────┘  │
               └─────────────────────────────────────────────────────────────────┘
```

## Components

### 1. API Gateway Configuration

The API Gateway must add a secret header to all requests it forwards to backend services.

**Responsibilities:**
- Add `X-Gateway-Secret` header with a shared secret value
- Expose a `/health` endpoint for backend services to check availability
- Forward all other headers and request body unchanged

**Example Header Addition:**
```
X-Gateway-Secret: your-secure-secret-token-here
```

### 2. Backend Service Middleware

Each backend service implements middleware that validates incoming requests.

**Decision Flow:**
```
Request Received
       │
       ▼
┌──────────────────────────┐
│ Has X-Gateway-Secret     │
│ header with valid value? │
└───────────┬──────────────┘
            │
     ┌──────┴──────┐
     │             │
    YES           NO
     │             │
     ▼             ▼
  ALLOW    ┌──────────────────┐
           │ Is Gateway       │
           │ currently UP?    │
           └────────┬─────────┘
                    │
             ┌──────┴──────┐
             │             │
            YES           NO
             │             │
             ▼             ▼
          REJECT        ALLOW
          (403)      (fallback)
```

### 3. Health Check Poller

A background process that periodically checks gateway availability.

**Characteristics:**
- Runs in a separate thread/goroutine/async task
- Polls gateway health endpoint every 5 seconds (configurable)
- Caches the result to avoid per-request latency
- Uses short timeout (2 seconds) to quickly detect failures

## Implementation Details

### Secret Header Configuration

**Environment Variables:**
```bash
# Shared between Gateway and Backend Services
GATEWAY_SECRET=your-secure-random-string-here

# Backend Service Configuration
GATEWAY_HEALTH_URL=http://api-gateway:5000/health
HEALTH_CHECK_INTERVAL=5000  # milliseconds
HEALTH_CHECK_TIMEOUT=2000   # milliseconds
```

**Security Considerations for the Secret:**
- Use a cryptographically random string (minimum 32 characters)
- Store in secure secret management (Vault, K8s Secrets, etc.)
- Rotate periodically
- Never log or expose in error messages

### Health Check Strategy

**Why Cached Health Checks?**

| Approach | Latency Impact | Accuracy | Complexity |
|----------|---------------|----------|------------|
| Per-request health check | High (+100-500ms) | Real-time | Low |
| Cached health check | None | Slightly delayed | Medium |
| Service discovery | Low | Near real-time | High |

Cached health checks provide the best balance of accuracy and performance.

**Polling Configuration Tradeoffs:**

| Interval | Detection Speed | Gateway Load | Recommended For |
|----------|-----------------|--------------|-----------------|
| 1 second | Fast | High | Critical systems |
| 5 seconds | Moderate | Low | Most applications |
| 30 seconds | Slow | Minimal | Low-traffic systems |

### Response Codes

| Scenario | HTTP Status | Response Body |
|----------|-------------|---------------|
| Valid gateway request | 2xx (normal) | Normal response |
| Direct request, gateway UP | 403 Forbidden | `{"error": "Direct access forbidden", "message": "Please use the API Gateway at http://gateway-url"}` |
| Direct request, gateway DOWN | 2xx (normal) | Normal response (fallback mode) |
| Health check endpoint | 200 OK | `{"status": "healthy"}` |

## Sequence Diagrams

### Scenario 1: Request Through Gateway (Normal Flow)

```
Client              Gateway             Employee Service
  │                    │                       │
  │  GET /api/employees│                       │
  │───────────────────►│                       │
  │                    │                       │
  │                    │  GET /api/employees   │
  │                    │  X-Gateway-Secret: xxx│
  │                    │──────────────────────►│
  │                    │                       │
  │                    │                       │ Validate header ✓
  │                    │                       │
  │                    │      200 OK           │
  │                    │◄──────────────────────│
  │                    │                       │
  │      200 OK        │                       │
  │◄───────────────────│                       │
  │                    │                       │
```

### Scenario 2: Direct Request When Gateway is UP

```
Client                          Employee Service          Gateway
  │                                    │                     │
  │  GET /api/employees (direct)       │                     │
  │───────────────────────────────────►│                     │
  │                                    │                     │
  │                                    │ No gateway header   │
  │                                    │ Check cached status │
  │                                    │ Gateway is UP       │
  │                                    │                     │
  │      403 Forbidden                 │                     │
  │◄───────────────────────────────────│                     │
  │   "Direct access forbidden"        │                     │
  │                                    │                     │
```

### Scenario 3: Direct Request When Gateway is DOWN (Fallback)

```
Client                          Employee Service          Gateway
  │                                    │                     │
  │                                    │   Health Check      │ (down)
  │                                    │────────────────────►│ X
  │                                    │   Timeout/Error     │
  │                                    │◄ ─ ─ ─ ─ ─ ─ ─ ─ ─ │
  │                                    │                     │
  │                                    │ Cache: gateway=DOWN │
  │                                    │                     │
  │  GET /api/employees (direct)       │                     │
  │───────────────────────────────────►│                     │
  │                                    │                     │
  │                                    │ No gateway header   │
  │                                    │ Check cached status │
  │                                    │ Gateway is DOWN     │
  │                                    │ ALLOW (fallback)    │
  │                                    │                     │
  │      200 OK                        │                     │
  │◄───────────────────────────────────│                     │
  │   [employee data]                  │                     │
  │                                    │                     │
```

## Edge Cases and Considerations

### 1. Gateway Restart / Flapping

**Problem:** Gateway rapidly goes up and down, causing inconsistent behavior.

**Solution:** Implement a stability threshold:
- Require N consecutive successful health checks before marking gateway as UP
- Use exponential backoff for health check retries on failures

```
Gateway DOWN ──► 3 consecutive successes ──► Gateway UP
Gateway UP ──► 1 failure ──► Gateway DOWN
```

### 2. Network Partition

**Problem:** Backend can't reach gateway health endpoint, but gateway is actually running.

**Solution:**
- Consider this as "gateway DOWN" from the backend's perspective
- Log warnings for investigation
- The fallback behavior is acceptable since the alternative (blocking all traffic) is worse

### 3. Multiple Gateway Instances

**Problem:** Load-balanced gateway with multiple instances.

**Solution:**
- Health check should target the gateway's load balancer endpoint
- If using service discovery, check for any healthy gateway instance
- Consider the gateway "UP" if at least one instance is healthy

### 4. Startup Race Condition

**Problem:** Backend starts before first health check completes.

**Solution:**
- Initialize gateway status as "UNKNOWN" or "UP" (conservative)
- Perform immediate health check on startup before accepting requests
- Or: Allow direct access during startup grace period

### 5. Secret Header Leakage

**Problem:** Client discovers and uses the gateway secret header.

**Mitigations:**
- Never return the secret in error messages
- Use short-lived tokens (JWT) instead of static secrets for higher security
- Implement IP-based restrictions as additional layer
- Monitor for direct requests with valid secrets (anomaly detection)

## Alternative Approaches Comparison

### Service Mesh (Istio/Linkerd)

**How it works:** Authorization policies at the network level.

**Pros:**
- No application code changes
- Centralized policy management
- mTLS-based identity

**Cons:**
- Requires service mesh infrastructure
- Doesn't natively support health-based dynamic policies
- Operational complexity

**When to use:** Large Kubernetes deployments with existing service mesh.

### Kubernetes Network Policies

**How it works:** L3/L4 network rules blocking direct access.

**Pros:**
- Native Kubernetes resource
- No application changes

**Cons:**
- Static rules (no fallback support)
- Requires compatible CNI

**When to use:** When fallback is not required (strict gateway enforcement).

### JWT Gateway Verification

**How it works:** Gateway signs short-lived JWTs for each request.

**Pros:**
- Cryptographically secure
- Can include request context
- No shared secret distribution

**Cons:**
- Higher complexity
- JWT generation/validation overhead
- Still needs health check for fallback

**When to use:** High-security environments, or when request context needs to be cryptographically verified.

## Monitoring and Observability

### Metrics to Track

| Metric | Description | Alert Threshold |
|--------|-------------|-----------------|
| `gateway_health_check_success` | Counter of successful health checks | N/A |
| `gateway_health_check_failure` | Counter of failed health checks | > 3 consecutive |
| `direct_access_rejected` | Counter of rejected direct requests | Sudden spike |
| `direct_access_fallback` | Counter of allowed fallback requests | Any occurrence |
| `gateway_status` | Gauge (1=UP, 0=DOWN) | Change events |

### Log Events

```json
{
  "event": "gateway_status_change",
  "previous": "UP",
  "current": "DOWN",
  "timestamp": "2024-01-15T10:30:00Z"
}

{
  "event": "direct_access_rejected",
  "client_ip": "192.168.1.100",
  "path": "/api/employees",
  "reason": "gateway_available",
  "timestamp": "2024-01-15T10:30:00Z"
}

{
  "event": "direct_access_allowed_fallback",
  "client_ip": "192.168.1.100",
  "path": "/api/employees",
  "reason": "gateway_unavailable",
  "timestamp": "2024-01-15T10:30:00Z"
}
```

### Dashboard Suggestions

1. **Gateway Health Timeline**: Shows gateway UP/DOWN status over time
2. **Request Flow Distribution**: Pie chart of gateway vs direct vs fallback requests
3. **Fallback Events**: Timeline of when fallback mode was active
4. **Rejected Requests**: Count and source IPs of rejected direct access attempts

## Testing Strategy

### Unit Tests

1. Middleware allows requests with valid gateway header
2. Middleware rejects requests without header when gateway is UP
3. Middleware allows requests without header when gateway is DOWN
4. Health check poller updates cached status correctly

### Integration Tests

1. End-to-end request through gateway succeeds
2. Direct request is rejected when gateway is running
3. Direct request succeeds when gateway is stopped
4. Gateway restart triggers status change in backend

### Chaos Testing

1. Kill gateway process → verify fallback activates
2. Network partition between backend and gateway → verify fallback
3. Gateway returns 500 errors → verify behavior (should treat as DOWN)
4. Slow gateway health endpoint → verify timeout handling

## Security Considerations

1. **Secret Management**: Store gateway secret in secure vault, not in code
2. **Transport Security**: Use HTTPS/TLS for all communication
3. **Secret Rotation**: Implement zero-downtime secret rotation
4. **Audit Logging**: Log all direct access attempts (rejected and fallback)
5. **Rate Limiting**: Still enforce rate limits even in fallback mode
6. **Authentication**: Fallback mode should still require user authentication

## Conclusion

The Gateway-Aware Access Control pattern provides a practical solution for balancing security (enforcing gateway usage) with availability (allowing fallback when gateway fails). The header validation with cached health check approach offers:

- **Simplicity**: Easy to understand and implement
- **Low Latency**: Cached health checks avoid per-request overhead
- **Flexibility**: Works with any technology stack
- **Graceful Degradation**: Automatic fallback during gateway outages

This pattern is recommended for microservices architectures where both gateway enforcement and high availability are important requirements.
