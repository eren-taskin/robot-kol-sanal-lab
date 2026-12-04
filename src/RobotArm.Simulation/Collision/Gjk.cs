using System;

namespace RobotArm.Simulation.Collision;

/// <summary>
/// İki dışbükey katı arasındaki en kısa uzaklık (Gilbert–Johnson–Keerthi). A − B Minkowski farkında başlangıç noktasına
/// en yakın nokta, destek noktalarından kurulan en çok dört köşeli bir simplekste aranır (bkz. <see cref="GjkSimplex"/>).
/// Katılar kesişiyorsa (ya da değiyorsa) 0 döner; batma derinliği Penetration ile ayrıca kestirilir.
/// </summary>
public static class Gjk
{
    private const int MaxIterations = 64;
    private const double RelativeTolerance = 1e-10;   // |v|² − v·w ≤ tol·|v|² olunca yakınsadı
    private const double TouchSquaredM2 = 1e-20;      // |v|² bundan küçükse başlangıç noktası simplekste: kesişme

    /// <summary>A ile B arasındaki en kısa uzaklık, m (kesişiyorlarsa 0).</summary>
    public static double Distance(ConvexShape a, ConvexShape b)
    {
        Vec3[] simplex = new Vec3[4];
        Vec3 d = a.BoundCenter - b.BoundCenter;
        if (d.LengthSquared < 1e-24)
            d = new Vec3(1.0, 0.0, 0.0);
        Vec3 v = Support(a, b, d);
        simplex[0] = v;
        int n = 1;
        for (int it = 0; it < MaxIterations; it++)
        {
            double vv = v.LengthSquared;
            if (vv < TouchSquaredM2)
                return 0.0;
            Vec3 w = Support(a, b, -v);
            if (vv - Vec3.Dot(v, w) <= RelativeTolerance * vv || Contains(simplex, n, w))
                return Math.Sqrt(vv);
            simplex[n++] = w;
            v = GjkSimplex.Closest(simplex, ref n);
            if (n == 4)
                return 0.0;
        }
        return v.Length;
    }

    /// <summary>
    /// Kesişen iki katının batma derinliği kestirimi, m: birinin içindeki örnek noktaların ötekine en derin batışı
    /// (her iki yönde). Izgara aralığı kadar belirsizdir; kesişme yoksa 0.
    /// </summary>
    public static double Penetration(ConvexShape a, ConvexShape b, int grid)
    {
        Vec3 at;
        return Penetration(a, b, grid, out at);
    }

    /// <summary>Batma derinliği kestirimi, m; at en derin batan örnek noktasıdır (çarpışma işareti için).</summary>
    public static double Penetration(ConvexShape a, ConvexShape b, int grid, out Vec3 at)
    {
        double depth = 0.0;
        at = (a.BoundCenter + b.BoundCenter) * 0.5;
        foreach (Vec3 p in a.Samples(grid))
            Deeper(-b.SignedDistance(p), p, ref depth, ref at);
        foreach (Vec3 p in b.Samples(grid))
            Deeper(-a.SignedDistance(p), p, ref depth, ref at);
        return depth;
    }

    private static void Deeper(double d, Vec3 p, ref double depth, ref Vec3 at)
    {
        if (d > depth)
        {
            depth = d;
            at = p;
        }
    }

    // Minkowski farkının d yönündeki destek noktası.
    private static Vec3 Support(ConvexShape a, ConvexShape b, Vec3 d)
    {
        return a.Support(d) - b.Support(-d);
    }

    // Yeni nokta simplekste zaten var mı (ilerleme yok: yakınsadı).
    private static bool Contains(Vec3[] simplex, int n, Vec3 w)
    {
        for (int i = 0; i < n; i++)
        {
            if ((simplex[i] - w).LengthSquared < 1e-24)
                return true;
        }
        return false;
    }
}
