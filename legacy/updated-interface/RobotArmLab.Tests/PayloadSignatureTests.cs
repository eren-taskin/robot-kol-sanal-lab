using System;
using RobotArmLab.Core.Controllers;
using RobotArmLab.Core.Dynamics;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;

namespace RobotArmLab.Tests;

/// <summary>
/// RAL.IT.28, PS-STSMC'nin parça testleri: yükün dinamiğe doğrusal girişi (imza), imzanın nokta kütle enerjisiyle
/// uyuşması, bulanık kazanç tablosu ve sarsıntısız aktarımda torkun korunması.
/// </summary>
public class PayloadSignatureTests
{
    private const double Ts = 0.002;
    private readonly ArmParameters _p = ArmParameters.Default();

    [Fact(DisplayName = "RAL.IT.28: ID(m) = ID0 + m(ID1 − ID0), 20 rastgele durum")]
    public void RAL_IT_28_SignatureIsLinearInThePayload()
    {
        PayloadSignatureController c = Controller(PayloadSignatureGains.Default(), 0.0);
        Random rng = new Random(28);
        for (int n = 0; n < 20; n++)
        {
            double[] q = Check.RandomQInLimits(rng, _p), qd = Check.Uniform(rng, 1.5), qdd = Check.Uniform(rng, 3.0);
            double m = Payload.MaxMassKg * rng.NextDouble();
            double[] want = new ArmDynamics(new Payload(m).ApplyTo(_p), 9.81).InverseDynamics(q, qd, qdd);
            double[] got = c.InverseDynamics(q, qd, qdd, m);
            for (int i = 0; i < 4; i++)
                Assert.True(Math.Abs(want[i] - got[i]) < 1e-9, $"state {n}, joint {i + 1}: {want[i] - got[i]:E2} N·m");
        }
    }

    [Fact(DisplayName = "RAL.IT.28: imza, takım noktasındaki 1 kg'lık kütlenin Euler–Lagrange denklemi (sonlu farklar)")]
    public void RAL_IT_28_SignatureMatchesPointMassEnergy()
    {
        PayloadSignatureController c = Controller(PayloadSignatureGains.Default(), 0.0);
        Random rng = new Random(29);
        for (int n = 0; n < 10; n++)
        {
            double[] q = Check.RandomQInLimits(rng, _p), qd = Check.Uniform(rng, 1.5), qdd = Check.Uniform(rng, 3.0);
            double[] t1 = c.InverseDynamics(q, qd, qdd, 1.0), t0 = c.InverseDynamics(q, qd, qdd, 0.0);
            double[] y = new double[4];
            for (int i = 0; i < 4; i++)
                y[i] = t1[i] - t0[i];
            Check.RelativeClose(LagrangeTorque(q, qd, qdd, 9.81), y, 1e-6, $"signature, state {n}");
        }
    }

    [Theory(DisplayName = "RAL.IT.28: bulanık tablo")]
    [InlineData(0.0, 0.0, 0.4)]
    [InlineData(1.0, 0.0, 1.0)]
    [InlineData(0.0, 1.0, 1.0)]
    [InlineData(0.5, 0.0, 0.7)]
    public void RAL_IT_28_FuzzyTable(double xs, double xi, double gamma)
    {
        Assert.Equal(gamma, FuzzyGainSupervisor.Combine(xs, xi), 12);
        // Aynı nokta ham girişlerden: max|s| = 0,05·xs rad/s, Δm̂ = xi·Ts·0,5 kg.
        double[] s = { 0.0, -FuzzyGainSupervisor.LargeSlidingRadPerS * xs, 0.0, 0.0 };
        double dm = xi * Ts * FuzzyGainSupervisor.FastEstimateKgPerS;
        Assert.Equal(gamma, FuzzyGainSupervisor.Scale(s, dm, Ts), 12);
        Assert.Equal(1.0, FuzzyGainSupervisor.Scale(new double[] { 3.0, 0.0, 0.0, 0.0 }, 1.0, Ts), 12);   // girişler 1'de doyar
    }

