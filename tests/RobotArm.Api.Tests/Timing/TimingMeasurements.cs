// =====================================================================================================================
// Adım 4 zamanlama ölçümleri (kılavuz Tablo 6 adım 4, WEB.D.4; RAL-TST WT.4 ve WT.5). Sorumlu: Yavuz Selim.
//
// NASIL ÇALIŞTIRILIR (deponun kökünde, ~75 s sürer; sonuçları docs/web_olcumler.md'ye kendisi yazar):
//
//   PowerShell:  $env:ROBOTARM_TIMING = "1"; dotnet test tests/RobotArm.Api.Tests --filter "Category=Timing" --logger "console;verbosity=detailed"; Remove-Item Env:ROBOTARM_TIMING
//   bash:        ROBOTARM_TIMING=1 dotnet test tests/RobotArm.Api.Tests --filter "Category=Timing" --logger "console;verbosity=detailed"
//
// ROBOTARM_TIMING=1 verilmezse test "atlandı" görünür: sıradan `dotnet test` hem 75 s uzamasın hem de her koşuda belgeyi
// değiştirmesin. Ölçüm sırasında makinede başka ağır iş olmasın (derleme, tarayıcıda 3B görünüm): sayılar duvar saatidir.
//
// Ne ölçülür (hepsi sırayla, aynı bellek-içi sunucuda, sayfanın yaptığını yapan istemciyle, TestPage.cs):
//   1. 30 s'lik varsayılan koşu: duvar saatinde süresi, saniyedeki paket (FrameBatch) sayısı, paket başına kare (ortalama,
//      en az, en çok), atlanan kare, tempo (duvar saati − paketin son karesinin zamanı).
//   2. Aynı koşu, 10. s'de 2 s duraklatılarak: bitişin ne kadar kaydığı, duraklarken gelen paket.
//   3. Durdurma: StopSimulation döndükten sonra 2 s içinde gelen mesaj (FrameBatch, SimulationComplete, SimulationError,
//      RunStarted) sayısı; sunucuda koşu kaldı mı.
//   4. Bağlantı kapanınca (sekme kapandı): sunucudaki koşu bitti mi, ne kadar sürede, motor kare hesaplamayı bıraktı mı.
// Sonuç docs/web_olcumler.md'de <!-- TIMING:BEGIN --> ile <!-- TIMING:END --> arasına yazılır (yoksa "Adım 4"
// bölümünün sonuna eklenir); ölçüm tarihi ve makine bilgisiyle. Sınırlar ölçüm yazıldıktan sonra denetlenir: sınır
// aşılsa da sayılar belgeye girer, test kırmızı olur.
// =====================================================================================================================

using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using RobotArm.Api.Hubs;
using RobotArm.Simulation;
using Xunit.Abstractions;

namespace RobotArm.Api.Tests.Timing;

/// <summary>Ölçüm başka testlerle aynı anda koşmasın (işlemci yükü sayıları bozar).</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class TimingCollection
{
    /// <summary>Koleksiyonun adı.</summary>
    public const string Name = "Timing";
}

/// <summary>Yalnız ROBOTARM_TIMING=1 iken koşan test.</summary>
public sealed class TimingFactAttribute : FactAttribute
{
    /// <summary>Ölçümü açan ortam değişkeni.</summary>
    public const string Variable = "ROBOTARM_TIMING";

    /// <summary>Değişken yoksa testi atlar.</summary>
    public TimingFactAttribute()
    {
        if (Environment.GetEnvironmentVariable(Variable) != "1")
            Skip = $"Zamanlama ölçümü yalnız {Variable}=1 iken koşar (~75 s; docs/web_olcumler.md'yi yeniden yazar). Bkz. dosyanın başı.";
    }
}

