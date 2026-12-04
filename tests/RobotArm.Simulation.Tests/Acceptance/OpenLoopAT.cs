using RobotArm.Simulation.Contract;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tests.Integration;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Acceptance;

// OMX.AT.1–7: açık çevrim kabul testleri (senaryolar S1–S6).
[Trait("Category", "Acceptance")]
public class OpenLoopAT
{
    private static ExperimentRun S1(string planet, bool friction = true, double payloadKg = 0.0, string? code = null) =>
        Experiment.Run($"{code ?? "S1"}_{planet}", s =>
        {
            s.Environment = Omx.Planet(planet);
            s.Payload = new Payload(payloadKg);
            s.DurationS = 2.0;
            if (!friction) Omx.FrictionOff(s);
        }, friction ? WebScenario.Open(planet, 2.0) with { PayloadKg = payloadKg } : null);

    internal static ExperimentRun S4(string code, double volts, SolverKind solver = SolverKind.Rk4, double h = 0.0001) =>
        Experiment.Run(code, s =>
        {
            s.Environment = GravityEnvironment.Orbit();
            s.Mode = InputMode.Voltage;
            s.Inputs[0].Amplitude = volts;
            s.InitialQRad[0] = Omx.Deg(-170.0);
            s.Solver = solver;
            s.StepSizeS = h;
            s.DurationS = 1.0;
        }, WebScenario.S4(volts, (SolverType)(int)solver, h));

    [Fact(DisplayName = "OMX.AT.1 Open-loop free fall on three planets")]
    public void OMX_AT_1_FreeFallThreePlanets()
    {
        var expected = new Dictionary<string, double> { ["Earth"] = 168.97, ["Mars"] = 294.85, ["Moon"] = 515.08 };
        var lines = new List<string>();
        bool ok = true;
        foreach ((string planet, double refMs) in expected)
        {
            ExperimentRun r = S1(planet, code: "OMX.AT.1");
            double ms = r.TimeS * 1000;
            bool pass = Math.Abs(ms - refMs) <= 2.0 && r.Session.StopReason == StopReason.Floor && r.Status.Contains("Takım noktası zemine çarptı");
            ok &= pass;
            lines.Add($"{planet}: floor at {F(ms, "F1")} ms (reference {refMs:F2} ms, difference {F(ms - refMs, "F2")} ms, limit +/-2 ms); " +
                $"message \"{r.Status}\"; {Experiment.WebCheck(r)}");
        }
        Write("OMX.AT.1", lines.ToArray());
        Assert.True(ok);
    }

    [Fact(DisplayName = "OMX.AT.2 Free fall without friction")]
    public void OMX_AT_2_FreeFallWithoutFriction()
    {
        ExperimentRun earth = S1("Earth", friction: false, code: "OMX.AT.2"), moon = S1("Moon", friction: false, code: "OMX.AT.2");
        double ratio = moon.TimeS / earth.TimeS, expected = Math.Sqrt(9.81 / 1.62);
        Write("OMX.AT.2",
            $"friction off: Earth floor at {F(earth.TimeS * 1000, "F1")} ms (reference 180.74), Moon {F(moon.TimeS * 1000, "F1")} ms (reference 444.76)",
            $"ratio {F(ratio, "F4")}, sqrt(9.81/1.62) = {F(expected, "F4")}, deviation {F(100 * (ratio / expected - 1), "F3")} % (limit 1 %)",
            "web engine: not run (joint friction is not a web setting)");
        Assert.Equal(StopReason.Floor, earth.Session.StopReason);
        Assert.Equal(StopReason.Floor, moon.Session.StopReason);
        Assert.InRange(ratio / expected, 0.99, 1.01);
    }

    [Fact(DisplayName = "OMX.AT.3 Free fall with a payload")]
    public void OMX_AT_3_FreeFallWithPayload()
    {
        ExperimentRun loaded = S1("Earth", payloadKg: 0.5, code: "OMX.AT.3"), bare = S1("Earth", code: "OMX.AT.3_bare");
        double ms = loaded.TimeS * 1000;
        Write("OMX.AT.3",
            $"Earth, payload 0.5 kg: floor at {F(ms, "F1")} ms (reference 191.85 ms, difference {F(ms - 191.85, "F2")} ms, limit +/-2 ms), " +
            $"without payload {F(bare.TimeS * 1000, "F1")} ms; \"{loaded.Status}\"",
            Experiment.WebCheck(loaded));
        Assert.Equal(StopReason.Floor, loaded.Session.StopReason);
        Assert.InRange(ms, 191.85 - 2.0, 191.85 + 2.0);
        Assert.True(loaded.TimeS > bare.TimeS);
    }

