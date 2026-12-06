using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Mvc.Testing;

namespace RobotArm.Api.Tests.Files;

/// <summary>
/// Parametre dosyası ve POST /api/simulation/validate (Yavuz Selim): kılavuz Tablo 6 adım 6 ("kaydedilen dosya aynı koşuyu
/// verir, elle bozulan dosya sunucunun mesajıyla reddedilir") ve RAL-TST WT.8 adım 1–3.
/// Dosyanın biçimi sayfadakiyle aynıdır (src/RobotArm.Web/src/components/files/parameterFile.ts): parametrelerin bütün
/// alanları ve başta üç bilgi alanı (fileFormat, fileVersion, savedAt). Sunucu bilgi alanlarını yok sayar.
/// </summary>
public class ParameterFileTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _http = factory.CreateClient();

    [Fact]
    public async Task ValidParametersAreAnsweredWith200AndTheParametersTheServerRead()
    {
        string defaults = await _http.GetStringAsync("/api/simulation/defaults");
        var answer = await Validate(defaults);

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal(Canonical(defaults), Canonical(await answer.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task MissingFieldsAreFilledWithDefaultsAndUnknownFieldsAreDropped()
    {
        var answer = await Validate("""{ "fileFormat": "robotarm-parametreler", "fileVersion": 1, "speedFactor": 5, "durationS": 7 }""");

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        var json = await answer.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(7.0, json.GetProperty("durationS").GetDouble());
        Assert.Equal(0.0005, json.GetProperty("stepS").GetDouble()); // dosyada yoktu: varsayılan
        Assert.Equal(4, json.GetProperty("q0Rad").GetArrayLength());
        Assert.False(json.TryGetProperty("fileFormat", out _));
        Assert.False(json.TryGetProperty("fileVersion", out _));
        Assert.False(json.TryGetProperty("speedFactor", out _));
    }

    // WT.8 adım 2: kaydedilen dosyada yük elle 3 kg yapılır; sunucu alan adıyla reddeder.
    [Fact]
    public async Task HandEditedFileWithA3KgPayloadIsRefusedNamingTheField()
    {
        JsonObject file = await SavedFile();
        file["payloadKg"] = 3.0;
        var answer = await Validate(file.ToJsonString(Indented));

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        var problems = (await answer.Content.ReadFromJsonAsync<List<string>>())!;
        Assert.Contains(problems, p => p.StartsWith("payloadKg:", StringComparison.Ordinal));
    }

    [Theory]
    [InlineData("""{ "stepS": 0.0005, }""", "gövde: geçerli bir JSON değil (satır 1, sütun")]
    [InlineData("{\n  \"durationS\": 5\n  \"stepS\": 0.0005\n}", "gövde: geçerli bir JSON değil (satır 3,")]
    [InlineData("""{ "stepS": "abc" }""", "stepS: bir sayı (ondalık ayırıcı nokta, ör. 0.5) bekleniyordu, metin \"abc\" bulundu")]
    [InlineData("""{ "stepS": 0,0005 }""", "gövde: geçerli bir JSON değil")]
    [InlineData("""{ "q0Rad": [0, 0, "x", 0] }""", "q0Rad[2]: bir sayı")]
    [InlineData("""{ "controller": "pid" }""", "controller: bir tam sayı (0, 1, 2, 3, 4, 5 değerlerinden biri) bekleniyordu, metin \"pid\" bulundu")]
    [InlineData("""{ "taskSettings": { "circle": { "radiusM": true } } }""", "taskSettings.circle.radiusM: bir sayı")]
    [InlineData("""{ "pid": 5 }""", "pid: bir nesne ({ … }) bekleniyordu, sayı 5 bulundu")]
    [InlineData("""{ "q0Rad": 0.5 }""", "q0Rad: bir dizi ([ … ], öğeleri: bir sayı")]
    [InlineData("""[1, 2]""", "gövde: bir JSON nesnesi ({ … }) bekleniyordu, 2 öğeli bir dizi bulundu")]
    [InlineData("null", "gövde: bir JSON nesnesi ({ … }) bekleniyordu, null bulundu")]
    [InlineData("", "gövde: boş")]
    [InlineData("bozuk", "gövde: geçerli bir JSON değil")]
    public async Task UnreadableFileIsAnsweredWith400AndAMessageNamingTheFieldAndTheExpectedType(string body, string expected)
    {
        var answer = await Validate(body);

        Assert.Equal(HttpStatusCode.BadRequest, answer.StatusCode);
        var problems = (await answer.Content.ReadFromJsonAsync<List<string>>())!;
        Assert.Contains(problems, p => p.Contains(expected, StringComparison.Ordinal));
    }

    [Fact]
    public async Task ValidateNeverStartsARun()
    {
        var probes = new ProbeEngineFactory(new ProbeOptions());
        await using var app = factory.WithEngines(probes);
        var answer = await app.CreateClient().PostAsync("/api/simulation/validate",
            new StringContent(await _http.GetStringAsync("/api/simulation/defaults"), Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Empty(probes.Created);
    }

    // WT.8 adım 1, kılavuz Tablo 6 adım 6: kaydedilen dosya yeniden yüklenince aynı ayarlar ve aynı koşu (her kare).
    [Theory]
    [InlineData(5, 0.2, 0.0)]  // PS-STSMC, bilinmeyen 0,2 kg yük
    [InlineData(2, 0.3, 0.3)]  // CT, model doğru
    [InlineData(0, 0.0, 0.0)]  // PID
    public async Task SavedFileReloadsToTheSameRun(int controller, double payloadKg, double estimatedPayloadKg)
    {
        JsonObject original = JsonNode.Parse(await _http.GetStringAsync("/api/simulation/defaults"))!.AsObject();
        original["controller"] = controller;
        original["payloadKg"] = payloadKg;
        original["estimatedPayloadKg"] = estimatedPayloadKg;
        original["durationS"] = 3.0;
        original["reference"]!["targetQRad"] = new JsonArray(0.4, -0.3, 0.3, 0.6);
        string originalText = original.ToJsonString();

        // Kaydet: sayfanın yazdığı dosya. Yükle: dosyanın içeriği olduğu gibi validate'e; panele dönen ayarlar konur.
        var loadedAnswer = await Validate(SaveAsFile(original));
        Assert.Equal(HttpStatusCode.OK, loadedAnswer.StatusCode);
        string loaded = await loadedAnswer.Content.ReadAsStringAsync();
        Assert.Equal(Canonical(originalText), Canonical(loaded));

        string runOriginal = await Run(originalText);
        string runLoaded = await Run(loaded);
        Assert.Equal(runOriginal, runLoaded); // bütün kareler, bütün alanlar, bit bit
        Assert.Equal(301, JsonDocument.Parse(runLoaded).RootElement.GetProperty("frames").GetArrayLength());
    }

    // Dosya görevi ve görev ayarlarını da taşır: yüklenince hepsi aynen döner. Eski bir dosyanın iç içe kayıtlardaki
    // bilinmeyen alanları da (üst düzeydekiler gibi) hata vermeden atılır.
    [Fact]
    public async Task SavedFileKeepsTheTaskSettingsAndOldUnknownFieldsAreIgnored()
    {
        JsonObject original = JsonNode.Parse(await _http.GetStringAsync("/api/simulation/defaults"))!.AsObject();
        original["taskKind"] = 4;
        original["durationS"] = 18.0;
        JsonNode settings = original["taskSettings"]!;
        settings["pickPlace"]!["blockMassKg"] = 0.2;
        settings["pickPlace"]!["approachS"] = 2.5;
        settings["circle"]!["radiusM"] = 0.04;
        settings["drawing"]!["text"] = "ABC";
        settings["door"]!["customerCount"] = 3;

        JsonObject file = JsonNode.Parse(SaveAsFile(original))!.AsObject();
        Assert.Equal(original["taskSettings"]!.ToJsonString(), file["taskSettings"]!.ToJsonString());
        file["speedFactor"] = 2.0;
        file["taskSettings"]!["circle"]!["oldField"] = 1;
        file["reference"]!["oldField"] = "eski";
        var answer = await Validate(file.ToJsonString(Indented));

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        Assert.Equal(Canonical(original.ToJsonString()), Canonical(await answer.Content.ReadAsStringAsync()));
    }

    // ----- yardımcılar -----

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    private Task<HttpResponseMessage> Validate(string body) =>
        _http.PostAsync("/api/simulation/validate", new StringContent(body, Encoding.UTF8, "application/json"));

    private async Task<string> Run(string parameters)
    {
        var answer = await _http.PostAsync("/api/simulation/run", new StringContent(parameters, Encoding.UTF8, "application/json"));
        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
        return await answer.Content.ReadAsStringAsync();
    }

    private async Task<JsonObject> SavedFile() =>
        JsonNode.Parse(SaveAsFile(JsonNode.Parse(await _http.GetStringAsync("/api/simulation/defaults"))!.AsObject()))!.AsObject();

    /// <summary>Sayfanın "Parametreleri kaydet"i: önce üç bilgi alanı, sonra parametrelerin bütün alanları, girintili.</summary>
    private static string SaveAsFile(JsonObject parameters)
    {
        var file = new JsonObject
        {
            ["fileFormat"] = "robotarm-parametreler",
            ["fileVersion"] = 1,
            ["savedAt"] = "2026-12-06T21:30:00.000Z",
        };
        foreach ((string name, JsonNode? value) in parameters) file[name] = value?.DeepClone();
        return file.ToJsonString(Indented);
    }

    /// <summary>Alan sırası ve boşluklardan bağımsız karşılaştırma için.</summary>
    private static string Canonical(string json) => Sort(JsonNode.Parse(json))?.ToJsonString() ?? "null";

    private static JsonNode? Sort(JsonNode? node) => node switch
    {
        JsonObject o => new JsonObject(o.OrderBy(p => p.Key, StringComparer.Ordinal)
            .Select(p => KeyValuePair.Create(p.Key, Sort(p.Value)))),
        JsonArray a => new JsonArray(a.Select(Sort).ToArray()),
        _ => node?.DeepClone(),
    };
}
