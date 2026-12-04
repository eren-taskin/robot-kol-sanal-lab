using RobotArm.Simulation.Dynamics;

namespace RobotArm.Simulation.Controllers;

/// <summary>
/// İleri beslemeli süper-büküm kayan kip kontrolü (FF-STSMC), Saied ve diğ., IEEE Transactions on Robotics 2023,
/// DOI 10.1109/TRO.2023.3255586. Geri besleme STSMC ile aynıdır, ama model terimi ölçülen durumda değil İSTENEN
/// yörüngede hesaplanır:
/// τ = M̂(q_ref)(q̈_ref + Λė + u_st) + ĉ(q_ref, q̇_ref) + ĝ(q_ref) + f̂(q̇_ref),
/// s = ė + Λe, u_st = k1·|s|^½·sign(s) + v, v̇ = k2·sign(s). Çıkış ±τmax'a kırpılır.
/// </summary>
/// <remarks>
/// Denklem numarası makaleden teyit edilecek. Makaleye erişilemediği için yapı görev tanımına göre kurulmuştur;
/// geri besleme teriminin de M̂(q_ref) ile çarpılması (M̂(q) yerine) makaleden teyit edilecektir.
///
/// Neden: ölçüm (kodlayıcı nicemlemesi, gürültü, sonlu farkla bulunan hız) modelin içinden geçmez; ĉ, ĝ ve f̂
/// pürüzsüz referanstan hesaplanır, bu yüzden tork komutu daha az gürültülüdür. Ölçüm yalnız e ve ė üzerinden,
/// süper-büküm geri beslemesine girer. Bedeli: kol referanstan uzaktayken model terimi kolun bulunduğu yerin
/// değil referansın dinamiğidir; aradaki fark geri beslemeye bozucu olarak yüklenir. Model referansa bağlı
/// olduğundan yarım örnek öngörüsü gerekmez (bayat ölçülmüş hız bir geri besleme döngüsü oluşturmaz).
/// </remarks>
public class FeedForwardStsmcController : IController, IModelPayload
{
    private readonly SuperTwistingTerm twisting = new SuperTwistingTerm();
    private ArmDynamics model;   // kontrolcünün kendi (tahmini) dinamik modeli
    private readonly SuperTwistingGains gains;
    private double lastTimeS;
    private bool started;

    /// <summary>Tahmini model ve kazançlarla kontrolcüyü kurar.</summary>
    public FeedForwardStsmcController(ArmDynamics model, SuperTwistingGains gains)
    {
        this.model = model;
        this.gains = gains;
    }

    /// <summary>Modeli değiştirir ("Görevden yük bilgisi (yalnız test)" ayarı); kazançlar ve iç durum korunur.</summary>
    public void ReplaceModel(ArmDynamics newModel)
    {
        model = newModel;
    }

    /// <summary>v, s ve örnek zamanını sıfırlar.</summary>
    public void Reset()
    {
        twisting.Reset();
        started = false;
        lastTimeS = 0.0;
    }

    /// <summary>FF-STSMC torku, N·m (±τmax'a kırpılmış).</summary>
    public double[] Compute(double t, double[] q, double[] qd, double[] qRef, double[] qdRef, double[] qddRef)
    {
        double dt = started ? t - lastTimeS : 0.0;
        started = true;
        lastTimeS = t;

        double[] a = new double[4];   // istenen ivme, rad/s²
        for (int i = 0; i < 4; i++)
        {
            double e = qRef[i] - q[i];
            double eDot = qdRef[i] - qd[i];
            double s = eDot + gains.Lambda[i] * e;
            a[i] = qddRef[i] + gains.Lambda[i] * eDot + twisting.Evaluate(i, s, dt, gains.K1[i], gains.K2[i]);
        }

        double[] tau = model.InverseDynamics(qRef, qdRef, a);   // M̂(q_ref) a + ĉ(q_ref, q̇_ref) + ĝ(q_ref) + f̂(q̇_ref)
        SuperTwistingController.CommitUnclamped(twisting, tau, model.Parameters.TorqueLimitNm);
        return HalfSample.Clamp(tau, model.Parameters.TorqueLimitNm);
    }
}