    [Fact(DisplayName = "OMX.AT.4 Motor voltage step on the base")]
    public void OMX_AT_4_MotorVoltageStep()
    {
        (string Line, bool Ok) twelve = Check(S4("OMX.AT.4_12V", 12.0), 4.730, 98.6);
        (string Line, bool Ok) six = Check(S4("OMX.AT.4_6V", 6.0), 2.357, -36.2);
        Write("OMX.AT.4", twelve.Line, six.Line);
        Assert.True(twelve.Ok && six.Ok);
    }

    // Hız (1 s'de) %1, q1(1 s) ±1° içinde mi; ayrıca %65'e varış anı ve öbür eklemlerin kıpırdaması (yalnız yazılır).
    internal static (string, bool) Check(ExperimentRun r, double speedRef, double angleRefDeg)
    {
        SimulationSample last = r.Session.History[^1];
        double speed = last.Qd[0], q1 = Omx.ToDeg(last.Q[0]);
        double t65 = r.Session.History.First(x => x.Qd[0] >= 0.65 * speed).TimeS;
        double others = r.Session.History.Max(x => Math.Max(Math.Abs(x.Q[1]), Math.Max(Math.Abs(x.Q[2]), Math.Abs(x.Q[3]))));
        bool ok = r.Session.IsFinished && !r.Session.IsStopped && Math.Abs(speed / speedRef - 1) <= 0.01 && Math.Abs(q1 - angleRefDeg) <= 1.0;
        string volts = F(r.Session.Inputs[0].Amplitude);
        return ($"{volts} V ({r.Session.Solver}, h = {F(r.Session.StepSizeS * 1000)} ms): t = {F(r.TimeS, "F3")} s, \"{r.Status}\"; " +
            $"speed at 1 s {F(speed, "F4")} rad/s (reference {speedRef:F3}, deviation {F(100 * (speed / speedRef - 1), "F2")} %, limit 1 %); " +
            $"q1(1 s) {F(q1, "F2")} deg (reference {angleRefDeg:F1}, limit +/-1 deg); 65 % of the final speed at {F(t65 * 1000, "F1")} ms; " +
            $"other joints moved at most {F(Omx.ToDeg(others), "F3")} deg; {Experiment.WebCheck(r)}", ok);
    }

    [Fact(DisplayName = "OMX.AT.5 Torque saturation")]
    public void OMX_AT_5_TorqueSaturation()
    {
        ExperimentRun r = Experiment.Run("OMX.AT.5", s =>
        {
            s.Environment = GravityEnvironment.Orbit();
            s.Inputs[0].Amplitude = 10.0;
            s.InitialQRad[0] = Omx.Deg(-170.0);
            s.DurationS = 1.0;
        }, WebScenario.Open("Orbit", 1.0) with { Inputs = [new() { AmplitudeNmOrV = 10.0 }, new(), new(), new()], Q0Rad = [Omx.Deg(-170.0), 0, 0, 0] });
        double worst = r.Session.History.Max(x => x.Tau.Max(Math.Abs));
        double min1 = r.Session.History.Min(x => x.Tau[0]), max1 = r.Session.History.Max(x => x.Tau[0]);
        Write("OMX.AT.5",
            $"S6, 10 N m requested on joint 1: applied tau1 from {F(min1)} to {F(max1)} N m over {r.Session.History.Count} samples " +
            $"(run to {F(r.TimeS, "F3")} s: \"{r.Status}\"); largest applied |tau| of every joint {F(worst)} N m (limit 4.1)",
            Experiment.WebCheck(r));
        Assert.True(worst <= 4.1);
        Assert.Equal(4.1, min1);
    }

