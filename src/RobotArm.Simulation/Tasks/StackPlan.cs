using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Blokları üst üste dizme planı: üç blok sol tarafta üç alanda (13 cm; +10°, +45°, +80°) durur; kol onları sırayla
/// kule alanına (13 cm, −40°) taşıyıp üst üste koyar. Her bacakta: uzan (dikey), kavra, kaldır (dikey), kuleye taşı,
/// yerleştir (dikey; bir blok yüksekliği yukarıda), bırak, geri çekil (dikey). Yükseklikler sahneden hesaplanır
/// (<see cref="SafeHeight"/>): taşınan bloğun altı kulenin o anki tepesinden, boş tutucunun parmak uçları kulenin ve
/// bloklarının tepesinden en az 2 cm yukarıda geçer. Alanlar 13 cm'dedir, çünkü üçüncü blok iki bloklu kulenin üstünden
/// dik tutucuyla ancak bu yakınlıkta taşınabilir (17 cm'de dik tutucu en çok 99 mm'ye çıkar). Tutucu bloklara az açık
/// iner: kapalı parmakların arası bile bloktan geniştir, tam açık parmak komşu bloğa yaklaşırdı.
/// </summary>
public static class StackPlan
{
    /// <summary>Blok sayısı.</summary>
    public const int Count = 3;

    /// <summary>Alanların ve kulenin tabana yatay uzaklığı, m.</summary>
    public const double SpotRadiusM = 0.13;

    /// <summary>Kulenin açısı, rad (−40°, B alanının yönü).</summary>
    public const double TowerAngleRad = -40.0 * Math.PI / 180.0;

    /// <summary>Tutucunun bloklara inerken ve bıraktıktan sonraki açıklığı (0..1).</summary>
    public const double ApproachOpening = 0.2;

    private static readonly double[] SourceAnglesDeg = { 10.0, 45.0, 80.0 };

    // Alanların yarıçapında dik tutucunun erişebildiği en yüksek nokta, 2 mm payla (bir kez hesaplanır).
    private static readonly Lazy<double> MaxEmptyZ = new Lazy<double>(
        () => SafeHeight.MaxUprightToolZ(RobotArm.Simulation.Model.ArmParameters.Default(), SpotRadiusM) - 0.002);

    /// <summary>k. bloğun ilk yeri (masada, z = 0), m.</summary>
    public static Point3 Source(int k)
    {
        double a = SourceAnglesDeg[k] * Math.PI / 180.0;
        return new Point3(SpotRadiusM * Math.Cos(a), SpotRadiusM * Math.Sin(a), 0.0);
    }

    /// <summary>Kulenin yeri (masada), m.</summary>
    public static Point3 Tower()
    {
        return new Point3(SpotRadiusM * Math.Cos(TowerAngleRad), SpotRadiusM * Math.Sin(TowerAngleRad), 0.0);
    }

    /// <summary>k. bloğu taşırken takım noktasının yüksekliği, m: kulede k blok var, taşınan bloğun altı onun 2 cm üstünde.</summary>
    public static double CarryZM(int k)
    {
        return SafeHeight.ToolZ(k * PickPlacePlan.BlockSizeM, SafeHeight.BlockBelowToolM(Math.PI / 2.0));
    }

    /// <summary>
    /// Boş tutucunun yüksekliği, m: kulede n blok varken parmak uçları kulenin ve masadaki blokların tepesinin 2 cm
    /// üstünde. Son bacaktan sonra kol kulenin üstünde durur; bu yükseklik erişilemiyorsa erişilebilen en yüksek nokta.
    /// </summary>
    public static double EmptyZM(int n)
    {
        double z = SafeHeight.ToolZ(Math.Max(n, 1) * PickPlacePlan.BlockSizeM, SafeHeight.EmptyBelowToolM);
        return Math.Min(z, MaxEmptyZ.Value);
    }

    /// <summary>Planı kurar.</summary>
    public static SegmentPlan Create()
    {
        SegmentPlan plan = new SegmentPlan();
        plan.Start = At(Source(0), EmptyZM(0));
        plan.PitchRad = Math.PI / 2.0;
        plan.InitialGripper = ApproachOpening;
        Point3 tower = Tower();
        double a = ApproachOpening;
        for (int k = 0; k < Count; k++)
        {
            Point3 src = Source(k);
            double placeZ = PickPlacePlan.LowZM + k * PickPlacePlan.BlockSizeM, carry = CarryZM(k);
            if (k > 0)
                Add(plan, At(src, EmptyZM(k)), 1.6, "sonraki bloğa gidiyor", a, false, true);
            Add(plan, At(src, PickPlacePlan.LowZM), 1.0, "uzanıyor", a, false, false);
            Add(plan, At(src, PickPlacePlan.LowZM), 0.5, "kavrıyor", 0.0, true, false);
            Add(plan, At(src, carry), 1.0, "kaldırıyor", 0.0, true, false);
            Add(plan, At(tower, carry), 2.0, "kuleye taşıyor", 0.0, true, true);
            Add(plan, At(tower, placeZ), 1.0, "yerleştiriyor", 0.0, true, false);
            Add(plan, At(tower, placeZ), 0.5, "bırakıyor", a, false, false);
            Add(plan, At(tower, EmptyZM(k + 1)), 1.0, "geri çekiliyor", a, false, false);
        }
        return plan;
    }

    /// <summary>
    /// t anında hangi bloğun bacağındayız (0..Count−1): bacak k, "kavrıyor" parçasıyla başlar ve bir sonraki
    /// bloğun "kavrıyor" parçasına dek sürer. Yaklaşma sırasında 0.
    /// </summary>
    public static int LegAt(SegmentPlan plan, double approachS, double t)
    {
        double tau = t - approachS, sum = 0.0;
        int leg = 0, grasps = 0;
        for (int k = 0; k < plan.Segments.Count && sum <= tau; k++)
        {
            if (plan.Segments[k].Phase == "kavrıyor")
            {
                leg = grasps;
                grasps++;
            }
            sum += plan.Segments[k].DurationS;
        }
        return leg;
    }

    /// <summary>
    /// t anında tutucunun ilgilendiği blok (0..Count−1): bacak k, bir önceki bacağın "geri çekiliyor" parçası bitince
    /// başlar, kendi "geri çekiliyor" parçası bitince biter. Çarpışma denetimi bu bloğu kavranacak nesne sayar.
    /// </summary>
    public static int TargetAt(SegmentPlan plan, double approachS, double t)
    {
        double sum = approachS;
        int done = 0;
        foreach (PlanSegment seg in plan.Segments)
        {
            sum += seg.DurationS;
            if (seg.Phase == "geri çekiliyor" && sum <= t)
                done++;
        }
        return Math.Min(done, Count - 1);
    }

    private static Point3 At(Point3 spot, double z)
    {
        return new Point3(spot.X, spot.Y, z);
    }

    private static void Add(SegmentPlan plan, Point3 end, double durationS, string phase, double gripper, bool carrying, bool polar)
    {
        plan.Segments.Add(new PlanSegment(end, durationS, phase, gripper, carrying, false, polar));
    }
}
