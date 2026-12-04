using Microsoft.AspNetCore.Mvc;
using RobotArm.Api.Engine;
using RobotArm.Simulation;

namespace RobotArm.Api.Controllers;

/// <summary>
/// Tek cevaplı sorular (sözleşme 3). Akan her şey hub'dan gider. Sorumlu: Alper.
/// ControllerBase tam adıyla yazılır: eski çekirdekte aynı adlı bir sınıf vardır (kılavuz 5.1, CS0104).
/// </summary>
[ApiController]
[Route("api/simulation")]
public sealed class SimulationController(ISimulationEngineFactory engines) : Microsoft.AspNetCore.Mvc.ControllerBase
{
    /// <summary>Motorun varsayılanları; sayfa bunlardan başlar, kendi varsayılanı yoktur.</summary>
    [HttpGet("defaults")]
    public RobotArmParameters Defaults() => new();

    /// <summary>
    /// Bütün koşu, olabildiğince hızlı, bütün kareler bir arada; denetim ve WinForms ile karşılaştırma için. Sunucu
    /// parametreleri kendisi denetler (WEB.S.8): geçersizse 400 + mesaj listesi, motor hiç kurulmaz.
    /// </summary>
    [HttpPost("run")]
    public ActionResult<RunResult> Run(RobotArmParameters parameters)
    {
        var problems = parameters.Problems();
        if (problems.Count > 0) return BadRequest(problems);
        ISimulationEngine engine = engines.Create(parameters);
        List<Frame> frames = engine.Run(HttpContext.RequestAborted).ToList();
        return new RunResult(frames, engine.StopReason);
    }
}
