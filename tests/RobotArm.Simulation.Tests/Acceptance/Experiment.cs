using RobotArm.Simulation.Contract;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tests.Integration;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Acceptance;

// Bir karedeki canlı okuma: zaman, görev aşaması (durum etiketi) ve bloğun yeri (okuma şeridi).
internal readonly record struct Tick(double TimeS, string Phase, string Block);

// Bir deneyin sonucu: oturum (bütün örnekler History'de), kare kare okumalar, CSV dosyası ve varsa web motorunun kareleri.
internal sealed class ExperimentRun
{
    public required LabSession Session { get; init; }

    public required List<Tick> Ticks { get; init; }

    public required string CsvPath { get; init; }

    public List<Frame>? Web { get; init; }

    public double TimeS => Session.TimeS;

    public string Status => Session.StatusMessage;
}

// Kabul testlerinin deney koşucusu (OMX-TST bölüm 4). Uygulamanın çekirdeğini pencere açmadan koşturur:
// LabSession, WinForms formunun ve web motorunun (RobotArmEngine) ilerlettiği oturumdur. Ayarlar belgenin senaryolarıyla
// yazılır, Sıfırla (Reset) uygulanır, koşu motorun kare aralığıyla (10 ms) sonuna dek ilerletilir. Sinyaller belgenin
// istediği gibi koşunun CSV dışa aktarımından (OMX.F.18) da okunabilir: her koşunun CSV'si bin/.../omx/csv'ye yazılır.
// Ayar web sözleşmesinde de varsa aynı deney RobotArmEngine ile de koşulur ve kareleri bu koşuyla karşılaştırılır.
internal static class Experiment
{
    public const double FrameS = 0.01;

    public static ExperimentRun Run(string name, Action<LabSession> setup, RobotArmParameters? web = null)
    {
        var s = new LabSession();
        setup(s);
        List<string> errors = s.Reset();
        Assert.True(errors.Count == 0, string.Join(" ", errors));
        var ticks = new List<Tick> { Read(s) };
        while (s.CanContinue)
        {
            s.Advance(FrameS);
            ticks.Add(Read(s));
        }
        return new ExperimentRun
        {
            Session = s,
            Ticks = ticks,
            CsvPath = SaveCsv(name, s),
            Web = web == null ? null : new RobotArmEngine(web).Run().ToList(),
        };
    }

    // Web motorunun kareleri, aynı andaki oturum örneğiyle t, q, q̇ ve τ'da bit bit aynı mı (yalnız yazılır).
    public static string WebCheck(ExperimentRun r)
    {
        if (r.Web == null) return "web engine: not run (a setting of this scenario is not in the web contract)";
        double h = r.Session.StepSizeS;
        int same = r.Web.Count(f =>
        {
            int k = (int)Math.Round(f.TS / h);
            if (k >= r.Session.History.Count) return false;
            SimulationSample x = r.Session.History[k];
            return x.TimeS == f.TS && x.Q.SequenceEqual(f.QRad) && x.Qd.SequenceEqual(f.QDotRad) && x.Tau.SequenceEqual(f.TauNm);
        });
        return $"web engine (RobotArmEngine, same settings): {same} of {r.Web.Count} frames identical in t, q, qd, tau; " +
            $"last frame t = {F(r.Web[^1].TS, "F4")} s";
    }

    public static string Csv(ExperimentRun r) => "CSV " + Path.GetFileName(r.CsvPath);

    private static Tick Read(LabSession s)
    {
        LiveReadout x = s.Readout();
        return new Tick(s.TimeS, x.Phase, x.BlockText);
    }
}

// Belgenin senaryolarının web sözleşmesindeki karşılıkları (yalnız sözleşmede bulunan ayarlar için).
internal static class WebScenario
{
    public static EnvironmentType Env(string planet) => planet switch
    {
        "Earth" => EnvironmentType.Earth,
        "Mars" => EnvironmentType.Mars,
        "Moon" => EnvironmentType.Moon,
        _ => EnvironmentType.Orbit,
    };

    public static RobotArmParameters Open(string planet, double durationS) =>
        new() { LoopMode = LoopMode.OpenLoop, Environment = Env(planet), DurationS = durationS };

    // S4: yörünge, gerilim girişi, eklem 1'e sabit gerilim, q0,1 = −170°, h = 0,1 ms, 1 s.
    public static RobotArmParameters S4(double volts, SolverType solver = SolverType.Rk4, double stepS = 0.0001) =>
        Open("Orbit", 1.0) with
        {
            InputType = InputType.Voltage,
            Inputs = [new() { AmplitudeNmOrV = volts }, new(), new(), new()],
            Q0Rad = [Omx.Deg(-170.0), 0.0, 0.0, 0.0],
            Solver = solver,
            StepS = stepS,
        };

    public static RobotArmParameters S7(ControllerType controller = ControllerType.ComputedTorque) =>
        new() { LoopMode = LoopMode.ClosedLoop, Controller = controller, TaskKind = Contract.TaskKind.JointQuintic, DurationS = 10.0 };
}
