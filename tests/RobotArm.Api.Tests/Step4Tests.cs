using System.Globalization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using RobotArm.Simulation;
using RobotArm.Simulation.Contract;
using Xunit.Abstractions;

namespace RobotArm.Api.Tests;

/// <summary>
/// Kılavuz Tablo 6, adım 4 ve WEB.D.4: 30 s'lik koşunun tempo, yığın ve duraklama ölçümleri (kılavuz Tablo 5'in bizim
/// kolumuz için tekrarı). Her test ölçtüğü sayıları yazdırır; docs/web_olcumler.md bu çıktıdan doldurulur:
/// <c>dotnet test --filter Category=Slow --logger "console;verbosity=detailed"</c>.
/// İki sınıf ayrıdır ki xUnit onları paralel koşsun (toplam ~32 s).
/// </summary>
[Trait("Category", "Slow")]
public class Step4ThirtySecondRunTests(WebApplicationFactory<Program> factory, ITestOutputHelper output)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task ThirtySecondRunKeepsPaceWithTheWallClock()
    {
        await TestPage.WarmUpAsync(factory);
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(new RobotArmParameters { DurationS = 30.0 }); // varsayılan koşu, 30 s, 10 ms
        double endS = await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(45));

        TestPage.Batch[] batches = page.Batches.ToArray();
        Frame[] frames = page.Frames.ToArray();
        double[] lags = batches.Select(b => b.AtS - b.Frames[^1].TS).ToArray();
        double rate = (batches.Length - 1) / (batches[^1].AtS - batches[0].AtS);
        var sizes = batches.GroupBy(b => b.Frames.Length).OrderByDescending(g => g.Count())
            .Select(g => $"{g.Count()} × {g.Key}");

        Step4Report.Write(output, "30 s'lik koşu (duraklamasız)",
            ("başlatma gecikmesi", $"ilk yığın {Step4Report.N(batches[0].AtS, 3)} s'de geldi (son karesi {Step4Report.N(batches[0].Frames[^1].TS, 3)} s)"),
            ("kareler", $"{frames.Length} kare, {batches.Length} yığın ({string.Join(", ", sizes)} kare)"),
            ("atlanan kare", $"{frames.Where((f, i) => Math.Abs(f.TS - i * 0.01) > 1e-9).Count()}"),
            ("mesaj hızı", $"{Step4Report.N(rate, 2)} yığın/s"),
            ("tempo (duvar − son karenin zamanı)", Step4Report.Range(lags)),
            ("bütün koşu", $"{Step4Report.N(endS, 3)} s (SimulationComplete'in geldiği an)"));

        Assert.Equal(3001, frames.Length);
        for (int i = 0; i < frames.Length; i++) Assert.Equal(i * 0.01, frames[i].TS, 9);
        Assert.All(batches.SkipLast(1), b => Assert.Equal(7, b.Frames.Length));
        Assert.InRange(rate, 13.5, 16.0);
        Assert.InRange(lags.Min(), -0.005, 0.1);
        Assert.InRange(lags.Max(), -0.005, 0.1);
        Assert.InRange(endS, 29.9, 30.1); // kılavuz adım 4: 30 s'nin 0,1 s içinde
    }
}

