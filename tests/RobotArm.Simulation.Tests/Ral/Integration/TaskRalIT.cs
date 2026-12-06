namespace RobotArm.Simulation.Tests.Ral.Integration;

using System.Xml.Linq;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using static RobotArm.Simulation.Tests.Ral.RalLog;

// RAL-TST 2.1, RAL.IT.16, IT.23, IT.27 ve IT.28: belgenin sayılarını ölçen vakalar (öbür vakaları legacy testleri denetler).

[Trait("Category", "RalIntegration")]
public class RalIt16FeasibilityTests
{
    [Fact(DisplayName = "RAL.IT.16 Feasibility check: the messages and their numbers")]
    public void RAL_IT_16_FeasibilityCheck()
    {
        var st = new RalSteps("RAL.IT.16");
        var cases = new (string What, Action<LabSession> Setup, string[] Must)[]
        {
            ("block at (300, 100) mm", s => { Pick(s); s.Closed.BlockStartXM = 0.300; s.Closed.BlockStartYM = 0.100; }, ["316", "186"]),
            ("pedestal 120 mm", s => { s.ClosedLoop = true; s.Closed.Task = TaskKind.BoxDrop; s.Closed.BoxPedestalM = 0.120; }, ["120", "105"]),
            ("obstacle 250 mm", s => { s.ClosedLoop = true; s.Closed.Task = TaskKind.Obstacle; s.Closed.ObstacleHeightM = 0.250; }, ["250", "160"]),
            ("Cartesian target 500 mm away", s => { s.ClosedLoop = true; s.Closed.Task = TaskKind.Cartesian; s.Closed.CartesianTarget = new Point3(0.5, 0.0, 0.1); }, ["500", "147", "376"]),
            ("target below the table", s => { s.ClosedLoop = true; s.Closed.Task = TaskKind.Cartesian; s.Closed.CartesianTarget = new Point3(0.2, 0.0, -0.05); }, ["masanın altında"]),
            ("load the motors cannot hold (motors limited to 0.6 N m, block 0.4 kg)", s => { Pick(s); s.Parameters.TorqueLimitNm = 0.6; s.Closed.BlockMassKg = 0.4; }, ["Yük çok ağır", "en çok"]),
            ("belt 200 mm/s", s => { s.ClosedLoop = true; s.Closed.Task = TaskKind.JamPacking; s.Closed.BeltSpeedMps = 0.200; }, ["Bant hızı", "100 mm/s"]),
            ("hoop at 700 mm", s => { s.ClosedLoop = true; s.Closed.Task = TaskKind.Basketball; s.Closed.HoopDistanceM = 0.700; }, ["4,8 rad/s"]),
        };
        var lines = new List<string>();
        bool all = true;
        foreach ((string what, Action<LabSession> setup, string[] must) in cases)
        {
            var s = new LabSession();
            setup(s);
            List<string> errors = s.Reset();
            string msg = string.Join(" ", errors);
            bool started = s.History.Count > 1 || s.TimeS > 0;
            string[] missing = must.Where(m => !msg.Contains(m)).ToArray();
            bool ok = errors.Count > 0 && missing.Length == 0 && !started;
            all &= ok;
            lines.Add($"{what}: {(errors.Count == 0 ? "ACCEPTED" : "refused")}, \"{msg}\"{(missing.Length > 0 ? " (missing: " + string.Join(", ", missing) + ")" : "")}");
        }
        st.Check(2, all, string.Join(" || ", lines));

        var a = new LabSession();
        Pick(a);
        a.Closed.BlockStartXM = 0.100;
        a.Closed.BlockStartYM = 0.120;
        List<string> e = a.Reset();
        Ral.RunToEnd(a);
        string phaseAt3 = "", block = a.Readout().BlockText;
        st.Check(3, e.Count == 0 && !a.IsStopped,
            $"block at (100, 120) mm: {(e.Count == 0 ? "accepted" : "refused: " + string.Join(" ", e))}; E8 with CT run to {F(a.TimeS, "F2")} s, " +
            $"\"{a.StatusMessage}\", block at the end: \"{block}\"{phaseAt3} (carrying from there: FeasibilityTests.BlockCanStartAnywhereReachableAndIsCarriedFromThere)");
        st.AssertAll();
    }

