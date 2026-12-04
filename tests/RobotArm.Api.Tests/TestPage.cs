using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.SignalR.Client;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using RobotArm.Simulation;

namespace RobotArm.Api.Tests;

/// <summary>
/// Sayfanın yaptığını yapan test istemcisi: /hubs/simulation'a WebSocket ile bağlanır, gelen her yığını geliş anıyla
/// kaydeder. Saat, <see cref="StartAsync"/> ile StartSimulation gönderilmeden hemen önce sıfırlanır.
/// </summary>
public sealed class TestPage : IAsyncDisposable
{
    private TestPage(HubConnection hub) => Hub = hub;

    /// <summary>Gelen bir yığın: geliş anı (s, sayfanın saatiyle) ve kareleri.</summary>
    public sealed record Batch(double AtS, Frame[] Frames);

    /// <summary>Bağlantı.</summary>
    public HubConnection Hub { get; }

    /// <summary>Sayfanın saati.</summary>
    public Stopwatch Clock { get; } = new();

    /// <summary>Gelen yığınlar, geliş sırasıyla.</summary>
    public ConcurrentQueue<Batch> Batches { get; } = new();

    /// <summary>SimulationComplete'in geliş anı (s).</summary>
    public TaskCompletionSource<double> Complete { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>İlk SimulationError mesajı.</summary>
    public TaskCompletionSource<string> Error { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>İlk RunStarted mesajı ve geldiğinde o ana dek gelmiş yığın sayısı.</summary>
    public TaskCompletionSource<(RunInfo Info, int BatchesBefore)> Started { get; } =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>Gelen bütün kareler.</summary>
    public IEnumerable<Frame> Frames => Batches.SelectMany(b => b.Frames);

    /// <summary>Saatin şu anki değeri, s.</summary>
    public double NowS => Clock.Elapsed.TotalSeconds;

    /// <summary>Bellekteki test sunucusuna bağlanır.</summary>
    public static async Task<TestPage> OpenAsync(WebApplicationFactory<Program> factory)
    {
        TestServer server = factory.Server;
        var hub = new HubConnectionBuilder()
            .WithUrl(new Uri(server.BaseAddress, "hubs/simulation"), o =>
            {
                // Bellekteki sunucunun gerçek soketi yok; WebSocket'i TestServer verir. Sayfa da WebSocket kullanır.
                o.Transports = HttpTransportType.WebSockets;
                o.SkipNegotiation = true;
                o.WebSocketFactory = async (context, cancel) =>
                    await server.CreateWebSocketClient().ConnectAsync(context.Uri, cancel);
            })
            // Sunucunun "NaN" emniyet ağını okuyabilsin (tarayıcının JSON.parse'ı da onu metin olarak okur, kopmaz).
            .AddJsonProtocol(o => o.PayloadSerializerOptions.NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals)
            .Build();

        var page = new TestPage(hub);
        hub.On<Frame[]>("FrameBatch", frames => page.Batches.Enqueue(new Batch(page.NowS, frames)));
        hub.On("SimulationComplete", () => page.Complete.TrySetResult(page.NowS));
        hub.On<string>("SimulationError", message => page.Error.TrySetResult(message));
        hub.On<RunInfo>("RunStarted", info => page.Started.TrySetResult((info, page.Batches.Count)));
        await hub.StartAsync();
        return page;
    }

    /// <summary>
    /// Sunucuyu ve istemciyi ısıtır: kısa bir koşu yapar. Yeni açılan sunucuda ilk çağrı JIT yüzünden ~0,15 s geç
    /// ulaşır; ölçüm, demodaki gibi ısınmış sunucuda yapılır.
    /// </summary>
    public static async Task WarmUpAsync(WebApplicationFactory<Program> factory)
    {
        await using var page = await OpenAsync(factory);
        await page.StartAsync(new RobotArmParameters { DurationS = 0.3 });
        await page.Complete.Task.WaitAsync(TimeSpan.FromSeconds(10));
    }

    /// <summary>Saati sıfırlar ve koşuyu başlatır.</summary>
    public async Task StartAsync(RobotArmParameters parameters)
    {
        Clock.Restart();
        await Hub.InvokeAsync("StartSimulation", parameters);
    }

    /// <summary>Koşul doğru olana kadar bekler; süre dolarsa testi düşürür.</summary>
    public static async Task WaitFor(Func<bool> condition, double timeoutS = 5.0)
    {
        var watch = Stopwatch.StartNew();
        while (!condition() && watch.Elapsed.TotalSeconds < timeoutS) await Task.Delay(10);
        Assert.True(condition(), $"{timeoutS} s içinde gerçekleşmedi.");
    }

    /// <summary>Sayfanın saati verilen ana gelene kadar bekler.</summary>
    public async Task DelayUntil(double atS)
    {
        double waitS = atS - NowS;
        if (waitS > 0) await Task.Delay(TimeSpan.FromSeconds(waitS));
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync() => Hub.DisposeAsync();
}

/// <summary>Test sunucusunu başka bir motorla kurar (Program.cs'teki tek motor kaydının yerine).</summary>
public static class TestHost
{
    /// <summary>Sunucunun motor fabrikasını değiştirir.</summary>
    public static WebApplicationFactory<Program> WithEngines(this WebApplicationFactory<Program> factory,
        Engine.ISimulationEngineFactory engines) =>
        factory.WithWebHostBuilder(b => b.ConfigureTestServices(s => s.AddSingleton(engines)));
}
