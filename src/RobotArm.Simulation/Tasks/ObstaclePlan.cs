using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Engelden kaçınma planı: blok A'dan B'ye taşınır, aradaki yol (tabandan 17 cm uzaktaki yay) üstünde bir engel
/// durur. Kaçınma açıksa kol bloğu kaldırır, tutucuyu 45° eğerek engelin üstünden aşırır (blok ve parmaklar engelin
/// en az 2 cm üstünde kalır) ve B'ye iner. Kaçınma kapalıysa blok A→B taşımadaki gibi 9 cm yükseklikten düz taşınır:
/// engel bundan yüksekse blok ve tutucu engele çarpar (çarpışma denetimi bunu bildirir). Bu çarpışma öğretici
/// amaçla bilerek korunur.
/// </summary>
public static class ObstaclePlan
{
    /// <summary>Engelin yarı genişlikleri, m: yarıçap yönünde 3 cm, yay yönünde 2 cm.</summary>
    public const double HalfRadialM = 0.03, HalfTangentialM = 0.02;

    /// <summary>Aşırırken engelin iki yanında kalınan açı, rad (±20°).</summary>
    public const double SideAngleRad = 20.0 * Math.PI / 180.0;

    private const double TiltRad = Math.PI / 4.0;   // aşırırken takım eğimi

    /// <summary>Engel: A ile B'nin tam ortasında (ileri eksen üstünde, 17 cm), verilen yükseklikte (m).</summary>
    public static Obstacle Box(double heightM)
    {
        double r = PickPlacePlan.SpotRadiusM;
        return new Obstacle("engel", new Point3(r - HalfRadialM, -HalfTangentialM, 0.0), new Point3(r + HalfRadialM, HalfTangentialM, heightM));
    }

    /// <summary>Planı kurar: kaçınma açıksa engelin üstünden, kapalıysa düz.</summary>
    public static SegmentPlan Create(double heightM, bool avoid)
    {
        Point3 a = PickPlacePlan.SpotA(), b = PickPlacePlan.SpotB();
        SegmentPlan plan = new SegmentPlan();
        plan.Start = At(a, PickPlacePlan.TravelZM());
        plan.PitchRad = Math.PI / 2.0;
        plan.BlockStart = a;
        plan.BlockStartPlace = "A";
        Add(plan, At(a, PickPlacePlan.LowZM), 1.0, "uzanıyor", 1.0, false, false);
        Add(plan, At(a, PickPlacePlan.LowZM), 0.5, "kavrıyor", 0.0, true, false);
        Add(plan, At(a, PickPlacePlan.TravelZM()), 1.0, "kaldırıyor", 0.0, true, false);
        if (avoid)
        {
            double z = SafeToolZ(heightM);
            Add(plan, Over(SideAngleRad, z), 1.4, "engelin üstüne çıkıyor", 0.0, true, true).PitchRad = TiltRad;
            Add(plan, Over(-SideAngleRad, z), 1.4, "engelin üstünden geçiyor", 0.0, true, true);
            Add(plan, At(b, PickPlacePlan.TravelZM()), 1.4, "B'ye iniyor", 0.0, true, true).PitchRad = Math.PI / 2.0;
        }
        else
            Add(plan, At(b, PickPlacePlan.TravelZM()), 2.0, "taşıyor", 0.0, true, true);
        Add(plan, At(b, PickPlacePlan.LowZM), 1.0, "indiriyor", 0.0, true, false).Place = "B";
        Add(plan, At(b, PickPlacePlan.LowZM), 0.5, "bırakıyor", 1.0, false, false);
        Add(plan, At(b, PickPlacePlan.TravelZM()), 1.0, "geri çekiliyor", 1.0, false, false);
        return plan;
    }

    /// <summary>
    /// Aşırırken takım noktasının yüksekliği, m: sahneden hesaplanan güvenli yükseklik. Engelin tepesi + pay + 45° eğik
    /// tutucuda en alçak noktanın (blok ya da parmak) takım noktasının altındaki uzaklığı; taşıma yüksekliğinden az değil.
    /// </summary>
    public static double SafeToolZ(double heightM)
    {
        double below = Math.Max(SafeHeight.BlockBelowToolM(TiltRad), SafeHeight.GripperBelowToolM(ArmParameters.Default(), TiltRad));
        return Math.Max(PickPlacePlan.TravelZM(), SafeHeight.ToolZ(heightM, below));
    }

    // Engelin yanında, açısı verilen ve bloğu 17 cm yarıçapta tutan takım noktası (takım 45° eğik).
    private static Point3 Over(double angle, double z)
    {
        double d = PickPlacePlan.LowZM - DroppedBlock.HalfM;
        double r = PickPlacePlan.SpotRadiusM - d * Math.Cos(TiltRad);
        return new Point3(r * Math.Cos(angle), r * Math.Sin(angle), z);
    }

    private static Point3 At(Point3 spot, double z)
    {
        return new Point3(spot.X, spot.Y, z);
    }

    private static PlanSegment Add(SegmentPlan plan, Point3 end, double durationS, string phase, double gripper, bool carrying, bool polar)
    {
        PlanSegment s = new PlanSegment(end, durationS, phase, gripper, carrying, false, polar);
        plan.Segments.Add(s);
        return s;
    }
}
