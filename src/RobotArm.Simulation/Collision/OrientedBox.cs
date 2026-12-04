using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Collision;

/// <summary>
/// Yönlü kutu: orta, üç birim eksen ve eksenler boyunca yarı boylar (m). Kol parçaları uzuv çerçevelerinde, sahnedeki
/// döndürülmüş nesneler (koli, kapı kanadı) kendi açılarıyla, diğerleri eksenlere hizalı kurulur.
/// </summary>
public sealed class OrientedBox : ConvexShape
{
    private readonly Vec3 center, u, v, w;
    private readonly double hu, hv, hw;

    /// <summary>Orta, eksenler ve yarı boylarla kurar.</summary>
    public OrientedBox(Vec3 center, Vec3 u, Vec3 v, Vec3 w, double hu, double hv, double hw)
    {
        this.center = center;
        this.u = u;
        this.v = v;
        this.w = w;
        this.hu = hu;
        this.hv = hv;
        this.hw = hw;
        BoundCenter = center;
        BoundRadius = Math.Sqrt(hu * hu + hv * hv + hw * hw);
    }

    /// <summary>Eksenlere hizalı kutu: alt ve üst köşeler, m.</summary>
    public static OrientedBox Aabb(double x0, double y0, double z0, double x1, double y1, double z1)
    {
        return new OrientedBox(new Vec3((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new Vec3(1, 0, 0), new Vec3(0, 1, 0),
            new Vec3(0, 0, 1), (x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2);
    }

    /// <summary>Düşey eksen çevresinde yaw kadar (rad) döndürülmüş kutu: orta ve yarı boylar, m.</summary>
    public static OrientedBox Yawed(Vec3 center, double yaw, double hx, double hy, double hz)
    {
        double c = Math.Cos(yaw), s = Math.Sin(yaw);
        return new OrientedBox(center, new Vec3(c, s, 0), new Vec3(-s, c, 0), new Vec3(0, 0, 1), hx, hy, hz);
    }

    /// <summary>Bir uzuv çerçevesinde verilen yerel köşeler (m) arasındaki kutu, taban çerçevesinde.</summary>
    public static OrientedBox InFrame(Frame3 f, double x0, double y0, double z0, double x1, double y1, double z1)
    {
        double[] r = f.Rotation;
        Point3 c = f.Apply((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2);
        return new OrientedBox(Vec3.From(c), new Vec3(r[0], r[3], r[6]), new Vec3(r[1], r[4], r[7]), new Vec3(r[2], r[5], r[8]),
            (x1 - x0) / 2, (y1 - y0) / 2, (z1 - z0) / 2);
    }

    /// <summary>Kutunun en alçak noktasının yüksekliği, m.</summary>
    public double MinZ { get { return center.Z - Math.Abs(u.Z) * hu - Math.Abs(v.Z) * hv - Math.Abs(w.Z) * hw; } }

    /// <inheritdoc/>
    public override Vec3 Support(Vec3 d)
    {
        return center + u * (Vec3.Dot(d, u) >= 0 ? hu : -hu) + v * (Vec3.Dot(d, v) >= 0 ? hv : -hv)
            + w * (Vec3.Dot(d, w) >= 0 ? hw : -hw);
    }

    /// <inheritdoc/>
    public override double SignedDistance(Vec3 p)
    {
        Vec3 d = p - center;
        double qx = Math.Abs(Vec3.Dot(d, u)) - hu, qy = Math.Abs(Vec3.Dot(d, v)) - hv, qz = Math.Abs(Vec3.Dot(d, w)) - hw;
        double ox = Math.Max(qx, 0.0), oy = Math.Max(qy, 0.0), oz = Math.Max(qz, 0.0);
        return Math.Sqrt(ox * ox + oy * oy + oz * oz) + Math.Min(Math.Max(qx, Math.Max(qy, qz)), 0.0);
    }

    /// <summary>Kutunun içinden n×n×n düzenli örnek noktası (yüzeyler dahil).</summary>
    public override List<Vec3> Samples(int n)
    {
        List<Vec3> list = new List<Vec3>();
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                for (int k = 0; k < n; k++)
                    list.Add(center + u * (Grid(i, n) * hu) + v * (Grid(j, n) * hv) + w * (Grid(k, n) * hw));
        return list;
    }
}
