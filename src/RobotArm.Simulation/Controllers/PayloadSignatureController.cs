using System;
using RobotArm.Simulation.Dynamics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Numerics;

namespace RobotArm.Simulation.Controllers;

/// <summary>
/// Yük imzalı süper-büküm kontrolü (PS-STSMC, RAL-NMP 2. ve 3. bölüm). STSMC yasası, modeli koşu sırasında öğrenilen
/// yük kestirimi m̂ ile: τ = ID_m̂(q, q̇, a), a = q̈_ref + Λė + u, u = γ·k1·|s|^½·sign(s) + v (SuperTwistingTerm).
/// Takım noktasındaki yük eklemlere yalnız imza yönünde etki eder: Y = ID1 − ID0 (q, q̇, q̈_ref'te). Kayan kipte u
/// modelin eksik ivmesine eşit olduğundan süzülmüş ū, Y'ye izdüşürülünce eksik kütleyi verir:
/// r = Yᵀ M̂ ū / YᵀY, ṁ̂ = r / T↑ (r &gt; 0) ya da r / T↓, m̂ ∈ [0, m_max]; |Y| &lt; Y_min iken m̂ tutulur.
/// Bulanık denetleyici (FuzzyGainSupervisor) k1, k2'yi γ ile ölçekler.
/// </summary>
/// <remarks>
/// Model iki sabit ArmDynamics nesnesinden kurulur: model0 (yük 0) ve model1 (yük 1 kg). Takım noktasındaki nokta
/// kütle dinamiğe doğrusal girdiğinden M̂ = M0 + m̂(M1 − M0) ve ID_m̂ = ID0 + m̂(ID1 − ID0) tam doğrudur; her örnekte
/// yeni model kurulmaz. Sarsıntısız aktarım açıksa m̂ değişince torku koruyan dv düşülür (Transfer).
/// </remarks>
public class PayloadSignatureController : IController, IPayloadEstimator
{
    private const double UnitPayloadKg = 1.0;   // model1'in yükü, kg (imza 1 kg başınadır)

    private readonly SuperTwistingTerm twisting = new SuperTwistingTerm();
    private readonly ArmDynamics model0, model1;
    private readonly PayloadSignatureGains gains;
    private readonly double declaredPayloadKg, samplePeriodS, torqueLimitNm;
    private readonly double[] uBar = new double[4];     // süzülmüş süper-büküm çıkışı ū, rad/s²
    private readonly double[] offset = new double[4];   // aktarımda v'den düşülen birikim, rad/s² (u'ya eklenir)
    private double mHat, gamma, lastTimeS;
    private bool started;

    /// <summary>
    /// Kontrolcüyü kurar: arm yüksüz kol parametreleri, gravityMps2 yerçekimi, declaredPayloadKg ayarlardaki tahmini
    /// yük (m̂'nin başlangıcı), samplePeriodS örnekleme süresi Ts (bulanık denetleyicinin hız girişi için).
    /// </summary>
    public PayloadSignatureController(ArmParameters arm, double gravityMps2, PayloadSignatureGains gains, double declaredPayloadKg,
        double samplePeriodS)
    {
        model0 = new ArmDynamics(new Payload(0.0).ApplyTo(arm), gravityMps2);
        model1 = new ArmDynamics(new Payload(UnitPayloadKg).ApplyTo(arm), gravityMps2);
        this.gains = gains;
        this.declaredPayloadKg = declaredPayloadKg;
        this.samplePeriodS = samplePeriodS;
        torqueLimitNm = arm.TorqueLimitNm;
        Reset();
    }

    /// <summary>Yük kestirimi m̂, kg.</summary>
    public double EstimatedPayloadKg { get { return mHat; } }

    /// <summary>Kazanç ölçeği γ (bir sonraki örnekte kullanılacak).</summary>
    public double GainScale { get { return gamma; } }

    /// <summary>v, ū, düzeltme birikimi ve örnek zamanını sıfırlar; m̂'yi başlangıç değerine, γ'yı 1'e getirir.</summary>
    public void Reset()
    {
        twisting.Reset();
        Array.Clear(uBar);
        Array.Clear(offset);
        mHat = gains.StartAtMax ? gains.MaxPayloadKg : Math.Max(0.0, Math.Min(gains.MaxPayloadKg, declaredPayloadKg));
        gamma = 1.0;
        started = false;
        lastTimeS = 0.0;
    }

