using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Kolun fırlattığı mini basket topu. Bırakılana dek tutucudadır; bırakılınca yerçekimi ve hava direnciyle uçar,
/// masaya, panoya, çembere ve kola çarpıp seker, fileden sürtünerek geçer. Merkezi çemberin düzleminden aşağı doğru,
/// çemberin içinden geçerse sayı olur. Adım 0,5 ms, yarı örtük Euler; çarpışmalarda hız normal yönünde ters çevrilip
/// kısaltılır.
/// </summary>
public partial class BasketBall
{
    /// <summary>Topun yarıçapı, m.</summary>
    public const double RadiusM = 0.022;

    private const double StepS = 0.0005;
    private const double FloorRestitution = 0.65, BoardRestitution = 0.6, RimRestitution = 0.5;
    private const double RollingKeep = 0.92;    // her sekmede yatay hızın korunan payı
    private const double RestSpeedMps = 0.03;   // bu hızın altında masadaki top durmuş sayılır
    private const double AirDensity = 1.2, DragCoefficient = 0.47;   // kg/m³, küre

    private readonly Hoop hoop;
    private readonly double gravityMps2;
    private readonly double massKg;
    private readonly double[] v = new double[3];   // file adımına hız dizisi olarak verilir
    private double timeS;

    /// <summary>Potanın filesi.</summary>
    public HoopNet Net { get; }

    /// <summary>Topun merkezi, m.</summary>
    public Point3 Position { get; private set; } = new Point3(0.0, 0.0, 0.0);

    /// <summary>Hızın x bileşeni, m/s.</summary>
    public double Vx { get { return v[0]; } set { v[0] = value; } }

    /// <summary>Hızın y bileşeni, m/s.</summary>
    public double Vy { get { return v[1]; } set { v[1] = value; } }

    /// <summary>Hızın z bileşeni, m/s.</summary>
    public double Vz { get { return v[2]; } set { v[2] = value; } }

    /// <summary>Top bırakıldı mı.</summary>
    public bool Released { get; private set; }

    /// <summary>Top çemberin içinden geçti mi (sayı).</summary>
    public bool Scored { get; private set; }

    /// <summary>Top masada durdu mu.</summary>
    public bool Settled { get; private set; }

    /// <summary>Çembere çarpma sayısı.</summary>
    public int RimHits { get; private set; }

    /// <summary>Panoya çarptı mı.</summary>
    public bool BoardHit { get; private set; }

    /// <summary>Bırakma anındaki hız büyüklüğü, m/s.</summary>
    public double LaunchSpeedMps { get; private set; }

    /// <summary>Topun varsayılan kütlesi, kg.</summary>
    public const double DefaultMassKg = 0.03;

    /// <summary>Pota ve yerçekimi ivmesiyle (m/s²) 30 g'lık topu kurar.</summary>
    public BasketBall(Hoop hoop, double gravityMps2) : this(hoop, gravityMps2, DefaultMassKg)
    {
    }

    /// <summary>Pota, yerçekimi ivmesi (m/s²) ve top kütlesiyle (kg; hava direncinin etkisi kütleyle azalır) kurar.</summary>
    public BasketBall(Hoop hoop, double gravityMps2, double massKg)
    {
        this.hoop = hoop;
        this.gravityMps2 = gravityMps2;
        this.massKg = massKg > 0.0 ? massKg : DefaultMassKg;
        Net = new HoopNet(hoop);
    }

    /// <summary>Top tutucudayken: merkezi verilen noktaya taşınır.</summary>
    public void Hold(Point3 center, double t)
    {
        Position = center;
        timeS = t;
    }

    /// <summary>Topu verilen konum ve hızla (m, m/s) t anında bırakır.</summary>
    public void Launch(Point3 center, double vx, double vy, double vz, double t)
    {
        Position = center;
        Vx = vx;
        Vy = vy;
        Vz = vz;
        timeS = t;
        Released = true;
        LaunchSpeedMps = Math.Sqrt(vx * vx + vy * vy + vz * vz);
    }

    /// <summary>Bırakılmış topu t anına kadar 0,5 ms'lik adımlarla ilerletir; top durduktan sonra file sallanmayı sürdürür.</summary>
    public void AdvanceTo(double t)
    {
        while (Released && timeS + StepS <= t + 1e-12)
        {
            if (Settled)
                Net.Step(Position, v, RadiusM, massKg, StepS);
            else
                Step();
            timeS += StepS;
        }
    }

    /// <summary>Hava direncinin ivmesi bölü hızın karesi, 1/m: a = k·|v|·v, k = ½ ρ C_d π r² / m.</summary>
    public static double DragPerSpeed(double massKg)
    {
        return 0.5 * AirDensity * DragCoefficient * Math.PI * RadiusM * RadiusM / massKg;
    }

