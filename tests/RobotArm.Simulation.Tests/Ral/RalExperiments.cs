namespace RobotArm.Simulation.Tests.Ral;

using System.Text.Json.Nodes;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

// RAL-TST 2.1, Tablo 1: deney dosyaları E1–E14 (E4 artık gerekmiyor). Her biri referans yapılandırmadan (LabSession'ın
// varsayılanları: Dünya, tork girişi, ideal algılayıcı, RK4 0,5 ms, Ts 2 ms, tohum 1) yalnız tablodaki ayarları değiştirir.
// Kontrolcüyü her test kendisi seçer; dosyada referans yapılandırmanınki (CT) durur. Dosyalar ürünün kendi deney dosyası
// işleviyle (ScenarioFile.Save, RAL.F.46) tst/ klasörüne yazılır: RAL_WRITE_TST=1 ile RalTstFiles testi yazar.
internal static class RalExperiments
{
    public static readonly double[] Qa = [0.0, -0.6, 0.3, 0.6], Qb = [0.5, -0.2, 0.2, 0.8];

    public static readonly (string Name, Action<LabSession> Setup, string Text)[] All =
    [
        ("E1", E1, "Reference move: closed loop, q(0) = qa, quintic joint move to qb over 2 s; 3 s"),
        ("E2", E2, "Reference circle (RAL-REQ 1.3): r = 30 mm about (200, 0, 150) mm, vertical, 4 s per turn, psi = 0, elbow up; approach 2 s from qa, ramp 2 s; 10 s"),
        ("E3", E3, "E1 with the reference push scheduled at 3.0 s; 5 s"),
        ("E5", E5, "Open loop, torque 0 on every joint, q(0) = 0, Earth; 1 s"),
        ("E6", s => Task(s, TaskKind.Drawing, 14.0, c => c.DrawingShape = DrawingShape.Star), "Drawing, five-pointed star; 14 s"),
        ("E7", s => Task(s, TaskKind.Drawing, 25.0, c => { c.DrawingShape = DrawingShape.Text; c.DrawingText = "KON445E"; }), "Drawing, text KON445E; 25 s"),
        ("E8", s => Task(s, TaskKind.PickPlace, 17.0, c => c.BlockMassKg = 0.1), "Pick and place, reference block of 0.1 kg from spot A; 17 s"),
        ("E9", s => Task(s, TaskKind.Basketball, double.NaN, c => { c.HoopDistanceM = 0.40; c.HoopHeightM = 0.25; }), "Throw, hoop at 400 mm, 250 mm high; duration of the task bar"),
        ("E10", s => Task(s, TaskKind.BoxDrop, double.NaN, c => c.BoxPedestalM = 0.06), "Box drop, pedestal 60 mm; duration of the task bar"),
        ("E11", s => Task(s, TaskKind.Obstacle, 12.0, c => { c.ObstacleHeightM = 0.10; c.AvoidObstacle = true; }), "Obstacle of 100 mm, avoidance on; 12 s"),
        ("E12", s => Task(s, TaskKind.Stack, 27.0, _ => { }), "Stack, three blocks; 27 s"),
        ("E13", s => Task(s, TaskKind.JamPacking, 39.0, c => c.BeltSpeedMps = 0.04), "Packing, belt at 40 mm/s; 39 s"),
        ("E14", s => Task(s, TaskKind.Door, 16.0, c => { c.DoorCustomers = 2; c.DoorAutoPressS = 1.0; }), "Door, 2 customers, bell at 1 s; 16 s"),
    ];

    public static void E1(LabSession s)
    {
        s.ClosedLoop = true;
        s.InitialQRad = (double[])Qa.Clone();
        s.Closed.Task = TaskKind.JointQuintic;
        s.Closed.TargetQRad = (double[])Qb.Clone();
        s.Closed.StartTimeS = 0.0;
        s.Closed.MotionDurationS = 2.0;
        s.DurationS = 3.0;
    }

    public static void E2(LabSession s)
    {
        s.ClosedLoop = true;
        s.InitialQRad = (double[])Qa.Clone();
        s.Closed.Task = TaskKind.Circle;
        s.Closed.CircleCenter = new Point3(0.200, 0.0, 0.150);
        s.Closed.CircleRadiusM = 0.030;
        s.Closed.CirclePlane = CirclePlane.Vertical;
        s.Closed.CirclePeriodS = 4.0;
        s.Closed.CircleApproachS = 2.0;
        s.Closed.CircleRampS = 2.0;
        s.Closed.PitchRad = 0.0;
        s.Closed.ElbowUp = true;
        s.DurationS = 10.0;
    }

    public static void E3(LabSession s)
    {
        E1(s);
        s.Closed.PushEnabled = true;
        s.Closed.PushTimeS = 3.0;
        s.DurationS = 5.0;
    }

