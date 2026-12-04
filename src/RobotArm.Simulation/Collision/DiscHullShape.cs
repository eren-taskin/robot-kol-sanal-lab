using System;

namespace RobotArm.Simulation.Collision;

/// <summary>
/// İki dairenin dışbükey zarfı: eksen boyunca iki uç dairesi (orta ve yarıçap). Yarıçaplar eşitse silindir (kavanoz,
/// direk, merdane, müşteri gövdesi), farklıysa kesik koni (kalemin ucu). Eksen her yönde olabilir.
/// </summary>
public sealed class DiscHullShape : ConvexShape
{
    private readonly Vec3 c1, c2, axis;
    private readonly double r1, r2, length;

    /// <summary>Uç daireleriyle (orta, yarıçap; m) kurar.</summary>
    public DiscHullShape(Vec3 c1, double r1, Vec3 c2, double r2)
    {
        this.c1 = c1;
        this.c2 = c2;
        this.r1 = r1;
        this.r2 = r2;
        length = (c2 - c1).Length;
        axis = (c2 - c1).Normalized();
        BoundCenter = (c1 + c2) * 0.5;
        double r = Math.Max(r1, r2);
        BoundRadius = Math.Sqrt(length * length / 4.0 + r * r);
    }

    /// <summary>Düşey silindir: alt yüzün ortası, yarıçap ve boy, m.</summary>
    public static DiscHullShape Upright(Vec3 bottom, double radius, double height)
    {
        return new DiscHullShape(bottom, radius, bottom + new Vec3(0, 0, height), radius);
    }

    /// <inheritdoc/>
    public override Vec3 Support(Vec3 d)
    {
        Vec3 a = Rim(c1, r1, d), b = Rim(c2, r2, d);
        return Vec3.Dot(d, a) >= Vec3.Dot(d, b) ? a : b;
    }

    // Dairenin d yönünde en uçtaki noktası.
    private Vec3 Rim(Vec3 c, double r, Vec3 d)
    {
        Vec3 perp = d - axis * Vec3.Dot(d, axis);
        return perp.LengthSquared < 1e-24 ? c : c + perp.Normalized() * r;
    }

    /// <summary>İşaretli uzaklık: silindirde kesin; kesik konide büyük yarıçapla (içeriyi biraz büyük sayar).</summary>
    public override double SignedDistance(Vec3 p)
    {
        Vec3 d = p - c1;
        double h = Vec3.Dot(d, axis);
        double radial = (d - axis * h).Length, r = Math.Max(r1, r2);
        double qr = radial - r, qh = Math.Abs(h - length / 2.0) - length / 2.0;
        double ox = Math.Max(qr, 0.0), oy = Math.Max(qh, 0.0);
        return Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qr, qh), 0.0);
    }
}