    /// <summary>PS-STSMC torku, N·m (±τmax'a kırpılmış).</summary>
    public double[] Compute(double t, double[] q, double[] qd, double[] qRef, double[] qdRef, double[] qddRef)
    {
        double dt = started ? t - lastTimeS : 0.0;
        started = true;
        lastTimeS = t;
        double[] s = new double[4], u = new double[4], a = new double[4];
        Sliding(q, qd, qRef, qdRef, qddRef, dt, s, u, a);
        double f = gains.FilterTimeS > 0.0 ? Math.Min(1.0, dt / gains.FilterTimeS) : 1.0;   // ≤ 1: süzgeç kararlı kalsın
        for (int i = 0; i < 4; i++)
            uBar[i] += f * (u[i] - uBar[i]);
        double[] y = Difference(model1.InverseDynamics(q, qd, qddRef), model0.InverseDynamics(q, qd, qddRef));
        double dm = EstimateStep(y, Blend(model0.MassMatrix(q), model1.MassMatrix(q), mHat), dt);
        if (gains.BumplessTransfer && dm != 0.0)
            Transfer(q, qd, a, dm);
        mHat += dm;
        gamma = gains.FuzzyEnabled ? FuzzyGainSupervisor.Scale(s, dm, samplePeriodS) : 1.0;
        double[] tau = InverseDynamics(q, qd, a, mHat);
        SuperTwistingController.CommitUnclamped(twisting, tau, torqueLimitNm);
        return HalfSample.Clamp(tau, torqueLimitNm);
    }

    /// <summary>Kestirimli modelin ters dinamiği ID_m(q, q̇, a) = ID0 + m(ID1 − ID0), N·m (yük doğrusal girer).</summary>
    public double[] InverseDynamics(double[] q, double[] qd, double[] a, double m)
    {
        double[] t0 = model0.InverseDynamics(q, qd, a), t1 = model1.InverseDynamics(q, qd, a);
        double[] tau = new double[4];
        for (int i = 0; i < 4; i++)
            tau[i] = t0[i] + m * (t1[i] - t0[i]);
        return tau;
    }

    // s = ė + Λe, u = süper-büküm (γ ölçekli kazançlarla) + düzeltme birikimi, a = q̈_ref + Λė + u.
    private void Sliding(double[] q, double[] qd, double[] qRef, double[] qdRef, double[] qddRef, double dt, double[] s, double[] u, double[] a)
    {
        for (int i = 0; i < 4; i++)
        {
            double e = qRef[i] - q[i], eDot = qdRef[i] - qd[i];
            s[i] = eDot + gains.Lambda[i] * e;
            u[i] = twisting.Evaluate(i, s[i], dt, gamma * gains.K1[i], gamma * gains.K2[i]) + offset[i];
            a[i] = qddRef[i] + gains.Lambda[i] * eDot + u[i];
        }
    }

    // Kestirimin bu örnekteki değişimi dm, kg: imza yeterince büyükse ū'nun imzaya izdüşümü r, asimetrik hızla.
    private double EstimateStep(double[] y, double[,] mHatMatrix, double dt)
    {
        double yy = Dot(y, y);
        if (Math.Sqrt(yy) < gains.MinSignature || dt <= 0.0)
            return 0.0;
        double r = Dot(y, Small4x4.Multiply(mHatMatrix, uBar)) / yy;
        double time = r > 0.0 ? gains.RiseTimeS : gains.FallTimeS;
        double next = Math.Max(0.0, Math.Min(gains.MaxPayloadKg, mHat + dt * r / time));
        return next - mHat;
    }

    // Sarsıntısız aktarım: yeni modelin üstlendiği ivme dv = dm · M̂_yeni⁻¹ · Y(q, q̇, a) v'den (düzeltme birikimiyle),
    // ū'dan ve a'dan düşülür. Böylece ID_{m̂+dm}(a − dv) = ID_m̂(a): tork bu örnekte değişmez.
    private void Transfer(double[] q, double[] qd, double[] a, double dm)
    {
        double[] ya = Difference(model1.InverseDynamics(q, qd, a), model0.InverseDynamics(q, qd, a));
        double[] dv = Small4x4.SolveSymmetricPositiveDefinite(Blend(model0.MassMatrix(q), model1.MassMatrix(q), mHat + dm), ya);
        for (int i = 0; i < 4; i++)
        {
            dv[i] *= dm;
            offset[i] -= dv[i];
            uBar[i] -= dv[i];
            a[i] -= dv[i];
        }
    }

    private static double[,] Blend(double[,] m0, double[,] m1, double m)
    {
        double[,] r = new double[4, 4];
        for (int i = 0; i < 4; i++)
            for (int j = 0; j < 4; j++)
                r[i, j] = m0[i, j] + m * (m1[i, j] - m0[i, j]);
        return r;
    }

    private static double[] Difference(double[] a, double[] b)
    {
        double[] d = new double[4];
        for (int i = 0; i < 4; i++)
            d[i] = a[i] - b[i];
        return d;
    }

    private static double Dot(double[] a, double[] b)
    {
        double s = 0.0;
        for (int i = 0; i < 4; i++)
            s += a[i] * b[i];
        return s;
    }
}