    public static void E5(LabSession s)
    {
        s.ClosedLoop = false;
        s.Mode = InputMode.Torque;
        foreach (JointInput u in s.Inputs) u.Amplitude = 0.0;
        s.InitialQRad = new double[4];
        s.Environment = GravityEnvironment.Earth();
        s.DurationS = 1.0;
    }

    // Plan görevi, görev çubuğu gibi: kapalı çevrim, görev ve ayarları; süre verilmezse ⌈plan⌉ + 1 s (MainForm.RunQuickTask).
    private static void Task(LabSession s, TaskKind kind, double durationS, Action<ClosedLoopSettings> settings)
    {
        s.ClosedLoop = true;
        s.Closed.Task = kind;
        settings(s.Closed);
        s.DurationS = double.IsNaN(durationS) ? Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed)) + 1.0 : durationS;
    }

    // RAL.IT.22'nin "değişmiş değerli yapılandırması".
    public static void ChangedConfiguration(LabSession s)
    {
        s.Environment = GravityEnvironment.Moon();
        s.Payload.MassKg = 0.2;
        s.Solver = SolverKind.Heun;
        s.StepSizeS = 0.00025;
        s.Parameters.MassKg[1] = 0.140;
        s.ClosedLoop = true;
        s.Closed.Controller = ControllerKind.Pid;
        s.Closed.SamplePeriodS = 0.001;
        s.Closed.Sensor = SensorKind.Encoder;
        s.Closed.EncoderCounts = 2048;
        s.Closed.NoiseStdDevRad = 0.002;
        s.Closed.NoiseSeed = 7;
        s.Closed.Task = TaskKind.Stack;
        s.DurationS = 7.0;
        s.SpeedFactor = 2.0;
    }

    public static string Save(LabSession s)
    {
        var w = new StringWriter();
        ScenarioFile.Save(s, w);
        return w.ToString();
    }

    // Deney aç: tst/<ad>.json'u (çıktı klasörüne kopyalanmış) yeni bir oturuma yükler.
    public static LabSession Open(string name)
    {
        var s = new LabSession();
        string msg = ScenarioFile.Load(new StringReader(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "tst", name + ".json"))), s);
        Assert.True(msg == "", name + ": " + msg);
        return s;
    }

    public static string RepoRoot()
    {
        var d = new DirectoryInfo(AppContext.BaseDirectory);
        while (d != null && !File.Exists(Path.Combine(d.FullName, "RobotArm.slnx"))) d = d.Parent;
        return d?.FullName ?? throw new InvalidOperationException("RobotArm.slnx not found");
    }

    // tst/broken: RAL.IT.22'nin dört bozuk dosyası.
    public static IEnumerable<(string File, string Text)> BrokenFiles()
    {
        var s = new LabSession();
        string good = Save(s);
        yield return ("not_json.json", "{ bu bir deney dosyası değil");
        JsonObject missing = JsonNode.Parse(good)!.AsObject();
        missing.Remove("Parameters");
        yield return ("missing_value.json", missing.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        JsonObject heavy = JsonNode.Parse(good)!.AsObject();
        heavy["Parameters"]!["MassKg"]![1] = 3.0;
        yield return ("mass_3kg.json", heavy.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        JsonObject v99 = JsonNode.Parse(good)!.AsObject();
        v99["Version"] = 99;
        yield return ("version_99.json", v99.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
    }
}

public class RalTstFiles
{
    // tst/E*.json ve tst/broken/*.json'u yazar (RAL_WRITE_TST=1) ya da depodakilerin güncel olduğunu denetler.
    [Fact(DisplayName = "RAL test data: tst/E*.json and tst/broken/*.json are the product's own files for these settings")]
    public void TstFilesAreUpToDate()
    {
        string dir = Path.Combine(RalExperiments.RepoRoot(), "tst");
        bool write = Environment.GetEnvironmentVariable("RAL_WRITE_TST") == "1";
        var stale = new List<string>();
        foreach ((string name, Action<LabSession> setup, _) in RalExperiments.All)
        {
            var s = new LabSession();
            setup(s);
            Assert.True(s.Validate().Count == 0, name + ": " + string.Join(" ", s.Validate()));
            Compare(Path.Combine(dir, name + ".json"), RalExperiments.Save(s), write, stale);
        }
        foreach ((string file, string text) in RalExperiments.BrokenFiles())
            Compare(Path.Combine(dir, "broken", file), text, write, stale);
        Assert.True(stale.Count == 0, "out of date (run with RAL_WRITE_TST=1): " + string.Join(", ", stale));
    }

    private static void Compare(string path, string text, bool write, List<string> stale)
    {
        if (write)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, text.ReplaceLineEndings("\n"));
        }
        else if (!File.Exists(path) || File.ReadAllText(path).ReplaceLineEndings("\n") != text.ReplaceLineEndings("\n"))
            stale.Add(Path.GetFileName(path));
    }
}