    private static void Pick(LabSession s)
    {
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.PickPlace;
        s.DurationS = 17.0;
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt23MetricsAndComparisonTests
{
    [Fact(DisplayName = "RAL.IT.23 Comparison: every controller has a row")]
    public void RAL_IT_23_Comparison()
    {
        var st = new RalSteps("RAL.IT.23");
        var s = new LabSession();
        RalExperiments.E1(s);
        Assert.Empty(s.Reset());
        string before = RalExperiments.Save(s);
        List<ControllerKind> kinds = Enum.GetValues<ControllerKind>().ToList();
        List<ComparisonResult> one = s.CompareControllers(kinds), two = s.CompareControllers(kinds);
        string Table(List<ComparisonResult> rows)
        {
            var w = new StringWriter();
            ComparisonCsv.Write(rows, w);
            return w.ToString();
        }
        bool equal = Table(one) == Table(two);
        bool unchanged = RalExperiments.Save(s) == before && s.History.Count == 1;
        st.Check(3, equal && unchanged && one.Count == 6 && one.All(r => r.Metrics != null),
            $"E1 compared twice with {kinds.Count} controllers: {one.Count} rows ({string.Join(", ", one.Select(r => r.Name))}); exported tables " +
            $"{(equal ? "equal" : "DIFFERENT")}; session {(unchanged ? "unchanged" : "CHANGED")}");
        st.AssertAll();
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt27CoreWithoutWindowTests
{
    [Fact(DisplayName = "RAL.IT.27 Core without a window: project files")]
    public void RAL_IT_27_CoreWithoutAWindow()
    {
        var st = new RalSteps("RAL.IT.27");
        string root = Path.Combine(RalExperiments.RepoRoot(), "legacy", "updated-interface");
        XDocument core = XDocument.Load(Path.Combine(root, "RobotArmLab.Core", "RobotArmLab.Core.csproj"));
        XDocument tests = XDocument.Load(Path.Combine(root, "RobotArmLab.Tests", "RobotArmLab.Tests.csproj"));
        string tf = core.Descendants("TargetFramework").Select(x => x.Value).FirstOrDefault() ?? "";
        int coreRefs = core.Descendants("ProjectReference").Count() + core.Descendants("PackageReference").Count();
        bool forms = core.Descendants("UseWindowsForms").Any(x => x.Value == "true") || core.Descendants("UseWPF").Any(x => x.Value == "true");
        string[] testRefs = tests.Descendants("ProjectReference").Select(x => Path.GetFileName(x.Attribute("Include")?.Value ?? "")).ToArray();
        string testTf = tests.Descendants("TargetFramework").Select(x => x.Value).FirstOrDefault() ?? "";
        bool formsLoaded = AppDomain.CurrentDomain.GetAssemblies().Any(x => x.GetName().Name == "System.Windows.Forms");
        st.Check(2, tf == "net10.0" && coreRefs == 0 && !forms && testTf == "net10.0" && testRefs.SequenceEqual(["RobotArmLab.Core.csproj"]) && !formsLoaded,
            $"RobotArmLab.Core.csproj: TargetFramework {tf}, {coreRefs} project/package references, Windows Forms/WPF {(forms ? "ON" : "off")}; " +
            $"RobotArmLab.Tests.csproj: {testTf}, references {string.Join(", ", testRefs)}; System.Windows.Forms loaded in this test host: {formsLoaded}");
        st.AssertAll();
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt28PayloadSignatureRunTests
{
    [Fact(DisplayName = "RAL.IT.28 PS-STSMC: measured values of the reference move, orbit and door")]
    public void RAL_IT_28_PayloadSignature()
    {
        var st = new RalSteps("RAL.IT.28");
        var lines = new List<string>();
        bool ok = true;
        double lo = double.PositiveInfinity, hi = double.NegativeInfinity;
        foreach ((double arm, double model) in new[] { (0.3, 0.0), (0.0, 0.3) })
        {
            LabSession s = Move(arm, model, 3.0, 9.81);
            Ral.RunToEnd(s);
            double tool = ControlMetrics.ToolErrorMm(s.Parameters, s.History[^1]);
            double off = s.History.Where(x => x.TimeS >= 1.0).Max(x => Math.Abs(x.EstimatedPayloadKg - arm));
            lo = Math.Min(lo, s.History.Min(x => x.EstimatedPayloadKg));
            hi = Math.Max(hi, s.History.Max(x => x.EstimatedPayloadKg));
            bool good = !s.IsStopped && tool <= 0.5 && off <= 0.03;
            ok &= good;
            lines.Add($"arm {F(arm)} kg / controller-side {F(model)} kg: {(s.IsStopped ? "STOPPED " + s.StatusMessage : "no stop")}, final tool error {F(tool, "F4")} mm (limit 0.5), " +
                $"largest |m^ - m| from 1 s {F(off, "F4")} kg (limit 0.03)");
        }
        st.Check(4, ok, "reference move of RAL-NMP, 3 s, Earth, fuzzy supervisor on: " + string.Join("; ", lines));

        LabSession orbit = Move(0.3, 0.1, 2.0, 0.0);
        orbit.Closed.TargetQRad = (double[])orbit.InitialQRad.Clone();
        Assert.Empty(orbit.Reset());
        Ral.RunToEnd(orbit);
        int changed = orbit.History.Count(x => x.EstimatedPayloadKg != 0.1);
        var door = new LabSession { ClosedLoop = true };
        door.Closed.Task = TaskKind.Door;
        door.Closed.Controller = ControllerKind.PayloadSignature;
        door.Closed.DoorAutoPressS = 1.0;
        door.DurationS = ClosedLoopBuilder.PlanDurationS(door.Closed);
        Assert.Empty(door.Reset());
        Ral.RunToEnd(door);
        double doorMax = door.History.Max(x => x.EstimatedPayloadKg);
        lo = Math.Min(lo, Math.Min(orbit.History.Min(x => x.EstimatedPayloadKg), door.History.Min(x => x.EstimatedPayloadKg)));
        hi = Math.Max(hi, Math.Max(orbit.History.Max(x => x.EstimatedPayloadKg), doorMax));
        st.Check(5, changed == 0 && doorMax <= 0.01 && lo >= 0.0 && hi <= 0.5,
            $"orbit, arm at rest (0.3 kg, m^ starts at 0.1): {changed} of {orbit.History.Count} samples with m^ != 0.1; door task ({F(door.TimeS, "F1")} s, " +
            $"{door.DoorTask?.CompletedCycles} cycle): largest m^ {F(doorMax, "F5")} kg (limit 0.01); m^ over all these runs between {F(lo, "F4")} and {F(hi, "F4")} kg (limit 0-0.5)");
        st.AssertAll();
    }

    private static LabSession Move(double armKg, double modelKg, double durationS, double g)
    {
        var s = new LabSession { ClosedLoop = true, InitialQRad = (double[])RalExperiments.Qa.Clone(), DurationS = durationS };
        s.Closed.Controller = ControllerKind.PayloadSignature;
        s.Closed.Task = TaskKind.JointQuintic;
        s.Closed.TargetQRad = (double[])RalExperiments.Qb.Clone();
        s.Payload = new Payload(armKg);
        s.Closed.EstimatedPayloadKg = modelKg;
        s.Environment = new GravityEnvironment("g", g);
        s.Closed.PayloadSignature.FuzzyEnabled = true;
        Assert.Empty(s.Reset());
        return s;
    }
}
