using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Tasks;

/// <summary>Reçel hattı bacağının yolu (takım noktası) ve aşama bilgisi.</summary>
public partial class ConveyorTask
{
    private const int ReleaseSegment = 4;          // kaldırmadan sonraki parçalardan "bırakıyor"un sırası
    private const int ExitSegment = 6;             // ... "koliden çekiliyor"un sırası
    private const double ExitStartS = 4.9;         // kaldırmanın bitişinden koliden çekilmenin başına: 0,6 + 1,0 + 0,8 + 1,0 + 0,5 + 1,0 s
    private const double ExitS = 0.8;              // koliden çekilme süresi

    /// <summary>
    /// t anında takım noktasının olması gereken yer, m. Bekleme noktası: kavrama yerinden bloğun inme süresinde
    /// aldığı yol kadar yukarıda (y_bekle = bloğun yetişmenin sonundaki yeri); böylece kol yetişirken çok az yol alır.
    /// </summary>
    public Point3 PointAt(double t)
    {
        double catchStart = approachS + WaitS, descend = catchStart + CatchUpS, grasp = GraspStartS;
        double waitY = BlockY(descend), high = HoverZM, low = GraspZM;
        if (t < catchStart)
            return new Point3(BeltX, waitY, high);
        if (t < descend)
            return new Point3(BeltX, waitY + SegmentPlan.Smooth((t - catchStart) / CatchUpS) * (BlockY(t) - waitY), high);
        if (t < grasp)
            return new Point3(BeltX, BlockY(t), high + (low - high) * SegmentPlan.Smooth((t - descend) / DescendS));
        if (t < grasp + GraspS)
            return new Point3(BeltX, BlockY(t), low);
        if (t < LiftEndS)
            return LiftPoint(t);
        return TailPoint(t);
    }

    // Kaldırma: blokla aynı hızdan durmaya yumuşakça (y = y_dur + (1 − S)(y_blok − y_dur)) ve bekleme yüksekliğine.
    private Point3 LiftPoint(double t)
    {
        double s = (t - (GraspStartS + GraspS)) / LiftS, m = SegmentPlan.Smooth(s);
        double stopY = BlockY(GraspStartS + GraspS) - speed * LiftS / 2.0;
        double y = stopY + (1.0 - m) * (BlockY(t) - stopY);
        return new Point3(BeltX, y, GraspZM + (HoverZM - GraspZM) * m);
    }

    // Kaldırmadan sonra sabit parçalar: bandın üstünde, raylar arasında kalarak kavrama noktasına dönüp rayların
    // güvenli yüksekliğine çık, sıranın yayına taşı, bölmenin üstüne geç, dikey indir, bırak, dikey kalk, koliden
    // çekil; son noktada durur (sonraki bacak banda oradan döner).
    private Point3 TailPoint(double t)
    {
        double tau = t - LiftEndS;
        for (int k = 0; k < tail.Segments.Count; k++)
        {
            if (tau < tail.Segments[k].DurationS)
                return tail.PointOn(k, tau / tail.Segments[k].DurationS);
            tau -= tail.Segments[k].DurationS;
        }
        return tail.Segments[tail.Segments.Count - 1].End;
    }

    private SegmentPlan BuildTail()
    {
        Point3 a = drop, gate = Gate(drop);
        double place = GraspZM + JamPackingTask.CrateFloorM;   // kavanozun altı koli tabanında
        SegmentPlan p = new SegmentPlan();
        p.Start = LiftPoint(LiftEndS);
        p.PitchRad = Math.PI / 2.0;
        p.Segments.Add(new PlanSegment(new Point3(BeltX, CatchYM, LiftZM), 0.6, "raylardan yükseliyor", 0.0, true, false, false));
        p.Segments.Add(new PlanSegment(gate, 1.0, "koliye taşıyor", 0.0, true, false, true));
        p.Segments.Add(new PlanSegment(new Point3(a.X, a.Y, CarryZM), 0.8, "bölmenin üstüne geçiyor", 0.0, true, false, true));
        p.Segments.Add(new PlanSegment(new Point3(a.X, a.Y, place), 1.0, "koliye yerleştiriyor", 0.0, true, false, false));
        p.Segments.Add(new PlanSegment(new Point3(a.X, a.Y, place), 0.5, "bırakıyor", 0.0, false, false, false));
        p.Segments.Add(new PlanSegment(new Point3(a.X, a.Y, CarryZM), 1.0, "geri çekiliyor", 0.0, false, false, false));
        p.Segments.Add(new PlanSegment(gate, ExitS, "koliden çekiliyor", ReleaseOpening, false, false, true));
        return p;
    }

