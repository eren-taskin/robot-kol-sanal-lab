using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Basket atışı: kol topu tutarak kafasının arkasındaki kurulma duruşuna geçer, kısa bir süre nişan alır, sonra
/// eklem uzayında tek bir beşinci derece hareketle öne savrulur ve hareketin %35'inde topu bırakır (bu anda uç
/// noktası ileri ve yukarı ≈ 45° ile hareket eder). Savurma süresi T, kaynak referansın verdiği bırakma hızıyla
/// topun çemberin ortasından aşağı geçeceği biçimde ikili aramayla seçilir (hız ∝ 1/T). Gerçek atış, kontrolcünün
/// izleme hatası yüzünden bundan sapabilir: top kaçabilir.
/// </summary>
public class BasketballTask : IReferenceTask, ITaskStatus
{
    /// <summary>Savurmanın bırakma anına kadarki oranı (beşinci derece yörüngenin s değeri).</summary>
    public const double ReleaseFraction = 0.35;

    /// <summary>Kurulma duruşunda nişan alma süresi, s.</summary>
    public const double AimPauseS = 0.5;

    /// <summary>Eklemlerin en yüksek hızı, rad/s: XM430-W350'nin 12 V'taki yüksüz hızı (46 rpm).</summary>
    public const double MaxJointSpeedRadPerS = 4.8;

    /// <summary>Top tutulurken parmakların açıklığı (0..1): parmaklar 44 mm'lik topu sarar, içine gömülmez.</summary>
    public const double BallGripOpening = 0.62;

    private const double MaxThrowS = 2.0;   // ikili aramanın üst sınırı, s
    private const double GripReleaseS = 0.08;                // bırakınca parmakların açılma süresi, s

    /// <summary>Kurulma duruşu (kol geriye ve yukarı kurulmuş), rad.</summary>
    public static readonly double[] WindUpQ = { 0.0, -1.45, -1.2, -0.8 };

    /// <summary>Savurmanın bittiği duruş (takip hareketi), rad.</summary>
    public static readonly double[] FollowThroughQ = { 0.0, 0.0, 0.0, 0.6 };

    private readonly QuinticTask approach;
    private readonly QuinticTask swing;
    private readonly double approachS;

    /// <summary>Pota.</summary>
    public Hoop Hoop { get; }

    /// <summary>Savurma süresi T, s; pota erişilemiyorsa NaN.</summary>
    public double ThrowS { get; }

    /// <summary>Savurmanın başladığı an, s.</summary>
    public double ThrowStartS { get { return approachS + AimPauseS; } }

    /// <summary>Topun bırakıldığı an, s.</summary>
    public double ReleaseTimeS { get { return ThrowStartS + ReleaseFraction * ThrowS; } }

    /// <summary>Görevi 30 g'lık topla kurar.</summary>
    public BasketballTask(ArmParameters p, double[] start, Hoop hoop, double gravityMps2, double approachS)
        : this(p, start, hoop, gravityMps2, approachS, BasketBall.DefaultMassKg)
    {
    }

    /// <summary>Görevi kurar: savurma süresi pota, yerçekimi ve topun kütlesine (hava direnci) göre hesaplanır.</summary>
    public BasketballTask(ArmParameters p, double[] start, Hoop hoop, double gravityMps2, double approachS, double ballMassKg)
    {
        Hoop = hoop;
        this.approachS = approachS;
        ThrowS = SolveThrowDuration(p, hoop, gravityMps2, ballMassKg);
        approach = new QuinticTask(start, WindUpQ, 0.0, approachS);
        swing = new QuinticTask(WindUpQ, FollowThroughQ, ThrowStartS, double.IsNaN(ThrowS) ? 1.0 : ThrowS);
    }

    /// <summary>Pota erişilemiyorsa Türkçe neden, yoksa boş metin.</summary>
    public string Validate()
    {
        if (double.IsNaN(ThrowS))
            return "Pota bu uzaklık ve yükseklikte atışla erişilemiyor: eklemler en çok 4,8 rad/s dönebilir "
                + "(uzaklık 0,30–0,52 m, yükseklik 0,15–0,35 m deneyin).";
        return "";
    }

    /// <summary>t anındaki referans: savurma başlamadan yaklaşma (ve kurulma duruşunda bekleme), sonra savurma.</summary>
    public JointReference At(double t)
    {
        return t < ThrowStartS ? approach.At(t) : swing.At(t);
    }

    /// <summary>Görev aşaması.</summary>
    public string PhaseAt(double t)
    {
        if (t < approachS)
            return "atış duruşuna geçiyor";
        if (t < ThrowStartS)
            return "nişan alıyor";
        if (t < ReleaseTimeS)
            return "fırlatıyor";
        return t < ThrowStartS + ThrowS ? "takip hareketi" : "bekliyor";
    }

