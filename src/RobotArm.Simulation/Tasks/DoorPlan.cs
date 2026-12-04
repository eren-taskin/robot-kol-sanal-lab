using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Simulation;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Restoran kapısı görevinin geometrisi ve süreleri. Kol dik tutamak çubuğuna tutucusu yatay (ψ = 0) ve parmakları
/// neredeyse kapalı yaklaşır (açık parmaklar kapıya değerdi); kapıyı tutamağın menteşe çevresindeki yayı boyunca açar
/// ve kapatır.
/// Bütün parçalar beşinci derece zaman ölçeklemesiyle başlar ve durur (hız ve ivme sıfırdan).
/// </summary>
public static class DoorPlan
{
    /// <summary>Takım eğimi ψ, rad: tutucu yataydır, dik çubuğu dik açıyla kavrar.</summary>
    public const double PitchRad = 0.0;

    /// <summary>Tutucunun beklerken, yaklaşırken ve bırakınca açıklığı (0..1): parmaklar çubuğu geçecek kadar açılır,
    /// kapıya değmez.</summary>
    public const double ApproachOpening = 0.1;

    /// <summary>Kapının açık tutulduğu açı, rad (90°).</summary>
    public const double OpenAngleRad = 90.0 * Math.PI / 180.0;

    /// <summary>Kavramadan önceki duruş noktasının tutamaktan geri uzaklığı (tabana doğru), m.</summary>
    public const double PreGraspBackM = 0.03;

    /// <summary>Bekleme noktasının tutamaktan geri uzaklığı, m.</summary>
    public const double HomeBackM = 0.10;

    /// <summary>Parça süreleri, s: uzanma, yaklaşma, kavrama, açma, en kısa açık tutma, kapama, bırakma, geri çekilme, dönüş.</summary>
    public const double ReachS = 1.0, InsertS = 0.8, GripS = 0.5, OpenS = 2.5, MinHoldS = 1.0,
        CloseS = 3.0, ReleaseS = 0.5, WithdrawS = 0.6, ReturnS = 0.8;

    /// <summary>Döngü başından kavramanın bittiği ana kadar geçen süre, s.</summary>
    public const double GripEndS = ReachS + InsertS + GripS;

    /// <summary>Döngü başından kapının tam açıldığı ana kadar geçen süre, s.</summary>
    public const double OpenEndS = GripEndS + OpenS;

    /// <summary>Kapamanın başından döngünün bittiği ana kadar geçen süre, s.</summary>
    public const double AfterCloseS = CloseS + ReleaseS + WithdrawS + ReturnS;

    /// <summary>Kapalı kapının tutamağı (kavrama noktası), m.</summary>
    public static Point3 Grasp()
    {
        return SwingDoor.HandleAt(0.0);
    }

    /// <summary>Kavramadan önceki duruş noktası, m.</summary>
    public static Point3 PreGrasp()
    {
        return Back(PreGraspBackM);
    }

    /// <summary>Kolun müşteri beklediği nokta, m.</summary>
    public static Point3 Home()
    {
        return Back(HomeBackM);
    }

    /// <summary>a'dan b'ye s ∈ [0, 1] oranında beşinci derece ölçeklemeyle giden nokta, m.</summary>
    public static Point3 Between(Point3 a, Point3 b, double s)
    {
        double m = SegmentPlan.Smooth(Math.Max(0.0, Math.Min(1.0, s)));
        return new Point3(a.X + (b.X - a.X) * m, a.Y + (b.Y - a.Y) * m, a.Z + (b.Z - a.Z) * m);
    }

    /// <summary>
    /// Bir döngünün beklenen süresi, s (zile basıştan dönüşe): müşteriler kapı PassAngleRad'ı geçince yürür,
    /// son müşteri kapı bölgesini geçince kapama başlar. Kapı referansı izlerken birkaç yüz ms gecikebilir.
    /// </summary>
    public static double CycleEstimateS(int customers)
    {
        // Referansın PassAngleRad'a ulaştığı oran: 10s³ − 15s⁴ + 6s⁵ = 70/90 → s ≈ 0,68.
        double go = GripEndS + 0.68 * OpenS;
        double walk = (CustomerGroup.StartY - CustomerGroup.ClearY) / CustomerGroup.SpeedMps;
        double lastPassed = go + Math.Max(0, customers - 1) * (CustomerGroup.SpacingS + 0.035 / CustomerGroup.SpeedMps) + walk;
        return Math.Max(OpenEndS + MinHoldS, lastPassed) + AfterCloseS;
    }

    // Tutamaktan tabana doğru, yatayda backM geri çekilmiş nokta.
    private static Point3 Back(double backM)
    {
        Point3 h = Grasp();
        double r = Math.Sqrt(h.X * h.X + h.Y * h.Y);
        return new Point3(h.X - backM * h.X / r, h.Y - backM * h.Y / r, h.Z);
    }
}
