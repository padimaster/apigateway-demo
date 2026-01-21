using ApiEmployee.Services;

namespace ApiEmployee.Middleware;

/// <summary>
/// Middleware that enforces gateway-aware access control.
///
/// Behavior:
/// - If request has valid X-Gateway-Secret header -> ALLOW (came through gateway)
/// - If no valid header AND gateway is UP -> REJECT 403 (bypass attempt)
/// - If no valid header AND gateway is DOWN -> ALLOW (fallback mode)
/// </summary>
public class GatewayAwareMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GatewayAwareMiddleware> _logger;
    private readonly string _gatewaySecret;
    private readonly string[] _excludedPaths;

    public GatewayAwareMiddleware(
        RequestDelegate next,
        ILogger<GatewayAwareMiddleware> logger,
        IConfiguration configuration)
    {
        _next = next;
        _logger = logger;
        _gatewaySecret = configuration["GatewayAccess:Secret"] ?? "default-gateway-secret-change-in-production";

        // Paths that should always be accessible (health checks, metrics, etc.)
        _excludedPaths = configuration.GetSection("GatewayAccess:ExcludedPaths")
            .Get<string[]>() ?? new[] { "/health", "/metrics" };
    }

    public async Task InvokeAsync(HttpContext context, GatewayHealthChecker healthChecker)
    {
        var path = context.Request.Path.Value ?? "";

        // Skip middleware for excluded paths (health checks, etc.)
        if (IsExcludedPath(path))
        {
            await _next(context);
            return;
        }

        // Check for gateway secret header
        var hasValidSecret = context.Request.Headers.TryGetValue("X-Gateway-Secret", out var secretHeader)
                             && secretHeader == _gatewaySecret;

        if (hasValidSecret)
        {
            // Request came through the gateway - allow it
            await _next(context);
            return;
        }

        // No valid gateway header - check if gateway is available
        if (healthChecker.IsGatewayAvailable)
        {
            // Gateway is UP but request didn't come through it - reject
            _logger.LogWarning(
                "Direct access rejected. Path: {Path}, ClientIP: {ClientIP}",
                path,
                context.Connection.RemoteIpAddress);

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsJsonAsync(new
            {
                error = "Direct access forbidden",
                message = "Please use the API Gateway to access this service",
                code = "GATEWAY_REQUIRED"
            });
            return;
        }

        // Gateway is DOWN - allow direct access (fallback mode)
        _logger.LogInformation(
            "Direct access allowed (fallback mode - gateway unavailable). Path: {Path}, ClientIP: {ClientIP}",
            path,
            context.Connection.RemoteIpAddress);

        await _next(context);
    }

    private bool IsExcludedPath(string path)
    {
        return _excludedPaths.Any(excluded =>
            path.Equals(excluded, StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith(excluded + "/", StringComparison.OrdinalIgnoreCase));
    }
}

/// <summary>
/// Extension methods for registering the GatewayAwareMiddleware.
/// </summary>
public static class GatewayAwareMiddlewareExtensions
{
    public static IApplicationBuilder UseGatewayAwareAccess(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<GatewayAwareMiddleware>();
    }
}
