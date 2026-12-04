using RobotArm.Simulation.Dynamics;

namespace RobotArm.Simulation.Controllers;

/// <summary>
/// PD + yerçekimi ileri beslemesi: τ = Kp e + Kd ė + ĝ(q), e = q_ref − q, ė = q̇_ref − q̇. Çıkış ±τmax'a kırpılır.
/// ĝ kontrolcünün kendi (tahmini yüklü) modelinden gelir. Yerçekimi ileri beslemesi koşu sırasında açılıp
/// kapatılabilir: kapatılınca eklemler ağırlığı yalnız Kp ile taşır ve omuz yaklaşık g/Kp kadar sarkar.
/// </summary>
public class PdGravityController : IController, IModelPayload
{
    private ArmDynamics model;   // kontrolcünün kendi (tahmini) modeli; yalnız ĝ(q) kullanılır
    private readonly PdGravityGains gains;

    /// <summary>Yerçekimi ileri beslemesi açık mı. Sıfırlama gerektirmez; bir sonraki örnekte etki eder.</summary>
    public bool GravityFeedForward { get; set; } = true;

    /// <summary>Tahmini model ve kazançlarla kontrolcüyü kurar. τmax modelin parametrelerinden alınır.</summary>
    public PdGravityController(ArmDynamics model, PdGravityGains gains)
    {
        this.model = model;
        this.gains = gains;
    }

    /// <summary>Modeli değiştirir ("Görevden yük bilgisi (yalnız test)" ayarı); kazançlar ve iç durum korunur.</summary>
    public void ReplaceModel(ArmDynamics newModel)
    {
        model = newModel;
    }

    /// <summary>Bu kontrolcünün iç durumu yoktur.</summary>
    public void Reset()
    {
    }

    /// <summary>PD + ĝ torku, N·m (±τmax'a kırpılmış).</summary>
    public double[] Compute(double t, double[] q, double[] qd, double[] qRef, double[] qdRef, double[] qddRef)
    {
        double[] g = GravityFeedForward ? model.GravityVector(q) : new double[4];
        double[] tau = new double[4];
        for (int i = 0; i < 4; i++)
            tau[i] = gains.Kp[i] * (qRef[i] - q[i]) + gains.Kd[i] * (qdRef[i] - qd[i]) + g[i];
        return HalfSample.Clamp(tau, model.Parameters.TorqueLimitNm);
    }
}
