using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Planın bir parçası: takım noktası bir önceki parçanın sonundan bu parçanın sonuna, verilen sürede beşinci derece
/// zaman ölçeklemesiyle gider. Tutma ve bırakma gibi yerinde bekleyen parçalarda bitiş noktası öncekiyle aynıdır.
/// </summary>
public class PlanSegment
{
    /// <summary>Parçanın bitiş noktası, m.</summary>
    public Point3 End;

    /// <summary>Parçanın süresi, s (&gt; 0).</summary>
    public double DurationS;

    /// <summary>Bu parçadaki görev aşamasının adı.</summary>
    public string Phase = "";

    /// <summary>Parçanın sonunda tutucunun açıklığı (0 kapalı, 1 açık); açıklık parça boyunca yumuşakça değişir.</summary>
    public double Gripper = 1.0;

    /// <summary>Blok bu parça boyunca tutucuda mı.</summary>
    public bool Carrying;

    /// <summary>Kalem bu parça boyunca kâğıtta mı.</summary>
    public bool Drawing;

    /// <summary>true: yol silindirik koordinatlarda (r, açı, z) ara değerlenir, kol yay çizer; false: düz çizgi.</summary>
    public bool Polar;

    /// <summary>Parçanın sonunda takım eğimi ψ, rad; NaN ise bir önceki parçanınki (ilk parçada planınki) korunur.</summary>
    public double PitchRad = double.NaN;

    /// <summary>Parçanın bittiği alanın adı (ör. "A"); blok burada bırakılırsa yeri bu adla bildirilir.</summary>
    public string Place = "";

    /// <summary>Alanları doldurarak bir parça kurar.</summary>
    public PlanSegment(Point3 end, double durationS, string phase, double gripper, bool carrying, bool drawing, bool polar)
    {
        End = end;
        DurationS = durationS;
        Phase = phase;
        Gripper = gripper;
        Carrying = carrying;
        Drawing = drawing;
        Polar = polar;
    }
}

/// <summary>
/// Takım uzayında bir hareket planı: başlangıç noktası, sırayla izlenecek parçalar, takım eğimi, dirsek dalı ve
/// planın başa dönüp dönmediği. Blok taşıyan planlarda bloğun ilk yeri de buradadır.
/// </summary>
public class SegmentPlan
{
    /// <summary>Planın başladığı nokta, m. Kol önce eklem uzayında bu noktaya götürülür.</summary>
    public Point3 Start;

    /// <summary>Sırayla izlenecek parçalar.</summary>
    public List<PlanSegment> Segments = new List<PlanSegment>();

    /// <summary>Takım eğimi ψ, rad (π/2: takım dik aşağı bakar).</summary>
    public double PitchRad;

    /// <summary>Ters kinematik dirsek dalı (true: yukarı).</summary>
    public bool ElbowUp = true;

    /// <summary>true: son parçadan sonra plan başa döner (son nokta Start olmalıdır); false: son noktada durur.</summary>
    public bool Loop;

    /// <summary>Planın başında tutucunun açıklığı (0..1).</summary>
    public double InitialGripper = 1.0;

    /// <summary>Bloğun ilk yeri (alt yüzünün ortası, m); blok yoksa null.</summary>
    public Point3 BlockStart;

    /// <summary>Bloğun ilk bulunduğu alanın adı.</summary>
    public string BlockStartPlace = "";

    /// <summary>
    /// k. parçanın s ∈ [0, 1] oranındaki noktası, m: önceki parçanın sonundan bu parçanın sonuna beşinci derece zaman
    /// ölçeklemesiyle; Polar parçalarda silindirik koordinatlarda (kol yay çizer), diğerlerinde düz çizgide.
    /// </summary>
    public Point3 PointOn(int k, double s)
    {
        Point3 a = k == 0 ? Start : Segments[k - 1].End;
        Point3 b = Segments[k].End;
        double m = Smooth(s);
        if (!Segments[k].Polar)
            return new Point3(a.X + (b.X - a.X) * m, a.Y + (b.Y - a.Y) * m, a.Z + (b.Z - a.Z) * m);
        double ra = Math.Sqrt(a.X * a.X + a.Y * a.Y), rb = Math.Sqrt(b.X * b.X + b.Y * b.Y);
        double fa = Math.Atan2(a.Y, a.X), fb = Math.Atan2(b.Y, b.X);
        double r = ra + (rb - ra) * m, f = fa + (fb - fa) * m;
        return new Point3(r * Math.Cos(f), r * Math.Sin(f), a.Z + (b.Z - a.Z) * m);
    }

    /// <summary>k. parçanın s oranındaki takım eğimi, rad: önceki parçanın sonundaki eğimden bu parçanınkine yumuşakça.</summary>
    public double PitchOn(int k, double s)
    {
        double from = k == 0 ? PitchRad : EndPitch(k - 1);
        return from + (EndPitch(k) - from) * Smooth(s);
    }

    /// <summary>k. parçanın sonundaki takım eğimi, rad (NaN olan parçalar öncekinin eğimini taşır).</summary>
    public double EndPitch(int k)
    {
        for (int j = k; j >= 0; j--)
        {
            if (!double.IsNaN(Segments[j].PitchRad))
                return Segments[j].PitchRad;
        }
        return PitchRad;
    }

    /// <summary>Beşinci derece zaman ölçeklemesi 10s³ − 15s⁴ + 6s⁵: başta ve sonda hız ve ivme sıfır.</summary>
    public static double Smooth(double s)
    {
        return s * s * s * (10.0 - 15.0 * s + 6.0 * s * s);
    }

    /// <summary>Planın toplam süresi, s (yaklaşma hariç).</summary>
    public double TotalDurationS()
    {
        double sum = 0.0;
        for (int k = 0; k < Segments.Count; k++)
            sum += Segments[k].DurationS;
        return sum;
    }
}