[Trait("Category", "Timing")]
[Collection(TimingCollection.Name)]
public class TimingMeasurements(WebApplicationFactory<Program> factory, ITestOutputHelper output)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private const double RunS = 30.0;
    private const double PauseAtS = 10.0;
    private const double PauseS = 2.0;
    private const double FrameS = 0.01; // varsayılan outputIntervalS

    [TimingFact]
    public async Task Step4TimingIsMeasuredAndWrittenToTheDocs()
    {
        await TestPage.WarmUpAsync(factory);
        RunMeasurement plain = await ThirtySecondRun(pause: false);
        RunMeasurement paused = await ThirtySecondRun(pause: true);
        StopMeasurement stop = await StopRun();
        CloseMeasurement close = await CloseRun();

        string section = TimingReport.Build(plain, paused, stop, close, DateTimeOffset.Now);
        output.WriteLine(section);
        output.WriteLine($"Yazıldı: {TimingReport.WriteToDocs(section)}");

        // Kılavuz Tablo 6 adım 4'ün sınırları.
        Assert.InRange(plain.EndS, RunS - 0.1, RunS + 0.1);
        Assert.Equal(3001, plain.Frames);
        Assert.Equal(0, plain.Skipped);
        Assert.InRange(plain.LagMax, -0.005, 0.1);
        Assert.Equal(0, paused.BatchesDuringPause);
        Assert.InRange(paused.EndS - RunS - paused.PauseS, -0.1, 0.1);
        Assert.Equal(0, stop.MessagesAfter);
        Assert.Equal(0, stop.RunsLeft);
        Assert.True(close.Ended, "Bağlantı kapanınca sunucudaki koşu bitmedi.");
        Assert.Equal(close.PulledAtEnd, close.PulledLater);
        Assert.Equal(0, close.RunsLeft);
    }

    // 1 ve 2: 30 s'lik varsayılan koşu, istenirse 10. s'de 2 s duraklama.
    private async Task<RunMeasurement> ThirtySecondRun(bool pause)
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(new RobotArmParameters { DurationS = RunS });

        double pausedS = 0;
        int batchesDuringPause = 0;
        if (pause)
        {
            await page.DelayUntil(PauseAtS);
            await page.Hub.InvokeAsync("PauseSimulation");
            double pausedAt = page.NowS;
            int before = page.Batches.Count;
            await page.DelayUntil(PauseAtS + PauseS);
            batchesDuringPause = page.Batches.Count - before;
            await page.Hub.InvokeAsync("ResumeSimulation");
            pausedS = page.NowS - pausedAt;
        }

        Task ended = await Task.WhenAny(page.Complete.Task, page.Error.Task).WaitAsync(TimeSpan.FromSeconds(RunS + 20));
        if (ended == page.Error.Task) Assert.Fail($"Koşu erken durdu: {await page.Error.Task}");
        double endS = await page.Complete.Task;

        TestPage.Batch[] batches = page.Batches.ToArray();
        int[] sizes = batches.Select(b => b.Frames.Length).ToArray();
        Frame[] frames = batches.SelectMany(b => b.Frames).ToArray();
        // Tempo yalnız duraklamadan önceki paketlerde (duraklamadan sonra duraklama kadar büyür, bu beklenir).
        double[] lags = batches.Where(b => !pause || b.AtS < PauseAtS).Select(b => b.AtS - b.Frames[^1].TS).ToArray();
        double[] lagsAfter = pause ? batches.Where(b => b.AtS > PauseAtS + PauseS).Select(b => b.AtS - b.Frames[^1].TS).ToArray() : [];
        return new RunMeasurement(
            EndS: endS,
            Frames: frames.Length,
            Batches: batches.Length,
            PerBatchMin: sizes.Min(), PerBatchMax: sizes.Max(), PerBatchMean: sizes.Average(),
            BatchesPerS: batches.Length / endS,
            Skipped: frames.Where((f, i) => Math.Abs(f.TS - i * FrameS) > 1e-9).Count(),
            LagMin: lags.Min(), LagMax: lags.Max(), LagMean: lags.Average(),
            LagAfterMin: lagsAfter.DefaultIfEmpty(double.NaN).Min(), LagAfterMax: lagsAfter.DefaultIfEmpty(double.NaN).Max(),
            FirstBatchS: batches[0].AtS,
            PauseS: pausedS, BatchesDuringPause: batchesDuringPause);
    }

    // 3: Stop'tan sonra hiçbir mesaj gelmemeli, SimulationComplete bile.
    private async Task<StopMeasurement> StopRun()
    {
        const double watchS = 2.0;
        await using var page = await TestPage.OpenAsync(factory);
        var arrivals = new ConcurrentQueue<(double AtS, string Message)>();
        page.Hub.On<object>("FrameBatch", _ => arrivals.Enqueue((page.NowS, "FrameBatch")));
        page.Hub.On("SimulationComplete", () => arrivals.Enqueue((page.NowS, "SimulationComplete")));
        page.Hub.On<string>("SimulationError", _ => arrivals.Enqueue((page.NowS, "SimulationError")));
        page.Hub.On<object>("RunStarted", _ => arrivals.Enqueue((page.NowS, "RunStarted")));

        await page.StartAsync(new RobotArmParameters { DurationS = RunS });
        await page.DelayUntil(3.0);
        await page.Hub.InvokeAsync("StopSimulation");
        double stoppedAtS = page.NowS; // StopSimulation döndü: döngü bitmiş olmalı
        await page.DelayUntil(stoppedAtS + watchS);

        var runs = factory.Services.GetRequiredService<RunRegistry>();
        var after = arrivals.Where(a => a.AtS > stoppedAtS).ToArray();
        return new StopMeasurement(stoppedAtS, watchS, page.Batches.Count, after.Length,
            string.Join(", ", after.GroupBy(a => a.Message).Select(g => $"{g.Count()} {g.Key}")), runs.Count);
    }

    // 4: Bağlantı kapanınca (sekme kapandı) koşu sunucuda biter. Motoru gözlemek için deneme motoru (ProbeEngine) sarılır;
    // hesap gerçek motorundur.
    private async Task<CloseMeasurement> CloseRun()
    {
        var probes = new ProbeEngineFactory(new ProbeOptions());
        await using var app = factory.WithEngines(probes);
        var runs = app.Services.GetRequiredService<RunRegistry>();
        var page = await TestPage.OpenAsync(app);
        await page.StartAsync(new RobotArmParameters { DurationS = RunS });
        await TestPage.WaitFor(() => page.Batches.Count >= 20);
        int runsBefore = runs.Count;

        var clock = Stopwatch.StartNew();
        await page.DisposeAsync(); // sekme kapandı
        ProbeEngine engine = probes.Created.Single();
        bool ended = await Task.WhenAny(engine.Ended.Task, Task.Delay(TimeSpan.FromSeconds(5))) == engine.Ended.Task;
        double endedAfterS = clock.Elapsed.TotalSeconds;
        int pulledAtEnd = engine.Pulled;
        await Task.Delay(500);
        return new CloseMeasurement(runsBefore, ended, endedAfterS, pulledAtEnd, engine.Pulled, runs.Count);
    }
}

