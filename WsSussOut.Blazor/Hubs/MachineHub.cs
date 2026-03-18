using ControlLayer;
using Microsoft.AspNetCore.SignalR;

namespace WsSussOut.Blazor.Hubs;

public class MachineHub : Hub
{
    private readonly SimulatedMachine _machine;

    public MachineHub(SimulatedMachine machine)
    {
        _machine = machine;
    }

    public override async Task OnConnectedAsync()
    {
        // Send current state snapshot to newly connected client
        await Clients.Caller.SendAsync("machineState", new
        {
            state = _machine.CurrentState.ToString(),
            timestamp = DateTimeOffset.UtcNow
        });

        await Clients.Caller.SendAsync("motorPosition", new
        {
            position = _machine.CurrentPosition,
            timestamp = DateTimeOffset.UtcNow
        });

        await base.OnConnectedAsync();
    }

    // ── Inbound commands ─────────────────────────────────────────────────────

    public Task StartMachine()
    {
        _machine.Start();
        return Task.CompletedTask;
    }

    public Task StopMachine()
    {
        _machine.Stop();
        return Task.CompletedTask;
    }

    public Task StartCalibration()
    {
        _machine.StartCalibration();
        return Task.CompletedTask;
    }

    public Task TriggerFault()
    {
        _machine.TriggerFault();
        return Task.CompletedTask;
    }

    public Task ClearFault()
    {
        _machine.ClearFault();
        return Task.CompletedTask;
    }
}
