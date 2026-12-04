#nullable enable
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation;

/// <summary>
/// Bir koşu. Run, istendikçe bir kare verir; saati, iş parçacığını, sayfayı ve ağı bilmez. Bir motor bir kez koşulur.
/// Kareleri eski WinForms çekirdeği hesaplar (LabSession; ayrıntı RobotArmEngine.Core.cs): aynı ayarla WinForms
/// laboratuvarıyla basamağı basamağına aynı sonucu verir (EqualityTests).
/// </summary>
public sealed partial class RobotArmEngine
{
    private readonly RobotArmParameters _parameters;

    // Başka iş parçacıklarından gelen canlı girişler burada bekler; Run onları iki kare arasında, kendi iş parçacığında
    // uygular. Modele yalnız tek bir iş parçacığı dokunur.
    private readonly ConcurrentQueue<Action> _commands = new();

    /// <summary>Denetlenmiş parametrelerle motoru kurar. Geçersiz parametrede ArgumentException atar.</summary>
    public RobotArmEngine(RobotArmParameters parameters)
    {
        ArgumentNullException.ThrowIfNull(parameters);
        List<string> problems = parameters.Problems();
        if (problems.Count > 0) throw new ArgumentException(string.Join(" ", problems), nameof(parameters));
        _parameters = parameters;
        BuildRun();
    }

    /// <summary>Koşu süre dolmadan durduysa nedeni (eklem sınırı, zemin, sayısal patlama); yoksa null.</summary>
    public string? StopReason { get; private set; }

    /// <summary>
    /// Canlı giriş: yeni referans hareket (taskKind 0–2). Çağıran önce reference.Problems(taskKind) ile denetler; sonraki
    /// kareden önce uygulanır.
    /// </summary>
    public void SetReference(TaskKind taskKind, ReferenceSettings reference) =>
        _commands.Enqueue(() => ApplyReference(taskKind, reference));

    /// <summary>Canlı giriş: gerçek yük, kg. Çağıran önce PayloadProblems ile denetler; sonraki kareden önce uygulanır.</summary>
    public void SetPayload(double payloadKg) => _commands.Enqueue(() => ApplyPayload(payloadKg));

    /// <summary>
    /// Canlı giriş: kapının ziline basılır (WinForms'taki "Zile bas" düğmesi, LabSession.PressDoorButton). Sonraki kareden
    /// önce oturuma iletilir; çekirdek zili bir sonraki çözücü adımında işler. Kapı görevi değilse, kol bir aç-tut-kapat
    /// döngüsündeyken ya da koşu bitmişse çekirdek basışı saymaz (WinForms'taki gibi). Görevi çağıran denetler.
    /// </summary>
    public void PressBell() => _commands.Enqueue(() => _session.PressDoorButton());

    /// <summary>Koşunun başında bilinenler: süre, plan süresi, sabit sahne, kolun ölçüleri, uç izinin ayarı.</summary>
    public RunInfo Info { get; private set; } = null!;

    /// <summary>Bütün koşu, kare kare. Kare istenmeden hiçbir şey hesaplanmaz; ilk kare t = 0 anıdır.</summary>
    public IEnumerable<Frame> Run(CancellationToken cancel = default)
    {
        yield return Snapshot();
        while (!Finished && !cancel.IsCancellationRequested)
        {
            while (_commands.TryDequeue(out Action? command)) command();
            AdvanceOneFrame();
            yield return Snapshot();
        }
    }
}
