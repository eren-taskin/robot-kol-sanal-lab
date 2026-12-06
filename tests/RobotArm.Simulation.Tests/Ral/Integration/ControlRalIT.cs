namespace RobotArm.Simulation.Tests.Ral.Integration;

using RobotArmLab.Core.Controllers;
using RobotArmLab.Core.Dynamics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Solvers;
using RobotArmLab.Core.Tasks;
using static RobotArm.Simulation.Tests.Ral.RalLog;

// RAL-TST 2.1, RAL.IT.7–IT.12 (Tablo 4'teki eksikler dahil), WinForms çekirdeği üzerinde.

[Trait("Category", "RalIntegration")]
public class RalIt07SolverTests
{
    [Fact(DisplayName = "RAL.IT.7 Order of the solvers on the reference fall (extended, Table 4)")]
    public void RAL_IT_7_OrderOfTheSolvers()
    {
        var st = new RalSteps("RAL.IT.7");
        // Referans düşüş (RAL.F.16): sürtünme yok, giriş yok, Dünya, q(0) = 0, 0,1 s; referans RK4 1 µs.
        double[] reference = Fall(new Rk4Solver(), 1e-6);
        st.Check(2, true, $"reference fall: fv = fc = 0, zero torque, Earth, q(0) = 0, state at 0.1 s; reference RK4 with h = 1 us: " +
            $"q = {V(reference[..4], "F6")} rad (product's OpenLoopSimulator)");
        var lines = new List<string>();
        bool ok = true;
        foreach ((string name, Func<IOdeSolver> make, double expected) in new (string, Func<IOdeSolver>, double)[]
                 { ("Euler", () => new EulerSolver(), 2.0), ("Heun", () => new HeunSolver(), 4.0), ("RK4", () => new Rk4Solver(), 16.0) })
        {
            double e1 = Err(Fall(make(), 1e-3), reference), e2 = Err(Fall(make(), 0.5e-3), reference);
            double ratio = e1 / e2;
            bool good = Math.Abs(ratio / expected - 1.0) <= 0.10;
            ok &= good;
            lines.Add($"{name}: error {E(e1)} at 1 ms, {E(e2)} at 0.5 ms, ratio {F(ratio, "F3")} (expected {F(expected)} within 10 %{(good ? "" : ", outside")})");
        }
        st.Check(3, ok, string.Join("; ", lines) + " (prototype 2.00, 3.96, 15.95)");

        // Dormand–Prince: bozunma ve salınıcı, rtol = 1e-4, 1e-6, 1e-8 (atol = 1e-3 rtol, SolverTests ile aynı kurulum).
        var dp = new List<string>();
        bool dpOk = true;
        int prevSteps = 0;
        foreach (double rtol in new[] { 1e-4, 1e-6, 1e-8 })
        {
            var s = new DormandPrinceSolver { RelativeTolerance = rtol, AbsoluteTolerance = rtol * 1e-3 };
            double[] x = s.Step((t, y) => [-y[0]], 0.0, [1.0], 2.0);
            double decayRel = Math.Abs(x[0] - Math.Exp(-2.0)) / Math.Exp(-2.0);
            int steps = s.AcceptedStepCount;
            var o = new DormandPrinceSolver { RelativeTolerance = rtol, AbsoluteTolerance = rtol * 1e-3 };
            double[] y = [1.0, 0.0];
            for (int k = 0; k < 20; k++) y = o.Step((t, z) => [z[1], -z[0]], 0.1 * k, y, 0.1);
            double osc = Math.Max(Math.Abs(y[0] - Math.Cos(2.0)), Math.Abs(y[1] + Math.Sin(2.0)));
            bool good = decayRel <= rtol && osc <= rtol && steps > prevSteps;
            dpOk &= good;
            dp.Add($"rtol {E(rtol)}: decay relative error {E(decayRel)}, oscillator error {E(osc)} (amplitude 1), {steps} accepted steps on the decay");
            prevSteps = steps;
        }
        st.Check(4, dpOk, string.Join("; ", dp) + "; judged: each error at most rtol and more steps for a tighter tolerance");
        st.AssertAll();
    }

