namespace ApiEmployee.Services;

/// <summary>
/// Background service that periodically checks the API Gateway health status.
/// This is used by GatewayAwareMiddleware to determine if direct access should be allowed.
/// </summary>
public class GatewayHealthChecker : BackgroundService
{
    private readonly ILogger<GatewayHealthChecker> _logger;
    private readonly IConfiguration _configuration;
    private readonly HttpClient _httpClient;

    private volatile bool _isGatewayAvailable = true;
    private readonly object _statusLock = new();

    public GatewayHealthChecker(
        ILogger<GatewayHealthChecker> logger,
        IConfiguration configuration,
        IHttpClientFactory httpClientFactory)
    {
        _logger = logger;
        _configuration = configuration;
        _httpClient = httpClientFactory.CreateClient("GatewayHealthCheck");
    }

    /// <summary>
    /// Gets the current cached gateway availability status.
    /// </summary>
    public bool IsGatewayAvailable
    {
        get
        {
            lock (_statusLock)
            {
                return _isGatewayAvailable;
            }
        }
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var healthUrl = _configuration["GatewayAccess:HealthUrl"] ?? "http://localhost:5000/health";
        var intervalMs = _configuration.GetValue<int>("GatewayAccess:HealthCheckIntervalMs", 5000);
        var timeoutMs = _configuration.GetValue<int>("GatewayAccess:HealthCheckTimeoutMs", 2000);

        _logger.LogInformation(
            "Gateway health checker started. URL: {HealthUrl}, Interval: {Interval}ms, Timeout: {Timeout}ms",
            healthUrl, intervalMs, timeoutMs);

        while (!stoppingToken.IsCancellationRequested)
        {
            await CheckGatewayHealthAsync(healthUrl, timeoutMs, stoppingToken);
            await Task.Delay(intervalMs, stoppingToken);
        }
    }

    private async Task CheckGatewayHealthAsync(string healthUrl, int timeoutMs, CancellationToken stoppingToken)
    {
        bool newStatus;

        try
        {
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(stoppingToken);
            cts.CancelAfter(timeoutMs);

            var response = await _httpClient.GetAsync(healthUrl, cts.Token);
            newStatus = response.IsSuccessStatusCode;
        }
        catch (OperationCanceledException) when (!stoppingToken.IsCancellationRequested)
        {
            // Timeout - gateway is considered unavailable
            newStatus = false;
            _logger.LogWarning("Gateway health check timed out");
        }
        catch (HttpRequestException ex)
        {
            // Connection error - gateway is unavailable
            newStatus = false;
            _logger.LogWarning("Gateway health check failed: {Message}", ex.Message);
        }
        catch (Exception ex)
        {
            // Unexpected error - assume gateway is unavailable for safety
            newStatus = false;
            _logger.LogError(ex, "Unexpected error during gateway health check");
        }

        // Update status and log changes
        bool previousStatus;
        lock (_statusLock)
        {
            previousStatus = _isGatewayAvailable;
            _isGatewayAvailable = newStatus;
        }

        if (previousStatus != newStatus)
        {
            _logger.LogInformation(
                "Gateway status changed: {PreviousStatus} -> {NewStatus}",
                previousStatus ? "UP" : "DOWN",
                newStatus ? "UP" : "DOWN");
        }
    }
}
