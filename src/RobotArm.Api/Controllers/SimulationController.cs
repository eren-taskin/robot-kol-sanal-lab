using Microsoft.AspNetCore.Mvc;
using RobotArm.Simulation;

namespace RobotArm.Api.Controllers;

/// <summary>Tek cevaplı sorular. Akan her şey hub'dan gider. Sorumlu: Alper.</summary>
[ApiController]
[Route("api/simulation")]
public sealed class SimulationController : Microsoft.AspNetCore.Mvc.ControllerBase
{
    /// <summary>Varsayılanlar; sayfa bunlardan başlar, kendi varsayılanı yoktur.</summary>
    [HttpGet("defaults")]
    public RobotArmParameters Defaults() => new();

    /// <summary>Bütün koşu, olabildiğince hızlı; geçersiz parametrede 400 + mesaj listesi.</summary>
    [HttpPost("run")]
    public ActionResult<RunResult> Run(RobotArmParameters parameters)
    {
        var problems = parameters.Problems();
        if (problems.Count > 0) return BadRequest(problems);
        var engine = new RobotArmEngine(parameters);
        var frames = engine.Run(HttpContext.RequestAborted).ToList();
        return new RunResult(frames, engine.StopReason);
    }
}
