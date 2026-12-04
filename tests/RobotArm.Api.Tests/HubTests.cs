using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.Extensions.DependencyInjection;
using RobotArm.Api.Hubs;
using RobotArm.Simulation;
using RobotArm.Simulation.Contract;

namespace RobotArm.Api.Tests;

/// <summary>Hub'ın sözleşmedeki davranışı (docs/web_sozlesme.md, bölüm 4). Hızlı testler; 30 s ölçümleri Step4Tests'te.</summary>
public class HubTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly RobotArmParameters Closed = new() { DurationS = 1.0 };

    // ---- koşu ve yığınlar ----

    [Fact]
    public async Task RunArrivesInBatchesWithoutSkippingAFrameAndCompletes()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(Closed);
        await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Frame[] frames = page.Frames.ToArray();
        Assert.Equal(101, frames.Length);
        for (int i = 0; i < frames.Length; i++) Assert.Equal(i * 0.01, frames[i].TS, 9);
        Assert.All(page.Batches.SkipLast(1), b => Assert.Equal(7, b.Frames.Length)); // 66 ms / 10 ms
        Assert.False(page.Error.Task.IsCompleted);
    }

    [Fact]
    public async Task NoFrameArrivesBeforeItsTime()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(Closed);
        double endS = await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10));

        // Yığın, son karesinin zamanı gelince gönderilir: sayfanın saati karenin zamanının gerisinde kalmaz.
        Assert.All(page.Batches, b => Assert.True(b.AtS >= b.Frames[^1].TS - 0.005, $"{b.AtS} < {b.Frames[^1].TS}"));
        Assert.InRange(endS, 1.0, 1.35); // üst sınır: yeni sunucuda ilk çağrının ısınma gecikmesi
    }

    [Fact]
    public async Task SpeedFactorScalesThePaceAndTheBatch()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(new RobotArmParameters { DurationS = 2.0, SpeedFactor = 2.0 });
        double endS = await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.InRange(endS, 1.0, 1.35); // 2 s, 2× hızla
        Assert.All(page.Batches.SkipLast(1), b => Assert.Equal(13, b.Frames.Length)); // yuvarla(66 · 2 / 10)
        Assert.Equal(201, page.Frames.Count());
    }

    [Fact]
    public async Task LiveSpeedChangeTakesEffectAtOnce()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(new RobotArmParameters { DurationS = 4.0 });
        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetSpeed", 4.0));
        double endS = await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.InRange(endS, 0.95, 1.4); // 4 s, 4× hızla
        Assert.Equal(401, page.Frames.Count()); // hız kare atlatmaz
    }

    // ---- başlatma ----

    [Fact]
    public async Task InvalidParametersAreRefusedWithAMessage()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(Closed with { StepS = 0 });
        Assert.Contains("stepS", await page.Error.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Empty(page.Batches);
    }

    [Fact]
    public async Task InvalidRestartLeavesTheOldRunRunning()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(Closed);
        await page.Hub.InvokeAsync("StartSimulation", Closed with { DurationS = -1 });

        Assert.Contains("durationS", await page.Error.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10)); // eski koşu sonuna kadar sürdü
        Assert.Equal(101, page.Frames.Count());
    }

    [Fact]
    public async Task RestartReplacesTheOldRunWithoutMixingItsFrames()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(Closed with { DurationS = 60.0 });
        await TestPage.WaitFor(() => page.Batches.Count >= 3);

        await page.Hub.InvokeAsync("StartSimulation", Closed with { PayloadKg = 0.2 });
        int before = page.Batches.Count;
        await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Frame[] after = page.Batches.Skip(before).SelectMany(b => b.Frames).ToArray();
        Assert.Equal(101, after.Length); // yalnız yeni koşunun kareleri, t = 0'dan
        Assert.Equal(0.0, after[0].TS);
        Assert.All(after, f => Assert.Equal(0.2, f.PayloadKg));
    }

    [Fact]
    public async Task EngineThatCannotBeBuiltIsReported()
    {
        await using var app = factory.WithEngines(new ProbeEngineFactory(new ProbeOptions(FailToBuild: true)));
        await using var page = await TestPage.OpenAsync(app);
        await page.StartAsync(Closed);
        Assert.Contains("Motor kurulamadı", await page.Error.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(HubConnectionState.Connected, page.Hub.State);
    }

    // ---- canlı girişler ----

    [Fact]
    public async Task LiveInputsAreCheckedAndApplied()
    {
        await using var page = await TestPage.OpenAsync(factory);
        Assert.Equal("Çalışan bir koşu yok.", (await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.3)).Single());
        await page.StartAsync(Closed with { DurationS = 60.0 });

        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.3));
        await TestPage.WaitFor(() => page.Frames.Any(f => f.PayloadKg == 0.3));
        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.JointStep, new ReferenceSettings { TargetQRad = [0.3, 0.0, 0.0, 0.0] })); // yalnız taban döner
        await TestPage.WaitFor(() => page.Frames.Any(f =>
            f.QRefRad!.Zip([0.3, 0.0, 0.0, 0.0]).All(p => Math.Abs(p.First - p.Second) < 1e-9)));
        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetSpeed", 2.0));

        Assert.Contains("payloadKg", (await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.6)).Single());
        Assert.Contains("payloadKg", (await page.Hub.InvokeAsync<List<string>>("SetPayload", double.NaN)).Single());
        Assert.Contains("speedFactor", (await page.Hub.InvokeAsync<List<string>>("SetSpeed", 0.0)).Single());
        Assert.Contains("speedFactor", (await page.Hub.InvokeAsync<List<string>>("SetSpeed", 101.0)).Single());
        Assert.Contains("reference.targetQRad", (await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.JointQuintic, new ReferenceSettings { TargetQRad = [] })).Single());
        Assert.Contains("taskKind", (await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.PickPlace, new ReferenceSettings())).Single());
        Assert.Contains("reference", (await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.JointStep, null)).Single());
        Assert.False(page.Error.Task.IsCompleted); // reddedilen canlı giriş koşuyu bozmaz
    }

    [Fact]
    public async Task ArgumentOfTheWrongTypeIsASignalRError()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await Assert.ThrowsAsync<HubException>(() => page.Hub.InvokeAsync<List<string>>("SetPayload", "abc"));
        Assert.Equal(HubConnectionState.Connected, page.Hub.State);
    }

    [Fact]
    public async Task PlanTaskRefusesALiveReference()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(Closed with { TaskKind = TaskKind.PickPlace, DurationS = 60.0 });
        Assert.Contains("taskKind", (await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.JointStep, new ReferenceSettings())).Single());
        Assert.NotEmpty(await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.45)); // blokla birlikte 0,5 kg'ı aşar
        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.2));
    }

    [Fact]
    public async Task OpenLoopRefusesALiveReference()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(Closed with { LoopMode = LoopMode.OpenLoop, DurationS = 60.0 });
        Assert.Contains("açık çevrim", (await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.JointStep, new ReferenceSettings())).Single());
    }

    // ---- duraklat, sürdür, durdur, sekme kapama ----

    [Fact]
    public async Task NothingArrivesWhilePausedAndThePauseShiftsTheEnd()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(Closed);
        await TestPage.WaitFor(() => page.Batches.Count >= 2);

        await page.Hub.InvokeAsync("PauseSimulation");
        await page.Hub.InvokeAsync("PauseSimulation"); // ikinci kez etkisiz
        double pausedAtS = page.NowS;
        int paused = page.Batches.Count;
        await Task.Delay(500);
        Assert.Equal(paused, page.Batches.Count); // Pause döndükten sonra tek yığın bile gelmez

        await page.Hub.InvokeAsync("ResumeSimulation");
        double pauseS = page.NowS - pausedAtS;
        await page.Hub.InvokeAsync("ResumeSimulation"); // beklemiyorken etkisiz
        double endS = await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.InRange(endS, 1.0 + pauseS - 0.05, 1.0 + pauseS + 0.3);
        Assert.Equal(101, page.Frames.Count());
    }

    [Fact]
    public async Task NothingArrivesAfterStop()
    {
        await using var page = await TestPage.OpenAsync(factory);
        var runs = factory.Services.GetRequiredService<RunRegistry>();
        await page.StartAsync(Closed with { DurationS = 60.0 });
        await TestPage.WaitFor(() => page.Batches.Count >= 2);

        await page.Hub.InvokeAsync("StopSimulation");
        int stopped = page.Batches.Count; // StopSimulation döndüğünde döngü bitmiştir
        await Task.Delay(500);
        Assert.Equal(stopped, page.Batches.Count);
        Assert.False(page.Complete.Task.IsCompleted);
        Assert.False(page.Error.Task.IsCompleted);
        Assert.Equal("Çalışan bir koşu yok.", (await page.Hub.InvokeAsync<List<string>>("SetSpeed", 2.0)).Single());
        Assert.Equal(0, runs.Count);
        await page.Hub.InvokeAsync("StopSimulation"); // koşu yokken etkisiz
        await page.Hub.InvokeAsync("PauseSimulation");
        await page.Hub.InvokeAsync("ResumeSimulation");
    }

    [Fact]
    public async Task ClosingTheTabEndsTheRunOnTheServer()
    {
        var probes = new ProbeEngineFactory(new ProbeOptions());
        await using var app = factory.WithEngines(probes);
        var runs = app.Services.GetRequiredService<RunRegistry>();
        var page = await TestPage.OpenAsync(app);
        await page.StartAsync(Closed with { DurationS = 60.0 });
        await TestPage.WaitFor(() => page.Batches.Count >= 2);
        Assert.Equal(1, runs.Count);

        await page.DisposeAsync(); // sekme kapandı
        ProbeEngine engine = probes.Created.Single();
        await engine.Ended.Task.WaitAsync(TimeSpan.FromSeconds(5)); // motor bırakıldı
        await TestPage.WaitFor(() => runs.Count == 0);
        int pulled = engine.Pulled;
        await Task.Delay(300);
        Assert.Equal(pulled, engine.Pulled); // sunucu artık kare hesaplamıyor
    }

    // ---- hata yolları ----

    [Fact]
    public async Task EngineExceptionReachesThePageAndKeepsTheConnection()
    {
        var probes = new ProbeEngineFactory(new ProbeOptions(ThrowAt: 30));
        await using var app = factory.WithEngines(probes);
        await using var page = await TestPage.OpenAsync(app);
        await page.StartAsync(Closed);

        Assert.Contains("deneme istisnası", await page.Error.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.False(page.Complete.Task.IsCompleted);
        Assert.Equal(HubConnectionState.Connected, page.Hub.State);
        await TestPage.WaitFor(() => app.Services.GetRequiredService<RunRegistry>().Count == 0);
    }

    [Fact]
    public async Task EarlyStopSendsItsReasonAfterTheLastBatch()
    {
        await using var app = factory.WithEngines(new ProbeEngineFactory(new ProbeOptions(StopAfter: 25)));
        await using var page = await TestPage.OpenAsync(app);
        await page.StartAsync(Closed);

        Assert.Equal(ProbeOptions.StopReasonText, await page.Error.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Equal(25, page.Frames.Count()); // son yığın da geldi
        await Task.Delay(200);
        Assert.False(page.Complete.Task.IsCompleted); // erken duran koşu SimulationComplete göndermez
    }

    [Fact]
    public async Task NaNInAFrameDoesNotDropTheConnection()
    {
        await using var app = factory.WithEngines(new ProbeEngineFactory(new ProbeOptions(NaNAt: 5)));
        await using var page = await TestPage.OpenAsync(app);
        await page.StartAsync(Closed with { DurationS = 0.5 });

        await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(5)); // NaN'dan sonraki kareler de geldi
        Frame[] frames = page.Frames.ToArray();
        Assert.Equal(51, frames.Length);
        Assert.True(double.IsNaN(frames[5].QRad[0]));
        Assert.Equal(HubConnectionState.Connected, page.Hub.State);
    }
}
