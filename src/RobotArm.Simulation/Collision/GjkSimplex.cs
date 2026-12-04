using System;

namespace RobotArm.Simulation.Collision;

/// <summary>
/// GJK'nin simpleks adımı: bir nokta, doğru parçası, üçgen ya da dörtyüzlünün başlangıç noktasına en yakın noktası ve
/// simpleksin o noktayı taşıyan en küçük alt kümeye indirgenmesi (Ericson, Real-Time Collision Detection, 5.1).
/// Dörtyüzlü başlangıç noktasını içine alıyorsa simpleks dört köşeli kalır (kesişme).
/// </summary>
public static class GjkSimplex
{
    /// <summary>Simpleksin başlangıç noktasına en yakın noktası; s ve n en küçük alt kümeye indirgenir.</summary>
    public static Vec3 Closest(Vec3[] s, ref int n)
    {
        switch (n)
        {
            case 1:
                return s[0];
            case 2:
                return Segment(s, ref n);
            case 3:
                return Triangle(s, ref n);
            default:
                return Tetrahedron(s, ref n);
        }
    }

    // Doğru parçası s[0]–s[1].
    private static Vec3 Segment(Vec3[] s, ref int n)
    {
        Vec3 a = s[0], ab = s[1] - s[0];
        double len2 = ab.LengthSquared;
        double t = len2 < 1e-30 ? 0.0 : -Vec3.Dot(a, ab) / len2;
        if (t <= 0.0)
            return Keep(s, ref n, a);
        if (t >= 1.0)
            return Keep(s, ref n, s[1]);
        return a + ab * t;
    }

    // Üçgen s[0], s[1], s[2]: Voronoi bölgelerine göre köşe, kenar ya da yüz.
    private static Vec3 Triangle(Vec3[] s, ref int n)
    {
        Vec3 a = s[0], b = s[1], c = s[2], ab = b - a, ac = c - a;
        double d1 = -Vec3.Dot(ab, a), d2 = -Vec3.Dot(ac, a);
        if (d1 <= 0.0 && d2 <= 0.0)
            return Keep(s, ref n, a);
        double d3 = -Vec3.Dot(ab, b), d4 = -Vec3.Dot(ac, b);
        if (d3 >= 0.0 && d4 <= d3)
            return Keep(s, ref n, b);
        double vc = d1 * d4 - d3 * d2;
        if (vc <= 0.0 && d1 >= 0.0 && d3 <= 0.0)
            return Keep(s, ref n, a, b, a + ab * (d1 / (d1 - d3)));
        double d5 = -Vec3.Dot(ab, c), d6 = -Vec3.Dot(ac, c);
        if (d6 >= 0.0 && d5 <= d6)
            return Keep(s, ref n, c);
        double vb = d5 * d2 - d1 * d6;
        if (vb <= 0.0 && d2 >= 0.0 && d6 <= 0.0)
            return Keep(s, ref n, a, c, a + ac * (d2 / (d2 - d6)));
        double va = d3 * d6 - d5 * d4;
        if (va <= 0.0 && d4 - d3 >= 0.0 && d5 - d6 >= 0.0)
            return Keep(s, ref n, b, c, b + (c - b) * ((d4 - d3) / ((d4 - d3) + (d5 - d6))));
        double denom = 1.0 / (va + vb + vc);
        return a + ab * (vb * denom) + ac * (vc * denom);
    }

    // Dörtyüzlü: başlangıç noktası hangi yüzlerin dışındaysa o yüzlerin en yakın noktalarından en yakını; hiçbirinin
    // dışında değilse içeridedir.
    private static Vec3 Tetrahedron(Vec3[] s, ref int n)
    {
        int[,] faces = { { 0, 1, 2, 3 }, { 0, 2, 3, 1 }, { 0, 3, 1, 2 }, { 1, 3, 2, 0 } };
        double best = double.PositiveInfinity;
        Vec3 bestPoint = Vec3.Zero;
        Vec3[] bestSet = null;
        int bestCount = 0;
        for (int f = 0; f < 4; f++)
        {
            Vec3 a = s[faces[f, 0]], b = s[faces[f, 1]], c = s[faces[f, 2]], d = s[faces[f, 3]];
            if (!OriginOutside(a, b, c, d))
                continue;
            Vec3[] tri = { a, b, c, Vec3.Zero };
            int m = 3;
            Vec3 p = Triangle(tri, ref m);
            if (p.LengthSquared < best)
            {
                best = p.LengthSquared;
                bestPoint = p;
                bestSet = tri;
                bestCount = m;
            }
        }
        if (bestSet == null)
            return Vec3.Zero;   // n = 4 kalır: kesişme
        Array.Copy(bestSet, s, bestCount);
        n = bestCount;
        return bestPoint;
    }

    // Başlangıç noktası abc düzleminin d'nin karşı yanında mı (yassı dörtyüzlüde her yüz dışarıda sayılır).
    private static bool OriginOutside(Vec3 a, Vec3 b, Vec3 c, Vec3 d)
    {
        Vec3 normal = Vec3.Cross(b - a, c - a);
        double sideOrigin = -Vec3.Dot(a, normal), sideD = Vec3.Dot(d - a, normal);
        if (sideD * sideD < 1e-40)
            return true;
        return sideOrigin * sideD < 0.0;
    }

    // Simpleksi tek köşeye indirger.
    private static Vec3 Keep(Vec3[] s, ref int n, Vec3 a)
    {
        s[0] = a;
        n = 1;
        return a;
    }

    // Simpleksi bir kenara indirger; kenardaki en yakın noktayı döndürür.
    private static Vec3 Keep(Vec3[] s, ref int n, Vec3 a, Vec3 b, Vec3 point)
    {
        s[0] = a;
        s[1] = b;
        n = 2;
        return point;
    }
}
