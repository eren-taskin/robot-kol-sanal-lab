using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Görevin kolun yapabileceği bir görev olup olmadığını denetler; yapamıyorsa nedenini sayılarla anlatır (ör. "blok
/// tabandan 320 mm uzakta, kol dik tutucuyla en çok 262 mm'ye uzanır"). Sıfırla bu denetimi geçemeyen görevi
/// başlatmaz; arayüz nedeni görev sayfasında ve sahnenin üstünde gösterir.
/// </summary>
public static partial class TaskFeasibility
{
    /// <summary>Bloğun başlangıç yeri ile B alanı arasındaki en kısa uzaklık, m (bloklar üst üste binmesin).</summary>
    public const double MinSpotGapM = 0.045;

    /// <summary>Bloğun ortasının tabanın eksenine en yakın uzaklığı, m: taban gövdesi ≈ 35 mm yarıçaplıdır, blok ve parmaklar da yer kaplar.</summary>
    public const double BaseClearanceM = 0.07;

    private const double ScanStepM = 0.005;   // en yüksek kaide ve engel aranırken adım

    /// <summary>Görev yapılabiliyorsa boş metin, yapılamıyorsa Türkçe neden (Dünya yerçekimi, uçta ek yük yok).</summary>
    public static string Explain(ClosedLoopSettings c, ArmParameters p)
    {
        return Explain(c, p, 9.81, 0.0);
    }

    /// <summary>Görevin yapılabilirliği: önce yer ve erişim, sonra taşınan yükün motorlara ağırlığı.</summary>
    public static string Explain(ClosedLoopSettings c, ArmParameters p, double gravityMps2, double payloadKg)
    {
        string where = Geometry(c, p);
        return where.Length > 0 ? where : LoadProblem(c, p, gravityMps2, payloadKg);
    }

    // Yer ve erişim denetimleri (göreve göre).
    private static string Geometry(ClosedLoopSettings c, ArmParameters p)
    {
        if (c.Task == TaskKind.Cartesian)
            return CartesianProblem(c, p);
        if (c.Task == TaskKind.PickPlace)
            return BlockStartProblem(c, p, PickPlacePlan.SpotB(), MinSpotGapM, "B alanına");
        if (c.Task == TaskKind.BoxDrop)
        {
            DropBox box = BoxDropPlan.BoxAt(c.BoxPedestalM);
            string e = BlockStartProblem(c, p, box.Center, box.OuterHalfM + DroppedBlock.HalfM + 0.01, "kutuya");
            return e.Length > 0 ? e : BoxProblem(c, p);
        }
        if (c.Task == TaskKind.Obstacle && c.AvoidObstacle)
            return ObstacleProblem(c, p);
        return "";
    }

    /// <summary>
    /// Bloğu dik tutucuyla kavrayıp taşıyabildiği yatay uzaklık aralığı, m (kavrama ve taşıma yüksekliklerinin ikisinde
    /// de erişilebilen); aralık yoksa false.
    /// </summary>
    public static bool GraspRange(ArmParameters p, out double rMin, out double rMax)
    {
        bool ok = Reach.RadialRange(p, PickPlacePlan.LowZM, PickPlacePlan.HighZM, Math.PI / 2.0, out rMin, out rMax);
        rMin = Math.Max(rMin, BaseClearanceM);   // daha yakında tutucu ve blok tabanın gövdesine çarpar
        return ok && rMin <= rMax;
    }

    // Bloğun yeri: kolun dik tutucuyla kavrayabildiği halkanın içinde mi, bırakılacak yerden yeterince uzak mı.
    private static string BlockStartProblem(ClosedLoopSettings c, ArmParameters p, Point3 other, double gap, string otherName)
    {
        Point3 a = c.BlockStart();
        double r = Reach.RadiusOf(a), rMin, rMax;
        if (!GraspRange(p, out rMin, out rMax))
            return "Kol bloğu dik tutucuyla hiçbir yerde kavrayamıyor: kol ölçülerini ve eklem sınırlarını denetleyin.";
        if (r < rMin)
            return "Blok tabana çok yakın: tabandan " + Mm(r) + " mm uzakta. Kol bloğu dik tutucuyla ancak " + Mm(rMin)
                + "–" + Mm(rMax) + " mm arasında kavrayabilir (daha yakında tutucu tabanın gövdesine çarpar).";
        if (r > rMax)
            return "Kol bloğa uzanamıyor: blok tabandan " + Mm(r) + " mm uzakta, kol dik tutucuyla en çok " + Mm(rMax)
                + " mm'ye erişir (kavrama aralığı " + Mm(rMin) + "–" + Mm(rMax) + " mm).";
        double dx = a.X - other.X, dy = a.Y - other.Y, d = Math.Sqrt(dx * dx + dy * dy);
        if (d < gap)
            return "Blok " + otherName + " çok yakın (" + Mm(d) + " mm): aralarında en az " + Mm(gap) + " mm olmalı.";
        return "";
    }

    // Kutu: plan kurulamıyorsa kaidenin en çok ne kadar yüksek olabileceği aranır.
    private static string BoxProblem(ClosedLoopSettings c, ArmParameters p)
    {
        if (BoxPlanOk(p, c.BoxPedestalM, c.BlockStart(), c.PlanApproachS))
            return "";
        double best = double.NaN;
        for (double h = 0.0; h <= 0.3 + 1e-9; h += ScanStepM)
        {
            if (BoxPlanOk(p, h, c.BlockStart(), c.PlanApproachS))
                best = h;
        }
        return double.IsNaN(best)
            ? "Kol bloğu bu yerden kutuya hiçbir kaide yüksekliğinde götüremiyor."
            : "Kutu çok yüksek: kaide " + Mm(c.BoxPedestalM) + " mm iken kol bloğu kutunun ağzına uzatamıyor; 45° eğik tutucuyla "
                + "en çok " + Mm(best) + " mm'lik kaidedeki kutuya bırakabilir.";
    }

    private static bool BoxPlanOk(ArmParameters p, double pedestalM, Point3 start, double approachS)
    {
        SegmentPlan plan = BoxDropPlan.Create(BoxDropPlan.BoxAt(pedestalM), start);
        return new SegmentPlanTask(p, new double[4], plan, approachS).Validate().Length == 0;
    }

    // Engel: kol bloğu engelin üstünden aşıramıyorsa aşabileceği en yüksek engel aranır.
    private static string ObstacleProblem(ClosedLoopSettings c, ArmParameters p)
    {
        if (ObstaclePlanOk(p, c.ObstacleHeightM, c.PlanApproachS))
            return "";
        double best = double.NaN;
        for (double h = 0.0; h <= 0.3 + 1e-9; h += ScanStepM)
        {
            if (ObstaclePlanOk(p, h, c.PlanApproachS))
                best = h;
        }
        return double.IsNaN(best)
            ? "Kol bloğu engelin üstünden hiçbir yükseklikte aşıramıyor."
            : "Engel çok yüksek: " + Mm(c.ObstacleHeightM) + " mm'lik engelin üstünden blok aşırılamıyor; kol en çok "
                + Mm(best) + " mm'lik engeli aşabilir (ya da kaçınmayı kapatın: kol çarpar).";
    }

    private static bool ObstaclePlanOk(ArmParameters p, double heightM, double approachS)
    {
        SegmentPlan plan = ObstaclePlan.Create(heightM, true);
        return new SegmentPlanTask(p, new double[4], plan, approachS).Validate().Length == 0;
    }

    private static string Mm(double m)
    {
        return Math.Round(m * 1000.0).ToString("0", System.Globalization.CultureInfo.InvariantCulture);
    }
}