    [Fact(DisplayName = "OMX.AT.6 Forward Euler and RK4 energy")]
    public void OMX_AT_6_EulerAndRk4Energy()
    {
        SolverIT.Drift rk4 = SolverIT.EnergyDrift(S5("OMX.AT.6_RK4", SolverKind.Rk4).Session);
        SolverIT.Drift euler = SolverIT.EnergyDrift(S5("OMX.AT.6_Euler", SolverKind.Euler).Session);
        bool increasing = euler.Final > 0.0 && Math.Abs(euler.Final - euler.Max) < 1e-12;
        Write("OMX.AT.6",
            $"S5 (h = 5 ms, friction off), E0 = {F(rk4.E0, "F4")} J",
            $"RK4: largest |E - E0| {E(rk4.Max)} J (limit 1e-6 J); stop at {F(rk4.StopS, "F3")} s \"{rk4.Stop}\"",
            $"Euler: largest |E - E0| {E(euler.Max)} J (limit > 1e-3 J), E rises in {F(100 * euler.UpFraction, "F0")} % of the steps, " +
            $"E_end - E0 = {E(euler.Final)} J; stop at {F(euler.StopS, "F3")} s \"{euler.Stop}\" (both stops must be 0.135-0.145 s)",
            "web engine: not run (joint friction is not a web setting)");
        Assert.True(rk4.Max < 1e-6);
        Assert.True(euler.Max > 1e-3 && increasing);
        Assert.InRange(rk4.StopS, 0.135, 0.145);
        Assert.InRange(euler.StopS, 0.135, 0.145);
    }

    private static ExperimentRun S5(string code, SolverKind solver) => Experiment.Run(code, s =>
    {
        s.Solver = solver;
        s.StepSizeS = 0.005;
        Omx.FrictionOff(s);
        s.InitialQRad = [0.0, Omx.Deg(-60.0), Omx.Deg(30.0), Omx.Deg(30.0)];
    });

    // 0,5 ms'lik koşunun 0,1 ms'lik koşudan farkı: 1 s'deki açılar ve bileğin en büyük hızı.
    private static string Compare(ExperimentRun coarse, ExperimentRun fine)
    {
        double[] a = coarse.Session.History[^1].Q, b = fine.Session.History[^1].Q;
        string diff = string.Join(", ", a.Select((v, i) => F(Omx.ToDeg(v - b[i]), "F2")));
        double wrist = coarse.Session.History.Max(x => Math.Abs(x.Qd[3])), wristFine = fine.Session.History.Max(x => Math.Abs(x.Qd[3]));
        return $"q(1 s) minus the h = 0.1 ms run: [{diff}] deg; largest wrist speed {F(wrist, "F3")} rad/s (h = 0.1 ms: {F(wristFine, "F3")})";
    }

    [Fact(DisplayName = "OMX.AT.7 Stiff voltage mode and the step size")]
    public void OMX_AT_7_StiffVoltageMode()
    {
        // h = 0,5 ms, Euler: önce ayar denetimi (Sıfırla), geçerse koşu.
        var probe = new LabSession { Environment = GravityEnvironment.Orbit(), Mode = InputMode.Voltage, Solver = SolverKind.Euler, StepSizeS = 0.0005, DurationS = 1.0 };
        probe.Inputs[0].Amplitude = 12.0;
        probe.InitialQRad[0] = Omx.Deg(-170.0);
        List<string> refused = probe.Reset();
        List<string> webRefused = WebScenario.S4(12.0, SolverType.Euler, 0.0005).Problems();
        string coarse;
        bool coarseOk;
        if (refused.Count > 0)
        {
            coarseOk = refused.Any(e => e.Contains("h"));
            coarse = $"h = 0.5 ms: rejected: \"{string.Join(" ", refused)}\"";
        }
        else
        {
            ExperimentRun bad = S4("OMX.AT.7_Euler_0.5ms", 12.0, SolverKind.Euler, 0.0005);
            (string line, _) = Check(bad, 4.730, 98.6);
            ExperimentRun fine = S4("OMX.AT.7_Euler_0.1ms_ref", 12.0, SolverKind.Euler, 0.0001);
            coarseOk = bad.Session.IsStopped; // geçme satırı: reddedilir ya da nedeni söylenerek durur
            coarse = $"h = 0.5 ms: accepted and run; stop reason {bad.Session.StopReason}; {line}; " + Compare(bad, fine);
        }
        (string Line, bool Ok) fine12 = Check(S4("OMX.AT.7_Euler_0.1ms_12V", 12.0, SolverKind.Euler, 0.0001), 4.730, 98.6);
        (string Line, bool Ok) fine6 = Check(S4("OMX.AT.7_Euler_0.1ms_6V", 6.0, SolverKind.Euler, 0.0001), 2.357, -36.2);
        Write("OMX.AT.7", coarse,
            $"web contract for the same settings: {(webRefused.Count == 0 ? "accepted" : "rejected: " + string.Join(" ", webRefused))}",
            "h = 0.1 ms, " + fine12.Line, "h = 0.1 ms, " + fine6.Line);
        Assert.True(coarseOk, coarse);
        Assert.True(fine12.Ok && fine6.Ok);
    }
}
