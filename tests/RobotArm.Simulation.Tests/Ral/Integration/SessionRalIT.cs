namespace RobotArm.Simulation.Tests.Ral.Integration;

using System.Diagnostics;
using System.Globalization;
using RobotArmLab.Core.Controllers;
using RobotArmLab.Core.Dynamics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Solvers;
using RobotArmLab.Core.Tasks;
using static RobotArm.Simulation.Tests.Ral.RalLog;

// RAL-TST 2.1, RAL.IT.13, IT.14, IT.22 ve IT.26 (Tablo 4'teki eksikler dahil), WinForms çekirdeği üzerinde.

[Trait("Category", "RalIntegration")]
public class RalIt13LabSessionTests
{
    [Fact(DisplayName = "RAL.IT.13 Determinism")]
    public void RAL_IT_13_Determinism()
    {
        var st = new RalSteps("RAL.IT.13");
        LabSession a = Noisy(1), b = Noisy(1);
        Ral.RunToEnd(a);
        Ral.RunToEnd(b);
        st.Check(2, SameLog(a, b) == "",
            $"E1 (CT), encoder 4096 with 1 mrad noise, seed 1, run twice: {a.History.Count} and {b.History.Count} samples; {Describe(SameLog(a, b))}");

        LabSession fast = Noisy(1);
        fast.SpeedFactor = 2.0;
        var rng = new Random(5);
        int calls = 0, pauses = 0;
        while (fast.CanContinue)
        {
            if (rng.NextDouble() < 0.1) { pauses++; continue; } // duraklatılmış: form Advance çağırmaz
            fast.Advance(0.02 + 0.03 * rng.NextDouble());
            calls++;
        }
        st.Check(3, SameLog(a, fast) == "",
            $"same run at 2x speed in {calls} uneven wall-clock slices of 20-50 ms with {pauses} paused ticks: {Describe(SameLog(a, fast))}");

        LabSession other = Noisy(2);
        Ral.RunToEnd(other);
        int differ = a.History.Zip(other.History).Count(p => !p.First.Q.SequenceEqual(p.Second.Q));
        st.Check(4, differ > 0, $"seed 2: {differ} of {a.History.Count} logged samples differ in at least one angle");

        LabSession changed = Noisy(1);
        while (changed.TimeS < 1.0) changed.Advance(0.01);
        changed.Parameters.MassKg[1] = 0.5;
        changed.Payload.MassKg = 0.4;
        changed.Closed.Controller = ControllerKind.Pid;
        Ral.RunToEnd(changed);
        st.Check(5, SameLog(a, changed) == "",
            $"at 1 s, without a reset: link-2 mass set to 0.5 kg, payload to 0.4 kg, controller to PID; the run in progress: {Describe(SameLog(a, changed))}");
        st.AssertAll();
    }

    private static LabSession Noisy(int seed)
    {
        var s = new LabSession();
        RalExperiments.E1(s);
        s.Closed.Sensor = SensorKind.Encoder;
        s.Closed.EncoderCounts = 4096;
        s.Closed.NoiseStdDevRad = 0.001;
        s.Closed.NoiseSeed = seed;
        Assert.Empty(s.Reset());
        return s;
    }

    // "" ise iki günlük değer değer aynıdır; değilse ilk fark.
    internal static string SameLog(LabSession a, LabSession b)
    {
        if (a.History.Count != b.History.Count) return $"different sample counts {a.History.Count} and {b.History.Count}";
        for (int n = 0; n < a.History.Count; n++)
        {
            SimulationSample x = a.History[n], y = b.History[n];
            if (x.TimeS != y.TimeS || !x.Q.SequenceEqual(y.Q) || !x.Qd.SequenceEqual(y.Qd) || !x.Tau.SequenceEqual(y.Tau)
                || !(x.TauCommand ?? []).SequenceEqual(y.TauCommand ?? []) || !(x.QRef ?? []).SequenceEqual(y.QRef ?? []) || x.PayloadKg != y.PayloadKg)
                return $"first difference at sample {n}, t = {F(x.TimeS, "F4")} s";
        }
        return "";
    }

    private static string Describe(string diff) => diff == "" ? "identical value for value (t, q, qd, tau, command, reference, payload)" : diff;
}

