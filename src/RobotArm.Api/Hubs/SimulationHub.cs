using System.Collections.Concurrent;
using Microsoft.AspNetCore.SignalR;
using RobotArm.Simulation;
using RobotArm.Simulation.Contract;

namespace RobotArm.Api.Hubs;

/// <summary>
/// Canlı koşunun mesajları (docs/web_sozlesme.md, bölüm 4). Sorumlu: Alper. Hub nesnesi tek çağrı yaşar; koşuya ait
/// hiçbir şey alanında tutulmaz. Koşular bağlantı kimliğiyle statik sözlüktedir, kareler IHubContext ile gönderilir.
/// </summary>
public sealed class SimulationHub(IHubContext<SimulationHub> hubContext) : Hub
{
    private const string NoRun = "Çalışan bir koşu yok.";

    private static readonly ConcurrentDictionary<string, RunSession> Sessions = new();

    /// <summary>Denetler, varsa eski koşuyu durdurur, yenisini başlatır. Geçersizse SimulationError gönderir.</summary>
    public async Task StartSimulation(RobotArmParameters parameters)
    {
        List<string> problems = parameters is null ? ["parameters: boş olamaz."] : parameters.Problems();
        if (problems.Count > 0)
        {
            await Clients.Caller.SendAsync("SimulationError", string.Join(" ", problems));
            return;
        }

        string id = Context.ConnectionId;
        StopSession(id);
        RunSession session;
        try
        {
            session = new RunSession(parameters!);
        }
        catch (Exception ex)
        {
            // Motor kurulurken çıkan hata da sayfaya mesaj olarak ulaşır.
            Console.WriteLine($"Koşu kurulamadı: {ex}");
            await Clients.Caller.SendAsync("SimulationError", ex.Message);
            return;
        }
        Sessions[id] = session;

        // Hub metodu hemen döner; koşu kendi görevinde sürer.
        var client = hubContext.Clients.Client(id);
        _ = Task.Run(async () =>
        {
            await session.RunLoop(client);
            Sessions.TryRemove(new KeyValuePair<string, RunSession>(id, session)); // yenisi başladıysa ona dokunmaz
        });
    }

    /// <summary>Koşuyu bekletir; koşu yoksa ya da zaten bekliyorsa etkisizdir.</summary>
    public void PauseSimulation()
    {
        if (Sessions.TryGetValue(Context.ConnectionId, out var s)) s.Pause();
    }

    /// <summary>Bekleyen koşuyu sürdürür; beklemiyorsa etkisizdir.</summary>
    public void ResumeSimulation()
    {
        if (Sessions.TryGetValue(Context.ConnectionId, out var s)) s.Resume();
    }

    /// <summary>Koşuyu bitirir; ardından hiçbir mesaj gelmez.</summary>
    public void StopSimulation() => StopSession(Context.ConnectionId);

    /// <summary>Canlı referans hareket (taskKind 0–2); plan görevinde ve açık çevrimde reddedilir. Dönüş: sorun listesi; boş liste "kabul edildi".</summary>
    public List<string> SetReference(TaskKind taskKind, ReferenceSettings reference)
    {
        if (!Sessions.TryGetValue(Context.ConnectionId, out var s)) return [NoRun];
        if (s.Parameters.LoopMode != LoopMode.ClosedLoop) return ["reference: açık çevrimde referans yoktur."];
        if (!TaskSettings.IsReference(s.Parameters.TaskKind)) return ["taskKind: bu görevde referans canlı değiştirilmez."];
        if (reference is null) return ["reference: boş olamaz."];
        var problems = reference.Problems(taskKind);
        if (problems.Count == 0) s.Engine.SetReference(taskKind, reference);
        return problems;
    }

    /// <summary>Canlı gerçek yük, kg. Dönüş: sorun listesi; boş liste "kabul edildi".</summary>
    public List<string> SetPayload(double payloadKg)
    {
        if (!Sessions.TryGetValue(Context.ConnectionId, out var s)) return [NoRun];
        var problems = s.Parameters.PayloadProblems(payloadKg);
        if (problems.Count == 0) s.Engine.SetPayload(payloadKg);
        return problems;
    }

    /// <summary>Canlı oynatma hızı; motoru değil tempoyu değiştirir. Dönüş: sorun listesi; boş liste "kabul edildi".</summary>
    public List<string> SetSpeed(double speedFactor)
    {
        if (!Sessions.TryGetValue(Context.ConnectionId, out var s)) return [NoRun];
        var problems = RobotArmParameters.SpeedProblems(speedFactor);
        if (problems.Count == 0) s.SetSpeed(speedFactor);
        return problems;
    }

    /// <summary>Kapanan sekme arkasında koşu bırakmaz.</summary>
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        StopSession(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }

    private static void StopSession(string connectionId)
    {
        if (Sessions.TryRemove(connectionId, out var old)) old.Cancel.Cancel();
    }
}