    /// <summary>
    /// Bölmenin giriş noktası, m: bölmeyle aynı yarıçapta (aynı yaydaki bölmeler aynı yarıçaptadır), kolinin bant
    /// yanındaki duvarının dışında; kavanozun kenarı duvardan en az <see cref="SafeHeight.MarginM"/> uzakta. Kol buraya
    /// taşıma yüksekliğinde gelir, yay boyunca bölmenin üstüne geçer; böylece kavanoz yalnız duvarın üstünden geçer.
    /// </summary>
    public static Point3 Gate(Point3 cell)
    {
        double a = JamPackingTask.CrateAngleRad, r = Math.Sqrt(cell.X * cell.X + cell.Y * cell.Y);
        double side = JamPackingTask.CellPitchM + JamPackingTask.CrateBoardM / 2.0 + JamPackingTask.JarRadiusM + SafeHeight.MarginM;
        double phi = a - Math.Asin(Math.Min(1.0, side / r));
        return new Point3(r * Math.Cos(phi), r * Math.Sin(phi), CarryZM);
    }

    // Kaldırmadan sonraki parçanın sırası (yoksa −1).
    private int TailIndex(double t)
    {
        double tau = t - LiftEndS;
        for (int k = 0; tau >= 0.0 && k < tail.Segments.Count; k++)
        {
            if (tau < tail.Segments[k].DurationS)
                return k;
            tau -= tail.Segments[k].DurationS;
        }
        return tau >= 0.0 ? tail.Segments.Count : -1;
    }

    /// <summary>Görev aşaması.</summary>
    public string PhaseAt(double t)
    {
        if (t < approachS) return approachFromS > 0.0 ? "banda dönüyor" : "başlangıç noktasına gidiyor";
        if (t < approachS + WaitS) return "kavanozu bekliyor";
        if (t < approachS + WaitS + CatchUpS) return "kavanoza yetişiyor";
        if (t < GraspStartS) return "kavanozla birlikte iniyor";
        if (t < GraspStartS + GraspS) return "kapağından kavrıyor";
        if (t < LiftEndS) return "kaldırıyor";
        int k = TailIndex(t);
        return k < tail.Segments.Count ? tail.Segments[k].Phase : "bitti";
    }

    /// <summary>
    /// Tutucu: banda dönerken yarı açıklıktan tam açılır, kavrayınca kapanır; bölmede bırakırken ve kalkarken kapalı
    /// kalır, koliden çekilirken yarıya açılır (açık parmaklar komşu kavanozlara yaklaşmasın).
    /// </summary>
    public double GripperOpeningAt(double t)
    {
        if (t < approachS && approachFromS > 0.0)
            return ReleaseOpening + (1.0 - ReleaseOpening) * SegmentPlan.Smooth((t - approachFromS) / (approachS - approachFromS));
        if (t < GraspStartS) return 1.0;
        if (t < GraspStartS + GraspS) return 1.0 - SegmentPlan.Smooth((t - GraspStartS) / GraspS);
        int k = TailIndex(t);
        return k == ExitSegment ? ReleaseOpening * SegmentPlan.Smooth((t - LiftEndS - ExitStartS) / ExitS)
            : k > ExitSegment ? ReleaseOpening : 0.0;
    }

    /// <summary>Kavanoz kavramanın başından bölmede bırakılana dek tutucudadır (yakalama başarılıysa; bkz. ConveyorCatch).</summary>
    public bool CarryingAt(double t)
    {
        return t >= GraspStartS && TailIndex(t) < ReleaseSegment;
    }

    /// <summary>Bu görevde kalem yoktur.</summary>
    public bool DrawingAt(double t) { return false; }

    /// <summary>Kavanozun yeri: kavranana dek bantta, bırakıldıktan sonra bölmesinde.</summary>
    public Point3 BlockPositionAt(double t)
    {
        if (t < GraspStartS)
            return new Point3(BeltX, BlockY(t), 0.0);
        return drop;
    }

    /// <summary>Kavanozun yeri sözle.</summary>
    public string BlockPlaceAt(double t)
    {
        if (t < GraspStartS) return "bantta";
        return CarryingAt(t) ? "tutucuda" : "kolide";
    }
}
