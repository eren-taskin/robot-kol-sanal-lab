using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Reçel hattının bir bacağı (bir kavanoz): kavanoz ileri eksene paralel bir bant üstünde (x = 19 cm) +y'den −y'ye sabit
/// hızla akar. Kol bandın üstünde bekler, kavanoza yetişip hızını eşler (y = y_bekle + S(s)·(y_kavanoz(t) − y_bekle), S
/// beşinci derece zaman ölçeklemesi), onunla birlikte iner, kavanozu kapağından kavrar, yavaşlayarak kaldırır ve kolideki
/// bölmesine dik olarak indirir. Kapaktan tutulduğu için parmak uçları koli duvarlarının ve komşu kavanozların üstünde
/// kalır. Referans her an ters kinematikle bulunur; hız ve ivme merkezî farkla.
/// </summary>
public partial class ConveyorTask : IReferenceTask, ITaskStatus
{
    /// <summary>Bandın x konumu, m (kapaktan kavrama yüksekliğinde 100 mm/s bantta da erişilsin diye 17 cm).</summary>
    public const double BeltX = 0.17;

    /// <summary>OpenMANIPULATOR-X'in parmak uçları takım noktasının bu kadar ötesindedir, m (parmak parçasının ölçüsü).</summary>
    public const double FingertipReachM = GripperGeometry.FingertipReachM;

    /// <summary>Parmakların kavanozun tepesinden aşağı sardığı boy, m: kapak (7 mm) ve boyun.</summary>
    public const double LidGripM = 0.010;

    /// <summary>Kavanoz masadayken (alt yüzü z = 0) onu kapağından kavrayan takım noktasının yüksekliği, m.</summary>
    public const double GraspZM = JamPackingTask.JarHeightM - LidGripM + FingertipReachM;

    /// <summary>Bandın üstünde bekleme ve yetişme yüksekliği (takım noktası), m: parmak uçları kapağın 6 mm üstünde.</summary>
    public const double HoverZM = JamPackingTask.JarHeightM + FingertipReachM + 0.006;

    /// <summary>Kayışın yarı genişliği ve üst yüzü, m (Belt3D aynı ölçülerle çizer).</summary>
    public const double BeltHalfWidthM = 0.035, BeltTopM = 0.0008;

    /// <summary>Yan rayların genişliği ve yüksekliği, m; rayın ortası kayış kenarının RailGapM dışında.</summary>
    public const double RailWidthM = 0.006, RailHeightM = 0.012, RailGapM = 0.004;

    /// <summary>Uç merdanelerinin yarıçapı ve eksen yüksekliği, m.</summary>
    public const double RollerRadiusM = 0.008, RollerZM = 0.008;

    /// <summary>
    /// Taşıma yüksekliği (takım noktası), m, sahneden: kavanozun altı koli duvarlarının <see cref="SafeHeight.MarginM"/>
    /// üstünden geçer. Kavanoz yolunda dolu bölme olmaz (bölmelerin sırası, bkz. JamPackingTask.Cell).
    /// </summary>
    public const double CarryZM = JamPackingTask.CrateWallM + SafeHeight.MarginM + GraspZM;

    /// <summary>
    /// Raylardan geçiş yüksekliği (takım noktası), m: kavanozun altı bant raylarının 2 cm üstünde. Kol bu yüksekliğe
    /// bandın üstünde, kavrama noktasında çıkar (hızlı bantta kavanozun durduğu yer dik tutucuyla bu kadar yükselemez).
    /// </summary>
    public const double LiftZM = RailHeightM + SafeHeight.MarginM + GraspZM;

    /// <summary>
    /// Koliden çekilirken açılan parmakların açıklığı (0..1). Parmaklar bırakırken ve dikey kalkarken kapalı kalır
    /// (kapalı parmakların arası kapaktan geniştir; açılsalar komşu kavanoza 10 mm'den çok yaklaşırlardı), komşu
    /// kavanozların üstüne çıkınca yarıya açılır.
    /// </summary>
    public const double ReleaseOpening = 0.5;

    /// <summary>Bloğun kavrandığı y konumu, m: hep kolun tam önünde; bloğun banttaki ilk yeri bant hızından bulunur.</summary>
    public const double CatchYM = 0.0;

    /// <summary>Bandın bittiği y konumu, m (blok buradan düşer).</summary>
    public const double EndY = -0.22;

