using System.Globalization;
using System.Reflection;
using System.Xml.Linq;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Tasks;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Integration;

// OMX.IT.19–21: Kartezyen yol görevi, CSV biçimi, pencere olmadan çekirdek (OMX.F.15, F.18, Q.1, Q.3).
[Trait("Category", "Integration")]
public class TaskExportIT
{
    [Fact(DisplayName = "OMX.IT.19 Cartesian path task")]
    public void OMX_IT_19_CartesianPathTask()
    {
        LabSession s = Omx.Session(x => { Omx.S7(x); x.Closed.Task = TaskKind.Drawing; x.Closed.DrawingShape = DrawingShape.Square; });
        Assert.Empty(s.Reset());
        IReferenceTask task = s.ReferenceTask;
        ITaskStatus status = s.TaskStatus;
        double end = s.Closed.PlanApproachS + ((SegmentPlanTask)task).CycleS + 1.0;
        Point3[] path = Paths.Polyline(DrawingPlan.Strokes(DrawingShape.Square, "", out _)[0]);
        Point3 Ref(double t) => ForwardKinematics.ToolPosition(s.Parameters, task.At(t).Q);

        double offPath = 0.0;
        var runs = new List<(bool Down, double MaxZ)>();
        for (double t = 0.0; t <= end; t += 0.001)
        {
            Point3 p = Ref(t);
            bool down = status.DrawingAt(t);
            if (down) offPath = Math.Max(offPath, Paths.Distance(p, path));
            if (runs.Count == 0 || runs[^1].Down != down) runs.Add((down, p.Z));
            else runs[^1] = (down, Math.Max(runs[^1].MaxZ, p.Z));
        }
        double[] corners = path[..4].Select(c => Paths.ClosestApproach(Ref, c, 0.0, end)).ToArray();
        double[] lifts = runs.Where(r => !r.Down).Select(r => r.MaxZ - DrawingPlan.PenDownZM).ToArray();
        double side = Paths.Dist(path[0], path[1]);
        Write("OMX.IT.19",
            $"square of the application: side {F(side * 1000, "F1")} mm, centre ({F(DrawingPlan.CenterXM * 1000, "F0")}, 0) mm " +
            "(document: 60 mm at (200, 0) mm; size and centre are not settings of the application)",
            $"reference tool path while the pen is down: largest distance to the edges {E(offPath)} m (limit 1e-6 m)",
            $"closest approach to the 4 corners: {string.Join(", ", corners.Select(E))} m (limit 1e-6 m)",
            $"{lifts.Length} pen-up moves, rise above the paper {string.Join(", ", lifts.Select(l => F(l * 1000, "F1")))} mm (limit >= 10 mm)");
        Assert.True(offPath <= 1e-6);
        Assert.All(corners, c => Assert.True(c <= 1e-6));
        Assert.All(lifts, l => Assert.True(l >= 0.010));
    }

