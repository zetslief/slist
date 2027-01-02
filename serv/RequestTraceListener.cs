using System.Diagnostics;

namespace Serv;

public sealed class RequestTraceListener : BackgroundService
{
    private readonly ILogger<RequestTraceListener> _logger;
    private readonly ActivityListener _listener = new();

    public RequestTraceListener(ILogger<RequestTraceListener> logger)
    {
        _logger = logger;
        _listener = new()
        {
            ShouldListenTo = ShouldListenTo,
            Sample = (ref _) => ActivitySamplingResult.AllData,
            ActivityStarted = OnActivityStarted,
            ActivityStopped = OnActivityStopped,
        };
    }

    protected override async Task ExecuteAsync(CancellationToken cancellationToken)
    {
        _logger.LogInformation("Adding acitivty listener");
        ActivitySource.AddActivityListener(_listener);
    }

    private bool ShouldListenTo(ActivitySource source)
    {
        _logger.LogInformation("{Name} should listen", source.Name);
        return true;
    }

    private void OnActivityStarted(Activity activity)
    {
        _logger.LogInformation("{OperationName} started", activity.OperationName);
    }

    private void OnActivityStopped(Activity activity)
    {
        _logger.LogInformation("{OperationName} finished. Duration: {Duration}", activity.OperationName, activity.Duration);
    }
}