// Sayısı olmayan tork veren test dublörü: 0,5 s'den önce kolu tutar, sonra NaN döndürür.
internal sealed class NaNController(ArmDynamics model, double fromS) : IController
{
    public void Reset() { }

    public double[] Compute(double t, double[] q, double[] qd, double[] qRef, double[] qdRef, double[] qddRef) =>
        t >= fromS - 1e-12 ? [double.NaN, double.NaN, double.NaN, double.NaN] : model.GravityVector(q);
}

[Trait("Category", "RalIntegration")]
public class RalIt14LabSessionTests
{
    [Fact(DisplayName = "RAL.IT.14 Non-finite state: NaN test double (extended, Table 4)")]
    public void RAL_IT_14_NonFiniteState()
    {
        var st = new RalSteps("RAL.IT.14");
        double[] q0 = [0.0, -0.6, 0.3, 0.6];
        var plant = new OpenLoopSimulator(ArmParameters.Default(), GravityEnvironment.Earth(), new Payload(0.0), new Rk4Solver()) { StepSizeS = 0.0005 };
        var loop = new ClosedLoopSimulator(plant, new NaNController(new ArmDynamics(ArmParameters.Default(), 9.81), 0.5),
            new QuinticTask(q0, q0, 0, 1), new JointSensor(), ActuatorKind.IdealTorque, 0.002);
        loop.Reset(ArmState.AtRest(q0[0], q0[1], q0[2], q0[3]));
        st.Check(2, true, "test-double controller: holds the arm (gravity of the model) until 0.5 s, then returns NaN on every joint; h = 0.5 ms, Ts = 2 ms");
        var log = new List<SimulationSample>();
        Exception? thrown = null;
        try
        {
            while (!plant.IsStopped && plant.TimeS < 2.0) log.AddRange(loop.Step());
        }
        catch (Exception ex) { thrown = ex; }
        double stopT = plant.TimeS;
        StopReason reason = plant.StopReason;
        int nonFiniteLogged = log.Count(x => !x.Q.Concat(x.Qd).All(double.IsFinite));
        double lastFinite = log.Where(x => x.Q.Concat(x.Qd).All(double.IsFinite)).Max(x => x.TimeS);
        string msg = plant.StopMessage ?? "";
        bool namesTime = msg.Contains("0,5") || msg.Contains("0.5");
        bool namesVariable = new[] { "q1", "q2", "q3", "q4", "açı", "hız", "tork", "eklem", "Eklem" }.Any(msg.Contains);
        // Yeni koşu: sıfırla ve 0,4 s koş.
        loop.Reset(ArmState.AtRest(q0[0], q0[1], q0[2], q0[3]));
        var again = new List<SimulationSample>();
        while (!plant.IsStopped && plant.TimeS < 0.4 - 1e-9) again.AddRange(loop.Step());
        bool restarted = !plant.IsStopped && again.All(x => x.Q.All(double.IsFinite));
        st.Check(3, thrown == null && reason == StopReason.NotFinite && stopT >= 0.5 && stopT <= 0.5 + 0.0005 + 1e-12 && namesTime && namesVariable && restarted,
            $"{(thrown == null ? "no exception" : "exception " + thrown.GetType().Name)}; stopped: {reason} at t = {F(stopT, "F4")} s " +
            $"(last finite logged state {F(lastFinite, "F4")} s, {nonFiniteLogged} non-finite logged samples); message \"{msg}\": " +
            $"time {(namesTime ? "named" : "NOT named")}, variable {(namesVariable ? "named" : "NOT named")}; a new run after Reset: " +
            $"{again.Count} finite samples to {F(plant.TimeS, "F3")} s{(restarted ? "" : " (failed)")}");

        var s = new LabSession();
        s.Environment.GravityMps2 = double.NaN;
        s.Inputs[0].Amplitude = double.PositiveInfinity;
        s.StepSizeS = double.NaN;
        s.InitialQRad[2] = double.NegativeInfinity;
        s.Payload.MassKg = double.NaN;
        List<string>? errors = null;
        Exception? ex2 = null;
        try { errors = s.Reset(); } catch (Exception e) { ex2 = e; }
        st.Check(4, ex2 == null && errors != null && errors.Count >= 4,
            $"g = NaN, input 1 = +inf, h = NaN, q0,3 = -inf, payload NaN: {(ex2 == null ? "no exception" : "exception " + ex2.GetType().Name)}; " +
            $"{errors?.Count ?? 0} messages: " + string.Join(" | ", errors ?? []));
        st.AssertAll();
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt22ScenarioFileTests
{
    [Fact(DisplayName = "RAL.IT.22 Files: four broken files and the export (extended, Table 4)")]
    public void RAL_IT_22_Files()
    {
        var st = new RalSteps("RAL.IT.22");
        var original = new LabSession();
        RalExperiments.ChangedConfiguration(original);
        Assert.Empty(original.Reset());
        string saved = Save(original);
        var loaded = new LabSession();
        string loadMsg = ScenarioFile.Load(new StringReader(saved), loaded);
        string again = Save(loaded);
        Assert.Empty(loaded.Reset());
        Ral.RunToEnd(original);
        Ral.RunToEnd(loaded);
        string same = RalIt13LabSessionTests.SameLog(original, loaded);
        st.Check(2, loadMsg == "" && again == saved && same == "",
            $"configuration with changed values (Moon, payload 0.2 kg, Heun 0.25 ms, PID, Ts 1 ms, encoder 2048 / 2 mrad / seed 7, stack task, " +
            $"body-2 mass 140 g, 7 s, speed 2x) saved ({saved.Length} characters) and loaded: load message \"{loadMsg}\", saved again " +
            $"{(again == saved ? "identical in every value" : "DIFFERENT")}; loaded experiment run: {(same == "" ? "identical value for value" : same)}");

        var lines = new List<string>();
        bool all = true;
        foreach (string file in new[] { "not_json.json", "missing_value.json", "mass_3kg.json", "version_99.json" })
        {
            var s = new LabSession();
            string before = Save(s);
            string msg = ScenarioFile.Load(new StringReader(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "tst", "broken", file))), s);
            bool unchanged = Save(s) == before;
            bool ok = msg != "" && unchanged;
            all &= ok;
            lines.Add($"{file}: {(msg == "" ? "ACCEPTED, no message" : "\"" + Short(msg) + "\"")}, session {(unchanged ? "unchanged" : "CHANGED")}" +
                (msg == "" ? $" (Reset then gives: {(s.Reset() is { Count: > 0 } e ? string.Join(" ", e) : "no error, the run starts")})" : ""));
        }
        st.Check(3, all, string.Join("; ", lines));

        CultureInfo culture = CultureInfo.CurrentCulture;
        string path = CsvPath("RAL.IT.22_tr-TR");
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = new CultureInfo("tr-TR");
            original.SaveCsv(path);
        }
        finally { CultureInfo.CurrentCulture = CultureInfo.CurrentUICulture = culture; }
        string[] rows = File.ReadAllLines(path);
        string[] header = rows[0].Split(',');
        bool units = header.All(h => h.Contains('_') && h[(h.LastIndexOf('_') + 1)..].Length > 0);
        int badCells = rows.Skip(1).SelectMany(r => r.Split(',')).Count(c => c != "" && !double.TryParse(c, NumberStyles.Float, CultureInfo.InvariantCulture, out _));
        bool decimalComma = rows.Skip(1).Any(r => r.Split(',').Length != header.Length);
        st.Check(4, units && badCells == 0 && !decimalComma && rows.Length - 1 == original.History.Count,
            $"export under tr-TR: {header.Length} columns, every name with its unit ({header[0]}, {header[1]}, ..., {header[^1]}); " +
            $"{rows.Length - 1} data rows for {original.History.Count} logged samples; cells not a dot-decimal number: {badCells}; " +
            $"rows with a different column count: {(decimalComma ? "some" : "none")}", path);
        st.AssertAll();
    }

    private static string Save(LabSession s)
    {
        var w = new StringWriter();
        ScenarioFile.Save(s, w);
        return w.ToString();
    }

    private static string Short(string m) => m.Length > 140 ? m[..140] + "..." : m;
}