/// <summary>Bir 30 s'lik koşunun ölçümü.</summary>
public sealed record RunMeasurement(
    double EndS, int Frames, int Batches, int PerBatchMin, int PerBatchMax, double PerBatchMean, double BatchesPerS,
    int Skipped, double LagMin, double LagMax, double LagMean, double LagAfterMin, double LagAfterMax, double FirstBatchS,
    double PauseS, int BatchesDuringPause);

/// <summary>Durdurmanın ölçümü.</summary>
public sealed record StopMeasurement(double StoppedAtS, double WatchS, int BatchesBefore, int MessagesAfter, string After, int RunsLeft);

/// <summary>Bağlantı kapanmasının ölçümü.</summary>
public sealed record CloseMeasurement(int RunsBefore, bool Ended, double EndedAfterS, int PulledAtEnd, int PulledLater, int RunsLeft);

/// <summary>Ölçümü Markdown tablosu olarak yazar ve docs/web_olcumler.md'ye koyar.</summary>
public static class TimingReport
{
    public const string Begin = "<!-- TIMING:BEGIN (tests/RobotArm.Api.Tests/Timing/TimingMeasurements.cs yazar; elle değiştirmeyin) -->";
    public const string End = "<!-- TIMING:END -->";
    private const string BeginPrefix = "<!-- TIMING:BEGIN";

