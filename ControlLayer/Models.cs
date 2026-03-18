namespace ControlLayer;

public enum MachineState
{
    Idle,
    Running,
    Calibrating,
    Fault
}

public record PositionChangedEventArgs(double Position, DateTimeOffset Timestamp);

public record MachineStateChangedEventArgs(
    MachineState Previous,
    MachineState Current,
    DateTimeOffset Timestamp);

public record DiagnosticSampleEventArgs(
    string SensorId,
    double Value,
    DateTimeOffset Timestamp);
