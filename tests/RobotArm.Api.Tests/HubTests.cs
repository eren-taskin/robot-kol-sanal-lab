using System.Collections.Concurrent;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using RobotArm.Simulation;
using RobotArm.Simulation.Contract;

namespace RobotArm.Api.Tests;

public class HubTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly RobotArmParameters Closed = new() { DurationS = 1.0 };

    private sealed class Page : IAsyncDisposable
    {
        public required HubConnection Hub { get; init; }
        public ConcurrentQueue<Frame[]> Batches { get; } = new();
        public TaskCompletionSource Complete { get; } = new();
        public TaskCompletionSource<string> Error { get; } = new();
        public IEnumerable<Frame> Frames => Batches.SelectMany(b => b);

        public async Task WaitFor(Func<bool> condition)
        {
            for (int i = 0; i < 400 && !condition(); i++) await Task.Delay(10);
            Assert.True(condition());
        }

        public ValueTask DisposeAsync() => Hub.DisposeAsync();
    }

    private async Task<Page> Open()
    {
        var hub = new HubConnectionBuilder()
            .WithUrl("http://localhost/hubs/simulation", o =>
            {
                o.Transports = HttpTransportType.LongPolling; // bellekteki sunucunun gerçek soketi yok
                o.HttpMessageHandlerFactory = _ => factory.Server.CreateHandler();
            })
            .Build();
        var page = new Page { Hub = hub };
        hub.On<Frame[]>("FrameBatch", page.Batches.Enqueue);
        hub.On("SimulationComplete", () => page.Complete.TrySetResult());
        hub.On<string>("SimulationError", m => page.Error.TrySetResult(m));
        await hub.StartAsync();
        return page;
    }

    [Fact]
    public async Task RunArrivesInBatchesAndCompletes()
    {
        await using var page = await Open();
        await page.Hub.InvokeAsync("StartSimulation", Closed);
        await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10));
        Assert.Equal(101, page.Frames.Count());
        Assert.All(page.Batches.SkipLast(1), b => Assert.Equal(7, b.Length)); // 66 ms / 10 ms
    }

    [Fact]
    public async Task InvalidParametersAreRefusedWithAMessage()
    {
        await using var page = await Open();
        await page.Hub.InvokeAsync("StartSimulation", Closed with { StepS = 0 });
        Assert.Contains("stepS", await page.Error.Task.WaitAsync(TimeSpan.FromSeconds(5)));
        Assert.Empty(page.Batches);
    }

    [Fact]
    public async Task LiveInputsAreCheckedAndApplied()
    {
        await using var page = await Open();
        Assert.NotEmpty(await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.3)); // koşu yok
        await page.Hub.InvokeAsync("StartSimulation", Closed with { DurationS = 60.0 });

        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.3));
        await page.WaitFor(() => page.Frames.Any(f => f.PayloadKg == 0.3));
        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.JointStep, new ReferenceSettings { TargetQRad = [0.1, 0.2, 0.3, 0.4] }));
        await page.WaitFor(() => page.Frames.Any(f => f.QRefRad![3] == 0.4));
        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetSpeed", 2.0));

        Assert.Contains("payloadKg", (await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.6)).Single());
        Assert.Contains("speedFactor", (await page.Hub.InvokeAsync<List<string>>("SetSpeed", 0.0)).Single());
        Assert.Contains("reference.targetQRad", (await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.JointQuintic, new ReferenceSettings { TargetQRad = [] })).Single());
        Assert.Contains("taskKind", (await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.PickPlace, new ReferenceSettings())).Single());
        Assert.False(page.Error.Task.IsCompleted); // reddedilen canlı giriş koşuyu bozmaz
    }

    [Fact]
    public async Task PlanTaskRefusesALiveReference()
    {
        await using var page = await Open();
        await page.Hub.InvokeAsync("StartSimulation", Closed with { TaskKind = TaskKind.PickPlace, DurationS = 60.0 });
        Assert.Contains("taskKind", (await page.Hub.InvokeAsync<List<string>>("SetReference",
            TaskKind.JointStep, new ReferenceSettings())).Single());
        Assert.NotEmpty(await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.45)); // blokla birlikte 0,5 kg'ı aşar
        Assert.Empty(await page.Hub.InvokeAsync<List<string>>("SetPayload", 0.2));
    }

    [Fact]
    public async Task NothingArrivesWhilePausedOrAfterStop()
    {
        await using var page = await Open();
        await page.Hub.InvokeAsync("StartSimulation", Closed with { DurationS = 60.0 });
        await page.WaitFor(() => page.Batches.Count >= 2);

        await page.Hub.InvokeAsync("PauseSimulation");
        await Task.Delay(300);
        int paused = page.Batches.Count;
        await Task.Delay(300);
        Assert.Equal(paused, page.Batches.Count);

        await page.Hub.InvokeAsync("ResumeSimulation");
        await page.WaitFor(() => page.Batches.Count > paused);

        await page.Hub.InvokeAsync("StopSimulation");
        await Task.Delay(200);
        int stopped = page.Batches.Count;
        await Task.Delay(300);
        Assert.Equal(stopped, page.Batches.Count);
        Assert.False(page.Complete.Task.IsCompleted);
    }
}
