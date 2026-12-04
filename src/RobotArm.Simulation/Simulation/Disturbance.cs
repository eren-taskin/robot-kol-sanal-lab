using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Kola dışarıdan uygulanan kısa itme (bozucu darbe): uç noktasına kısa süre bir F kuvveti etki eder; eklemlerde
/// τ_d = Jᵀ(q) F torku olarak görünür. Bu tork motor torkuna değil, doğrudan kolun dinamiğine eklenir (kontrolcü onu
/// ölçemez, yalnız etkisini görür). Tork itmenin başladığı anki poza göre hesaplanır ve itme boyunca sabit tutulur.
/// </summary>
public class Disturbance
{
    /// <summary>Varsayılan itme süresi, s.</summary>
    public const double DefaultDurationS = 0.1;

    /// <summary>Varsayılan itmenin yandan (kolun düzlemine dik) bileşeni, N.</summary>
    public const double DefaultSideForceN = 1.5;

    /// <summary>Varsayılan itmenin aşağı doğru bileşeni, N.</summary>
    public const double DefaultDownForceN = 1.5;

    private const double ShowAfterS = 0.35;   // itme bittikten sonra okun ekranda kalma süresi, s

    private readonly double[] torque = new double[4];
    private double endS = double.NegativeInfinity;

    /// <summary>Son itmenin kuvveti, N (ok çizimi için).</summary>
    public Point3 Force { get; private set; } = new Point3(0.0, 0.0, 0.0);

    /// <summary>Son itmenin uygulandığı nokta (o anki uç noktası), m.</summary>
    public Point3 At { get; private set; } = new Point3(0.0, 0.0, 0.0);

    /// <summary>Kaç kez itildi (bu koşuda).</summary>
    public int Count { get; private set; }

    /// <summary>İtme t anında etkili mi.</summary>
    public bool ActiveAt(double t) { return t < endS; }

    /// <summary>İtmenin oku t anında gösterilmeli mi (itme sürerken ve bittikten kısa süre sonra).</summary>
    public bool VisibleAt(double t) { return t < endS + ShowAfterS; }

    /// <summary>İtmeyi siler (Sıfırla'da).</summary>
    public void Clear()
    {
        Array.Clear(torque);
        endS = double.NegativeInfinity;
        Count = 0;
    }

    /// <summary>Etkili itmenin torkunu tau dizisine (N·m) ekler.</summary>
    public void AddTo(double t, double[] tau)
    {
        if (!ActiveAt(t))
            return;
        for (int i = 0; i < 4; i++)
            tau[i] += torque[i];
    }

    /// <summary>
    /// Uç noktasına force (N) kuvvetini startS anından itibaren durationS süreyle uygular. Eklem torkları τ = Jᵀ F;
    /// J'nin i. sütunu uç noktasının q_i'ye göre türevidir (q̇ = e_i iken uç hızı).
    /// </summary>
    public void Start(ArmParameters p, double[] q, Point3 force, double startS, double durationS)
    {
        double[] tau = TorquesFor(p, q, force);
        for (int i = 0; i < 4; i++)
            torque[i] = tau[i];
        endS = startS + durationS;
        Force = force;
        At = ForwardKinematics.ToolPosition(p, q);
        Count++;
    }

    /// <summary>Varsayılan itme: kolun düzlemine dik yandan ve aşağıdan, 0,1 s.</summary>
    public void StartDefault(ArmParameters p, double[] q, double startS)
    {
        double c = Math.Cos(q[0]), s = Math.Sin(q[0]);
        Point3 f = new Point3(-s * DefaultSideForceN, c * DefaultSideForceN, -DefaultDownForceN);
        Start(p, q, f, startS, DefaultDurationS);
    }

    /// <summary>Uç noktasındaki kuvvetin (N) eklem torkları τ = Jᵀ F, N·m.</summary>
    public static double[] TorquesFor(ArmParameters p, double[] q, Point3 force)
    {
        double[] tau = new double[4];
        for (int i = 0; i < 4; i++)
        {
            double[] e = new double[4];
            e[i] = 1.0;
            Point3 column = ForwardKinematics.ToolVelocity(p, q, e);
            tau[i] = column.X * force.X + column.Y * force.Y + column.Z * force.Z;
        }
        return tau;
    }
}
