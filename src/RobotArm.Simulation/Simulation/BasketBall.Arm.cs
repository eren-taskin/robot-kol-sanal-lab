using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Topun kola çarpması. Kol üç kapsül olarak alınır (üst kol, ön kol, tutucu; yarıçaplar ArmCollision'dan). Bırakılan
/// top bir kapsüle değerse kapsülün o noktadaki hızına göre seker: kol hızla gelip topa vurursa top itilir, top
/// duran kola düşerse geri seker. Top bırakıldığı anda tutucunun içindedir; tutucu kapsülü top ondan bir kez
/// ayrıldıktan sonra denetlenir (yoksa top bırakılır bırakılmaz kendi tutucusundan sekerdi).
/// </summary>
public partial class BasketBall
{
    private const double ArmRestitution = 0.4;

    private readonly bool[] armClear = new bool[3];   // top o kapsülden ayrıldı mı

    /// <summary>Top kola çarptı mı.</summary>
    public bool ArmHit { get; private set; }

    /// <summary>
    /// Kolun yeni pozuyla çarpışmayı denetler. points: ileri kinematiğin beş noktası (taban, omuz, dirsek, bilek, uç),
    /// before: aynı noktaların dt saniye önceki yerleri (kapsül hızı için; null ise kol duruyor sayılır).
    /// </summary>
    public void CollideArm(Point3[] points, Point3[] before, double dt)
    {
        if (!Released || points == null)
            return;
        for (int k = 0; k < 3; k++)
        {
            Point3 a = points[k + 1], b = points[k + 2];
            double s = Closest(a, b, Position);
            Point3 c = Lerp(a, b, s);
            double nx = Position.X - c.X, ny = Position.Y - c.Y, nz = Position.Z - c.Z;
            double d = Math.Sqrt(nx * nx + ny * ny + nz * nz), reach = RadiusM + ArmCollision.LinkRadiusM[k];
            if (d >= reach)
            {
                armClear[k] = true;
                continue;
            }
            if (!armClear[k] || d < 1e-9)
                continue;
            nx /= d; ny /= d; nz /= d;
            Bounce(nx, ny, nz, LinkVelocity(points, before, k, s, dt));
            Position = new Point3(c.X + nx * reach, c.Y + ny * reach, c.Z + nz * reach);   // topu kapsülün dışına al
            ArmHit = true;
            Settled = false;
        }
    }

    // Panonun direği: masadan panonun üstüne dik silindir; çemberin altından geçen top direğe çarpıp seker.
    private void CollidePole()
    {
        double dx = Position.X - hoop.PoleX, dy = Position.Y - hoop.Center.Y, d = Math.Sqrt(dx * dx + dy * dy);
        double reach = RadiusM + Hoop.PoleRadiusM;
        if (d >= reach || d < 1e-9 || Position.Z > hoop.BoardTopZ)
            return;
        Bounce(dx / d, dy / d, 0.0, new double[3]);
        Position = new Point3(hoop.PoleX + dx / d * reach, hoop.Center.Y + dy / d * reach, Position.Z);
    }

    // Topun kapsüle göre bağıl hızının normal bileşeni içe doğruysa ters çevrilip kısaltılır.
    private void Bounce(double nx, double ny, double nz, double[] w)
    {
        double vn = (Vx - w[0]) * nx + (Vy - w[1]) * ny + (Vz - w[2]) * nz;
        if (vn >= 0.0)
            return;
        Vx -= (1.0 + ArmRestitution) * vn * nx;
        Vy -= (1.0 + ArmRestitution) * vn * ny;
        Vz -= (1.0 + ArmRestitution) * vn * nz;
    }

    // Kapsülün s oranındaki noktasının hızı, m/s (iki pozun farkından).
    private static double[] LinkVelocity(Point3[] now, Point3[] before, int k, double s, double dt)
    {
        if (before == null || !(dt > 0.0))
            return new double[3];
        Point3 p = Lerp(now[k + 1], now[k + 2], s), q = Lerp(before[k + 1], before[k + 2], s);
        return new double[] { (p.X - q.X) / dt, (p.Y - q.Y) / dt, (p.Z - q.Z) / dt };
    }

    // a–b doğru parçasının p'ye en yakın noktasının oranı (0..1).
    private static double Closest(Point3 a, Point3 b, Point3 p)
    {
        double abx = b.X - a.X, aby = b.Y - a.Y, abz = b.Z - a.Z, len2 = abx * abx + aby * aby + abz * abz;
        if (len2 < 1e-12)
            return 0.0;
        double s = ((p.X - a.X) * abx + (p.Y - a.Y) * aby + (p.Z - a.Z) * abz) / len2;
        return Math.Max(0.0, Math.Min(1.0, s));
    }

    private static Point3 Lerp(Point3 a, Point3 b, double s)
    {
        return new Point3(a.X + (b.X - a.X) * s, a.Y + (b.Y - a.Y) * s, a.Z + (b.Z - a.Z) * s);
    }
}