    private static double[] Fall(IOdeSolver solver, double h)
    {
        ArmParameters p = ArmParameters.Default();
        p.ViscousFrictionNmsPerRad = 0.0;
        p.CoulombFrictionNm = 0.0;
        var sim = new OpenLoopSimulator(p, GravityEnvironment.Earth(), new Payload(0.0), solver) { StepSizeS = h };
        sim.FrameTimeS = h;
        sim.Reset(ArmState.AtRest(0, 0, 0, 0));
        int n = (int)Math.Round(0.1 / h);
        for (int k = 0; k < n && !sim.IsStopped; k++) sim.Step();
        Assert.False(sim.IsStopped, sim.StopMessage);
        return [.. sim.State.Q, .. sim.State.Qd];
    }

    private static double Err(double[] x, double[] reference) => x.Zip(reference, (a, b) => Math.Abs(a - b)).Max();
}

[Trait("Category", "RalIntegration")]
public class RalIt08EnergyTests
{
    [Fact(DisplayName = "RAL.IT.8 Energy on the energy reference run (extended, Table 4)")]
    public void RAL_IT_8_EnergyConservation()
    {
        var st = new RalSteps("RAL.IT.8");
        (double rk4, LabSession a) = Drift(SolverKind.Rk4);
        st.Check(2, rk4 <= 1e-9,
            $"energy reference run (Earth, q(0) = (0, -60, 30, 30) deg, fv = fc = 0, zero input, RK4 0.5 ms): E0 = {F(a.History[0].TotalEnergyJ, "F6")} J, " +
            $"largest |E - E0| {E(rk4)} J over {a.History.Count} samples until the stop at {F(a.TimeS, "F4")} s (\"{a.StatusMessage}\") (limit 1e-9 J; prototype 7e-13)");
        (double euler, LabSession b) = Drift(SolverKind.Euler);
        st.Check(3, euler > 1e-3,
            $"forward Euler, same step: largest |E - E0| {E(euler)} J until {F(b.TimeS, "F4")} s (must exceed 1e-3 J)");
        st.AssertAll();
    }

    private static (double, LabSession) Drift(SolverKind kind)
    {
        var s = new LabSession { Solver = kind, StepSizeS = 0.0005 };
        s.Parameters.ViscousFrictionNmsPerRad = 0.0;
        s.Parameters.CoulombFrictionNm = 0.0;
        s.InitialQRad = [0.0, -Math.PI / 3, Math.PI / 6, Math.PI / 6];
        Assert.Empty(s.Reset());
        Ral.RunToEnd(s);
        double e0 = s.History[0].TotalEnergyJ;
        return (s.History.Max(x => Math.Abs(x.TotalEnergyJ - e0)), s);
    }
}

// Çağrılarını sayan test dublörü: kolu yerçekimi telafisiyle tutar ve her örnekte değişen küçük bir tork ekler,
// böylece "örnek içinde sabit" denetimi anlamlıdır.
internal sealed class CountingController(ArmDynamics model) : IController
{
    public List<double> Calls { get; } = [];

    public void Reset() => Calls.Clear();

