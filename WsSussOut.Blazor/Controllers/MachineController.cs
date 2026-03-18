using ControlLayer;
using Microsoft.AspNetCore.Mvc;

namespace WsSussOut.Blazor.Controllers;

[ApiController]
[Route("api/machine")]
public class MachineController : ControllerBase
{
    private readonly SimulatedMachine _machine;

    public MachineController(SimulatedMachine machine)
    {
        _machine = machine;
    }

    [HttpGet("snapshot")]
    public IActionResult GetSnapshot()
    {
        return Ok(new
        {
            state = _machine.CurrentState.ToString(),
            position = _machine.CurrentPosition,
            timestamp = DateTimeOffset.UtcNow
        });
    }

    [HttpPost("command")]
    public IActionResult PostCommand([FromBody] CommandRequest request)
    {
        IActionResult result = request.Command?.ToLowerInvariant() switch
        {
            "start" => Execute(_machine.Start),
            "stop" => Execute(_machine.Stop),
            "calibrate" => Execute(_machine.StartCalibration),
            "fault" => Execute(_machine.TriggerFault),
            "clear" => Execute(_machine.ClearFault),
            _ => BadRequest(new { error = $"Unknown command: {request.Command}" })
        };

        return result;
    }

    private OkObjectResult Execute(Action action)
    {
        action();
        return Ok(new
        {
            state = _machine.CurrentState.ToString(),
            timestamp = DateTimeOffset.UtcNow
        });
    }
}

public record CommandRequest(string? Command);
