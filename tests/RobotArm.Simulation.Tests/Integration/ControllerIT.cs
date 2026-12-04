using RobotArm.Simulation.Controllers;
using RobotArm.Simulation.Dynamics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Solvers;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Integration;

// OMX.IT.10–13: kontrolcüler (OMX.F.11, F.12, P.3).
[Trait("Category", "Integration")]
public class ControllerIT
{
    [Fact(DisplayName = "OMX.IT.10 PID algorithm")]
    public void OMX_IT_10_PidAlgorithm()
    {
        PidGains gains = PidGains.Default();
        var pid = new PidController(gains, 4.1);
        pid.Reset();
        // Belgenin tablosu: e, ė ve beklenen τ (eklem 1, Kp = 6, Ki = 5, Kd = 0,3, Ts = 2 ms).
        double[][] table =
        [
            [0.1, 0.0, 0.6000], [0.1, 0.0, 0.6010], [0.1, 0.5, 0.7520], [1.0, 0.0, 4.1000],
            [1.0, 0.0, 4.1000], [-1.0, 0.0, -4.1000], [0.1, 0.0, 0.6030],
        ];
        double worst = 0.0;
        var got = new List<double>();
        for (int k = 0; k < table.Length; k++)
        {
            double[] tau = pid.Compute(0.002 * k, new double[4], new double[4], [table[k][0], 0, 0, 0], [table[k][1], 0, 0, 0], new double[4]);
            got.Add(tau[0]);
            worst = Math.Max(worst, Math.Abs(tau[0] - table[k][2]));
        }
        Write("OMX.IT.10",
            $"gains joint 1: Kp {F(gains.Kp[0])}, Ki {F(gains.Ki[0])}, Kd {F(gains.Kd[0])}; tau_max 4.1 N m",
            $"outputs tau = {V(got.ToArray(), "F4")} N m; largest deviation from the table {E(worst)} N m (limit 1e-12)");
        Assert.Equal([6.0, 5.0, 0.3], new[] { gains.Kp[0], gains.Ki[0], gains.Kd[0] });
        Assert.True(worst <= 1e-12, $"{worst:E3}");
    }

    [Fact(DisplayName = "OMX.IT.11 Computed torque with an exact model")]
    public void OMX_IT_11_ComputedTorqueExactModel()
    {
        LabSession s = Omx.Session(x => Omx.S7(x));
        Assert.Empty(s.Reset());
        Omx.RunToEnd(s);
        double worst = Omx.MaxJointError(s.History);
        Write("OMX.IT.11",
            $"S7, CT, controller model = plant: largest joint error {E(worst)} rad (limit 1e-3 rad); " +
            $"run ended at {F(s.TimeS, "F3")} s: {s.StatusMessage}");
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.True(s.IsFinished);
        Assert.True(worst <= 1e-3, $"{worst:E3}");
    }

    [Fact(DisplayName = "OMX.IT.12 Super-twisting term")]
    public void OMX_IT_12_SuperTwistingTerm()
    {
        var term = new SuperTwistingTerm();
        term.Reset();
        double worst = 0.0;
        var values = new List<double>();
        for (int n = 1; n <= 10; n++)
        {
            double u = term.Evaluate(0, 0.01, 0.002, 10.0, 100.0); // test dublörü: s = +0,01 rad/s
            term.Commit(0);
            values.Add(u);
            worst = Math.Max(worst, Math.Abs(u - (1.0 + 0.2 * n)));
        }
        double clamped = term.Evaluate(0, 0.01, 0.002, 10.0, 100.0); // kırpılan örnek: Commit çağrılmaz
        double after = term.Evaluate(0, 0.01, 0.002, 10.0, 100.0);
        Write("OMX.IT.12",
            $"s = +0.01 rad/s, k1 = 10, k2 = 100, Ts = 2 ms; term after n = 1..10 samples: {V(values.ToArray(), "F4")} rad/s^2",
            $"largest deviation from 1.0 + 0.2 n: {E(worst)}",
            $"clamped sample (not committed): {F(clamped, "F4")}, next sample {F(after, "F4")} (v stays 2.0, term 3.2)");
        Assert.True(worst <= 1e-12);
        Assert.Equal(3.2, clamped, 12);
        Assert.Equal(3.2, after, 12);
    }

    [Fact(DisplayName = "OMX.IT.13 Controller model separate from the plant")]
    public void OMX_IT_13_ControllerModelSeparate()
    {
        ArmParameters p = ArmParameters.Default();
        double[] q0 = new double[4];
        (double[] withEstimate, OpenLoopSimulator plant03, double pe03) = FirstCommand(p, q0, 0.3);
        (double[] noEstimate, OpenLoopSimulator plant0, double pe0) = FirstCommand(p, q0, 0.0);
        double[] g03 = new ArmDynamics(new Payload(0.3).ApplyTo(p), 9.81).GravityVector(q0);
        double[] g0 = new ArmDynamics(p, 9.81).GravityVector(q0);
        double modelError = withEstimate.Select((v, i) => Math.Abs(v - g03[i])).Max();
        double samePlant = Math.Abs(pe03 - pe0); // aynı q0'da, ilk adımdan önce
        Write("OMX.IT.13",
            $"estimated payload 0.3 kg, true 0: first CT command at rest {V(withEstimate, "F5")} N m = g(q0) of a model with 0.3 kg " +
            $"{V(g03, "F5")} (difference {E(modelError)}); with estimate 0 it is {V(noEstimate, "F5")} = g of the bare arm {V(g0, "F5")}",
            $"plant payload: {F(plant03.Payload.MassKg)} kg (estimate 0.3) and {F(plant0.Payload.MassKg)} kg (estimate 0); " +
            $"plant potential energy differs by {E(samePlant)} J; ArmParameters link 4 mass after both {F(p.MassKg[3])} kg");
        Assert.True(modelError <= 1e-12);
        Assert.True(noEstimate.Select((v, i) => Math.Abs(v - g0[i])).Max() <= 1e-12);
        Assert.Equal(0.0, plant03.Payload.MassKg);
        Assert.Equal(0.0, plant0.Payload.MassKg);
        Assert.Equal(0.0, samePlant);
        Assert.Equal(0.1433, p.MassKg[3]);
    }

    // CT, beşinci derece görev, q0'da durağan kol: ilk örnekte e = 0, q̈_ref = 0, q̇ = 0 ⇒ τ = g_model(q0).
    private static (double[] Command, OpenLoopSimulator Plant, double PotentialJ) FirstCommand(ArmParameters p, double[] q0, double estimateKg)
    {
        var settings = new ClosedLoopSettings { Controller = ControllerKind.ComputedTorque, EstimatedPayloadKg = estimateKg };
        var plant = new OpenLoopSimulator(p.Clone(), GravityEnvironment.Earth(), new Payload(0.0), new Rk4Solver()) { StepSizeS = 0.0005 };
        ClosedLoopSimulator loop = ClosedLoopBuilder.Build(settings, p, 9.81, q0, plant, out string error);
        Assert.True(loop != null, error);
        loop!.Reset(ArmState.AtRest(q0[0], q0[1], q0[2], q0[3]));
        double potential = loop.Plant.CurrentSample().PotentialEnergyJ;
        List<SimulationSample> samples = loop.Step();
        return (samples[0].TauCommand, loop.Plant, potential);
    }
}
