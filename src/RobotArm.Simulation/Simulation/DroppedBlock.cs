using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Yüksekteki kutu: masada bir kaidenin üstünde duran, üstü açık kare kutu. Kenarlar taban eksenlerine paraleldir.
/// Kaidenin yüksekliği ayarlanabilir; kutunun iç genişliği 9 cm, duvarları 4,5 cm yüksek ve 6 mm kalındır.
/// </summary>
public class DropBox
{
    /// <summary>Kutunun iç yarı genişliği, m.</summary>
    public const double InnerHalfM = 0.045;

    /// <summary>Duvar kalınlığı, m.</summary>
    public const double WallM = 0.006;

    /// <summary>Duvar yüksekliği (kutu tabanının üstünden), m.</summary>
    public const double WallHeightM = 0.045;

    /// <summary>Kutu tabanının kalınlığı, m.</summary>
    public const double BottomM = 0.004;

    /// <summary>Kutunun ortası (masada, z = 0), m.</summary>
    public Point3 Center;

    /// <summary>Kaidenin yüksekliği, m.</summary>
    public double PedestalHeightM;

    /// <summary>Verilen yerde (m) ve kaide yüksekliğinde (m) bir kutu kurar.</summary>
    public DropBox(double x, double y, double pedestalHeightM)
    {
        Center = new Point3(x, y, 0.0);
        PedestalHeightM = pedestalHeightM;
    }

    /// <summary>Kutunun iç tabanının yüksekliği, m.</summary>
    public double FloorZ { get { return PedestalHeightM + BottomM; } }

    /// <summary>Kutu ağzının (duvarların üst kenarının) yüksekliği, m.</summary>
    public double RimZ { get { return FloorZ + WallHeightM; } }

    /// <summary>Kutunun dış yarı genişliği, m.</summary>
    public double OuterHalfM { get { return InnerHalfM + WallM; } }
}

/// <summary>
/// Kolun kutuya bıraktığı küp blok (kenar 2,5 cm). Bırakılana dek tutucudadır; bırakılınca yerçekimiyle düşer ve
/// kutu tabanına, duvarlara, duvarların üst kenarına ve masaya çarpar. Blok, merkezi ve yarı kenarıyla eksene paralel
/// bir kutu gibi ele alınır (dönmez). Adım 0,5 ms; çarpışmada hız normal yönünde ters çevrilip kısaltılır.
/// </summary>
public class DroppedBlock
{
    /// <summary>Bloğun yarı kenarı, m.</summary>
    public const double HalfM = 0.0125;

    private const double StepS = 0.0005;
    private const double Restitution = 0.3;
    private const double RestSpeedMps = 0.02;
    private const double RimKickMps = 0.15;   // kenarın üstüne düşen blok, ağırlığının olduğu yana devrilir

    private readonly DropBox box;
    private readonly double gravityMps2;
    private double timeS;

    /// <summary>Bloğun merkezi, m.</summary>
    public Point3 Position { get; private set; } = new Point3(0.0, 0.0, 0.0);

    /// <summary>Hız bileşenleri, m/s.</summary>
    public double Vx, Vy, Vz;

    /// <summary>Blok bırakıldı mı.</summary>
    public bool Released { get; private set; }

    /// <summary>Blok durdu mu.</summary>
    public bool Settled { get; private set; }

    /// <summary>Blok kutu duvarlarının üst kenarına çarptı mı.</summary>
    public bool RimHit { get; private set; }

    /// <summary>Blok kutunun içinde mi (iç bölgede ve kutu ağzının altında).</summary>
    public bool InBox { get { return InsideInner(Position) && Position.Z < box.RimZ; } }

    /// <summary>Kutu ve yerçekimi ivmesiyle (m/s²) bloğu kurar.</summary>
    public DroppedBlock(DropBox box, double gravityMps2)
    {
        this.box = box;
        this.gravityMps2 = gravityMps2;
    }

    /// <summary>Bloğu verilen merkez ve hızla (m, m/s) t anında bırakır.</summary>
    public void Release(Point3 center, double vx, double vy, double vz, double t)
    {
        Position = center;
        Vx = vx;
        Vy = vy;
        Vz = vz;
        timeS = t;
        Released = true;
    }

