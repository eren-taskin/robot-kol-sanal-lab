using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Kutuya bırakma planı: blok A alanındadır, kutu B alanında bir kaidenin üstündedir. Kol bloğu dik aşağı bakarak
/// kavrar ve dikey kaldırır. A'nın üstünde tutucuyu 45° eğerek güvenli yüksekliğe çıkar (dik tutucuyla yüksek kutuya
/// erişilemez), o yükseklikte bloğun ortası kutunun ortasının tam üstüne gelene dek yay çizer, dikey iner, bekler,
/// bırakır, dikey kalkar ve geri çekilir. Güvenli yükseklik sahneden hesaplanır: en alçak nokta (blok ya da parmak)
/// kutu ağzının <see cref="SafeHeight.MarginM"/> üstündedir; bırakırken bloğun altı ağzın <see cref="ClearanceM"/>
/// üstündedir. Blok bırakılınca fizikle düşer (DroppedBlock). Plan başa dönmez.
/// </summary>
public static class BoxDropPlan
{
    /// <summary>Bırakma anındaki takım eğimi, rad (45°).</summary>
    public const double ReleasePitchRad = Math.PI / 4.0;

    /// <summary>Bırakmada bloğun alt yüzü ile kutu ağzı arasındaki boşluk, m (45° eğikken en alçak nokta bloktur).</summary>
    public const double ClearanceM = SafeHeight.MinClearanceM;

    /// <summary>Kutunun yeri: B alanı (17 cm, −40°), verilen kaide yüksekliğiyle (m).</summary>
    public static DropBox BoxAt(double pedestalHeightM)
    {
        Point3 b = PickPlacePlan.SpotB();
        return new DropBox(b.X, b.Y, pedestalHeightM);
    }

    /// <summary>Planı kurar (blok A alanında).</summary>
    public static SegmentPlan Create(DropBox box)
    {
        return Create(box, PickPlacePlan.SpotA());
    }

    /// <summary>Blok a noktasındayken (masada, m) planı kurar.</summary>
    public static SegmentPlan Create(DropBox box, Point3 a)
    {
        double travel = PickPlacePlan.TravelZM();
        Point3 high = new Point3(a.X, a.Y, travel), low = new Point3(a.X, a.Y, PickPlacePlan.LowZM);
        Point3 release = ReleaseToolPoint(box), above = new Point3(release.X, release.Y, AboveToolZ(box));
        double r = Math.Sqrt(release.X * release.X + release.Y * release.Y), fa = Math.Atan2(a.Y, a.X);
        Point3 rise = new Point3(r * Math.Cos(fa), r * Math.Sin(fa), above.Z);
        SegmentPlan plan = new SegmentPlan();
        plan.Start = high;
        plan.PitchRad = Math.PI / 2.0;
        plan.InitialGripper = 1.0;
        plan.BlockStart = a;
        plan.BlockStartPlace = "A";
        Add(plan, low, 1.0, "uzanıyor", 1.0, false, false);
        Add(plan, low, 0.5, "kavrıyor", 0.0, true, false);
        Add(plan, high, 1.0, "kaldırıyor", 0.0, true, false);
        Add(plan, rise, 0.8, "yükseliyor", 0.0, true, false).PitchRad = ReleasePitchRad;
        Add(plan, above, 1.0, "kutuya taşıyor", 0.0, true, true);
        Add(plan, release, 0.4, "kutuya iniyor", 0.0, true, false);
        Add(plan, release, 0.5, "kutunun üstünde nişan alıyor", 0.0, true, false);
        Add(plan, release, 0.4, "bırakıyor", 1.0, false, false).Place = "kutu";
        Add(plan, above, 0.5, "kalkıyor", 1.0, false, false);
        double back = 1.0 - 0.05 / r;   // tabana doğru 5 cm
        Add(plan, new Point3(above.X * back, above.Y * back, above.Z), 0.5, "geri çekiliyor", 1.0, false, false);
        return plan;
    }

    /// <summary>
    /// Bırakma anında takım noktası, m: bloğun merkezi kutu ortasının üstünde, alt yüzü ağzın ClearanceM üstündedir.
    /// Blok takım ekseni boyunca d = (kavrama yüksekliği − yarı kenar) uzaktadır; eksen 45° eğik olduğundan takım
    /// noktası bloktan tabana doğru d·cos ψ geri ve d·sin ψ yukarıdadır.
    /// </summary>
    public static Point3 ReleaseToolPoint(DropBox box)
    {
        double d = PickPlacePlan.LowZM - DroppedBlock.HalfM;
        double angle = Math.Atan2(box.Center.Y, box.Center.X);
        double blockZ = box.RimZ + ClearanceM + DroppedBlock.HalfM;
        double back = d * Math.Cos(ReleasePitchRad);
        return new Point3(box.Center.X - back * Math.Cos(angle), box.Center.Y - back * Math.Sin(angle),
            blockZ + d * Math.Sin(ReleasePitchRad));
    }

    /// <summary>
    /// Kutunun üstüne gelirken takım noktasının yüksekliği, m: kutu ağzı + pay + 45° eğik tutucuda en alçak noktanın
    /// (blok ya da parmak) takım noktasının altındaki uzaklığı.
    /// </summary>
    public static double AboveToolZ(DropBox box)
    {
        double below = Math.Max(SafeHeight.BlockBelowToolM(ReleasePitchRad), SafeHeight.GripperBelowToolM(ArmParameters.Default(), ReleasePitchRad));
        return SafeHeight.ToolZ(box.RimZ, below);
    }

    private static PlanSegment Add(SegmentPlan plan, Point3 end, double durationS, string phase, double gripper, bool carrying, bool polar)
    {
        PlanSegment s = new PlanSegment(end, durationS, phase, gripper, carrying, false, polar);
        plan.Segments.Add(s);
        return s;
    }
}
