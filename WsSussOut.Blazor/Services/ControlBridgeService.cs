using ControlLayer;
using Microsoft.AspNetCore.SignalR;
using WsSussOut.Blazor.Hubs;

namespace WsSussOut.Blazor.Services;

/// <summary>
/// Bridges SimulatedMachine events to SignalR clients.
/// Position is throttled to 30Hz; state changes and diagnostics forwarded immediately.
/// </summary>
public sealed class ControlBridgeService : IHostedService, IDisposable
{
    private readonly SimulatedMachine _machine;
    private readonly IHubContext<MachineHub> _hub;
    private readonly ILogger<ControlBridgeService> _logger;

    // 30Hz position push — sample latest, not every raw event
    private readonly Timer _positionTimer;
    private double _latestPosition;
    private bool _disposed;

    public ControlBridgeService(
        SimulatedMachine machine,
        IHubContext<MachineHub> hub,
        ILogger<ControlBridgeService> logger)
    {
        _machine = machine;
        _hub = hub;
        _logger = logger;
        _positionTimer = new Timer(PushPosition, null, Timeout.Infinite, Timeout.Infinite);
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        _machine.StateChanged += OnStateChanged;
        _machine.DiagnosticSampleAvailable += OnDiagnosticSample;
        _machine.PositionChanged += OnPositionChanged;

        // Start 30Hz timer (≈33.3ms period)
        _positionTimer.Change(TimeSpan.Zero, TimeSpan.FromMilliseconds(1000.0 / 30));

        _logger.LogInformation("ControlBridgeService started");
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _positionTimer.Change(Timeout.Infinite, Timeout.Infinite);
        _machine.StateChanged -= OnStateChanged;
        _machine.DiagnosticSampleAvailable -= OnDiagnosticSample;
        _machine.PositionChanged -= OnPositionChanged;

        _logger.LogInformation("ControlBridgeService stopped");
        return Task.CompletedTask;
    }

    // ── Event handlers ───────────────────────────────────────────────────────

    private void OnPositionChanged(object? sender, PositionChangedEventArgs e)
    {
        // Just capture latest; timer will push it
        Volatile.Write(ref _latestPosition, e.Position);
    }

    private void OnStateChanged(object? sender, MachineStateChangedEventArgs e)
    {
        _ = _hub.Clients.All.SendAsync("machineState", new
        {
            state = e.Current.ToString(),
            previous = e.Previous.ToString(),
            timestamp = e.Timestamp
        });
    }

    private void OnDiagnosticSample(object? sender, DiagnosticSampleEventArgs e)
    {
        _ = _hub.Clients.All.SendAsync("diagnosticSample", new
        {
            sensorId = e.SensorId,
            value = e.Value,
            timestamp = e.Timestamp
        });
    }

    private void PushPosition(object? state)
    {
        var position = Volatile.Read(ref _latestPosition);
        _ = _hub.Clients.All.SendAsync("motorPosition", new
        {
            position,
            timestamp = DateTimeOffset.UtcNow
        });
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _positionTimer.Dispose();
    }
}