    /// <summary>Bırakılmış bloğu t anına kadar ilerletir.</summary>
    public void AdvanceTo(double t)
    {
        while (Released && !Settled && timeS + StepS <= t + 1e-12)
        {
            Step();
            timeS += StepS;
        }
    }

    /// <summary>Bloğun durumu sözle: tutucuda, düşüyor, kutuda!, kutunun dışına düştü.</summary>
    public string Describe()
    {
        if (!Released)
            return "tutucuda";
        string rim = RimHit ? " · kenara çarptı" : "";
        if (!Settled)
            return "düşüyor" + rim;
        return (InBox ? "kutuda!" : "kutunun dışına düştü") + rim;
    }

    private void Step()
    {
        Point3 before = Position;
        Vz -= gravityMps2 * StepS;
        Position = new Point3(Position.X + Vx * StepS, Position.Y + Vy * StepS, Position.Z + Vz * StepS);
        if (WithinOuter(Position) && !InsideInner(Position) && Position.Z - HalfM < box.RimZ)
            HitWall(before);
        double floor = InsideInner(Position) ? box.FloorZ : WithinOuter(Position) ? box.RimZ : 0.0;
        if (Position.Z - HalfM < floor)
            Land(floor);
    }

    // Duvar bölgesine girdi: yukarıdan geldiyse kenarın üstüne düşmüştür (seker ve devrilir), yandan geldiyse
    // duvardan geri seker (içeriden geldiyse içeride, dışarıdan geldiyse dışarıda kalır).
    private void HitWall(Point3 before)
    {
        if (before.Z - HalfM >= box.RimZ - 1e-9)
        {
            RimHit = true;
            double dx = Position.X - box.Center.X, dy = Position.Y - box.Center.Y;
            double mid = DropBox.InnerHalfM + 0.5 * DropBox.WallM;
            bool alongX = Math.Abs(dx) >= Math.Abs(dy);
            double d = alongX ? dx : dy, push = Math.Abs(d) < mid ? -Math.Sign(d) * RimKickMps : Math.Sign(d) * RimKickMps;
            if (alongX) Vx = push; else Vy = push;
            return;
        }
        bool fromInside = InsideInner(before);
        double limit = fromInside ? DropBox.InnerHalfM - HalfM : box.OuterHalfM + HalfM;
        double x = Clamp(Position.X - box.Center.X, limit, fromInside, ref Vx);
        double y = Clamp(Position.Y - box.Center.Y, limit, fromInside, ref Vy);
        Position = new Point3(box.Center.X + x, box.Center.Y + y, Position.Z);
    }

    // Bir eksende bloğu duvarın doğru yanına çeker ve o eksendeki hızı ters çevirir.
    private static double Clamp(double d, double limit, bool inside, ref double v)
    {
        if (inside && Math.Abs(d) > limit)
        {
            v = -Restitution * v;
            return Math.Sign(d) * limit;
        }
        if (!inside && Math.Abs(d) < limit && Math.Abs(d) > DropBox.InnerHalfM)
        {
            v = -Restitution * v;
            return Math.Sign(d) * limit;
        }
        return d;
    }

    // Yüzeye indi: seker, sürtünmeyle yavaşlar, yavaşlayınca durur.
    private void Land(double floor)
    {
        Position = new Point3(Position.X, Position.Y, floor + HalfM);
        if (Vz < 0.0)
            Vz = -Restitution * Vz;
        if (Vz < 0.1)
            Vz = 0.0;
        Vx *= 0.98;
        Vy *= 0.98;
        if (Math.Sqrt(Vx * Vx + Vy * Vy + Vz * Vz) < RestSpeedMps)
        {
            Vx = Vy = Vz = 0.0;
            Settled = true;
        }
    }

    private bool InsideInner(Point3 p)
    {
        double lim = DropBox.InnerHalfM - HalfM;
        return Math.Abs(p.X - box.Center.X) < lim && Math.Abs(p.Y - box.Center.Y) < lim;
    }

    private bool WithinOuter(Point3 p)
    {
        double lim = box.OuterHalfM + HalfM;
        return Math.Abs(p.X - box.Center.X) < lim && Math.Abs(p.Y - box.Center.Y) < lim;
    }
}
