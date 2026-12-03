using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using RobotArm.Api.Hubs;

var builder = WebApplication.CreateBuilder(args);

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
app.UseCors();
app.MapControllers();
app.MapHub<SimulationHub>("/hubs/simulation");
app.Run();

/// <summary>Testlerin sunucuyu bellekte kurabilmesi için.</summary>
public partial class Program;
