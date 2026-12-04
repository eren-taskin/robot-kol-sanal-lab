using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace RobotArm.Api.Controllers;

/// <summary>Deney föyünün yeri ve indirme adı; appsettings.json'daki "ExperimentSheet" bölümünden okunur.</summary>
public sealed class ExperimentSheetOptions
{
    /// <summary>appsettings.json'daki bölümün adı.</summary>
    public const string Section = "ExperimentSheet";

    /// <summary>Föyün yolu; göreliyse sunucunun içerik köküne (src/RobotArm.Api) göredir.</summary>
    public string Path { get; set; } = "../../docs/deney_foyu/deney_foyu.pdf";

    /// <summary>Tarayıcının kaydedeceği dosya adı.</summary>
    public string DownloadName { get; set; } = "RobotArm_Deney_Foyu.pdf";
}

/// <summary>Belgeler. Uç: Alper; belgenin kendisi: Merve (docs/deney_foyu).</summary>
[ApiController]
[Route("api/simulation")]
public sealed class DocsController(IOptions<ExperimentSheetOptions> options, IWebHostEnvironment environment)
    : Microsoft.AspNetCore.Mvc.ControllerBase
{
    /// <summary>
    /// Deney föyü (PDF), indirilecek dosya olarak (Content-Disposition: attachment). Föy henüz eklenmemişse 404 + mesaj
    /// listesi (sözleşme 3).
    /// </summary>
    [HttpGet("experiment-sheet")]
    public IActionResult ExperimentSheet()
    {
        ExperimentSheetOptions sheet = options.Value;
        string path = Path.GetFullPath(Path.Combine(environment.ContentRootPath, sheet.Path));
        if (!System.IO.File.Exists(path))
            return NotFound(new List<string>
            {
                $"experiment-sheet: deney föyü henüz eklenmedi; sunucu onu \"{sheet.Path}\" yolunda arıyor (ayar: {ExperimentSheetOptions.Section}:Path).",
            });
        return PhysicalFile(path, "application/pdf", sheet.DownloadName);
    }
}