    /// <summary>Ondalık virgüllü sayı (belgenin geri kalanı gibi).</summary>
    public static string N(double value, int digits) =>
        double.IsFinite(value) ? value.ToString($"F{digits}", CultureInfo.InvariantCulture).Replace('.', ',') : "–";

    private static string Ok(bool ok) => ok ? "geçti" : "**KALDI**";

    public static string Build(RunMeasurement plain, RunMeasurement paused, StopMeasurement stop, CloseMeasurement close,
        DateTimeOffset at)
    {
        double shift = paused.EndS - 30.0;
        var text = new StringBuilder();
        text.AppendLine("### Adım 4: otomatik zamanlama ölçümü (`Timing/`)");
        text.AppendLine();
        text.AppendLine($"Ölçüm: {at.ToString("d MMMM yyyy HH:mm", CultureInfo.GetCultureInfo("tr-TR"))} (UTC{at:zzz}). Makine: {Machine.Describe()}.");
        text.AppendLine("Kod: `tests/RobotArm.Api.Tests/Timing/TimingMeasurements.cs` (nasıl çalıştırılacağı dosyanın başında). Bellek-içi");
        text.AppendLine("sunucu, sayfanın yaptığını yapan WebSocket istemcisi (`TestPage.cs`), gerçek motor, varsayılan parametreler (kapalı");
        text.AppendLine("çevrim, PS-STSMC bulanık açık, RK4, h = 0,5 ms, Ts = 2 ms, kare aralığı 10 ms), 30 s; ölçümden önce 0,3 s'lik ısınma");
        text.AppendLine("koşusu. Paket = bir `FrameBatch` mesajı. Tempo = paketin geldiği an − paketteki son karenin zamanı.");
        text.AppendLine();
        text.AppendLine("| Ölçüm | Sonuç | Beklenen (kılavuz) | |");
        text.AppendLine("|---|---|---|---|");
        text.AppendLine($"| 30 s'lik koşunun duvar saati süresi | {N(plain.EndS, 3)} s (`StartSimulation` → `SimulationComplete`) | 30 s ± 0,1 s | {Ok(Math.Abs(plain.EndS - 30.0) <= 0.1)} |");
        text.AppendLine($"| kareler | {plain.Frames} kare, atlanan {plain.Skipped} | 3001, atlanan yok | {Ok(plain.Frames == 3001 && plain.Skipped == 0)} |");
        text.AppendLine($"| paket sayısı ve hızı | {plain.Batches} paket, {N(plain.BatchesPerS, 2)} paket/s | yaklaşık 15/s | |");
        text.AppendLine($"| paket başına kare | ortalama {N(plain.PerBatchMean, 2)}, en az {plain.PerBatchMin}, en çok {plain.PerBatchMax} | 10 ms'de 7 | |");
        text.AppendLine($"| tempo | en küçük {N(plain.LagMin, 3)} s, en büyük {N(plain.LagMax, 3)} s, ortalama {N(plain.LagMean, 3)} s | 0,1 s'nin altında | {Ok(plain.LagMax <= 0.1)} |");
        text.AppendLine($"| ilk paket | {N(plain.FirstBatchS, 3)} s'de geldi | – | |");
        text.AppendLine($"| 2 s duraklama (10. s'de) | duraklama {N(paused.PauseS, 3)} s; bu sürede gelen paket {paused.BatchesDuringPause} | paket gelmez | {Ok(paused.BatchesDuringPause == 0)} |");
        text.AppendLine($"| duraklamalı koşunun bitişi | {N(paused.EndS, 3)} s: bitiş {N(shift, 3)} s kaydı (duraklamadan {N(shift - paused.PauseS, 3)} s fazla) | duraklama kadar kayar (± 0,1 s) | {Ok(Math.Abs(shift - paused.PauseS) <= 0.1)} |");
        text.AppendLine($"| tempo, duraklamadan sonra | {N(paused.LagAfterMin, 3)} – {N(paused.LagAfterMax, 3)} s | duraklama kadar büyür | |");
        text.AppendLine($"| Stop'tan sonra gelen mesaj | {stop.MessagesAfter} ({N(stop.StoppedAtS, 2)} s'de durduruldu, {N(stop.WatchS, 1)} s izlendi{(stop.MessagesAfter > 0 ? $": {stop.After}" : "")}); sunucuda kalan koşu {stop.RunsLeft} | hiçbiri, `SimulationComplete` bile | {Ok(stop.MessagesAfter == 0 && stop.RunsLeft == 0)} |");
        text.AppendLine($"| bağlantı kapanınca (sekme kapandı) | koşu {(close.Ended ? $"bitti, {N(close.EndedAfterS * 1000, 0)} ms içinde" : "**5 s içinde bitmedi**")}; motor {close.PulledAtEnd} karede durdu, 0,5 s sonra {close.PulledLater}; sunucudaki koşu {close.RunsBefore} → {close.RunsLeft} | koşu sunucuda biter | {Ok(close.Ended && close.PulledAtEnd == close.PulledLater && close.RunsLeft == 0)} |");
        text.AppendLine();
        text.AppendLine("Paket hızı burada *paket sayısı / koşunun süresi*dir; Alper'in `Step4Tests`'i aynı koşuda *(paket − 1) / ilk ile son");
        text.AppendLine("paket arası* kullanır, iki sayı yüzde birkaç farklı çıkabilir.");
        return text.ToString();
    }

