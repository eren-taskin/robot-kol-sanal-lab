#nullable enable
using System;
using System.Collections.Generic;
using System.Globalization;
using RobotArm.Simulation.Contract;
using ClosedLoopBuilder = RobotArm.Simulation.Session.ClosedLoopBuilder;

namespace RobotArm.Simulation;

// Koşunun süresi (sözleşme 2.2 "Bir turun süresi" ve 3, POST plan). Sayfa plan süresini hesaplayamaz (WEB.S.5); sunucu
// eski çekirdeğin ClosedLoopBuilder.PlanDurationS'ini kullanır ve canlı koşunun süresini WinForms'un hızlı görev düğmesi
// gibi seçer: plan görevinde en az ⌈tur⌉ + 1 s; kapı zile yalnız elle basılacaksa (autoPressS < 0) en az 60 s.
public sealed partial record RobotArmParameters
{
    /// <summary>Zile yalnız elle basılacak kapı koşusunun en kısa süresi, s (WinForms MainForm.ManualDoorRunS).</summary>
    public const double ManualDoorRunS = 60.0;

    /// <summary>
    /// Görevin bir turu, s (yaklaşma dahil; eski ClosedLoopBuilder.PlanDurationS). Açık çevrimde, referans hareketlerde,
    /// çemberde (süresiz döner) ve plan kurulamıyorsa (ör. çizilemeyen yazı) null.
    /// </summary>
    public double? PlanDurationS()
    {
        if (LoopMode != LoopMode.ClosedLoop || TaskSettings.IsReference(TaskKind) || !Enum.IsDefined(TaskKind)) return null;
        double plan = ClosedLoopBuilder.PlanDurationS(SessionBuilder.Create(this).Closed);
        return double.IsFinite(plan) ? plan : null;
    }

    /// <summary>
    /// Canlı koşunun (StartSimulation) gerçek süresi, s: durationS; plan görevinde en az ⌈plan süresi⌉ + 1 s; kapıda zile
    /// yalnız elle basılacaksa en az 60 s. WinForms'un hızlı görev düğmesiyle aynı kural (MainForm.RunQuickTask).
    /// </summary>
    public double LiveRunDurationS()
    {
        double run = DurationS;
        if (PlanDurationS() is double plan) run = Math.Max(run, Math.Ceiling(plan) + 1.0);
        if (LoopMode == LoopMode.ClosedLoop && TaskKind == Contract.TaskKind.Door && TaskSettings?.Door is { AutoPressS: < 0.0 })
            run = Math.Max(run, ManualDoorRunS);
        return run;
    }

    /// <summary>Canlı koşunun parametreleri: durationS, <see cref="LiveRunDurationS"/> ile değiştirilmiş kopya.</summary>
    public RobotArmParameters ForLiveRun()
    {
        double run = LiveRunDurationS();
        return run == DurationS ? this : this with { DurationS = run };
    }

    /// <summary>
    /// Canlı koşunun kuralları: <see cref="Problems"/> ve uzatılmış sürenin de sınırlar (en çok 600 s ve 60 000 kare)
    /// içinde kalması. Hub (StartSimulation) ve POST plan bunu kullanır.
    /// </summary>
    public List<string> LiveRunProblems()
    {
        List<string> problems = Problems();
        if (problems.Count > 0) return problems;
        double run = LiveRunDurationS();
        if (run == DurationS) return problems;
        bool tooLong = run > RobotArmLimits.MaxDurationS;
        bool tooMany = run / OutputIntervalS > RobotArmLimits.MaxFrames * (1.0 + 1e-9);
        if (tooLong || tooMany)
        {
            string s = run.ToString("0.##", CultureInfo.InvariantCulture);
            problems.Add(tooLong
                ? $"durationS: görevin bir turu için koşu {s} s sürmeli; bu, en çok {RobotArmLimits.MaxDurationS:0} s sınırını aşar. Görevin ayarlarını kısaltın."
                : $"outputIntervalS: görevin bir turu için koşu {s} s sürmeli; bu aralıkla {RobotArmLimits.MaxFrames} kare sınırı aşılır. Aralığı büyütün.");
        }
        return problems;
    }
}