[CollectionDefinition("RalSerial", DisableParallelization = true)]
public class RalSerialCollection { }

[Collection("RalSerial")]
[Trait("Category", "RalIntegration")]
public class RalIt26PerformanceTests
{
    [Fact(DisplayName = "RAL.IT.26 Long run and memory (new, Table 4)")]
    public void RAL_IT_26_LongRunAndMemory()
    {
        var st = new RalSteps("RAL.IT.26");
        // Vaka 1: 10 s, 0,5 ms, CT: örnek başına bellek (çalışma kümesinin büyümesi ve yönetilen yığın).
        LabSession s = MemoryRun(10.0, out long ws0, out long ws1, out long heap0, out long heap1, out _);
        int samples = s.History.Count;
        double perSampleWs = (double)(ws1 - ws0) / samples, perSampleHeap = (double)(heap1 - heap0) / samples;
        st.Check(2, samples == 20001 && perSampleWs > 0,
            $"closed loop, CT, E1 settings with a run of 10 s, h = 0.5 ms: {samples} logged samples; working set {F(ws0 / 1e6, "F1")} -> {F(ws1 / 1e6, "F1")} MB, " +
            $"{F(perSampleWs, "F0")} B per sample (managed heap {F(perSampleHeap, "F0")} B per sample)");
        GC.KeepAlive(s);
        s = null!;
        GC.Collect();

        // Vaka 2: çözümleme, 600 s, her izinli adım (0,2 ms ve üstü): tasarım her adımı kaydeder.
        long before = CurrentWs();
        var table = new List<string>();
        bool allBelow = true;
        foreach (double h in new[] { 0.0002, 0.00025, 0.0005, 0.001, 0.002, 0.005, 0.05 })
        {
            double n = Math.Round(600.0 / h) + 1, mem = before + n * perSampleWs;
            allBelow &= mem < 1e9;
            table.Add($"h = {F(h * 1e3)} ms: {F(n, "N0")} samples, {F(mem / 1e6, "F0")} MB");
        }
        st.Check(3, allBelow, $"working set before the run {F(before / 1e6, "F0")} MB + samples x {F(perSampleWs, "F0")} B: " + string.Join("; ", table) + " (limit 1 GB)");

        // Vaka 3: 600 s, 0,5 ms koşu biter; ölçülen tepe çalışma kümesi çözümlemeyle %20 içinde.
        LabSession longRun = MemoryRun(600.0, out long w0, out _, out _, out _, out long peak);
        double predicted = w0 + longRun.History.Count * perSampleWs;
        double dev = peak / predicted - 1.0;
        st.Check(4, longRun.IsFinished && !longRun.IsStopped && Math.Abs(dev) <= 0.20,
            $"600 s at 0.5 ms: {(longRun.IsFinished ? "completed" : "did not complete: " + longRun.StatusMessage)}, {longRun.History.Count} samples; " +
            $"working set before {F(w0 / 1e6, "F0")} MB, measured peak {F(peak / 1e6, "F0")} MB, analysis {F(predicted / 1e6, "F0")} MB ({Signed(100 * dev, "F1")} %, limit 20 %)");
        st.AssertAll();
    }

