using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using RobotArm.Api.Controllers;
using RobotArm.Api.Engine;
using RobotArm.Api.Hubs;

// Üç katman: sayfa (RobotArm.Web) ↔ bu sunucu (uygulama katmanı) ↔ RobotArm.Simulation (alan katmanı). Port 5063
// appsettings.json'daki "Urls" ve launchSettings.json'dan gelir (WEB.S.9).
var builder = WebApplication.CreateBuilder(args);

// Motor tek yerde seçilir (gerçek çekirdek, RobotArmEngine). Başka bir motor denemek için yalnız bu satır değişir
// (testler de kendi motorlarını burada değiştirir).
builder.Services.AddSingleton<ISimulationEngineFactory, RobotArmEngineFactory>();

// Çalışan canlı koşular, bağlantı başına bir tane (hub nesnesi tek çağrı yaşadığı için koşular burada tutulur).
builder.Services.AddSingleton<RunRegistry>();

// Deney föyünün yolu ve indirme adı.
builder.Services.Configure<ExperimentSheetOptions>(builder.Configuration.GetSection(ExperimentSheetOptions.Section));

// İki kapıda tek JSON kuralı: camelCase adlar; NaN istisna yerine "NaN" yazılır (yazılamayan bir NaN, SignalR
// bağlantısını koparır). Bu bir emniyet ağıdır: tanımsız değer null olmalıdır.
builder.Services
    .AddControllers(o => o.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true)
    .AddJsonOptions(o =>
    {
        o.JsonSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
        o.JsonSerializerOptions.NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals;
    })
    // Okunamayan gövde de (bozuk JSON, yanlış tür) sözleşmedeki gibi 400 + mesaj listesi olsun.
    .ConfigureApiBehaviorOptions(o => o.InvalidModelStateResponseFactory = context =>
        new BadRequestObjectResult(context.ModelState
            .Where(entry => entry.Value is { Errors.Count: > 0 })
            .Select(entry => $"{(entry.Key.Length == 0 ? "gövde" : entry.Key)}: okunamadı; JSON biçimini denetleyin.")
            .ToList()));

builder.Services.AddSignalR().AddJsonProtocol(o =>
{
    o.PayloadSerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    o.PayloadSerializerOptions.NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals;
});

// Yalnız sayfanın geliştirme sunucusu bizi başka kökenden çağırabilir.
builder.Services.AddCors(o => o.AddDefaultPolicy(policy => policy
    .WithOrigins("http://localhost:5173")
    .AllowAnyHeader()
    .AllowAnyMethod()
    .AllowCredentials()));

var app = builder.Build();

// Bütün HTTP uçları için tek hata ara katmanı: beklenmeyen bir istisna 500 + Türkçe mesaj listesi döndürür (sözleşme 3),
// gövde öbür hatalardaki gibi string[]. Hatayı ara katman günlüğe yazar. En dışta durur; CORS başlıkları cevap
// başlarken eklendiği için sayfa 500'ün gövdesini de okuyabilir. Kendi 500'ünü yazan uç (validate) etkilenmez.
// Hub yöntemlerinin hataları buradan geçmez; onları hub SimulationError ile bildirir (sözleşme 4.2).
app.UseExceptionHandler(errors => errors.Run(async context =>
{
    Exception? error = context.Features.Get<IExceptionHandlerFeature>()?.Error;
    context.Response.StatusCode = StatusCodes.Status500InternalServerError;
    await context.Response.WriteAsJsonAsync(new List<string> { ServerErrors.Message(error) });
}));
app.UseCors();
app.MapControllers();
app.MapHub<SimulationHub>("/hubs/simulation");
app.Run();

/// <summary>Testlerin sunucuyu bellekte kurabilmesi için.</summary>
public partial class Program;

/// <summary>Beklenmeyen hatanın sayfaya giden mesajı (sözleşme 1: "alanAdı: Türkçe açıklama").</summary>
public static class ServerErrors
{
    /// <summary>"sunucu: beklenmeyen bir hata oluştu (InvalidOperationException: …)."</summary>
    public static string Message(Exception? error) =>
        error is null
            ? "sunucu: beklenmeyen bir hata oluştu."
            : $"sunucu: beklenmeyen bir hata oluştu ({error.GetType().Name}: {error.Message.TrimEnd('.')}).";
}