    public double[] Compute(double t, double[] q, double[] qd, double[] qRef, double[] qdRef, double[] qddRef)
    {
        Calls.Add(t);
        double[] g = model.GravityVector(q);
        double wobble = 0.05 * Math.Sin(2 * Math.PI * 7.0 * t);
        return [g[0] + wobble, g[1] + wobble, g[2] + wobble, g[3] + wobble];
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt09ClosedLoopTests
{
    [Fact(DisplayName = "RAL.IT.9 Sampling and hold: counting test double and sample-time edges (extended, Table 4)")]
    public void RAL_IT_9_SamplingAndHold()
    {
        var st = new RalSteps("RAL.IT.9");
        var counter = new CountingController(new ArmDynamics(ArmParameters.Default(), 9.81));
        var plant = new OpenLoopSimulator(ArmParameters.Default(), GravityEnvironment.Earth(), new Payload(0.0), new Rk4Solver()) { StepSizeS = 0.0005 };
        double[] q0 = [0.0, -0.6, 0.3, 0.6];
        var loop = new ClosedLoopSimulator(plant, counter, new QuinticTask(q0, q0, 0.0, 2.0), new JointSensor(), ActuatorKind.IdealTorque, 0.002);
        loop.Reset(ArmState.AtRest(q0[0], q0[1], q0[2], q0[3]));
        st.Check(2, plant.StepSizeS == 0.0005 && loop.SamplePeriodS == 0.002,
            "h = 0.5 ms, Ts = 2 ms, run of 1 s driven like LabSession.Advance (a sample starts while t < 1 s - Ts/2); " +
            "test-double controller that records the time of each call");
        int notHeld = 0, samples = 0;
        while (plant.TimeS < 1.0 - 0.001 && !plant.IsStopped)
        {
            List<SimulationSample> batch = loop.Step();
            samples += batch.Count;
            notHeld += batch.Count(x => !x.Tau.SequenceEqual(batch[0].Tau));
        }
        double offGrid = counter.Calls.Select((t, k) => Math.Abs(t - 0.002 * k)).Max();
        st.Check(3, counter.Calls.Count == 501 && offGrid <= 1e-12 && notHeld == 0,
            $"controller called {counter.Calls.Count} times, at {F(counter.Calls[0] * 1e3)}, {F(counter.Calls[1] * 1e3)}, ..., " +
            $"{F(counter.Calls[^1] * 1e3, "F1")} ms (largest deviation from k*2 ms {E(offGrid)} s); run ended at {F(plant.TimeS, "F4")} s; " +
            $"{samples} plant samples, {notHeld} with a torque different from the first of its sample (expected exactly 501 calls)");

        var msgs = new List<string>();
        string Ts(double ts, double h = 0.0005, ActuatorKind act = ActuatorKind.IdealTorque)
        {
            var s = new LabSession { ClosedLoop = true, StepSizeS = h };
            s.Closed.SamplePeriodS = ts;
            s.Closed.Actuator = act;
            List<string> e = s.Validate();
            return e.Count == 0 ? "accepted" : "rejected: \"" + string.Join(" ", e) + "\"";
        }
        string r21 = Ts(0.0021), r0 = Ts(0.0), r51 = Ts(0.051), r05 = Ts(0.0005), r50 = Ts(0.05);
        bool namesBoth = r21.Contains("2,1 ms") && r21.Contains("0,5 ms");
        st.Check(4, r21.StartsWith("rejected") && namesBoth && r0.StartsWith("rejected") && r51.StartsWith("rejected")
                && r05 == "accepted" && r50 == "accepted",
            $"h = 0.5 ms; Ts = 2.1 ms {r21}; Ts = 0 {r0}; Ts = 51 ms {r51}; Ts = 0.5 ms {r05}; Ts = 50 ms {r50}");
        string m05 = Ts(0.002, 0.0005, ActuatorKind.Motor), m02 = Ts(0.002, 0.0002, ActuatorKind.Motor);
        st.Check(5, m05.StartsWith("rejected") && m02 == "accepted",
            $"closed loop with the motor model, Ts = 2 ms: h = 0.5 ms {m05}; h = 0.2 ms {m02}");
        st.AssertAll();
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt10PidTests
{
    // RAL-TST Tablo 3: e, ė ve beklenen çıktı (eklem 2).
    private static readonly double[][] Table =
    [
        [0.0, 0.0, 0.0000], [0.1, 0.0, 0.6040], [0.2, 5.0, 4.1000], [0.2, 0.0, 1.2120],
        [1.0, 0.0, 4.1000], [1.0, 0.0, 4.1000], [-0.5, 0.0, -3.0080], [0.0, -10.0, -4.1000],
    ];

    [Fact(DisplayName = "RAL.IT.10 PID algorithm against Table 3 (new, Table 4)")]
    public void RAL_IT_10_PidAlgorithm()
    {
        var st = new RalSteps("RAL.IT.10");
        PidGains gains = PidGains.Default();
        var pid = new PidController(gains, 4.1);
        pid.Reset();
        st.Check(2, gains.Kp[1] == 6.0 && gains.Ki[1] == 20.0 && gains.Kd[1] == 0.6,
            $"reference PID, joint 2: Kp = {F(gains.Kp[1])} N m/rad, Ki = {F(gains.Ki[1])} N m/(rad s), Kd = {F(gains.Kd[1])} N m s/rad; " +
            "Ts = 2 ms (t = 0, 2, ..., 14 ms), limit 4.1 N m; inputs e and de/dt of Table 3 on joint 2, 0 on the others");
        var got = new List<double>();
        double worst = 0;
        for (int k = 0; k < Table.Length; k++)
        {
            double[] tau = pid.Compute(0.002 * k, new double[4], new double[4], [0, Table[k][0], 0, 0], [0, Table[k][1], 0, 0], new double[4]);
            got.Add(tau[1]);
            worst = Math.Max(worst, Math.Abs(tau[1] - Table[k][2]));
        }
        st.Check(3, worst <= 1e-9, $"outputs {V(got, "F4")} N m; largest deviation from Table 3 {E(worst)} N m (limit 1e-9)");
        // Doyumdaki örnekte integral tutulsaydı/tutulmasaydı: örnek 3'te (2'den sonra) ve örnek 6'da (4 ve 5'ten sonra) çıktı.
        double kept3 = 6 * 0.2 + 20 * (0.0002 + 0.0004 + 0.0004), kept6 = 6 * -0.5 + 20 * (0.0006 + 0.002 + 0.002 - 0.001);
        st.Check(4, Math.Abs(got[3] - 1.2120) <= 1e-9 && Math.Abs(got[6] + 3.0080) <= 1e-9,
            $"after the saturated sample 2 the output of sample 3 is {F(got[3], "F4")} N m (with the integral updated it would be {F(kept3, "F4")}); " +
            $"after saturated samples 4 and 5 sample 6 gives {F(got[6], "F4")} (updated: {F(kept6, "F4")}): the integral is held while the output is at the limit");
        st.AssertAll();
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt11ClosedLoopPartsTests
{
    private static readonly double[] Qa = [0.0, -0.6, 0.3, 0.6], Qb = [0.5, -0.2, 0.2, 0.8];

    [Fact(DisplayName = "RAL.IT.11 Model-based controllers")]
    public void RAL_IT_11_ModelBasedControllers()
    {
        var st = new RalSteps("RAL.IT.11");
        var d = new ArmDynamics(new Payload(0.2).ApplyTo(ArmParameters.Default()), 9.81);
        var rng = new Random(11);
        double worstId = 0;
        for (int n = 0; n < 20; n++)
        {
            double[] q = Ral.RandomQ(rng, ArmParameters.Default());
            double[] qd = Enumerable.Range(0, 4).Select(_ => 4 * rng.NextDouble() - 2).ToArray();
            double[] tau = Enumerable.Range(0, 4).Select(_ => 2 * rng.NextDouble() - 1).ToArray();
            worstId = Math.Max(worstId, Ral.Rel(tau, d.InverseDynamics(q, qd, d.Acceleration(q, qd, tau))));
        }
        st.Check(2, worstId <= 1e-9, $"20 random states (0.2 kg payload, friction on): largest relative |ID(q, qd, FD(q, qd, tau)) - tau| {E(worstId)} (limit 1e-9)");

        var lines = new List<string>();
        bool ok = true;
        foreach ((ControllerKind kind, double limit) in new[] { (ControllerKind.ComputedTorque, 2e-5), (ControllerKind.SuperTwisting, 2e-4), (ControllerKind.FeedForwardSuperTwisting, 2e-4) })
        {
            LabSession s = ReferenceMove(kind);
            double err = Ral.MaxJointError(s.History);
            bool good = !s.IsStopped && err < limit;
            ok &= good;
            lines.Add($"{LiveReadout.ShortControllerNames[(int)kind]} {E(err)} rad (below {E(limit)}){(s.IsStopped ? " STOPPED " + s.StatusMessage : "")}");
        }
        st.Check(3, ok, "reference move qa -> qb, 2 s quintic, 3 s, controller-side model = arm: largest joint error " + string.Join("; ", lines));

        // Kontrolcü tarafı model = ArmDynamics(Payload(m̂).ApplyTo(ModelParameters(ayarlar, kol))): parametreler kolun kopyası,
        // fark yalnız yükte. Davranışla da: CT'nin q0'da durağan koldaki ilk komutu g(q0)'dır; m̂ = 0,3 ile 0,3 kg'lı kolun g'si.
        var settings = new ClosedLoopSettings { EstimatedPayloadKg = 0.3 };
        ArmParameters arm = ArmParameters.Default();
        string diffBare = Ral.Differences(ClosedLoopBuilder.ModelParameters(settings, arm), arm);
        double[] cmd03 = FirstCommand(0.3), cmd0 = FirstCommand(0.0);
        double[] g03 = new ArmDynamics(new Payload(0.3).ApplyTo(ArmParameters.Default()), 9.81).GravityVector(Qa);
        double[] g0 = new ArmDynamics(ArmParameters.Default(), 9.81).GravityVector(Qa);
        double d03 = cmd03.Zip(g03, (x, y) => Math.Abs(x - y)).Max(), d0 = cmd0.Zip(g0, (x, y) => Math.Abs(x - y)).Max();
        st.Check(4, diffBare == "" && d03 <= 1e-12 && d0 <= 1e-12,
            $"controller-side parameters (ClosedLoopBuilder.ModelParameters) vs the arm: {(diffBare == "" ? "no difference" : diffBare)}; " +
            $"CT at rest at qa, arm payload 0: first command with controller-side payload 0.3 kg {V(cmd03, "F5")} N m = g(qa) of the arm with 0.3 kg " +
            $"(difference {E(d03)}); with 0 kg {V(cmd0, "F5")} = g of the bare arm (difference {E(d0)}); plant payload stays 0");

        // PD+G, ileri besleme kapalı: omuz g2(q)/Kp2 kadar sarkar (%5). Sonra açılır: bir sonraki örnekte komut ĝ kadar değişir.
        double[] pose = [0.0, -0.4, 0.3, 0.6];
        var pd = new LabSession { ClosedLoop = true, InitialQRad = (double[])pose.Clone(), DurationS = 8.0 };
        pd.Closed.Controller = ControllerKind.PdGravity;
        pd.Closed.Task = TaskKind.JointStep;
        pd.Closed.TargetQRad = (double[])pose.Clone();
        pd.Closed.GravityFeedForward = false;
        Assert.Empty(pd.Reset());
        while (pd.TimeS < 6.0 - 1e-9) pd.Advance(0.01);
        SimulationSample last = pd.History[^1];
        double e2 = last.QRef[1] - last.Q[1], kp2 = pd.Closed.PdGravity.Kp[1];
        double g2 = new ArmDynamics(pd.Parameters, 9.81).GravityVector(last.Q)[1];
        double sag = g2 / kp2, dev = e2 / sag - 1.0;
        int before = pd.History.Count;
        double tSwitch = pd.TimeS;
        pd.GravityFeedForward = true;
        pd.Advance(0.002);
        SimulationSample next = pd.History[before];
        double[] gNow = new ArmDynamics(pd.Parameters, 9.81).GravityVector(pd.History[before - 1].Q);
        double jump = next.TauCommand[1] - last.TauCommand[1];
        st.Check(5, Math.Abs(dev) <= 0.05 && Math.Abs(jump - gNow[1]) <= 1e-3 * Math.Abs(gNow[1]) + 1e-6 && pd.UsesGravityToggle,
            $"PD+G with the feed-forward off, holding (0, -0.4, 0.3, 0.6) rad: shoulder error at 6 s {F(e2, "F5")} rad, g2(q)/Kp2 = {F(g2, "F4")}/{F(kp2)} = " +
            $"{F(sag, "F5")} rad ({Signed(100 * dev, "F2")} %, limit 5 %); switched on at {F(tSwitch, "F3")} s without a reset: the shoulder command of the next sample " +
            $"(t = {F(next.TimeS, "F4")} s) changes by {F(jump, "F5")} N m against g2 = {F(gNow[1], "F5")} N m");
        st.AssertAll();
    }

    private static double[] FirstCommand(double estimateKg)
    {
        var settings = new ClosedLoopSettings { Controller = ControllerKind.ComputedTorque, EstimatedPayloadKg = estimateKg, TargetQRad = (double[])Qb.Clone() };
        var plant = new OpenLoopSimulator(ArmParameters.Default(), GravityEnvironment.Earth(), new Payload(0.0), new Rk4Solver()) { StepSizeS = 0.0005 };
        ClosedLoopSimulator loop = ClosedLoopBuilder.Build(settings, ArmParameters.Default(), 9.81, Qa, plant, out string error);
        Assert.True(loop != null, error);
        loop.Reset(ArmState.AtRest(Qa[0], Qa[1], Qa[2], Qa[3]));
        List<SimulationSample> samples = loop.Step();
        Assert.Equal(0.0, loop.Plant.Payload.MassKg);
        return samples[0].TauCommand;
    }

    private static LabSession ReferenceMove(ControllerKind kind)
    {
        var s = new LabSession { ClosedLoop = true, InitialQRad = (double[])Qa.Clone(), DurationS = 3.0 };
        s.Closed.Controller = kind;
        s.Closed.Task = TaskKind.JointQuintic;
        s.Closed.TargetQRad = (double[])Qb.Clone();
        s.Closed.MotionDurationS = 2.0;
        Assert.Empty(s.Reset());
        return Ral.RunToEnd(s);
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt12ClosedLoopPartsTests
{
    [Fact(DisplayName = "RAL.IT.12 Sensor model: statistics of 10 000 readings (extended, Table 4)")]
    public void RAL_IT_12_SensorModel()
    {
        var st = new RalSteps("RAL.IT.12");
        double q = 0.3, delta = 2 * Math.PI / 4096;
        double[] a = Readings(1), b = Readings(1), c = Readings(2);
        st.Check(2, a.Length == 10000, $"true angle {F(q)} rad on every joint, encoder 4096 counts per turn, noise 1 mrad, seed 1, {a.Length} samples at 2 ms");
        int offGrid = a.Count(x => Math.Abs(x / delta - Math.Round(x / delta)) > 1e-9);
        double mean = a.Average(), sd = Math.Sqrt(a.Sum(x => (x - mean) * (x - mean)) / (a.Length - 1));
        double expectedSd = Math.Sqrt(1e-6 + delta * delta / 12);
        st.Check(3, offGrid == 0 && Math.Abs(mean - q) <= 0.05e-3 && Math.Abs(sd / expectedSd - 1) <= 0.03,
            $"readings off the {F(delta * 1e3, "F4")} mrad grid: {offGrid}; mean {F(mean, "F6")} rad ({Signed((mean - q) * 1e3, "F4")} mrad from 0.3, limit 0.05 mrad); " +
            $"standard deviation {F(sd * 1e3, "F4")} mrad against {F(expectedSd * 1e3, "F4")} ({Signed(100 * (sd / expectedSd - 1), "F2")} %, limit 3 %)");
        st.Check(4, a.SequenceEqual(b) && !a.SequenceEqual(c),
            $"seed 1 twice: {(a.SequenceEqual(b) ? "identical" : "different")} sequences; seed 2: {a.Zip(c).Count(p => p.First != p.Second)} of 10000 readings differ");
        var ideal = new JointSensor();
        double[] qm = new double[4], qdm = new double[4], qt = [0.3, -0.2, 0.1, 0.05], qdt = [0.5, -1.0, 2.0, 0.1];
        ideal.Measure(0.0, qt, qdt, qm, qdm);
        ideal.Measure(0.002, qt, qdt, qm, qdm);
        st.Check(5, ideal.Kind == SensorKind.Perfect && qm.SequenceEqual(qt) && qdm.SequenceEqual(qdt),
            $"ideal sensor: angles {V(qm)} = true {V(qt)}, rates {V(qdm)} = true {V(qdt)}");
        st.AssertAll();
    }

    private static double[] Readings(int seed)
    {
        var s = new JointSensor { Kind = SensorKind.Encoder, CountsPerRevolution = 4096, NoiseStdDevRad = 0.001, Seed = seed };
        s.Reset();
        double[] qm = new double[4], qdm = new double[4];
        var r = new double[10000];
        for (int k = 0; k < r.Length; k++)
        {
            s.Measure(0.002 * k, [0.3, 0.3, 0.3, 0.3], new double[4], qm, qdm);
            r[k] = qm[1];
        }
        return r;
    }
}