    /// <summary>Parmaklar topu bırakana dek topu sarar, bırakınca hızla tam açılır.</summary>
    public double GripperOpeningAt(double t)
    {
        double opening = (t - ReleaseTimeS) / GripReleaseS;
        return Math.Max(BallGripOpening, Math.Min(1.0, BallGripOpening + (1.0 - BallGripOpening) * opening));
    }

    /// <summary>Top bırakılana dek tutucudadır (tesisin yükü buna göre değişir).</summary>
    public bool CarryingAt(double t) { return t < ReleaseTimeS; }

    /// <summary>Bu görevde kalem yoktur.</summary>
    public bool DrawingAt(double t) { return false; }

    /// <summary>Bu görevde blok yoktur.</summary>
    public Point3 BlockPositionAt(double t) { return null; }

    /// <summary>Bu görevde blok yoktur.</summary>
    public string BlockPlaceAt(double t) { return ""; }

    /// <summary>
    /// Savurma süresini ikili aramayla bulur: referansın bırakma anındaki uç konumu ve hızıyla atılan top çember
    /// yüksekliğini aşağı doğru çemberin ortasında geçmelidir. Uzaklık T büyüdükçe azalır. Bulunamazsa NaN.
    /// </summary>
    public static double SolveThrowDuration(ArmParameters p, Hoop hoop, double gravityMps2)
    {
        return SolveThrowDuration(p, hoop, gravityMps2, BasketBall.DefaultMassKg);
    }

    /// <summary>Savurma süresi, topun kütlesiyle (hava direnci hesaba katılır).</summary>
    public static double SolveThrowDuration(ArmParameters p, Hoop hoop, double gravityMps2, double ballMassKg)
    {
        double lo = MinThrowDuration(), hi = MaxThrowS;
        if (!(Overshoot(p, hoop, gravityMps2, ballMassKg, lo) > 0.0) || !(Overshoot(p, hoop, gravityMps2, ballMassKg, hi) < 0.0))
            return double.NaN;
        for (int k = 0; k < 40; k++)
        {
            double mid = 0.5 * (lo + hi);
            if (Overshoot(p, hoop, gravityMps2, ballMassKg, mid) > 0.0)
                lo = mid;
            else
                hi = mid;
        }
        return 0.5 * (lo + hi);
    }

    /// <summary>
    /// En kısa savurma süresi, s: beşinci derece yörüngede en yüksek hız 1,875·Δq/T'dir (s = 0,5'te); hiçbir eklem
    /// motorun yüksüz hızını aşmamalıdır.
    /// </summary>
    public static double MinThrowDuration()
    {
        double t = 0.0;
        for (int i = 0; i < 4; i++)
            t = Math.Max(t, 1.875 * Math.Abs(FollowThroughQ[i] - WindUpQ[i]) / MaxJointSpeedRadPerS);
        return t;
    }

    /// <summary>T süreli savurmanın referans bırakma anındaki uç konumu (m) ve hızı (m/s, x ve z).</summary>
    public static Point3 ReleaseState(ArmParameters p, double throwS, out double vx, out double vz)
    {
        QuinticTask s = new QuinticTask(WindUpQ, FollowThroughQ, 0.0, throwS);
        JointReference r = s.At(ReleaseFraction * throwS);
        Point3 v = ForwardKinematics.ToolVelocity(p, r.Q, r.Qd);
        vx = v.X;
        vz = v.Z;
        return ForwardKinematics.ToolPosition(p, r.Q);
    }

    // Topun çember yüksekliğini aşağı doğru geçtiği x ile çember ortası arasındaki fark, m (geçmiyorsa −∞).
    private static double Overshoot(ArmParameters p, Hoop hoop, double g, double massKg, double throwS)
    {
        double vx, vz;
        Point3 p0 = ReleaseState(p, throwS, out vx, out vz);
        double x = CrossingX(p0, vx, vz, hoop.Center.Z, g, massKg);
        return double.IsNaN(x) ? double.NegativeInfinity : x - hoop.Center.X;
    }

    /// <summary>
    /// p0'dan (vx, vz) hızıyla atılan topun z = zHoop düzlemini aşağı doğru geçtiği x, m; yerçekimi ve hava direnciyle
    /// 1 ms adımlarla bulunur. Top o yüksekliğe inmeden düşmüyorsa (ya da 3 s içinde geçmiyorsa) NaN.
    /// </summary>
    public static double CrossingX(Point3 p0, double vx, double vz, double zHoop, double g, double massKg)
    {
        const double dt = 0.001;
        double k = BasketBall.DragPerSpeed(massKg), x = p0.X, z = p0.Z;
        for (int n = 0; n < 3000 && vx > 0.0; n++)
        {
            double speed = Math.Sqrt(vx * vx + vz * vz), zBefore = z;
            vx -= k * speed * vx * dt;
            vz -= (g + k * speed * vz) * dt;
            x += vx * dt;
            z += vz * dt;
            if (vz < 0.0 && zBefore > zHoop && z <= zHoop)
                return x - vx * dt * (zHoop - z) / (zBefore - z);   // adım içinde doğrusal ara değer
        }
        return double.NaN;
    }
}
