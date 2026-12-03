using Microsoft.AspNetCore.Mvc;

namespace RobotArm.Api.Controllers;

/// <summary>Belgeler. Uç: Alper; belgenin kendisi: Merve (docs/deney_foyu).</summary>
[ApiController]
[Route("api/simulation")]
public sealed class DocsController : Microsoft.AspNetCore.Mvc.ControllerBase
{
    /// <summary>Deney föyü (PDF); föy henüz eklenmemişse 404 + mesaj listesi.</summary>
    [HttpGet("experiment-sheet")]
    public IActionResult ExperimentSheet()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "deney_foyu.pdf");
        return System.IO.File.Exists(path)
            ? PhysicalFile(path, "application/pdf")
            : NotFound(new List<string> { "Deney föyü henüz eklenmedi (docs/deney_foyu/deney_foyu.pdf)." });
    }
}