    /// <summary>Topun durumu sözle: tutucuda, havada, Basket!, Kaçtı (çarptığı yerlerle).</summary>
    public string Describe()
    {
        if (!Released)
            return "tutucuda";
        string hits = (RimHits > 0 ? " · çembere çarptı" : "") + (BoardHit ? " · panodan sekti" : "")
            + (ArmHit ? " · kola çarptı" : "");
        if (Scored)
            return "Basket!" + hits;
        return (Settled ? "Kaçtı" : "havada") + hits;
    }

    private void Step()
    {
        double zBefore = Position.Z;
        double speed = Math.Sqrt(Vx * Vx + Vy * Vy + Vz * Vz);
        double drag = DragPerSpeed(massKg) * speed;
        Vx -= drag * Vx * StepS;
        Vy -= drag * Vy * StepS;
        Vz -= (gravityMps2 + drag * Vz) * StepS;
        Net.Step(Position, v, RadiusM, massKg, StepS);
        Position = new Point3(Position.X + Vx * StepS, Position.Y + Vy * StepS, Position.Z + Vz * StepS);
        CheckScore(zBefore);
        CollideRim();
        CollideBoard();
        CollidePole();
        CollideFloor();
    }

    // Merkez çember düzlemini yukarıdan aşağı, çemberin iç kısmından (tel payı düşülerek) geçerse sayıdır.
    private void CheckScore(double zBefore)
    {
        double dx = Position.X - hoop.Center.X, dy = Position.Y - hoop.Center.Y;
        bool crossed = zBefore > hoop.Center.Z && Position.Z <= hoop.Center.Z;
        if (crossed && Math.Sqrt(dx * dx + dy * dy) < Hoop.RimRadiusM - Hoop.RimTubeM)
            Scored = true;
    }

    // Çember teli: topa en yakın tel noktası çemberin üstündedir; araları top + tel yarıçapından kısaysa seker.
    private void CollideRim()
    {
        double dx = Position.X - hoop.Center.X, dy = Position.Y - hoop.Center.Y;
        double d = Math.Sqrt(dx * dx + dy * dy);
        double ux = d > 1e-9 ? dx / d : 1.0, uy = d > 1e-9 ? dy / d : 0.0;
        double nx = Position.X - (hoop.Center.X + Hoop.RimRadiusM * ux);
        double ny = Position.Y - (hoop.Center.Y + Hoop.RimRadiusM * uy);
        double nz = Position.Z - hoop.Center.Z;
        double dist = Math.Sqrt(nx * nx + ny * ny + nz * nz), reach = RadiusM + Hoop.RimTubeM;
        if (dist >= reach || dist < 1e-9)
            return;
        nx /= dist; ny /= dist; nz /= dist;
        double vn = Vx * nx + Vy * ny + Vz * nz;
        if (vn < 0.0)
        {
            Vx -= (1.0 + RimRestitution) * vn * nx;
            Vy -= (1.0 + RimRestitution) * vn * ny;
            Vz -= (1.0 + RimRestitution) * vn * nz;
            RimHits++;
        }
        double push = reach - dist;   // topu telin dışına it
        Position = new Point3(Position.X + push * nx, Position.Y + push * ny, Position.Z + push * nz);
    }

    // Pano: x = BoardX düzleminde, yarı genişlik ve yükseklik sınırları içinde.
    private void CollideBoard()
    {
        bool inside = Math.Abs(Position.Y) < Hoop.BoardHalfWidthM && Position.Z > hoop.BoardBottomZ && Position.Z < hoop.BoardTopZ;
        if (!inside || Position.X + RadiusM < hoop.BoardX || Position.X > hoop.BoardX + 0.01 || Vx <= 0.0)
            return;
        Vx = -BoardRestitution * Vx;
        Position = new Point3(hoop.BoardX - RadiusM, Position.Y, Position.Z);
        BoardHit = true;
    }

    // Masa (z = 0): seker, her sekmede yatay hız biraz azalır; yavaşlayınca durur.
    private void CollideFloor()
    {
        if (Position.Z - RadiusM >= 0.0)
            return;
        Position = new Point3(Position.X, Position.Y, RadiusM);
        if (Vz < 0.0)
        {
            Vz = -FloorRestitution * Vz;
            Vx *= RollingKeep;
            Vy *= RollingKeep;
        }
        if (Vz < 0.1)
            Vz = 0.0;
        Vx *= 0.999;   // yuvarlanma direnci
        Vy *= 0.999;
        if (Math.Sqrt(Vx * Vx + Vy * Vy + Vz * Vz) < RestSpeedMps)
        {
            Vx = Vy = Vz = 0.0;
            Settled = true;
        }
    }
}