    [Fact(DisplayName = "OMX.IT.20 CSV format")]
    public void OMX_IT_20_CsvFormat()
    {
        LabSession s = Omx.Session(x => { Omx.S7(x); x.DurationS = 0.1; });
        Assert.Empty(s.Reset());
        Omx.RunToEnd(s);
        string tr = Csv(s, "tr-TR"), en = Csv(s, "en-US");
        string[] lines = tr.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => l.TrimEnd('\r')).ToArray();
        string[] header = lines[0].Split(',');
        string[] units = ["s", "rad", "radps", "Nm", "m", "J", "kg"];
        string[] noUnit = header.Where(h => !units.Contains(h[(h.LastIndexOf('_') + 1)..])).ToArray();
        int badRows = lines.Skip(1).Count(l => l.Split(',').Length != header.Length
            || !l.Split(',').All(c => double.TryParse(c, NumberStyles.Float, CultureInfo.InvariantCulture, out _)));
        Write("OMX.IT.20",
            $"culture tr-TR (decimal separator \"{CultureInfo.GetCultureInfo("tr-TR").NumberFormat.NumberDecimalSeparator}\"): " +
            $"{header.Length} columns, header \"{lines[0]}\"",
            $"columns without a unit suffix: {noUnit.Length}; {lines.Length - 1} data rows for {s.History.Count} logged samples; " +
            $"rows with a wrong cell count or a cell not a dot-decimal number: {badRows}; identical to the en-US export: {tr == en}");
        Assert.Empty(noUnit);
        Assert.Equal(s.History.Count, lines.Length - 1);
        Assert.Equal(0, badRows);
        Assert.Equal(en, tr);
    }

    [Fact(DisplayName = "OMX.IT.21 Core without the window")]
    public void OMX_IT_21_CoreWithoutWindow()
    {
        string root = Paths.RepoRoot();
        var lines = new List<string>();
        bool clean = true;
        foreach (string rel in new[] { "src/RobotArm.Simulation/RobotArm.Simulation.csproj", "legacy/updated-interface/RobotArmLab.Core/RobotArmLab.Core.csproj" })
        {
            XDocument doc = XDocument.Load(Path.Combine(root, rel));
            int projects = doc.Descendants("ProjectReference").Count(), packages = doc.Descendants("PackageReference").Count();
            string framework = doc.Descendants("TargetFramework").Single().Value;
            bool forms = doc.Descendants("UseWindowsForms").Any(e => e.Value.Trim() == "true");
            clean &= projects == 0 && packages == 0 && !forms && !framework.Contains("windows");
            lines.Add($"{rel}: {projects} project references, {packages} package references, target {framework}, UseWindowsForms {forms}");
        }
        bool formsLoaded = AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "System.Windows.Forms");
        int itTests = typeof(TaskExportIT).Assembly.GetTypes().SelectMany(t => t.GetMethods())
            .Count(m => m.GetCustomAttribute<FactAttribute>()?.DisplayName?.StartsWith("OMX.IT.") == true);
        lines.Add($"integration suite: {itTests} OMX.IT tests in the xUnit assembly, run by dotnet test in the test host; " +
            $"System.Windows.Forms loaded in the process: {formsLoaded}");
        Write("OMX.IT.21", lines.ToArray());
        Assert.True(clean);
        Assert.False(formsLoaded);
        Assert.Equal(21, itTests);
    }

    private static string Csv(LabSession s, string culture)
    {
        CultureInfo saved = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(culture);
        try { var w = new StringWriter(); s.WriteCsv(w); return w.ToString(); }
        finally { CultureInfo.CurrentCulture = saved; }
    }
}

// Yol geometrisi: kâğıttaki çizgiler (x, y çiftleri) kalemin indiği yükseklikte bir çoklu çizgi.
internal static class Paths
{
    public static Point3[] Polyline(double[] xy) =>
        Enumerable.Range(0, xy.Length / 2).Select(k => new Point3(xy[2 * k], xy[2 * k + 1], DrawingPlan.PenDownZM)).ToArray();

    public static double Dist(Point3 a, Point3 b) => Math.Sqrt(Sq(a.X - b.X) + Sq(a.Y - b.Y) + Sq(a.Z - b.Z));

    public static double Distance(Point3 p, IReadOnlyList<Point3> line)
    {
        double best = double.PositiveInfinity;
        for (int k = 0; k + 1 < line.Count; k++) best = Math.Min(best, Segment(p, line[k], line[k + 1]));
        return best;
    }

    public static double Distance(Point3 p, IEnumerable<Point3[]> lines) => lines.Min(l => Distance(p, l));

    // Yolun bir noktaya en çok yaklaştığı uzaklık: 1 ms'lik tarama, sonra en iyi örneğin çevresinde üçe bölme araması.
    public static double ClosestApproach(Func<double, Point3> path, Point3 c, double from, double to)
    {
        double bestT = from, best = double.PositiveInfinity;
        for (double t = from; t <= to; t += 0.001)
        {
            double d = Dist(path(t), c);
            if (d < best) { best = d; bestT = t; }
        }
        double lo = Math.Max(from, bestT - 0.002), hi = Math.Min(to, bestT + 0.002);
        for (int k = 0; k < 200; k++)
        {
            double m1 = lo + (hi - lo) / 3, m2 = hi - (hi - lo) / 3;
            if (Dist(path(m1), c) <= Dist(path(m2), c)) hi = m2; else lo = m1;
        }
        return Math.Min(best, Dist(path(0.5 * (lo + hi)), c));
    }

    public static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "RobotArm.slnx"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("RobotArm.slnx bulunamadı.");
    }

    private static double Segment(Point3 p, Point3 a, Point3 b)
    {
        double vx = b.X - a.X, vy = b.Y - a.Y, vz = b.Z - a.Z, len2 = vx * vx + vy * vy + vz * vz;
        double u = len2 == 0 ? 0 : Math.Clamp(((p.X - a.X) * vx + (p.Y - a.Y) * vy + (p.Z - a.Z) * vz) / len2, 0.0, 1.0);
        return Dist(p, new Point3(a.X + u * vx, a.Y + u * vy, a.Z + u * vz));
    }

    private static double Sq(double x) => x * x;
}
