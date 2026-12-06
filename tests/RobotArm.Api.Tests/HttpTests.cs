using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RobotArm.Api.Controllers;
using RobotArm.Simulation;

namespace RobotArm.Api.Tests;

public class HttpTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _http = factory.CreateClient();

    [Fact]
    public async Task DefaultsAreCamelCaseAndValid()
    {
        var json = await _http.GetFromJsonAsync<JsonElement>("/api/simulation/defaults");
        Assert.Equal(0.0005, json.GetProperty("stepS").GetDouble());
        Assert.Equal(4, json.GetProperty("q0Rad").GetArrayLength());
        Assert.Equal(2, json.GetProperty("solver").GetInt32());
        var answer = await _http.PostAsJsonAsync("/api/simulation/validate", json);
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    // Oynatma hızı kaldırıldı: varsayılanlarda yok; eski bir parametre dosyasındaki speedFactor yok sayılır, hata vermez.
    [Fact]
    public async Task OldFileWithSpeedFactorIsAcceptedAndTheFieldIgnored()
    {
        var json = await _http.GetFromJsonAsync<JsonElement>("/api/simulation/defaults");
        Assert.False(json.TryGetProperty("speedFactor", out _));
        string raw = json.GetRawText();
        string old = raw[..raw.LastIndexOf('}')] + ", \"speedFactor\": 5 }"; // eski dosya: aynı ayarlar + hız alanı
        var content = new StringContent(old, Encoding.UTF8, "application/json");
        Assert.Equal(HttpStatusCode.OK, (await _http.PostAsync("/api/simulation/validate", content)).StatusCode);
        var plan = await _http.PostAsync("/api/simulation/plan", new StringContent(old, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, plan.StatusCode);
        Assert.Equal(5.0, (await plan.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("runDurationS").GetDouble());
    }

    [Fact]
    public async Task RunReturnsEveryFrame()
    {
        var answer = await _http.PostAsJsonAsync("/api/simulation/run", new { durationS = 1.0 });
        var json = await answer.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(101, json.GetProperty("frames").GetArrayLength());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("stopReason").ValueKind);
        Assert.True(json.GetProperty("frames")[0].TryGetProperty("tS", out _));
    }

    [Fact]
    public async Task ExperimentSheetIsUnderSimulation()
    {
        var sheet = await _http.GetAsync("/api/simulation/experiment-sheet");
        if (sheet.StatusCode == HttpStatusCode.OK) // föy eklenince
            Assert.Equal("application/pdf", sheet.Content.Headers.ContentType!.MediaType);
        else
        {
            Assert.Equal(HttpStatusCode.NotFound, sheet.StatusCode);
            Assert.Single((await sheet.Content.ReadFromJsonAsync<List<string>>())!);
        }
        Assert.Equal(HttpStatusCode.NotFound, (await _http.GetAsync("/api/docs/experiment-sheet")).StatusCode);
    }

    [Fact]
    public async Task ExperimentSheetIsDownloadedAsAPdfFile()
    {
        string pdf = Path.Combine(Path.GetTempPath(), $"foy_{Guid.NewGuid():N}.pdf");
        byte[] content = "%PDF-1.4 deneme föyü"u8.ToArray();
        await File.WriteAllBytesAsync(pdf, content);
        try
        {
            await using var app = WithSheetAt(pdf);
            var answer = await app.CreateClient().GetAsync("/api/simulation/experiment-sheet");

            Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
            Assert.Equal("application/pdf", answer.Content.Headers.ContentType!.MediaType);
            Assert.Equal("attachment", answer.Content.Headers.ContentDisposition!.DispositionType);
            Assert.Equal("RobotArm_Deney_Foyu.pdf", answer.Content.Headers.ContentDisposition.FileNameStar);
            Assert.Equal(content, await answer.Content.ReadAsByteArrayAsync());
        }
        finally
        {
            File.Delete(pdf);
        }
    }

    [Fact]
    public async Task MissingExperimentSheetIs404WithAMessage()
    {
        await using var app = WithSheetAt(Path.Combine(Path.GetTempPath(), "olmayan_foy.pdf"));
        var answer = await app.CreateClient().GetAsync("/api/simulation/experiment-sheet");

        Assert.Equal(HttpStatusCode.NotFound, answer.StatusCode);
        Assert.Contains("experiment-sheet", (await answer.Content.ReadFromJsonAsync<List<string>>())!.Single());
    }

    [Fact]
    public async Task RunUsesTheRegisteredEngineAndReportsAnEarlyStop()
    {
        var probes = new ProbeEngineFactory(new ProbeOptions(StopAfter: 10));
        await using var app = factory.WithEngines(probes);
        var answer = await app.CreateClient().PostAsJsonAsync("/api/simulation/run", new { durationS = 1.0 });
        var json = await answer.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Single(probes.Created);
        Assert.Equal(10, json.GetProperty("frames").GetArrayLength());
        Assert.Equal(ProbeOptions.StopReasonText, json.GetProperty("stopReason").GetString());
    }

    [Fact]
    public async Task InvalidRunNeverBuildsAnEngine()
    {
        var probes = new ProbeEngineFactory(new ProbeOptions());
        await using var app = factory.WithEngines(probes);
        var answer = await app.CreateClient().PostAsJsonAsync("/api/simulation/run", new { durationS = 601.0 });

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        Assert.Contains("durationS", (await answer.Content.ReadFromJsonAsync<List<string>>())!.Single());
        Assert.Empty(probes.Created);
    }

    private WebApplicationFactory<Program> WithSheetAt(string path) =>
        factory.WithWebHostBuilder(b => b.ConfigureTestServices(s =>
            s.PostConfigure<ExperimentSheetOptions>(o => o.Path = path)));

    [Theory]
    [InlineData("/api/simulation/validate", "{\"taskKind\":12}", "taskKind")]
    [InlineData("/api/simulation/run", "{\"stepS\":0}", "stepS")]
    [InlineData("/api/simulation/validate", "{\"stepS\":0}", "stepS")]
    [InlineData("/api/simulation/validate", "{\"payloadKg\":\"NaN\"}", "payloadKg")]
    [InlineData("/api/simulation/validate", "{\"stepS\":\"abc\"}", "stepS")]
    [InlineData("/api/simulation/validate", "{\"q0Rad\":null}", "q0Rad")]
    [InlineData("/api/simulation/validate", "bozuk", "")]
    [InlineData("/api/simulation/validate", "null", "")]
    public async Task InvalidBodyIsAnsweredWith400AndMessages(string path, string body, string field)
    {
        var answer = await _http.PostAsync(path, new StringContent(body, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        var problems = await answer.Content.ReadFromJsonAsync<List<string>>();
        Assert.Contains(problems!, p => p.Contains(field));
    }

    [Theory]
    [InlineData("http://localhost:5173", true)]
    [InlineData("http://example.com", false)]
    public async Task OnlyTheDevelopmentPageMayCall(string origin, bool allowed)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/simulation/defaults");
        request.Headers.Add("Origin", origin);
        var answer = await _http.SendAsync(request);
        Assert.Equal(allowed, answer.Headers.Contains("Access-Control-Allow-Origin"));
    }

    // Beklenmeyen hata, hangi uçta olursa olsun: 500 + Türkçe mesaj listesi (sözleşme 3). Sayfanın gövdeyi okuyabilmesi
    // için CORS başlığı 500'de de vardır (yoksa tarayıcı onu "sunucuya ulaşılamıyor" sanardı).
    [Theory]
    [InlineData(true, null, "deneme: motor kurulamadı")]
    [InlineData(false, 3, "deneme istisnası")]
    public async Task UnexpectedErrorIsAnsweredWith500AndMessages(bool failToBuild, int? throwAt, string cause)
    {
        await using var app = factory.WithEngines(new ProbeEngineFactory(new ProbeOptions(ThrowAt: throwAt, FailToBuild: failToBuild)));
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/simulation/run")
        {
            Content = new StringContent("{\"durationS\":1}", Encoding.UTF8, "application/json"),
        };
        request.Headers.Add("Origin", "http://localhost:5173");
        var answer = await app.CreateClient().SendAsync(request);

        Assert.Equal(HttpStatusCode.InternalServerError, answer.StatusCode);
        Assert.Equal("application/json", answer.Content.Headers.ContentType!.MediaType);
        Assert.True(answer.Headers.Contains("Access-Control-Allow-Origin"));
        var problems = (await answer.Content.ReadFromJsonAsync<List<string>>())!;
        Assert.Equal($"sunucu: beklenmeyen bir hata oluştu (InvalidOperationException: {cause}).", Assert.Single(problems));
    }

    // Hata ara katmanı öbür cevapları değiştirmez: validate yine 200 + ayarlar ya da 400 + mesajlar.
    [Fact]
    public async Task ValidateStillAnswers200Or400()
    {
        await using var app = factory.WithEngines(new ProbeEngineFactory(new ProbeOptions(FailToBuild: true)));
        var http = app.CreateClient();
        var ok = await http.PostAsync("/api/simulation/validate", new StringContent("{\"payloadKg\":0.2}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, ok.StatusCode);
        Assert.Equal(0.2, (await ok.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("payloadKg").GetDouble());
        var bad = await http.PostAsync("/api/simulation/validate", new StringContent("{\"payloadKg\":3}", Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Contains("payloadKg", Assert.Single((await bad.Content.ReadFromJsonAsync<List<string>>())!));
    }

    [Fact]
    public void EveryContractTypeRoundTrips()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        string first = JsonSerializer.Serialize(new RobotArmParameters(), options);
        string second = JsonSerializer.Serialize(JsonSerializer.Deserialize<RobotArmParameters>(first, options), options);
        Assert.Equal(first, second);
    }
}
