using Microsoft.AspNetCore.Mvc;
using RobotArm.Simulation;

namespace RobotArm.Api.Controllers;

/// <summary>Parametre dosyası yüklemede sunucu denetimi. Sorumlu: Yavuz Selim.</summary>
[ApiController]
[Route("api/simulation")]
public sealed class ParametersController : Microsoft.AspNetCore.Mvc.ControllerBase
{
    /// <summary>Geçerliyse 200 (boş gövde), değilse 400 + mesaj listesi. Koşu başlatmaz.</summary>
    [HttpPost("validate")]
    public IActionResult Validate(RobotArmParameters parameters)
    {
        var problems = parameters.Problems();
        return problems.Count > 0 ? BadRequest(problems) : Ok();
    }
}