    // Sıkıştıran tam çöp toplamadan sonra çalışma kümesi: ölçüm, önceki testlerin çöpünden etkilenmesin.
    private static long CurrentWs()
    {
        for (int k = 0; k < 3; k++)
        {
            GC.Collect(2, GCCollectionMode.Forced, blocking: true, compacting: true);
            GC.WaitForPendingFinalizers();
        }
        using Process p = Process.GetCurrentProcess();
        p.Refresh();
        return p.WorkingSet64;
    }

    private static LabSession MemoryRun(double durationS, out long ws0, out long ws1, out long heap0, out long heap1, out long peak)
    {
        var warm = new LabSession();   // ısınma: JIT ve ilk ayırmalar ölçüme girmesin
        RalExperiments.E1(warm);
        warm.DurationS = 0.5;
        Assert.Empty(warm.Reset());
        Ral.RunToEnd(warm);
        warm = null!;
        var s = new LabSession();
        RalExperiments.E1(s);
        s.DurationS = durationS;
        ws0 = CurrentWs();
        heap0 = GC.GetTotalMemory(true);
        Assert.Empty(s.Reset());
        peak = ws0;
        using Process p = Process.GetCurrentProcess();
        int k = 0;
        while (s.CanContinue)
        {
            s.Advance(0.25);
            if (++k % 40 == 0)
            {
                p.Refresh();
                peak = Math.Max(peak, p.WorkingSet64);
            }
        }
        p.Refresh();
        peak = Math.Max(peak, p.WorkingSet64);
        ws1 = CurrentWs();
        heap1 = GC.GetTotalMemory(true);
        return s;
    }
}
