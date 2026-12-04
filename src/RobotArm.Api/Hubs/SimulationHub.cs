using Microsoft.AspNetCore.SignalR;
using RobotArm.Api.Engine;
using RobotArm.Simulation;
using RobotArm.Simulation.Contract;

namespace RobotArm.Api.Hubs;

/// <summary>
/// Canlı koşunun mesajları (docs/web_sozlesme.md, bölüm 4). Sorumlu: Alper.
/// <para>
/// Hub nesnesi tek çağrı yaşar: ASP.NET Core her mesaj için yenisini kurar, metot dönünce atar. Bu yüzden koşuya ait
/// hiçbir şey hub'ın alanında tutulmaz; koşular <see cref="RunRegistry"/>'dedir, kareler IHubContext ile gönderilir.
/// Sunucu her girişi kendisi denetler, sayfanın denetimine güvenmez (WEB.S.8).
/// </para>
/// </summary>
public sealed class SimulationHub(
    IHubContext<SimulationHub> hubContext,
    RunRegistry runs,
    ISimulationEngineFactory engines,
    ILogger<SimulationHub> logger) : Hub
{
    private const string NoRun = "Çalışan bir koşu yok.";

    /// <summary>
    /// Denetler, varsa eski koşuyu durdurur, yenisini başlatır ve hemen döner. Geçersizse SimulationError gönderir ve
    /// eski koşu sürer. Plan görevinde koşunun süresi en az ⌈tur⌉ + 1 s olur (RobotArmParameters.ForLiveRun); gerçek
    /// süre ilk yığından önce RunStarted ile gider.
    /// </summary>
    public async Task StartSimulation(RobotArmParameters parameters)
    {
        List<string> problems = parameters is null ? ["parameters: boş olamaz."] : parameters.LiveRunProblems();
        if (problems.Count > 0)
        {
            await Clients.Caller.SendAsync("SimulationError", string.Join(" ", problems));
            return;
        }

        RobotArmParameters run = parameters!.ForLiveRun();
        ISimulationEngine engine;
        try
        {
            engine = engines.Create(run);
        }
        catch (Exception ex)
        {
            // Motor kurulurken çıkan hata da sayfaya mesaj olarak ulaşır; eski koşu sürer.
            logger.LogError(ex, "Motor kurulamadı.");
            await Clients.Caller.SendAsync("SimulationError", $"Motor kurulamadı: {ex.Message}");
            return;
        }

        string id = Context.ConnectionId;
        await StopRunAsync(id); // eski koşunun hiçbir karesi yenisininkilere karışmaz
        var session = new RunSession(run, engine, hubContext.Clients.Client(id), logger, Context.ConnectionAborted);
        runs.Add(id, session);
        session.Start(() => runs.RemoveIfSame(id, session));
    }

    /// <summary>Koşuyu bekletir; koşu yoksa ya da zaten bekliyorsa etkisizdir. Döndükten sonra kare gelmez.</summary>
    public async Task PauseSimulation()
    {
        if (runs.TryGet(Context.ConnectionId, out var session)) await session.PauseAsync();
    }

    /// <summary>Bekleyen koşuyu sürdürür; beklemiyorsa etkisizdir.</summary>
    public void ResumeSimulation()
    {
        if (runs.TryGet(Context.ConnectionId, out var session)) session.Resume();
    }

    /// <summary>Koşuyu bitirir; döndükten sonra hiçbir mesaj (SimulationComplete dahil) gelmez.</summary>
    public Task StopSimulation() => StopRunAsync(Context.ConnectionId);

    /// <summary>
    /// Canlı referans hareket (taskKind 0–2); açık çevrimde ve plan görevinde reddedilir. Dönüş: sorun listesi; boş
    /// liste "kabul edildi".
    /// </summary>
    public List<string> SetReference(TaskKind taskKind, ReferenceSettings reference)
    {
        if (!runs.TryGet(Context.ConnectionId, out var session)) return [NoRun];
        if (session.Parameters.LoopMode != LoopMode.ClosedLoop) return ["reference: açık çevrimde referans yoktur."];
        if (!TaskSettings.IsReference(session.Parameters.TaskKind))
            return ["taskKind: bu görevde referans canlı değiştirilmez."];
        if (reference is null) return ["reference: boş olamaz."];
        var problems = reference.Problems(taskKind);
        if (problems.Count == 0) session.Engine.SetReference(taskKind, reference);
        return problems;
    }

    /// <summary>Canlı gerçek yük, kg. Dönüş: sorun listesi; boş liste "kabul edildi".</summary>
    public List<string> SetPayload(double payloadKg)
    {
        if (!runs.TryGet(Context.ConnectionId, out var session)) return [NoRun];
        var problems = session.Parameters.PayloadProblems(payloadKg);
        if (problems.Count == 0) session.Engine.SetPayload(payloadKg);
        return problems;
    }

    /// <summary>Canlı oynatma hızı; motoru değil tempoyu değiştirir. Dönüş: sorun listesi; boş liste "kabul edildi".</summary>
    public List<string> SetSpeed(double speedFactor)
    {
        if (!runs.TryGet(Context.ConnectionId, out var session)) return [NoRun];
        var problems = RobotArmParameters.SpeedProblems(speedFactor);
        if (problems.Count == 0) session.SetSpeed(speedFactor);
        return problems;
    }

    /// <summary>
    /// Kapının ziline basar (WinForms'taki "Zile bas"); yalnız kapı görevinde. Motor basışı bir sonraki adımında işler;
    /// kol bir döngüdeyken basış sayılmaz (WinForms'taki gibi), kabul edilen basış karede zili "yanıyor" yapar. Başka
    /// görevde SimulationError gönderilir (koşu sürer) ve aynı mesaj listede döner. Dönüş: boş liste "iletildi".
    /// </summary>
    public async Task<List<string>> PressBell()
    {
        if (!runs.TryGet(Context.ConnectionId, out var session)) return [NoRun];
        if (session.Parameters.LoopMode != LoopMode.ClosedLoop || session.Parameters.TaskKind != TaskKind.Door)
        {
            const string refused = "taskKind: zile yalnız kapı görevinde (11) basılır; koşu sürüyor.";
            await Clients.Caller.SendAsync("SimulationError", refused);
            return [refused];
        }
        session.Engine.PressBell();
        return [];
    }

    /// <summary>Kapanan sekme arkasında koşu bırakmaz.</summary>
    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        await StopRunAsync(Context.ConnectionId);
        await base.OnDisconnectedAsync(exception);
    }

    private async Task StopRunAsync(string connectionId)
    {
        if (runs.TryRemove(connectionId, out var old)) await old.StopAsync();
    }
}
