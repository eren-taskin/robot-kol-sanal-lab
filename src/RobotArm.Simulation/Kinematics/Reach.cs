using System;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Kinematics;

/// <summary>
/// Kolun erişim alanı: takım belli bir eğimle tutulduğunda tabandan hangi yatay uzaklıklara ve yüksekliklere
/// ulaşabildiği. Ters kinematik (eklem sınırlarıyla) 1 mm adımlarla denenir. Görevlerin "kol buraya uzanamıyor"
/// uyarılarındaki sayılar buradan gelir.
/// </summary>
public static class Reach
{
    private const double StepM = 0.001;
    private const double MaxRadiusM = 0.5;

    /// <summary>
    /// Takım ψ eğimiyle tutulduğunda iki yükseklikte de (lowZ ve highZ, m) erişilebilen yatay uzaklık aralığı, m.
    /// Aralık yoksa false döner. Tabana en yakın erişilebilir uzaklıktan başlayan ilk kesintisiz aralık verilir.
    /// </summary>
    public static bool RadialRange(ArmParameters p, double lowZ, double highZ, double pitchRad, out double rMin, out double rMax)
    {
        return RadialRange(p, lowZ, highZ, pitchRad, true, out rMin, out rMax);
    }

    /// <summary>Erişim aralığı, verilen dirsek dalıyla (true: yukarı).</summary>
    public static bool RadialRange(ArmParameters p, double lowZ, double highZ, double pitchRad, bool elbowUp, out double rMin, out double rMax)
    {
        rMin = double.NaN;
        rMax = double.NaN;
        int steps = (int)(MaxRadiusM / StepM);
        for (int k = 0; k <= steps; k++)
        {
            double r = k * StepM;
            bool ok = Reachable(p, r, lowZ, pitchRad, elbowUp) && Reachable(p, r, highZ, pitchRad, elbowUp);
            if (ok && double.IsNaN(rMin))
                rMin = r;
            if (ok)
                rMax = r;
            else if (!double.IsNaN(rMin))
                break;
        }
        return !double.IsNaN(rMin);
    }

    /// <summary>Tabandan r uzaklıkta (m, ileri eksende) ve z yüksekliğinde takım ψ eğimiyle tutulabilir mi.</summary>
    public static bool Reachable(ArmParameters p, double r, double z, double pitchRad)
    {
        return Reachable(p, r, z, pitchRad, true);
    }

    /// <summary>Erişilebilirlik, verilen dirsek dalıyla.</summary>
    public static bool Reachable(ArmParameters p, double r, double z, double pitchRad, bool elbowUp)
    {
        return InverseKinematics.Solve(p, r, 0.0, z, pitchRad, elbowUp, true).Success;
    }

    /// <summary>Bir noktanın tabana yatay uzaklığı, m.</summary>
    public static double RadiusOf(Point3 point)
    {
        return Math.Sqrt(point.X * point.X + point.Y * point.Y);
    }
}
