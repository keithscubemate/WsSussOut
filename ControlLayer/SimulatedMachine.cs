namespace ControlLayer;

public sealed class SimulatedMachine : IDisposable
{
    // Events
    public event EventHandler<PositionChangedEventArgs>? PositionChanged;
    public event EventHandler<MachineStateChangedEventArgs>? StateChanged;
    public event EventHandler<DiagnosticSampleEventArgs>? DiagnosticSampleAvailable;

    // Public state
    public MachineState CurrentState { get; private set; } = MachineState.Idle;
    public double CurrentPosition { get; private set; }

    // Internal
    private readonly Timer _updateTimer;
    private readonly Timer _stateTimer;
    private readonly Random _rng = new();
    private double _velocity;
    private int _stateTick;
    private bool _disposed;

    private static readonly string[] SensorIds = ["sensor-A", "sensor-B", "sensor-C", "sensor-D"];

    // State cycle durations (ticks at 200Hz)
    private const int IdleDuration = 200;        // 1 s
    private const int RunningDuration = 2000;    // 10 s
    private const int CalibratingDuration = 1000; // 5 s

    public SimulatedMachine()
    {
        // 200Hz internal update
        _updateTimer = new Timer(OnUpdate, null, TimeSpan.Zero, TimeSpan.FromMilliseconds(5));
        // State-cycle watchdog at 100ms
        _stateTimer = new Timer(OnStateTick, null, TimeSpan.FromMilliseconds(100), TimeSpan.FromMilliseconds(100));
    }

    // ── Commands ─────────────────────────────────────────────────────────────

    public void Start()
    {
        if (CurrentState is MachineState.Idle)
            SetState(MachineState.Running);
    }

    public void Stop()
    {
        if (CurrentState is MachineState.Running or MachineState.Calibrating)
            SetState(MachineState.Idle);
    }

    public void StartCalibration()
    {
        if (CurrentState is MachineState.Running)
            SetState(MachineState.Calibrating);
    }

    public void TriggerFault()
    {
        if (CurrentState is not MachineState.Fault)
            SetState(MachineState.Fault);
    }

    public void ClearFault()
    {
        if (CurrentState is MachineState.Fault)
            SetState(MachineState.Idle);
    }

    // ── Internal update loop ─────────────────────────────────────────────────

    private void OnUpdate(object? state)
    {
        switch (CurrentState)
        {
            case MachineState.Running:
                _velocity += (_rng.NextDouble() - 0.5) * 0.4;
                _velocity = Math.Clamp(_velocity, -3.0, 3.0);
                CurrentPosition += _velocity * 0.005; // dt = 5ms
                CurrentPosition = Math.Clamp(CurrentPosition, -100.0, 100.0);
                PositionChanged?.Invoke(this, new(CurrentPosition, DateTimeOffset.UtcNow));
                break;

            case MachineState.Calibrating:
                // Still move position
                _velocity += (_rng.NextDouble() - 0.5) * 0.1;
                _velocity = Math.Clamp(_velocity, -0.5, 0.5);
                CurrentPosition += _velocity * 0.005;
                CurrentPosition = Math.Clamp(CurrentPosition, -10.0, 10.0);
                PositionChanged?.Invoke(this, new(CurrentPosition, DateTimeOffset.UtcNow));

                // Emit diagnostic bursts from all 4 sensors
                foreach (var sensorId in SensorIds)
                {
                    var sampleValue = _rng.NextDouble() * 100.0 + _rng.NextDouble() * 5.0;
                    DiagnosticSampleAvailable?.Invoke(this,
                        new(sensorId, Math.Round(sampleValue, 4), DateTimeOffset.UtcNow));
                }
                break;

            case MachineState.Fault:
                // Drift slowly
                CurrentPosition += (_rng.NextDouble() - 0.5) * 0.002;
                PositionChanged?.Invoke(this, new(CurrentPosition, DateTimeOffset.UtcNow));
                break;

            case MachineState.Idle:
                // Nudge toward 0
                CurrentPosition *= 0.999;
                PositionChanged?.Invoke(this, new(CurrentPosition, DateTimeOffset.UtcNow));
                break;
        }
    }

    // ── Automatic state cycling ──────────────────────────────────────────────

    private void OnStateTick(object? state)
    {
        _stateTick++;

        switch (CurrentState)
        {
            case MachineState.Idle when _stateTick >= IdleDuration / 10:
                _stateTick = 0;
                SetState(MachineState.Running);
                break;

            case MachineState.Running when _stateTick >= RunningDuration / 10:
                _stateTick = 0;
                SetState(MachineState.Calibrating);
                break;

            case MachineState.Calibrating when _stateTick >= CalibratingDuration / 10:
                _stateTick = 0;
                SetState(MachineState.Idle);
                break;
        }
    }

    private void SetState(MachineState next)
    {
        var prev = CurrentState;
        if (prev == next) return;
        CurrentState = next;
        _stateTick = 0;
        if (next is MachineState.Running)
            _velocity = _rng.NextDouble() * 2.0 - 1.0;
        StateChanged?.Invoke(this, new(prev, next, DateTimeOffset.UtcNow));
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _updateTimer.Dispose();
        _stateTimer.Dispose();
    }
}
