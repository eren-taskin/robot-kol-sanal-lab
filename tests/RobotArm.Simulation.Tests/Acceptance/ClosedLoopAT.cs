using System.Diagnostics;
using RobotArm.Simulation.Contract;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Tests.Integration;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Acceptance;

// OMX.AT.8–11: kapalı çevrim kabul testleri (S7, S8).
[Trait("Category", "Acceptance")]
public class ClosedLoopAT
{
    // Belgenin karşılaştırdığı dört kontrolcü (uygulamada ayrıca PD+G ve PS-STSMC vardır).
    private static readonly List<ControllerKind> Four =
        [ControllerKind.Pid, ControllerKind.ComputedTorque, ControllerKind.SuperTwisting, ControllerKind.FeedForwardSuperTwisting];

    [Fact(DisplayName = "OMX.AT.8 Closed-loop tracking with an exact model")]
    public void OMX_AT_8_ClosedLoopTracking()
    {
        ExperimentRun r = Experiment.Run("OMX.AT.8", s => Omx.S7(s), WebScenario.S7());
        double worst = Omx.MaxJointError(r.Session.History);
        Write("OMX.AT.8",
            $"S7, CT: largest joint error {E(worst)} rad (limit 1e-3 rad); run ended at {F(r.TimeS, "F3")} s, status \"{r.Status}\"",
            Experiment.WebCheck(r));
        Assert.False(r.Session.IsStopped);
        Assert.Equal("Süre doldu.", r.Status);
        Assert.True(worst <= 1e-3);
    }

    [Fact(DisplayName = "OMX.AT.9 Controller comparison")]
    public void OMX_AT_9_ControllerComparison()
    {
        (List<ComparisonResult> rows, double seconds, string csv) = Compare("OMX.AT.9", s => Omx.S7(s));
        ComparisonResult ct = rows.Single(x => x.Kind == ControllerKind.ComputedTorque);
        var lines = new List<string> { $"S7, comparison of {rows.Count} controllers took {F(seconds, "F2")} s (limit 10 s, Debug build); table {csv}" };
        lines.AddRange(rows.Select(Row));
        Write("OMX.AT.9", lines.ToArray());
        Assert.Equal(4, rows.Count);
        Assert.All(rows, x => Assert.True(x.Metrics != null && !x.Faulted && x.Message == "", x.Name + ": " + x.Message));
        Assert.True(ct.Metrics.MaxErrorRad <= 1e-3);
        Assert.True(seconds <= 10.0);
    }

    [Fact(DisplayName = "OMX.AT.10 Controller with an over-estimated payload")]
    public void OMX_AT_10_OverEstimatedPayload()
    {
        (List<ComparisonResult> rows, double seconds, string csv) = Compare("OMX.AT.10", s => { Omx.S7(s); s.Closed.EstimatedPayloadKg = 0.3; });
        ExperimentRun st = Experiment.Run("OMX.AT.10_STSMC", s => { Omx.S7(s, ControllerKind.SuperTwisting); s.Closed.EstimatedPayloadKg = 0.3; },
            WebScenario.S7(ControllerType.SuperTwisting) with { EstimatedPayloadKg = 0.3 });
        double worst = Omx.MaxJointError(st.Session.History);
        var lines = new List<string> { $"S7, true payload 0, estimated 0.3 kg; comparison {F(seconds, "F2")} s; table {csv}" };
        lines.AddRange(rows.Select(Row));
        lines.Add($"CTC + STSMC alone: largest joint error {E(worst)} rad (limit 0.05 rad), run to {F(st.TimeS, "F3")} s \"{st.Status}\"");
        lines.Add(Experiment.WebCheck(st));
        Write("OMX.AT.10", lines.ToArray());
        Assert.False(st.Session.IsStopped);
        Assert.True(worst <= 0.05);
    }

    [Fact(DisplayName = "OMX.AT.11 Encoder and measurement noise")]
    public void OMX_AT_11_EncoderAndNoise()
    {
        (List<ComparisonResult> rows, double seconds, string csv) = Compare("OMX.AT.11", s => Omx.S8(s));
        ExperimentRun run = Experiment.Run("OMX.AT.11_CT", s => Omx.S8(s), WebScenario.S7() with
        {
            Sensor = new SensorSettings { Type = SensorType.Encoder, EncoderCountsPerRev = 4096, NoiseStdRad = 0.001, NoiseSeed = 1 },
        });
        string[] header = File.ReadLines(run.CsvPath).First().Split(',');
        string[] measured = header.Where(h => h.Contains("meas", StringComparison.OrdinalIgnoreCase) || h.StartsWith("qm")).ToArray();
        double r = 2 * Math.PI / 4096;
        double onGrid = run.Session.History.Skip(1).Average(x => Math.Abs(x.Q[0] / r - Math.Round(x.Q[0] / r)) < 1e-9 ? 1.0 : 0.0);
        bool allRows = rows.Count == 4 && rows.All(x => x.Metrics != null && double.IsFinite(x.Metrics.ChatteringNmPerS)
            && double.IsFinite(x.Metrics.SaturationTimeS));
        var lines = new List<string> { $"S8 (encoder 4096, 1 mrad, seed 1): comparison {F(seconds, "F2")} s; table {csv}" };
        lines.AddRange(rows.Select(Row));
        lines.Add($"export {Path.GetFileName(run.CsvPath)}: {header.Length} columns, measured-angle columns: {measured.Length} " +
            $"({(measured.Length == 0 ? "none; q1..q4 are the true plant angles" : string.Join(", ", measured))}); " +
            $"share of logged q1 values on the 1.534 mrad grid: {F(100 * onGrid, "F2")} %");
        lines.Add(Experiment.WebCheck(run));
        Write("OMX.AT.11", lines.ToArray());
        Assert.True(allRows);
        Assert.True(measured.Length > 0, "the export has no measured-angle column");
    }

    private static (List<ComparisonResult>, double, string) Compare(string code, Action<LabSession> setup)
    {
        var s = new LabSession();
        setup(s);
        Assert.Empty(s.Reset());
        var watch = Stopwatch.StartNew();
        List<ComparisonResult> rows = s.CompareControllers(Four);
        watch.Stop();
        string dir = Path.Combine(Folder, "csv");
        Directory.CreateDirectory(dir);
        string path = Path.Combine(dir, code + "_comparison.csv");
        using (var w = new StreamWriter(path)) ComparisonCsv.Write(rows, w);
        return (rows, watch.Elapsed.TotalSeconds, Path.GetFileName(path));
    }

    private static string Row(ComparisonResult x)
    {
        ControlMetrics m = x.Metrics;
        return m == null ? $"{x.Name}: no metrics, \"{x.Message}\"" :
            $"{x.Name}: RMS {E(m.RmsErrorRad)} rad, max {E(m.MaxErrorRad)} rad, final {E(m.FinalErrorRad)} rad, tool max " +
            $"{F(m.MaxToolErrorMm, "F3")} mm, overshoot {F(m.OvershootPercent, "F2")} %, max tau {F(m.MaxTorqueNm, "F3")} N m, " +
            $"saturation {F(m.SaturationTimeS, "F3")} s, chattering {F(m.ChatteringNmPerS, "F2")} N m/s, stop note \"{x.Message}\"";
    }
}