    [Fact(DisplayName = "RAL.IT.28: sarsıntısız aktarımda tork, kestirim değişmemiş hesaptan 1e-9 N·m'den fazla ayrılmaz")]
    public void RAL_IT_28_BumplessTransferKeepsTheTorque()
    {
        Random rng = new Random(30);
        int transfers = 0;
        for (int n = 0; n < 20; n++)
        {
            double[] q = Check.RandomQInLimits(rng, _p), qd = Check.Uniform(rng, 0.5);
            double[] qRef = Shift(q, Check.Uniform(rng, 0.02)), qdRef = Shift(qd, Check.Uniform(rng, 0.1)), qddRef = Check.Uniform(rng, 1.0);
            PayloadSignatureGains on = PayloadSignatureGains.Default(), held = PayloadSignatureGains.Default();
            on.BumplessTransfer = true;
            held.MinSignature = double.MaxValue;   // kestirim tutulur: aynı örnekteki aktarımsız tork
            PayloadSignatureController a = Controller(on, 0.2), b = Controller(held, 0.2);
            a.Compute(0.0, q, qd, qRef, qdRef, qddRef);
            b.Compute(0.0, q, qd, qRef, qdRef, qddRef);
            double[] ta = a.Compute(Ts, q, qd, qRef, qdRef, qddRef), tb = b.Compute(Ts, q, qd, qRef, qdRef, qddRef);
            if (a.EstimatedPayloadKg == 0.2 || Saturated(tb))
                continue;
            transfers++;
            for (int i = 0; i < 4; i++)
                Assert.True(Math.Abs(ta[i] - tb[i]) <= 1e-9, $"state {n}, joint {i + 1}: {ta[i] - tb[i]:E2} N·m");
        }
        Assert.True(transfers >= 10, $"only {transfers} states changed the estimate");
    }

    // Takım noktasında 1 kg: L = ½|J q̇|² − g z. τ = d/dt(∂L/∂q̇) − ∂L/∂q; türevler merkezî farklarla.
    private double[] LagrangeTorque(double[] q, double[] qd, double[] qdd, double g)
    {
        const double ht = 1e-4, hq = 1e-5;
        double[] pPlus = Momentum(Along(q, qd, qdd, ht), Shift(qd, Scaled(qdd, ht)));
        double[] pMinus = Momentum(Along(q, qd, qdd, -ht), Shift(qd, Scaled(qdd, -ht)));
        double[] tau = new double[4];
        for (int k = 0; k < 4; k++)
        {
            double[] qp = (double[])q.Clone(), qm = (double[])q.Clone();
            qp[k] += hq;
            qm[k] -= hq;
            double dTdq = (Kinetic(qp, qd) - Kinetic(qm, qd)) / (2.0 * hq);
            double dVdq = g * (ForwardKinematics.ToolPosition(_p, qp).Z - ForwardKinematics.ToolPosition(_p, qm).Z) / (2.0 * hq);
            tau[k] = (pPlus[k] - pMinus[k]) / (2.0 * ht) - dTdq + dVdq;
        }
        return tau;
    }

    // ∂T/∂q̇: T, q̇'de ikinci dereceden olduğundan merkezî fark tamdır (yalnız yuvarlama hatası).
    private double[] Momentum(double[] q, double[] qd)
    {
        double[] p = new double[4];
        for (int k = 0; k < 4; k++)
        {
            double[] up = (double[])qd.Clone(), down = (double[])qd.Clone();
            up[k] += 1e-3;
            down[k] -= 1e-3;
            p[k] = (Kinetic(q, up) - Kinetic(q, down)) / 2e-3;
        }
        return p;
    }

    private double Kinetic(double[] q, double[] qd)
    {
        Point3 v = ToolJacobian.Velocity(_p, q, qd);
        return 0.5 * (v.X * v.X + v.Y * v.Y + v.Z * v.Z);
    }

    // Yörünge üzerinde q(t) = q + q̇t + ½q̈t².
    private static double[] Along(double[] q, double[] qd, double[] qdd, double t)
    {
        double[] r = new double[4];
        for (int i = 0; i < 4; i++)
            r[i] = q[i] + qd[i] * t + 0.5 * qdd[i] * t * t;
        return r;
    }

    private static double[] Shift(double[] a, double[] d)
    {
        double[] r = new double[4];
        for (int i = 0; i < 4; i++)
            r[i] = a[i] + d[i];
        return r;
    }

    private static double[] Scaled(double[] a, double k)
    {
        double[] r = new double[4];
        for (int i = 0; i < 4; i++)
            r[i] = a[i] * k;
        return r;
    }

    private bool Saturated(double[] tau)
    {
        for (int i = 0; i < 4; i++)
            if (Math.Abs(tau[i]) >= _p.TorqueLimitNm)
                return true;
        return false;
    }

    private PayloadSignatureController Controller(PayloadSignatureGains gains, double declaredKg)
    {
        return new PayloadSignatureController(_p, 9.81, gains, declaredKg, Ts);
    }
}
