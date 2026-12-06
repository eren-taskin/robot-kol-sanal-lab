using System.Text.Json;
using RobotArm.Simulation.Dynamics;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Numerics;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Integration;

// OMX-TST Tablo "Integration tests", OMX.IT.1–4: kinematik ve dinamik model (OMX.F.1, F.2, F.7).
[Trait("Category", "Integration")]
public class ModelIT
{
    private static readonly ArmParameters P = ArmParameters.Default();

    [Fact(DisplayName = "OMX.IT.1 Forward kinematics")]
    public void OMX_IT_1_ForwardKinematics()
    {
        Point3 zero = ForwardKinematics.ToolPosition(P, new double[4]);
        double r = P.A2xM + P.L3M + P.L4M, z = P.D1M + P.A2zM; // analiz: 0,274 m ve 0,1875 m
        double errZero = Math.Max(Math.Abs(zero.X - r), Math.Max(Math.Abs(zero.Y), Math.Abs(zero.Z - z)));
        double worst = 0.0;
        int poses = 0;
        foreach (JsonElement pose in Omx.Json("test_vectors.json").GetProperty("poses").EnumerateArray())
        {
            Point3 tool = ForwardKinematics.ToolPosition(P, Omx.Vector(pose.GetProperty("q")));
            double[] expected = Omx.Vector(pose.GetProperty("tool_position"));
            worst = Math.Max(worst, new[] { tool.X - expected[0], tool.Y - expected[1], tool.Z - expected[2] }.Max(Math.Abs));
            poses++;
        }
        Write("OMX.IT.1",
            $"q = 0: tool at ({F(zero.X * 1000, "F4")}, {F(zero.Y * 1000, "F4")}, {F(zero.Z * 1000, "F4")}) mm; " +
            $"error vs analysis {E(errZero)} m (limit 1e-9 m)",
            $"{poses} poses of test_vectors.json: largest error vs prototype {E(worst)} m (limit 1e-12 m)");
        Assert.True(errZero <= 1e-9, $"q = 0 error {errZero:E3} m");
        Assert.True(worst <= 1e-12, $"test vector error {worst:E3} m");
    }

    [Fact(DisplayName = "OMX.IT.2 Inverse kinematics")]
    public void OMX_IT_2_InverseKinematics()
    {
        var rng = new Random(445);
        int accepted = 0, tried = 0;
        double worst = 0.0;
        while (accepted < 200)
        {
            tried++;
            double[] q = new double[4];
            for (int i = 0; i < 4; i++) q[i] = P.LowerLimitRad[i] + rng.NextDouble() * (P.UpperLimitRad[i] - P.LowerLimitRad[i]);
            Point3 target = ForwardKinematics.ToolPosition(P, q);
            if (target.X * Math.Cos(q[0]) + target.Y * Math.Sin(q[0]) <= 1e-3) continue; // tabanın arkası: SPEC §4.3 dışı
            accepted++;
            double pitch = ForwardKinematics.ToolPitch(q);
            foreach (bool elbowUp in new[] { true, false })
            {
                IkResult ik = InverseKinematics.Solve(P, target.X, target.Y, target.Z, pitch, elbowUp, false);
                Assert.True(ik.Success, ik.Reason);
                Point3 back = ForwardKinematics.ToolPosition(P, ik.Q);
                worst = Math.Max(worst, Math.Sqrt(Sq(back.X - target.X) + Sq(back.Y - target.Y) + Sq(back.Z - target.Z)));
            }
        }
        double reach = P.L2M + P.L3M + P.L4M;
        IkResult far = InverseKinematics.Solve(P, 0.5, 0.0, P.D1M, 0.0, true, true);
        Write("OMX.IT.2",
            $"200 reachable targets (seed 445, {tried - accepted} behind-the-base draws skipped), both elbows: " +
            $"largest FK(IK(target)) error {E(worst)} m (limit 1e-9 m)",
            $"target 0.5 m from the shoulder (reach {F(reach, "F4")} m): success = {far.Success}, failure = {far.Failure}, " +
            $"message \"{far.Reason}\"");
        Assert.True(worst <= 1e-9, $"round trip {worst:E3} m");
        Assert.False(far.Success);
        Assert.Equal(IkFailure.Unreachable, far.Failure);
        Assert.False(string.IsNullOrWhiteSpace(far.Reason));
    }