    /// <summary>Bölümü belgeye yazar ve belgenin yolunu döndürür.</summary>
    public static string WriteToDocs(string section)
    {
        string path = Path.Combine(RepositoryRoot(), "docs", "web_olcumler.md");
        string doc = File.ReadAllText(path, Encoding.UTF8).Replace("\r\n", "\n");
        string block = $"{Begin}\n{section.Replace("\r\n", "\n").TrimEnd()}\n{End}";

        int begin = doc.IndexOf(BeginPrefix, StringComparison.Ordinal);
        int end = doc.IndexOf(End, StringComparison.Ordinal);
        if (begin >= 0 && end > begin)
        {
            doc = doc[..begin] + block + doc[(end + End.Length)..];
        }
        else
        {
            // İlk kez: "Adım 4" bölümünün sonuna, sonraki "## " başlığından önce.
            int step4 = doc.IndexOf("## Adım 4", StringComparison.Ordinal);
            int next = step4 < 0 ? -1 : doc.IndexOf("\n## ", step4 + 1, StringComparison.Ordinal);
            doc = next < 0 ? doc.TrimEnd() + "\n\n" + block + "\n" : doc[..(next + 1)] + block + "\n\n" + doc[(next + 1)..];
        }
        File.WriteAllText(path, doc, new UTF8Encoding(false));
        return path;
    }

    private static string RepositoryRoot()
    {
        for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
            if (File.Exists(Path.Combine(dir.FullName, "RobotArm.slnx"))) return dir.FullName;
        throw new InvalidOperationException("Deponun kökü (RobotArm.slnx) bulunamadı.");
    }
}

/// <summary>Ölçümün yapıldığı makine: işletim sistemi, işlemci, çekirdek sayısı, .NET sürümü.</summary>
public static class Machine
{
    public static string Describe() =>
        $"{RuntimeInformation.OSDescription.Trim()} ({RuntimeInformation.OSArchitecture}), {Cpu()}, "
        + $"{Environment.ProcessorCount} mantıksal çekirdek, {RuntimeInformation.FrameworkDescription}";

    private static string Cpu()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                using var key = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
                if (key?.GetValue("ProcessorNameString") is string name) return name.Trim();
            }
            else if (OperatingSystem.IsLinux() && File.Exists("/proc/cpuinfo"))
            {
                string? line = File.ReadLines("/proc/cpuinfo").FirstOrDefault(l => l.StartsWith("model name", StringComparison.Ordinal));
                if (line is not null) return line[(line.IndexOf(':') + 1)..].Trim();
            }
        }
        catch (Exception)
        {
            // İşlemcinin adı yalnız bilgi içindir.
        }
        return $"işlemci: {RuntimeInformation.ProcessArchitecture}";
    }
}
