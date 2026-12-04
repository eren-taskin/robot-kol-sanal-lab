using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Integration;

// OMX.IT.5–6: çözücüler (OMX.F.3, P.1, P.2).
[Trait("Category", "Integration")]
public class SolverIT
{
    // S5: Dünya, sürtünme yok, q0 = (0°, −60°, 30°, 30°), giriş 0, h = 5 ms; durana dek.
    internal static LabSession S5(SolverKind solver)
    {
        LabSession s = Omx.Session(x =>
        {
            x.Solver = solver;
            x.StepSizeS = 0.005;
            Omx.FrictionOff(x);
            x.InitialQRad = [0.0, Omx.Deg(-60.0), Omx.Deg(30.0), Omx.Deg(30.0)];
        });
        Assert.Empty(s.Reset());
        return Omx.RunToEnd(s);
    }

    internal readonly record struct Drift(double E0, double Max, double Final, double UpFraction, double StopS, string Stop);

    internal static Drift EnergyDrift(LabSession s)
    {
        double e0 = s.History[0].TotalEnergyJ, max = 0.0;
        int up = 0;
        for (int n = 1; n < s.History.Count; n++)
        {
            max = Math.Max(max, Math.Abs(s.History[n].TotalEnergyJ - e0));
            if (s.History[n].TotalEnergyJ > s.History[n - 1].TotalEnergyJ) up++;
        }
        return new Drift(e0, max, s.History[^1].TotalEnergyJ - e0, (double)up / (s.History.Count - 1), s.TimeS, s.StatusMessage);
    }

    [Fact(DisplayName = "OMX.IT.5 Energy")]
    public void OMX_IT_5_Energy()
    {
        LabSession rk4Run = S5(SolverKind.Rk4), eulerRun = S5(SolverKind.Euler);
        Drift rk4 = EnergyDrift(rk4Run), euler = EnergyDrift(eulerRun);
        bool increasing = euler.Final > 0.0 && Math.Abs(euler.Final - euler.Max) < 1e-12 * Math.Max(1.0, euler.Max);
        Write("OMX.IT.5",
            $"E0 = {F(rk4.E0, "F4")} J (reference 0.7575 J)",
            $"RK4: largest |E - E0| = {E(rk4.Max)} J (limit 1e-6 J); stop at {F(rk4.StopS, "F3")} s: {rk4.Stop}",
            $"Euler: largest |E - E0| = {E(euler.Max)} J (limit > 1e-3 J), E_end - E0 = {E(euler.Final)} J, energy rose in " +
            $"{F(100 * euler.UpFraction, "F0")} % of steps; stop at {F(euler.StopS, "F3")} s: {euler.Stop}");
        Assert.True(rk4.Max < 1e-6, $"RK4 drift {rk4.Max:E3}");
        Assert.True(euler.Max > 1e-3 && increasing, $"Euler drift {euler.Max:E3}, final {euler.Final:E3}");
    }

    [Fact(DisplayName = "OMX.IT.6 Order of the solvers")]
    public void OMX_IT_6_SolverOrder()
    {
        double[] reference = StateAt(SolverKind.Rk4, 1e-6);
        var lines = new List<string> { $"S1 Earth, state at 0.1 s; reference RK4 h = 1 us: q = {V(reference[..4], "F9")} rad" };
        var ratios = new Dictionary<SolverKind, double>();
        foreach ((SolverKind kind, double expected) in new[] { (SolverKind.Euler, 2.0), (SolverKind.Heun, 4.0), (SolverKind.Rk4, 16.0) })
        {
            double e1 = Error(StateAt(kind, 0.0005), reference), e2 = Error(StateAt(kind, 0.00025), reference);
            ratios[kind] = e1 / e2;
            lines.Add($"{kind}: error at h = 0.5 ms {E(e1)}, at 0.25 ms {E(e2)}, ratio {F(e1 / e2, "F3")} " +
                $"(expected {expected:0} +/- 20 %: {0.8 * expected:0.0}-{1.2 * expected:0.0})");
        }
        LabSession dp = Run(SolverKind.DormandPrince, 0.0005);
        double[] x = State(dp);
        double worstRatio = 0.0; // |hata_i| / (atol + rtol |x_i|)
        for (int i = 0; i < 8; i++)
            worstRatio = Math.Max(worstRatio, Math.Abs(x[i] - reference[i]) / (dp.AbsoluteTolerance + dp.RelativeTolerance * Math.Abs(reference[i])));
        lines.Add($"Dormand-Prince (rtol {E(dp.RelativeTolerance)}, atol {E(dp.AbsoluteTolerance)}): largest error {E(Error(x, reference))}, " +
            $"largest |error| / (atol + rtol |x|) = {F(worstRatio, "F3")} (must be <= 1)");
        Write("OMX.IT.6", lines.ToArray());
        Assert.InRange(ratios[SolverKind.Euler], 1.6, 2.4);
        Assert.InRange(ratios[SolverKind.Heun], 3.2, 4.8);
        Assert.InRange(ratios[SolverKind.Rk4], 12.8, 19.2);
        Assert.True(worstRatio <= 1.0, $"Dormand-Prince {worstRatio:F3}");
    }

    private static LabSession Run(SolverKind kind, double h)
    {
        LabSession s = Omx.Session(x => { x.Solver = kind; x.StepSizeS = h; x.DurationS = 0.1; });
        Assert.Empty(s.Reset());
        return Omx.RunToEnd(s);
    }

    private static double[] StateAt(SolverKind kind, double h)
    {
        LabSession s = Run(kind, h);
        Assert.Equal(0.1, s.TimeS, 9);
        return State(s);
    }

    private static double[] State(LabSession s) => s.History[^1].Q.Concat(s.History[^1].Qd).ToArray();

    private static double Error(double[] a, double[] b) => a.Select((v, i) => Math.Abs(v - b[i])).Max();
}