    [Fact(DisplayName = "OMX.IT.3 Dynamic model against the prototype")]
    public void OMX_IT_3_DynamicsAgainstPrototype()
    {
        double worstM = 0.0, worstCg = 0.0, worstQdd = 0.0;
        int cases = 0;
        ArmParameters noFriction = P.Clone();
        noFriction.ViscousFrictionNmsPerRad = 0.0; // prototip sürtünmesizdir
        noFriction.CoulombFrictionNm = 0.0;
        foreach (JsonElement c in Omx.Json("it3_reference.json").GetProperty("cases").EnumerateArray())
        {
            double payload = c.GetProperty("payload_kg").GetDouble();
            var dyn = new ArmDynamics(new Payload(payload).ApplyTo(noFriction), c.GetProperty("g").GetDouble());
            double[] q = Omx.Vector(c.GetProperty("q")), qd = Omx.Vector(c.GetProperty("qd"));
            double[] cg = Add(dyn.CoriolisVector(q, qd), dyn.GravityVector(q));
            worstM = Math.Max(worstM, Omx.RelativeError(Omx.Flat(Omx.Matrix(c.GetProperty("M"))), Omx.Flat(dyn.MassMatrix(q))));
            worstCg = Math.Max(worstCg, Omx.RelativeError(Omx.Vector(c.GetProperty("c_plus_g")), cg));
            worstQdd = Math.Max(worstQdd, Omx.RelativeError(Omx.Vector(c.GetProperty("qdd")), dyn.Acceleration(q, qd, new double[4])));
            cases++;
        }
        Write("OMX.IT.3",
            $"{cases} cases (20 states x payload 0/0.3/0.5 kg x Earth/Moon), relative to the largest entry (limit 1e-9):",
            $"M {E(worstM)}; c + g {E(worstCg)}; qdd {E(worstQdd)}");
        Assert.Equal(120, cases);
        Assert.True(worstM <= 1e-9 && worstCg <= 1e-9 && worstQdd <= 1e-9);
    }

    [Fact(DisplayName = "OMX.IT.4 Model properties")]
    public void OMX_IT_4_ModelProperties()
    {
        var dyn = new ArmDynamics(P, 9.81);
        var rng = new Random(445);
        double asym = 0.0, gradient = 0.0;
        int cholesky = 0;
        for (int n = 0; n < 200; n++)
        {
            double[] q = new double[4];
            for (int i = 0; i < 4; i++) q[i] = P.LowerLimitRad[i] + rng.NextDouble() * (P.UpperLimitRad[i] - P.LowerLimitRad[i]);
            double[,] m = dyn.MassMatrix(q);
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++) asym = Math.Max(asym, Math.Abs(m[i, j] - m[j, i]));
            double[,] l = Small4x4.Cholesky(m); // pozitif tanımlı değilse istisna atar
            if (Enumerable.Range(0, 4).All(i => l[i, i] > 0.0)) cholesky++;
            gradient = Math.Max(gradient, Omx.RelativeError(dyn.GravityVector(q), NumericGradient(dyn, q)));
        }
        double[] tau = dyn.GravityVector(new double[4]); // τ = g(q0), q0 = 0
        var s = Omx.Session(x => { x.DurationS = 1.0; for (int i = 0; i < 4; i++) x.Inputs[i].Amplitude = tau[i]; });
        Assert.Empty(s.Reset());
        Omx.RunToEnd(s);
        double speed = s.History.Max(x => x.Qd.Max(Math.Abs));
        Write("OMX.IT.4",
            $"200 random poses (seed 445): largest |M_ij - M_ji| {E(asym)} (limit 1e-12); Cholesky succeeded {cholesky}/200",
            $"g(q) vs numerical gradient of V (central difference 1e-6 rad): largest relative error {E(gradient)} (limit 1e-6)",
            $"tau = g(q0) = {V(tau, "F5")} N m at rest for {F(s.TimeS)} s ({s.StatusMessage}): largest joint speed {E(speed)} rad/s (limit 1e-9)");
        Assert.True(asym <= 1e-12);
        Assert.Equal(200, cholesky);
        Assert.True(gradient <= 1e-6);
        Assert.True(s.IsFinished && speed < 1e-9);
    }

    private static double[] NumericGradient(ArmDynamics dyn, double[] q)
    {
        double[] g = new double[4];
        for (int k = 0; k < 4; k++)
        {
            double[] qp = (double[])q.Clone(), qm = (double[])q.Clone();
            qp[k] += 1e-6;
            qm[k] -= 1e-6;
            g[k] = (dyn.PotentialEnergy(qp) - dyn.PotentialEnergy(qm)) / 2e-6;
        }
        return g;
    }

    private static double[] Add(double[] a, double[] b) => a.Select((x, i) => x + b[i]).ToArray();

    private static double Sq(double x) => x * x;
}
