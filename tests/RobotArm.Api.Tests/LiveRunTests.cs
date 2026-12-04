using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using RobotArm.Simulation;
using RobotArm.Simulation.Contract;

namespace RobotArm.Api.Tests;

/// <summary>
/// 4 Aralık eklemeleri (sözleşme 3 ve 4): koşunun başında RunStarted, plan görevinde uzatılan koşu süresi, POST plan ve
/// kapının zili (PressBell).
/// </summary>
public class LiveRunTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly HttpClient _http = factory.CreateClient();

    private static readonly RobotArmParameters ManualDoor = new()
    {
        TaskKind = TaskKind.Door, OutputIntervalS = 0.02,
        TaskSettings = new TaskSettings { Door = new DoorSettings { AutoPressS = -1.0 } }, // zile yalnız düğmeyle basılır
    };

    // ---- RunStarted ve koşunun süresi ----

    [Fact]
    public async Task RunStartedComesOnceBeforeTheFirstBatch()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(new RobotArmParameters { DurationS = 1.0 });
        (RunInfo info, int before) = await page.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(0, before);
        Assert.Equal(1.0, info.RunDurationS);
        Assert.Null(info.PlanDurationS);
        Assert.Contains(info.StaticObjects, o => o.Type == SceneObjectType.Table);
        Assert.All(page.Frames, f => Assert.Single(f.SceneObjects, o => o.Type == SceneObjectType.Target)); // hedef karelerde
        Assert.All(page.Frames, f => Assert.Equal(5, f.LinkFrames.Length));
    }

    [Fact]
    public async Task JamRunIsExtendedToOneRoundPlusOneSecond()
    {
        await using var page = await TestPage.OpenAsync(factory);
        // durationS 5 (varsayılan) bir tura yetmez; sunucu koşuyu ⌈43,8⌉ + 1 = 45 s yapar. Koşu hep gerçek zamanda
        // (1×) yürüdüğü için sonuna dek beklenmez: süre RunStarted'da gelir ve 5 s geçilir. Uzatılmış koşunun sonunda
        // "kolide 4/4 kavanoz" olduğunu Scene3DTests aynı süreyle (ForLiveRun) motorda sınar.
        await page.StartAsync(new RobotArmParameters { TaskKind = TaskKind.JamPacking, OutputIntervalS = 0.02 });
        (RunInfo info, _) = await page.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(45.0, info.RunDurationS);
        Assert.InRange(info.PlanDurationS!.Value, 43.7, 43.9);
        Assert.True(info.RunDurationS >= info.PlanDurationS.Value + 1.0);
        await TestPage.WaitFor(() => page.Frames.Any(f => f.TS > 5.5), timeoutS: 10.0); // istenen 5 s'yi geçti
        Assert.False(page.Complete.Task.IsCompleted);
        await page.Hub.InvokeAsync("StopSimulation");
    }

    [Fact]
    public async Task PlanEndpointGivesTheRoundAndTheRunDuration()
    {
        var jam = await (await _http.PostAsJsonAsync("/api/simulation/plan", new { taskKind = 10 })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.InRange(jam.GetProperty("planDurationS").GetDouble(), 43.7, 43.9);
        Assert.Equal(45.0, jam.GetProperty("runDurationS").GetDouble());

        var stack = await (await _http.PostAsJsonAsync("/api/simulation/plan", new { taskKind = 9, durationS = 40.0 })).Content
            .ReadFromJsonAsync<JsonElement>();
        Assert.Equal(40.0, stack.GetProperty("runDurationS").GetDouble()); // daha uzun süre kısaltılmaz

        var reference = await (await _http.PostAsJsonAsync("/api/simulation/plan", new { })).Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Null, reference.GetProperty("planDurationS").ValueKind);
        Assert.Equal(5.0, reference.GetProperty("runDurationS").GetDouble());

        var bad = await _http.PostAsJsonAsync("/api/simulation/plan", new { durationS = -1.0 });
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);
        Assert.Contains((await bad.Content.ReadFromJsonAsync<List<string>>())!, m => m.StartsWith("durationS:", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BatchRunKeepsItsDurationAndTellsThePlan()
    {
        // POST run verilen süreyle koşar (sayfanın tek karelik önizlemesi bunu kullanır); runInfo planı söyler.
        var answer = await _http.PostAsJsonAsync("/api/simulation/run", new { taskKind = 4, durationS = 0.01 });
        var json = await answer.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, json.GetProperty("frames").GetArrayLength());
        JsonElement info = json.GetProperty("runInfo");
        Assert.Equal(0.01, info.GetProperty("runDurationS").GetDouble());
        Assert.InRange(info.GetProperty("planDurationS").GetDouble(), 16.7, 16.9);
        Assert.Contains(info.GetProperty("staticObjects").EnumerateArray(), o => o.GetProperty("id").GetString() == "table");
        Assert.Equal(5, json.GetProperty("frames")[0].GetProperty("linkFrames").GetArrayLength());
    }

    // ---- zil ----

    [Fact]
    public async Task PressBellOpensTheDoor()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(ManualDoor);
        (RunInfo info, _) = await page.Started.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(RobotArmParameters.ManualDoorRunS, info.RunDurationS); // zile elle: en az 60 s

        // Kol başlangıca yaklaşıp bekleme yerine geçsin (yaklaşma 2 s, gerçek zamanda); zile basılmadan kapı açılmaz.
        await TestPage.WaitFor(() => page.Frames.Any(f => f.TS >= 2.5), timeoutS: 6.0);
        Assert.All(page.Frames, f => Assert.True(Door(f).YawRad < 1e-6));

        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("PressBell"));
        await TestPage.WaitFor(() => page.Frames.Any(f => Door(f).YawRad > 1.4), timeoutS: 20.0); // ≈ 90° açılır
        Assert.Contains(page.Frames, f => f.SceneObjects.Single(o => o.Id == "bell").StateText == "yanıyor");
        Assert.False(page.Error.Task.IsCompleted);
        await page.Hub.InvokeAsync("StopSimulation");
    }

    [Fact]
    public async Task PressBellIsRefusedOutsideTheDoorTaskAndTheRunGoesOn()
    {
        await using var page = await TestPage.OpenAsync(factory);
        await page.StartAsync(new RobotArmParameters { DurationS = 1.0 });
        await TestPage.WaitFor(() => page.Batches.Count >= 1);

        List<string> answer = await page.Hub.InvokeAsync<List<string>>("PressBell");
        string error = await page.Error.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.StartsWith("taskKind:", Assert.Single(answer), StringComparison.Ordinal);
        Assert.Equal(answer[0], error);
        await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10)); // koşu sürer ve biter
        Assert.Equal(101, page.Frames.Count());
    }

    [Fact]
    public async Task PressBellWithoutARunSaysSo()
    {
        await using var page = await TestPage.OpenAsync(factory);
        Assert.Equal(["Çalışan bir koşu yok."], await page.Hub.InvokeAsync<List<string>>("PressBell"));
    }

    private static SceneObject Door(Frame f) => f.SceneObjects.Single(o => o.Id == "door");
}
