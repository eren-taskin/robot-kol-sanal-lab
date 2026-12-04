#nullable enable
using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Session;
using CoreTaskKind = RobotArm.Simulation.Session.TaskKind;

namespace RobotArm.Simulation;

/// <summary>
/// Çekirdek gerektiren kurallar: eski SettingsValidator, ClosedLoopValidator ve TaskFeasibility. Sözleşmenin kendi
/// kuralları (RobotArmParameters.Problems) geçtikten sonra çalışır; mesajın önüne sözleşmenin alan adı eklenir.
/// </summary>
internal static class CoreRules
{
    /// <summary>LabSession.Advance'in bir çağrıda en çok attığı adım ya da örnek sayısı.</summary>
    private const int MaxStepsPerFrame = LabSession.MaxStepsPerCall;

    /// <summary>
    /// Parametreler eski çekirdeğe yazılır ve onun denetimi çalıştırılır: başlangıç pozunun zeminin üstünde olması,
    /// Kartezyen hedefin ve bloğun erişilebilirliği, bloğun B alanına uzaklığı, yükün motorlarca taşınabilmesi …
    /// </summary>
    public static List<string> Problems(RobotArmParameters p)
    {
        var problems = new List<string>();
        CheckStepsPerFrame(p, problems);
        if (problems.Count > 0) return problems;
        LabSession s = SessionBuilder.Create(p);
        foreach (string message in s.Validate())
            problems.Add(FieldOf(p, s, message) + ": " + message);
        return problems;
    }

    /// <summary>Kartezyen hedefin erişilebilirliği (SetReference de kullanır); sorun yoksa boş metin.</summary>
    public static string CartesianProblem(ReferenceSettings r)
    {
        var c = new ClosedLoopSettings();
        c.Task = CoreTaskKind.Cartesian;
        c.CartesianTarget = new Point3(r.TargetPosM[0], r.TargetPosM[1], r.TargetPosM[2]);
        c.PitchRad = r.PitchRad;
        c.ElbowUp = r.ElbowUp;
        string why = TaskFeasibility.CartesianProblem(c, ArmParameters.Default());
        return why.Length == 0 ? "" : "reference.targetPosM: " + why;
    }

    // Bir kare en çok MaxStepsPerFrame adım (açık çevrim) ya da örnek (kapalı çevrim) olabilir; yoksa LabSession.Advance
    // kareyi yarıda keser ve kare zamanları outputIntervalS aralığından kayar.
    private static void CheckStepsPerFrame(RobotArmParameters p, List<string> problems)
    {
        double step = p.LoopMode == LoopMode.ClosedLoop ? p.SampleTimeS
            : p.Solver == SolverType.DormandPrince ? RobotArmLimits.DormandPrinceSampleS : p.StepS;
        if (p.OutputIntervalS / step > MaxStepsPerFrame + 0.5)
            problems.Add($"outputIntervalS: bir karede en çok {MaxStepsPerFrame} "
                + (p.LoopMode == LoopMode.ClosedLoop ? "örnek (sampleTimeS)" : "adım (stepS)") + " olabilir.");
    }

    // Çekirdeğin mesajı hangi alana ait: başlangıç pozu, çözücü, Kartezyen hedef ya da plan görevinin bir ayarı (taşınan
    // nesnenin kütlesi, bloğun yeri, kaide, engel, yazı …); bilinmeyen "parameters".
    private static string FieldOf(RobotArmParameters p, LabSession s, string message)
    {
        if (message.StartsWith("Başlangıç pozunda", StringComparison.Ordinal)) return "q0Rad";
        if (p.LoopMode != LoopMode.ClosedLoop) return "parameters";
        if (message.StartsWith("Kapı görevi sabit adımlı", StringComparison.Ordinal)) return "solver";
        if (p.TaskKind == Contract.TaskKind.Cartesian) return "reference.targetPosM";
        string? task = TaskField(p.TaskKind);
        if (task is null) return "parameters";
        string? mass = CarriedMassField(p.TaskKind);
        if (mass is not null && message == TaskFeasibility.LoadProblem(s.Closed, s.Parameters, s.Environment.GravityMps2, s.Payload.MassKg))
            return $"{task}.{mass}";
        return p.TaskKind switch
        {
            Contract.TaskKind.PickPlace => $"{task}.blockStartXyM",
            Contract.TaskKind.BoxDrop => message.StartsWith("Kutu çok yüksek", StringComparison.Ordinal) ? $"{task}.pedestalM" : $"{task}.blockStartXyM",
            Contract.TaskKind.Obstacle => $"{task}.heightM",
            Contract.TaskKind.JamPacking => $"{task}.beltSpeedMps",
            Contract.TaskKind.Basketball => message.StartsWith("Pota", StringComparison.Ordinal) ? $"{task}.hoopDistanceM" : task,
            Contract.TaskKind.Door => message.StartsWith("Müşteri", StringComparison.Ordinal) ? $"{task}.customerCount" : task,
            Contract.TaskKind.Circle => $"{task}.centerM",
            Contract.TaskKind.Drawing => p.TaskSettings.Drawing?.Shape switch
            {
                DrawingShapeType.Text => $"{task}.text",
                DrawingShapeType.Freehand => $"{task}.sketchXyM",
                _ => task,
            },
            _ => task,
        };
    }

    // Plan görevinin ayar kaydının JSON yolu; referans hareketlerde null.
    private static string? TaskField(Contract.TaskKind kind) => kind switch
    {
        Contract.TaskKind.Circle => "taskSettings.circle",
        Contract.TaskKind.PickPlace => "taskSettings.pickPlace",
        Contract.TaskKind.Drawing => "taskSettings.drawing",
        Contract.TaskKind.Basketball => "taskSettings.basketball",
        Contract.TaskKind.BoxDrop => "taskSettings.boxDrop",
        Contract.TaskKind.Obstacle => "taskSettings.obstacle",
        Contract.TaskKind.Stack => "taskSettings.stack",
        Contract.TaskKind.JamPacking => "taskSettings.jamPacking",
        Contract.TaskKind.Door => "taskSettings.door",
        _ => null,
    };

    // Görevin taşıdığı nesnenin kütle alanı; nesne taşımayan görevde null.
    private static string? CarriedMassField(Contract.TaskKind kind) => kind switch
    {
        Contract.TaskKind.PickPlace or Contract.TaskKind.BoxDrop or Contract.TaskKind.Obstacle or Contract.TaskKind.Stack => "blockMassKg",
        Contract.TaskKind.JamPacking => "jarMassKg",
        Contract.TaskKind.Basketball => "ballMassKg",
        _ => null,
    };
}