    /// <summary>Aşama süreleri, s: bekleme payı, yetişme, inme, kavrama, kaldırma.</summary>
    public const double WaitS = 0.5, CatchUpS = 1.0, DescendS = 0.8, GraspS = 0.4, LiftS = 0.8;

    private const double DerivativeStepS = 1e-4;

    private readonly ArmParameters parameters;
    private readonly double speed;          // bant hızı, m/s
    private readonly double approachS;      // başlangıç duruşuna yaklaşma süresi, s
    private readonly QuinticTask approach;
    private readonly SegmentPlan tail;      // kaldırmadan sonraki sabit parçalar (A'ya taşı, indir, bırak, geri çekil)
    private readonly Point3 drop;           // kavanozun konduğu bölmenin ortası (masada), m
    private readonly double approachFromS;  // kolun bekleme noktasına doğru yola çıktığı an, s
    private double[] lastQ;

    /// <summary>
    /// Bacağı kurar: kol approachFromS anında start duruşundan yola çıkar, approachS anında bekleme noktasına varır;
    /// yakaladığı kavanozu drop bölmesine (masada, m) koyar. Kavrama anı ve kavanozun banttaki yeri bant hızından bulunur.
    /// </summary>
    public ConveyorTask(ArmParameters parameters, double[] start, double beltSpeedMps, double approachFromS, double approachS, Point3 drop)
    {
        this.parameters = parameters;
        speed = beltSpeedMps;
        this.approachS = approachS;
        this.drop = drop;
        this.approachFromS = approachFromS;
        GraspStartS = approachS + WaitS + CatchUpS + DescendS;
        StartY = CatchYM + speed * GraspStartS;   // blok kavrama anında tam kolun önüne gelsin
        lastQ = (double[])start.Clone();
        tail = BuildTail();
        double[] wait = Solve(PointAt(approachS));
        approach = new QuinticTask(start, wait ?? start, approachFromS, approachS - approachFromS);
    }

    /// <summary>Kavramanın başladığı an (tutucu bloğun üstünde en alçakta), s.</summary>
    public double GraspStartS { get; }

    /// <summary>Bloğun banttaki ilk y konumu, m (bant hızına bağlı).</summary>
    public double StartY { get; }

    /// <summary>Kaldırmanın bittiği an, s.</summary>
    public double LiftEndS { get { return GraspStartS + GraspS + LiftS; } }

    /// <summary>Bacağın toplam süresi, s (kol bölmenin üstüne çekilene dek).</summary>
    public double TotalS { get { return LiftEndS + tail.TotalDurationS(); } }

    /// <summary>Bantta akan kavanozun t anındaki y konumu, m.</summary>
    public double BlockY(double t)
    {
        return StartY - speed * t;
    }

    /// <summary>Bekleme noktasından kavrama ve kaldırmanın sonuna dek her noktayı ters kinematikle dener.</summary>
    public string Validate()
    {
        for (double t = approachS; t <= TotalS; t += 0.05)
        {
            if (Solve(PointAt(t)) == null)
                return "Bant bu hızda yakalanamıyor: kavanoz kolun erişim alanından çıkıyor (bant hızını düşürün).";
        }
        return "";
    }

    /// <summary>t anındaki referans: yaklaşma, sonra plan noktasının ters kinematiği (hız ve ivme merkezî farkla).</summary>
    public JointReference At(double t)
    {
        if (t < approachS)
            return approach.At(t);
        double d = DerivativeStepS;
        double[] qm = JointsAt(t - d), q0 = JointsAt(t), qp = JointsAt(t + d);
        JointReference r = new JointReference();
        for (int i = 0; i < 4; i++)
        {
            r.Q[i] = q0[i];
            r.Qd[i] = (qp[i] - qm[i]) / (2.0 * d);
            r.Qdd[i] = (qp[i] - 2.0 * q0[i] + qm[i]) / (d * d);
        }
        return r;
    }

    private double[] JointsAt(double t)
    {
        double[] q = Solve(PointAt(Math.Max(t, approachS)));
        if (q != null)
            lastQ = q;
        return lastQ;
    }

    private double[] Solve(Point3 p)
    {
        IkResult ik = InverseKinematics.Solve(parameters, p.X, p.Y, p.Z, Math.PI / 2.0, true, true);
        return ik.Success ? ik.Q : null;
    }
}
