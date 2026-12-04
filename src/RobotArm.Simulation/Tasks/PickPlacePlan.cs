using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// A→B taşıma (al-bırak) planı: blok A alanındadır; kol uzanır, kavrar, kaldırır, B'ye taşır, indirir, bırakır,
/// geri çekilir; sonra bloğu aynı yoldan A'ya geri getirir ve döngü sürer. Takım dik aşağı bakar (ψ = 90°).
/// Alanlar OpenMANIPULATOR-X'in erişim alanına göre seçilmiştir: tabandan 17 cm uzakta, ±40° yanlarda.
/// </summary>
public static class PickPlacePlan
{
    /// <summary>Alanların tabana yatay uzaklığı, m.</summary>
    public const double SpotRadiusM = 0.17;

    /// <summary>Alanların ileri eksenden açısı, rad (A: +40°, B: −40°).</summary>
    public const double SpotAngleRad = 40.0 * Math.PI / 180.0;

    /// <summary>Önerilen taşıma yüksekliği (takım noktası), m; plan bundan ve güvenli yükseklikten büyüğünü kullanır (<see cref="TravelZM"/>).</summary>
    public const double HighZM = 0.09;

    /// <summary>Kavrama yüksekliği (takım noktası), m: parmak uçları masanın en az 10 mm üstünde kalır.</summary>
    public const double LowZM = GripperGeometry.FingertipReachM + SafeHeight.MinClearanceM;

    /// <summary>Küp biçimli bloğun kenar uzunluğu, m.</summary>
    public const double BlockSizeM = 0.025;

    /// <summary>
    /// Taşıma ve geri çekilme yüksekliği, m: önerilen yükseklik ile sahneden hesaplanan güvenli yüksekliklerin en büyüğü
    /// (blok taşırken yolda masadan başka nesne yok; boş tutucu bıraktığı bloğun tepesinden kalkar).
    /// </summary>
    public static double TravelZM()
    {
        double carrying = SafeHeight.ToolZ(0.0, SafeHeight.BlockBelowToolM(Math.PI / 2.0));
        double empty = SafeHeight.ToolZ(BlockSizeM, SafeHeight.EmptyBelowToolM);
        return Math.Max(HighZM, Math.Max(carrying, empty));
    }

    /// <summary>A alanının ortası (masada, z = 0), m.</summary>
    public static Point3 SpotA() { return Spot(SpotAngleRad); }

    /// <summary>B alanının ortası (masada, z = 0), m.</summary>
    public static Point3 SpotB() { return Spot(-SpotAngleRad); }

    /// <summary>A→B ve B→A bacaklarından oluşan, başa dönen planı kurar (blok A alanında).</summary>
    public static SegmentPlan Create()
    {
        return Create(SpotA());
    }

    /// <summary>Blok a noktasındayken (masada, m) planı kurar: a'dan B'ye taşır, sonra geri getirir.</summary>
    public static SegmentPlan Create(Point3 a)
    {
        Point3 b = SpotB();
        SegmentPlan plan = new SegmentPlan();
        plan.Start = At(a, TravelZM());
        plan.PitchRad = Math.PI / 2.0;
        plan.ElbowUp = true;
        plan.Loop = true;
        plan.InitialGripper = 1.0;
        plan.BlockStart = a;
        plan.BlockStartPlace = "A";
        AddLeg(plan, a, b, "B");
        AddLeg(plan, b, a, "A");
        return plan;
    }

    // Bir bacak: from'dan bloğu alıp to'ya bırakır, sonra to'nun üstünde kısa bir süre bekler.
    private static void AddLeg(SegmentPlan plan, Point3 from, Point3 to, string toName)
    {
        Add(plan, At(from, LowZM), 1.0, "uzanıyor", 1.0, false, false);
        Add(plan, At(from, LowZM), 0.5, "kavrıyor", 0.0, true, false);
        Add(plan, At(from, TravelZM()), 1.0, "kaldırıyor", 0.0, true, false);
        Add(plan, At(to, TravelZM()), 2.0, "taşıyor", 0.0, true, true);
        Add(plan, At(to, LowZM), 1.0, "indiriyor", 0.0, true, false);
        plan.Segments[plan.Segments.Count - 1].Place = toName;
        Add(plan, At(to, LowZM), 0.5, "bırakıyor", 1.0, false, false);
        Add(plan, At(to, TravelZM()), 1.0, "geri çekiliyor", 1.0, false, false);
        Add(plan, At(to, TravelZM()), 0.4, "bekliyor", 1.0, false, false);
    }

    private static void Add(SegmentPlan plan, Point3 end, double durationS, string phase, double gripper, bool carrying, bool polar)
    {
        plan.Segments.Add(new PlanSegment(end, durationS, phase, gripper, carrying, false, polar));
    }

    private static Point3 Spot(double angle)
    {
        return new Point3(SpotRadiusM * Math.Cos(angle), SpotRadiusM * Math.Sin(angle), 0.0);
    }

    private static Point3 At(Point3 spot, double z)
    {
        return new Point3(spot.X, spot.Y, z);
    }
}
