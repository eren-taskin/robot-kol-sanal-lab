namespace RobotArm.Simulation.Tests.Ral.Integration;

using System.Text.Json;
using RobotArmLab.Core.Dynamics;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Motor;
using RobotArmLab.Core.Numerics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Solvers;
using static RobotArm.Simulation.Tests.Ral.RalLog;

// RAL-TST 2.1, RAL.IT.1–IT.6: ölçülen değerler. Belgenin sınıf filtreleri legacy/updated-interface'teki testleri koşar
// (adım 1); bu sınıflar her vakanın sayısını belgenin toleransıyla ölçer. Hepsi WinForms çekirdeği (RobotArmLab.Core)
// üzerindedir. Sınıf adları belgenin filtresindeki adı içerir (ör. "DynamicsTests"), böylece filtre bunları da bulur.

[Trait("Category", "RalIntegration")]
public class RalIt01KinematicsTests
{
    private static readonly ArmParameters P = ArmParameters.Default();

    [Fact(DisplayName = "RAL.IT.1 Forward and inverse kinematics")]
    public void RAL_IT_1_ForwardAndInverseKinematics()
    {
        var st = new RalSteps("RAL.IT.1");
        JsonElement root = Ral.Vectors();

        // Vaka 1: 16 poz (konum ve eğim, 1e-12) ve q = 0'da takım noktası (274,0; 0; 187,5) mm (çözümleme, 0,1 mm'ye yazılı).
        double worstPos = 0, worstPitch = 0;
        int poses = 0;
        foreach (JsonElement pose in root.GetProperty("poses").EnumerateArray())
        {
            double[] q = Ral.Vec(pose.GetProperty("q")), exp = Ral.Vec(pose.GetProperty("tool_position"));
            Point3 t = ForwardKinematics.ToolPosition(P, q);
            worstPos = Math.Max(worstPos, new[] { t.X - exp[0], t.Y - exp[1], t.Z - exp[2] }.Max(Math.Abs));
            worstPitch = Math.Max(worstPitch, Math.Abs(ForwardKinematics.ToolPitch(q) - pose.GetProperty("tool_pitch").GetDouble()));
            poses++;
        }
        Point3 home = ForwardKinematics.ToolPosition(P, new double[4]);
        double homeErr = Math.Sqrt(Math.Pow(home.X - 0.2740, 2) + home.Y * home.Y + Math.Pow(home.Z - 0.1875, 2));
        st.Check(2, poses == 16 && worstPos <= 1e-12 && worstPitch <= 1e-12 && homeErr <= 0.05e-3,
            $"{poses} poses: largest position error {E(worstPos)} m, pitch error {E(worstPitch)} rad (limit 1e-12); " +
            $"q = 0: tool at ({F(home.X * 1e3, "F4")}, {F(home.Y * 1e3, "F4")}, {F(home.Z * 1e3, "F4")}) mm, " +
            $"{F(homeErr * 1e3, "F4")} mm from (274.0, 0, 187.5) mm (stated to 0.1 mm)");

        // Vaka 2: üç ters kinematik hedefi, iki çözüm, 1e-9 bağıl.
        double worstIk = 0;
        int targets = 0;
        foreach (JsonElement c in root.GetProperty("inverse_kinematics").EnumerateArray())
        {
            double[] t = Ral.Vec(c.GetProperty("target_position"));
            double pitch = c.GetProperty("target_pitch").GetDouble();
            IkResult up = InverseKinematics.Solve(P, t[0], t[1], t[2], pitch, true, true);
            IkResult down = InverseKinematics.Solve(P, t[0], t[1], t[2], pitch, false, false);
            worstIk = Math.Max(worstIk, up.Success ? Ral.Rel(Ral.Vec(c.GetProperty("elbow_up")), up.Q) : double.PositiveInfinity);
            worstIk = Math.Max(worstIk, down.Success ? Ral.Rel(Ral.Vec(c.GetProperty("elbow_down")), down.Q) : double.PositiveInfinity);
            targets++;
        }
        st.Check(3, targets == 3 && worstIk <= 1e-9,
            $"{targets} targets, elbow up and down: largest relative error {E(worstIk)} (limit 1e-9)");

        // Vaka 3: 200 rastgele erişilebilir hedef, ters sonra ileri kinematik.
        var rng = new Random(1);
        int accepted = 0;
        double worstTrip = 0;
        while (accepted < 200)
        {
            double[] q = Ral.RandomQ(rng, P);
            Point3 target = ForwardKinematics.ToolPosition(P, q);
            if (target.X * Math.Cos(q[0]) + target.Y * Math.Sin(q[0]) <= 1e-3) continue; // tabanın arkası: çözülmeyen dal
            accepted++;
            foreach (bool elbowUp in new[] { true, false })
            {
                IkResult r = InverseKinematics.Solve(P, target.X, target.Y, target.Z, ForwardKinematics.ToolPitch(q), elbowUp, false);
                worstTrip = Math.Max(worstTrip, r.Success ? Ral.Dist(target, ForwardKinematics.ToolPosition(P, r.Q)) : double.PositiveInfinity);
            }
        }
        st.Check(4, worstTrip <= 1e-9, $"200 random reachable targets (seed 1), both elbows: largest |FK(IK(p)) - p| {E(worstTrip)} m (limit 1e-9 m)");

        // Vaka 4: erişilemeyen hedef: neden var, sayı olmayan değer yok.
        IkResult far = InverseKinematics.Solve(P, 1.0, 0.0, 0.0, 0.0, true, true);
        bool noNaN = far.Q == null || far.Q.All(double.IsFinite);
        st.Check(5, !far.Success && !string.IsNullOrEmpty(far.Reason) && noNaN,
            $"target (1.0, 0, 0) m: success {far.Success}, failure {far.Failure}, reason \"{far.Reason}\", " +
            $"angles {(far.Q == null ? "none" : V(far.Q))}");
        st.AssertAll();
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt02DynamicsTests
{
    [Fact(DisplayName = "RAL.IT.2 Inertia matrix and gravity")]
    public void RAL_IT_2_InertiaMatrixAndGravity()
    {
        var st = new RalSteps("RAL.IT.2");
        ArmParameters p0 = ArmParameters.Default();
        double worstM = 0, worstG = 0;
        int poses = 0, loaded = 0;
        foreach (JsonElement pose in Ral.Vectors().GetProperty("poses").EnumerateArray())
        {
            double mp = pose.GetProperty("payload_kg").GetDouble();
            var dyn = new ArmDynamics(new Payload(mp).ApplyTo(ArmParameters.Default()), 9.81);
            double[] q = Ral.Vec(pose.GetProperty("q"));
            worstM = Math.Max(worstM, Ral.Rel(Ral.Flat(Ral.Mat(pose.GetProperty("M"))), Ral.Flat(dyn.MassMatrix(q))));
            worstG = Math.Max(worstG, Ral.Rel(Ral.Vec(pose.GetProperty("gravity_earth")), dyn.GravityVector(q)));
            poses++;
            if (mp > 0) loaded++;
        }
        // Simetri ve pozitif tanımlılık: 200 rastgele poz.
        var rng = new Random(2);
        double asym = 0;
        int spd = 0;
        var d0 = new ArmDynamics(p0, 9.81);
        for (int n = 0; n < 200; n++)
        {
            double[,] m = d0.MassMatrix(Ral.RandomQ(rng, p0));
            for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) asym = Math.Max(asym, Math.Abs(m[i, j] - m[j, i]));
            try { double[,] l = Small4x4.Cholesky(m); if (Enumerable.Range(0, 4).All(i => l[i, i] > 0)) spd++; } catch (Exception) { }
        }
        // g = ∂V/∂q (merkezi fark, 1e-6), 100 poz, 0,2 kg yükle.
        var dp = new ArmDynamics(new Payload(0.2).ApplyTo(ArmParameters.Default()), 9.81);
        double worstGrad = 0;
        rng = new Random(3);
        for (int n = 0; n < 100; n++)
        {
            double[] q = Ral.RandomQ(rng, p0), g = dp.GravityVector(q);
            for (int k = 0; k < 4; k++)
            {
                double[] qp = (double[])q.Clone(), qm = (double[])q.Clone();
                qp[k] += 1e-6; qm[k] -= 1e-6;
                worstGrad = Math.Max(worstGrad, Math.Abs((dp.PotentialEnergy(qp) - dp.PotentialEnergy(qm)) / 2e-6 - g[k]));
            }
        }
        // ∂M/∂q merkezi farklarla, 50 poz.
        double worstDm = 0;
        rng = new Random(4);
        for (int n = 0; n < 50; n++)
        {
            double[] q = Ral.RandomQ(rng, p0);
            double[,,] dM = MassMatrixFormulas.Derivative(p0, q);
            for (int k = 0; k < 4; k++)
            {
                double[] qp = (double[])q.Clone(), qm = (double[])q.Clone();
                qp[k] += 1e-6; qm[k] -= 1e-6;
                double[,] mp = MassMatrixFormulas.Compute(p0, qp), mm = MassMatrixFormulas.Compute(p0, qm);
                for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 4; j++) worstDm = Math.Max(worstDm, Math.Abs((mp[i, j] - mm[i, j]) / 2e-6 - dM[k, i, j]));
            }
        }
        st.Check(2, worstM <= 1e-9 && worstG <= 1e-9 && asym == 0 && spd == 200 && worstGrad <= 1e-8 && worstDm <= 1e-10,
            $"{poses} reference poses ({loaded} with payload): M {E(worstM)}, g {E(worstG)} relative (limit 1e-9); " +
            $"200 poses: largest |Mij - Mji| {E(asym)}, Cholesky succeeds {spd}/200; " +
            $"g vs central differences of V: {E(worstGrad)} N m (limit 1e-8); dM/dq vs central differences: {E(worstDm)} (limit 1e-10)");
        st.AssertAll();
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt03DynamicsTests
{
    [Fact(DisplayName = "RAL.IT.3 Free motion against the reference (new, Table 4)")]
    public void RAL_IT_3_FreeMotion()
    {
        var st = new RalSteps("RAL.IT.3");
        JsonElement fm = Ral.Vectors().GetProperty("free_motion");
        double[] x0 = Ral.Vec(fm.GetProperty("x0"));
        ArmParameters p = ArmParameters.Default();
        p.ViscousFrictionNmsPerRad = 0.0;
        p.CoulombFrictionNm = 0.0;
        double g = fm.GetProperty("g").GetDouble();
        st.Check(2, g == 9.81 && p.ViscousFrictionNmsPerRad == 0 && p.CoulombFrictionNm == 0,
            $"no friction (fv = fc = 0), g = {F(g)} m/s^2 (Earth), x0 = {V(x0)} of test_vectors.json, RK4 with h = 1 ms, zero torque");

        var dyn = new ArmDynamics(p, g);
        double[] zero = new double[4];
        OdeFunction f = (t, x) =>
        {
            double[] a = dyn.Acceleration(x[..4], x[4..], zero);
            return [x[4], x[5], x[6], x[7], a[0], a[1], a[2], a[3]];
        };
        var rk4 = new Rk4Solver();
        double[] state = x0;
        var errors = new List<string>();
        double worst = 0;
        int k = 0;
        foreach (string at in new[] { "0.1", "0.2", "0.4" })
        {
            int n = (int)Math.Round(double.Parse(at, System.Globalization.CultureInfo.InvariantCulture) / 0.001);
            for (; k < n; k++) state = rk4.Step(f, k * 0.001, state, 0.001);
            double[] reference = Ral.Vec(fm.GetProperty("reference_states").GetProperty(at));
            double e = state.Zip(reference, (a, b) => Math.Abs(a - b)).Max();
            worst = Math.Max(worst, e);
            errors.Add($"t = {at} s: {E(e)}");
        }
        st.Check(3, worst <= 5e-5,
            $"largest component difference to the reference (RK4, 0.1 ms): {string.Join("; ", errors)} (limit 5e-5; RAL-TST: 7.5e-6 measured)");
        st.AssertAll();
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt04LabScenarioTests
{
    [Fact(DisplayName = "RAL.IT.4 Fall to the table: frictionless Moon/Earth ratio (new, Table 4)")]
    public void RAL_IT_4_FallToTheTable()
    {
        var st = new RalSteps("RAL.IT.4");
        LabSession earth = Fall(GravityEnvironment.Earth(), 0.0, friction: false);
        LabSession moon = Fall(GravityEnvironment.Moon(), 0.0, friction: false);
        st.Check(2, earth.Mode == InputMode.Torque && !earth.ClosedLoop && earth.Inputs.All(u => u.Amplitude == 0)
                && earth.InitialQRad.All(q => q == 0) && earth.Parameters.CoulombFrictionNm == 0 && earth.Parameters.ViscousFrictionNmsPerRad == 0,
            "open loop, torque input 0 on every joint, q(0) = 0, fv = fc = 0, RK4 0.5 ms (LabSession as the form drives it)");
        double ratio = moon.TimeS / earth.TimeS, expected = Math.Sqrt(9.81 / 1.62);
        double dev = ratio / expected - 1.0;
        st.Check(3, earth.StopReason == StopReason.Floor && moon.StopReason == StopReason.Floor && Math.Abs(ratio / 2.461 - 1.0) <= 0.01,
            $"Earth: {earth.StopReason} at {F(earth.TimeS, "F4")} s (\"{earth.StatusMessage}\"); Moon: {moon.StopReason} at {F(moon.TimeS, "F4")} s; " +
            $"ratio {F(ratio, "F4")} against 9.81/1.62 under the root = {F(expected, "F4")} ({Signed(100 * dev, "F2")} %, limit 1 %)");

        LabSession withFriction = Fall(GravityEnvironment.Earth(), 0.0, friction: true);
        LabSession loaded = Fall(GravityEnvironment.Earth(), 0.5, friction: true);
        st.Check(4, withFriction.StopReason == StopReason.Floor && withFriction.TimeS >= 0.16 && withFriction.TimeS <= 0.18 && loaded.TimeS > withFriction.TimeS,
            $"friction on, Earth: {withFriction.StopReason} at {F(withFriction.TimeS, "F4")} s (near 0.169 s; band 0.16-0.18 s of LabScenarioTests); " +
            $"0.5 kg payload: {loaded.StopReason} at {F(loaded.TimeS, "F4")} s, later (prototype 0.192 s)");
        st.AssertAll();
    }

    private static LabSession Fall(GravityEnvironment env, double payloadKg, bool friction)
    {
        var s = new LabSession { Environment = env };
        s.Payload.MassKg = payloadKg;
        if (!friction)
        {
            s.Parameters.ViscousFrictionNmsPerRad = 0.0;
            s.Parameters.CoulombFrictionNm = 0.0;
        }
        Assert.Empty(s.Reset());
        Ral.RunToEnd(s);
        return s;
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt05OpenLoopTests
{
    [Fact(DisplayName = "RAL.IT.5 Rest in orbit")]
    public void RAL_IT_5_RestInOrbit()
    {
        var st = new RalSteps("RAL.IT.5");
        double[] q0 = [0.2, -0.4, 0.3, 0.5];
        var s = new LabSession { Environment = GravityEnvironment.Orbit(), DurationS = 10.0, InitialQRad = (double[])q0.Clone() };
        Assert.Empty(s.Reset());
        Ral.RunToEnd(s);
        int moved = s.History.Count(x => !x.Q.SequenceEqual(q0) || x.Qd.Any(v => v != 0.0));
        st.Check(2, s.IsFinished && !s.IsStopped && moved == 0,
            $"orbit, zero input, rest at {V(q0)} rad, 10 s: run ended at {F(s.TimeS, "F3")} s (\"{s.StatusMessage}\"); " +
            $"{s.History.Count} logged samples, {moved} differ from the initial state (exact comparison)");
        st.AssertAll();
    }
}

[Trait("Category", "RalIntegration")]
public class RalIt06MotorTests
{
    [Fact(DisplayName = "RAL.IT.6 Torque limit and motor")]
    public void RAL_IT_6_TorqueLimitAndMotor()
    {
        var st = new RalSteps("RAL.IT.6");
        var s = new LabSession { Environment = GravityEnvironment.Orbit(), DurationS = 0.5 };
        s.Inputs[0].Amplitude = 10.0;
        s.InitialQRad[0] = -170.0 * Math.PI / 180.0; // tabanın dönmesine yer
        Assert.Empty(s.Reset());
        Ral.RunToEnd(s);
        var applied = s.History.Skip(1).Select(x => x.Tau[0]).ToList();
        st.Check(2, applied.All(t => t == 4.1),
            $"request 10 N m on joint 1 (orbit, 0.5 s): applied torque logged {F(applied.Min(), "F6")} to {F(applied.Max(), "F6")} N m " +
            $"in {applied.Count} samples (expected 4.1 N m)");

        DcMotor m = DcMotor.Xm430W350(353.5);
        double stall = m.Torque(12.0, 0.0, 100.0), noLoadRpm = m.NoLoadSpeedRadPerS(12.0) * 60.0 / (2 * Math.PI);
        double at30 = m.Torque(30.0, 1.0, 4.1), at12 = m.Torque(12.0, 1.0, 4.1);
        double backDriven = Math.Max(Math.Abs(m.Torque(12.0, -3.0, 4.1)), Math.Abs(m.Torque(-12.0, 3.0, 4.1)));
        st.Check(3, Math.Abs(stall / 4.1 - 1) <= 0.02 && Math.Abs(noLoadRpm / 46.0 - 1) <= 0.05 && at30 == at12 && backDriven <= 4.1,
            $"12 V: stall torque {F(stall, "F4")} N m ({Signed(100 * (stall / 4.1 - 1), "F2")} % of 4.1, limit 2 %), " +
            $"no-load speed {F(noLoadRpm, "F2")} rpm ({Signed(100 * (noLoadRpm / 46 - 1), "F2")} % of 46, limit 5 %); " +
            $"30 V gives {F(at30, "F6")} N m = 12 V {F(at12, "F6")} N m (at 1 rad/s); back-driven at 3 rad/s: {F(backDriven, "F4")} N m (at most 4.1)");
        st.AssertAll();
    }
}

// Ortak yardımcılar.
internal static class Ral
{
    public static JsonElement Vectors() =>
        JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Integration", "test_vectors.json"))).RootElement;

    public static double[] Vec(JsonElement e) => e.EnumerateArray().Select(x => x.GetDouble()).ToArray();

    public static double[,] Mat(JsonElement e)
    {
        double[][] rows = e.EnumerateArray().Select(Vec).ToArray();
        var m = new double[rows.Length, rows[0].Length];
        for (int i = 0; i < rows.Length; i++) for (int j = 0; j < rows[i].Length; j++) m[i, j] = rows[i][j];
        return m;
    }

    public static double[] Flat(double[,] m) => m.Cast<double>().ToArray();

    // max |a − b| / max |a| (a: referans), Check.RelativeClose'un ölçüsü.
    public static double Rel(double[] expected, double[] actual)
    {
        double scale = Math.Max(expected.Max(Math.Abs), 1e-300);
        return expected.Zip(actual, (a, b) => Math.Abs(a - b)).Max() / scale;
    }

    public static double Dist(Point3 a, Point3 b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));

    public static double[] RandomQ(Random rng, ArmParameters p) =>
        Enumerable.Range(0, 4).Select(i => p.LowerLimitRad[i] + rng.NextDouble() * (p.UpperLimitRad[i] - p.LowerLimitRad[i])).ToArray();

    // Formun zamanlayıcısı gibi koşuyu sonuna dek ilerletir (10 ms'lik dilimler).
    public static LabSession RunToEnd(LabSession s, double tickS = 0.01)
    {
        int guard = 0;
        while (s.CanContinue && guard++ < 2_000_000) s.Advance(tickS);
        return s;
    }

    // İki parametre nesnesinin farklı olan özellikleri ("" = hepsi aynı): ad ve iki değer.
    public static string Differences(ArmParameters a, ArmParameters b)
    {
        var diffs = new List<string>();
        foreach (var p in typeof(ArmParameters).GetProperties().Where(p => p.CanRead && p.GetIndexParameters().Length == 0))
        {
            object? x = p.GetValue(a), y = p.GetValue(b);
            bool same = x is double[] xa && y is double[] ya ? xa.SequenceEqual(ya) : Equals(x, y);
            if (!same)
                diffs.Add($"{p.Name} {(x is double[] u ? V(u, "G4") : x)} vs {(y is double[] w ? V(w, "G4") : y)}");
        }
        return string.Join(", ", diffs);
    }

    public static double MaxJointError(IEnumerable<SimulationSample> history) =>
        history.Where(x => x.QRef != null).Max(x => Enumerable.Range(0, 4).Max(i => Math.Abs(x.QRef[i] - x.Q[i])));
}
