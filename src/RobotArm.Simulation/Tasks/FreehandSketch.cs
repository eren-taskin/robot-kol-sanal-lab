using System;
using System.Collections.Generic;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Fareyle çizilen serbest çizimi kolun çizebileceği çizgilere çevirir. Noktalar taban çerçevesinde (x, y) çiftleridir
/// (m), çizgi başına düz bir dizi: [x0, y0, x1, y1, ...]. Önce kolun erişebildiği kâğıt bölgesine kırpılır, sonra 3 mm'den
/// yakın noktalar atılır ve Ramer–Douglas–Peucker yöntemiyle 1,5 mm hassasiyetle sadeleştirilir (kol her küçük noktada
/// durup kalkmasın diye). İkiden az noktalı çizgiler atılır; toplam nokta sayısı sınırlıdır.
/// </summary>
public static class FreehandSketch
{
    /// <summary>
    /// Çizim bölgesi, m: x (ileri) 12–20 cm, y (yan) ±9 cm. Kalem bu bölgenin her yerine erişir, kalkık kalem (4 cm)
    /// dahil; uzak köşelerde daha geniş bir bölgeye dik tutucuyla erişilemez.
    /// </summary>
    public const double MinX = 0.12, MaxX = 0.20, HalfY = 0.09;

    /// <summary>En çok nokta sayısı (bütün çizgilerde toplam).</summary>
    public const int MaxPoints = 400;

    private const double MinStepM = 0.003;
    private const double ToleranceM = 0.0015;

    /// <summary>Ham çizgileri kırpar, seyreltir ve sadeleştirir.</summary>
    public static List<double[]> Simplify(List<double[]> raw)
    {
        List<double[]> result = new List<double[]>();
        int total = 0;
        for (int k = 0; raw != null && k < raw.Count; k++)
        {
            List<double> pts = Thin(raw[k]);
            if (pts.Count < 4)
                continue;
            List<double> kept = new List<double>();
            kept.Add(pts[0]);
            kept.Add(pts[1]);
            Reduce(pts, 0, pts.Count / 2 - 1, kept);
            if (total + kept.Count / 2 > MaxPoints)
                break;
            total += kept.Count / 2;
            result.Add(kept.ToArray());
        }
        return result;
    }

    // Noktaları bölgeye kırpar ve bir öncekine 3 mm'den yakın olanları atar.
    private static List<double> Thin(double[] stroke)
    {
        List<double> pts = new List<double>();
        for (int j = 0; j + 1 < stroke.Length; j += 2)
        {
            double x = Math.Max(MinX, Math.Min(MaxX, stroke[j])), y = Math.Max(-HalfY, Math.Min(HalfY, stroke[j + 1]));
            int n = pts.Count;
            if (n >= 2 && Math.Sqrt((x - pts[n - 2]) * (x - pts[n - 2]) + (y - pts[n - 1]) * (y - pts[n - 1])) < MinStepM)
                continue;
            pts.Add(x);
            pts.Add(y);
        }
        return pts;
    }

    // Ramer–Douglas–Peucker: a ile b arasındaki noktalardan doğruya en uzak olanı tolerans aşıyorsa tutar ve iki yana
    // böler; tutulan noktalar sırayla (a hariç, b dahil) kept'e eklenir.
    private static void Reduce(List<double> pts, int a, int b, List<double> kept)
    {
        double ax = pts[2 * a], ay = pts[2 * a + 1], bx = pts[2 * b], by = pts[2 * b + 1];
        double len = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay));
        int far = -1;
        double farD = ToleranceM;
        for (int i = a + 1; i < b; i++)
        {
            double px = pts[2 * i], py = pts[2 * i + 1];
            double d = len > 1e-12 ? Math.Abs((bx - ax) * (ay - py) - (ax - px) * (by - ay)) / len
                : Math.Sqrt((px - ax) * (px - ax) + (py - ay) * (py - ay));
            if (d > farD)
            {
                farD = d;
                far = i;
            }
        }
        if (far > 0)
        {
            Reduce(pts, a, far, kept);
            Reduce(pts, far, b, kept);
            return;
        }
        kept.Add(bx);
        kept.Add(by);
    }
}