/// <summary>Adım 4: 30 s'lik koşuda 2 s duraklama ve iki canlı giriş.</summary>
[Trait("Category", "Slow")]
public class Step4PauseAndLiveInputTests(WebApplicationFactory<Program> factory, ITestOutputHelper output)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task PauseShiftsTheEndByItsLengthAndLiveInputsShowInTheNextBatch()
    {
        // Varsayılan hedefte ([0.5, −0.2, 0.2, 0.8]) duran kolu yalnız tabandan 0,1 rad döndüren basamak: yükseklik değişmez.
        // (Rastgele bir hedefe ani basamak, gerçek kolu zemine savurur ve koşu erken durur.)
        double[] target = [0.4, -0.2, 0.2, 0.8];
        await TestPage.WarmUpAsync(factory);
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(new RobotArmParameters { DurationS = 30.0 });

        await page.DelayUntil(10.0);
        await page.Hub.InvokeAsync("PauseSimulation");
        double pausedAtS = page.NowS;
        int batchesAtPause = page.Batches.Count;
        await page.DelayUntil(12.0);
        int batchesBeforeResume = page.Batches.Count;
        await page.Hub.InvokeAsync("ResumeSimulation");
        double pauseS = page.NowS - pausedAtS;

        await page.DelayUntil(15.0);
        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.2));
        int payloadSentAt = page.Batches.Count;
        await page.DelayUntil(20.0);
        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.JointStep, new ReferenceSettings { TargetQRad = target }));
        int referenceSentAt = page.Batches.Count;

        Task ended = await Task.WhenAny(page.Complete.Task, page.Error.Task).WaitAsync(TimeSpan.FromSeconds(50));
        if (ended == page.Error.Task)
            Assert.Fail($"Koşu erken durdu: {await page.Error.Task} (son kare t = {page.Frames.LastOrDefault()?.TS} s)");
        double endS = await page.Complete.Task;
        TestPage.Batch[] batches = page.Batches.ToArray();
        double[] lagsBefore = batches.Take(batchesAtPause).Select(b => b.AtS - b.Frames[^1].TS).ToArray();
        double[] lagsAfter = batches.Skip(batchesAtPause).Select(b => b.AtS - b.Frames[^1].TS).ToArray();
        int payloadShownIn = Array.FindIndex(batches, b => b.Frames.Any(f => f.PayloadKg == 0.2));
        int referenceShownIn = Array.FindIndex(batches, b => b.Frames.Any(f => f.QRefRad!.Zip(target).All(p => Math.Abs(p.First - p.Second) < 1e-9)));

        Step4Report.Write(output, "30 s'lik koşu, 10. s'de 2 s duraklama, 15. s'de yük, 20. s'de referans",
            ("duraklama", $"{Step4Report.N(pauseS, 3)} s; bu sürede gelen yığın: {batchesBeforeResume - batchesAtPause}"),
            ("tempo, duraklamadan önce", Step4Report.Range(lagsBefore)),
            ("tempo, duraklamadan sonra", Step4Report.Range(lagsAfter)),
            ("bütün koşu", $"{Step4Report.N(endS, 3)} s = 30 s + {Step4Report.N(endS - 30.0, 3)} s"),
            ("SetPayload(0.2)", $"gönderildiğinde {payloadSentAt} yığın gelmişti; ilk {payloadShownIn + 1}. yığında göründü"),
            ("SetReference", $"gönderildiğinde {referenceSentAt} yığın gelmişti; ilk {referenceShownIn + 1}. yığında göründü"),
            ("bağlantı", page.Hub.State.ToString()));

        Assert.Equal(0, batchesBeforeResume - batchesAtPause); // duraklarken tek yığın gelmez
        Assert.InRange(lagsBefore.Min(), -0.005, 0.1);
        Assert.InRange(lagsBefore.Max(), -0.005, 0.1);
        Assert.InRange(lagsAfter.Min() - pauseS, -0.02, 0.1); // fark duraklama kadar büyür
        Assert.InRange(lagsAfter.Max() - pauseS, -0.02, 0.1);
        Assert.InRange(endS - pauseS, 29.9, 30.1); // bitiş duraklama kadar kayar
        Assert.InRange(payloadShownIn - payloadSentAt, 0, 1); // en geç bir sonraki yığında
        Assert.InRange(referenceShownIn - referenceSentAt, 0, 1);
        Assert.Equal(3001, page.Frames.Count());
    }
}

internal static class Step4Report
{
    public static string N(double value, int digits) => value.ToString($"F{digits}", CultureInfo.InvariantCulture);

    public static string Range(double[] values) =>
        $"en küçük {N(values.Min(), 3)} s, en büyük {N(values.Max(), 3)} s, ortalama {N(values.Average(), 3)} s ({values.Length} yığın)";

    public static void Write(ITestOutputHelper output, string title, params (string Check, string Result)[] rows)
    {
        output.WriteLine($"ADIM 4 · {title}");
        foreach ((string check, string result) in rows) output.WriteLine($"| {check} | {result} |");
    }
}
