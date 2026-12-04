using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Tasks;

/// <summary>Kolun masadaki kâğıda çizdiği şekil.</summary>
public enum DrawingShape
{
    /// <summary>Kenarı 8 cm olan kare.</summary>
    Square,

    /// <summary>Kenarı 9 cm olan eşkenar üçgen.</summary>
    Triangle,

    /// <summary>Beş köşeli yıldız (tek çizgiyle).</summary>
    Star,

    /// <summary>Yazı (çizgi fontuyla, en çok 10 karakter).</summary>
    Text,

    /// <summary>Serbest çizim: kullanıcının fareyle çizdiği çizgiler (bkz. FreehandSketch).</summary>
    Freehand,
}

/// <summary>
/// Şekil ve yazı çizme planı: kol tutucusundaki kalemle masadaki kâğıda çizer. Her çizgi için kalem çizginin
/// başının üstüne gider, iner, çizgiyi sabit hızla izler ve kalkar. Takım dik aşağı bakar (ψ = 90°). Kalemin ucu
/// parmak uçlarının 21 mm önündedir; kâğıda yalnız kalem değer. Kâğıdın ortası tabandan 17 cm ileridedir; yazı kola karşıdan bakan için okunur (harflerin üstü tabana doğru).
/// </summary>
public static class DrawingPlan
{
    /// <summary>
    /// Kâğıdın ortası (x), m. Kalem ucu parmakların önüne taştığından takım noktası kâğıdın 42 mm üstündedir; on
    /// karakterlik yazının uzak ucunda (tabandan 22 cm) dik tutucu kalemi yine 12 mm kaldırabilsin diye 17 cm.
    /// </summary>
    public const double CenterXM = 0.17;

    /// <summary>Kalem ucunun parmak uçlarının önüne taşması, m: kâğıda yalnız kalem değer, parmaklar masanın 2 cm üstünde kalır.</summary>
    public const double PenLeadM = 0.021;

    /// <summary>Kalem ucunun takım noktasının ötesindeki uzaklığı, m (parmak uçları + kalemin taşması).</summary>
    public const double PenTipBeyondToolM = GripperGeometry.FingertipReachM + PenLeadM;

    /// <summary>Kalemin kuyruğunun takım noktasının gerisindeki uzaklığı, m (kalem tutucunun üstünden taşar).</summary>
    public const double PenTailBehindToolM = 0.15;

    /// <summary>Kalem kâğıttayken takım noktasının yüksekliği, m: kalemin ucu kâğıtta.</summary>
    public const double PenDownZM = PenTipBeyondToolM;

    /// <summary>Kalemin kalkma yüksekliği, m (kâğıdın uzak kenarında dik tutucu ancak bu kadar yükselebilir).</summary>
    public const double PenLiftM = 0.012;

    /// <summary>Kalem kalkıkken takım noktasının yüksekliği, m.</summary>
    public const double PenUpZM = PenDownZM + PenLiftM;

    /// <summary>Çizme hızı, m/s.</summary>
    public const double DrawSpeedMps = 0.05;

    /// <summary>Harf yüksekliği, m.</summary>
    public const double LetterHeightM = 0.025;

    /// <summary>Yazının en çok karakter sayısı (kâğıt kolun erişim alanına sığsın diye).</summary>
    public const int MaxTextLength = 10;

    /// <summary>Çizim bitince kalemin park edildiği taban açısı, rad (kâğıdın sağ yanı; yazıyı kapatmaz).</summary>
    public const double ParkAzimuthRad = -75.0 * Math.PI / 180.0;

    /// <summary>Park noktasının tabana uzaklığı ve yüksekliği, m.</summary>
    public const double ParkRadiusM = 0.16, ParkZM = 0.14;

    private const double ParkS = 2.0;              // kâğıttan park noktasına gidiş süresi
    private const double TravelSpeedMps = 0.08;   // kalem kalkıkken gidiş hızı
    private const double PenMoveS = 0.4;           // kalemi indirme veya kaldırma süresi
    private const double MinSegmentS = 0.15;       // çok kısa çizgilerin en kısa süresi

    /// <summary>
    /// Çizilecek çizgiler, kâğıt düzleminde (x, y) çiftleri olarak, m: [x0, y0, x1, y1, ...]. Yazıda desteklenmeyen
    /// karakter varsa veya yazı boşsa null döner ve error nedeni verir.
    /// </summary>
    public static List<double[]> Strokes(DrawingShape shape, string text, out string error)
    {
        return Strokes(shape, text, null, out error);
    }

    /// <summary>Çizgiler; serbest çizimde sketch (ham fare çizgileri, m) sadeleştirilerek kullanılır.</summary>
    public static List<double[]> Strokes(DrawingShape shape, string text, List<double[]> sketch, out string error)
    {
        error = "";
        if (shape == DrawingShape.Freehand)
        {
            List<double[]> free = FreehandSketch.Simplify(sketch);
            if (free.Count == 0)
                error = "Serbest çizim boş: önce çizim tahtasında bir şey çizin.";
            return free.Count == 0 ? null : free;
        }
        if (shape == DrawingShape.Square)
            return One(Polygon(4, 0.04 * Math.Sqrt(2.0), Math.PI / 4.0, 1));
        if (shape == DrawingShape.Triangle)
            return One(Polygon(3, 0.09 / Math.Sqrt(3.0), Math.PI / 2.0, 1));
        if (shape == DrawingShape.Star)
            return One(Polygon(5, 0.045, Math.PI / 2.0, 2));
        return TextStrokes(text, out error);
    }

    /// <summary>Çizgilerden planı kurar; çizgi yoksa veya yazı geçersizse null döner ve error nedeni verir.</summary>
    public static SegmentPlan Create(DrawingShape shape, string text, out string error)
    {
        return Create(shape, text, null, out error);
    }

    /// <summary>Planı kurar; serbest çizimde sketch kullanılır.</summary>
    public static SegmentPlan Create(DrawingShape shape, string text, List<double[]> sketch, out string error)
    {
        List<double[]> strokes = Strokes(shape, text, sketch, out error);
        if (strokes == null)
            return null;
        SegmentPlan plan = new SegmentPlan();
        plan.Start = new Point3(strokes[0][0], strokes[0][1], PenUpZM);
        plan.PitchRad = Math.PI / 2.0;
        plan.InitialGripper = 0.0;   // kalem tutucuda
        Point3 here = plan.Start;
        for (int k = 0; k < strokes.Count; k++)
        {
            double[] s = strokes[k];
            Point3 above = new Point3(s[0], s[1], PenUpZM);
            if (k > 0)
                here = Add(plan, above, Math.Max(PenMoveS, Distance(here, above) / TravelSpeedMps), "sonraki çizgiye gidiyor", false);
            here = Add(plan, new Point3(s[0], s[1], PenDownZM), PenMoveS, "kalemi indiriyor", false);
            for (int j = 2; j + 1 < s.Length; j += 2)
            {
                Point3 next = new Point3(s[j], s[j + 1], PenDownZM);
                here = Add(plan, next, Math.Max(MinSegmentS, Distance(here, next) / DrawSpeedMps), "çiziyor", true);
            }
            here = Add(plan, new Point3(here.X, here.Y, PenUpZM), PenMoveS, "kalemi kaldırıyor", false);
        }
        AddPark(plan);
        return plan;
    }

    // Kâğıt düzleminde (a sağa = +y, b yukarı = −x) bir noktayı taban çerçevesine (x, y) çevirir.
    private static void Put(List<double> line, double a, double b)
    {
        line.Add(CenterXM - b);
        line.Add(a);
    }

    // Düzgün çokgen veya yıldız: n köşe, yarıçap r, ilk köşe açısı a0; step = 2 ise köşeler birer atlanır (yıldız).
    private static double[] Polygon(int n, double r, double a0, int step)
    {
        List<double> line = new List<double>();
        for (int k = 0; k <= n; k++)
        {
            double a = a0 + 2.0 * Math.PI * ((k * step) % n) / n;
            Put(line, r * Math.Cos(a), r * Math.Sin(a));
        }
        return line.ToArray();
    }

    // Yazıyı ortalanmış olarak harf harf çizgilere çevirir.
    private static List<double[]> TextStrokes(string text, out string error)
    {
        error = "";
        string t = text == null ? "" : text.Trim();
        if (t.Length == 0 || t.Length > MaxTextLength)
        {
            error = "Yazı 1 ile " + MaxTextLength + " karakter arasında olmalıdır.";
            return null;
        }
        double unit = LetterHeightM / StrokeFont.Height;
        double advance = (StrokeFont.Width + 2) * unit;   // harf genişliği + 2 birim boşluk
        double left = -(t.Length * advance - 2 * unit) / 2.0;
        List<double[]> strokes = new List<double[]>();
        for (int c = 0; c < t.Length; c++)
        {
            int[][] glyph = StrokeFont.Glyph(t[c]);
            if (glyph == null)
            {
                error = "\"" + t[c] + "\" karakteri çizilemiyor (harfler, rakamlar, boşluk ve - kullanılabilir).";
                return null;
            }
            for (int g = 0; g < glyph.Length; g++)
            {
                List<double> line = new List<double>();
                for (int j = 0; j + 1 < glyph[g].Length; j += 2)
                    Put(line, left + c * advance + glyph[g][j] * unit, glyph[g][j + 1] * unit - LetterHeightM / 2.0);
                strokes.Add(line.ToArray());
            }
        }
        if (strokes.Count == 0)
            error = "Yazıda çizilecek karakter yok.";
        return strokes.Count == 0 ? null : strokes;
    }

    // Çizim bitince kol yay çizerek kâğıdın yanına çekilir ve tutucuyu 45° kaldırır: kalem yazının üstünde durmaz.
    private static void AddPark(SegmentPlan plan)
    {
        Point3 park = new Point3(ParkRadiusM * Math.Cos(ParkAzimuthRad), ParkRadiusM * Math.Sin(ParkAzimuthRad), ParkZM);
        PlanSegment s = new PlanSegment(park, ParkS, "kalemi kenara çekiyor", 0.0, false, false, true);
        s.PitchRad = Math.PI / 4.0;
        plan.Segments.Add(s);
    }

    private static Point3 Add(SegmentPlan plan, Point3 end, double durationS, string phase, bool drawing)
    {
        plan.Segments.Add(new PlanSegment(end, durationS, phase, 0.0, false, drawing, false));
        return end;
    }

    private static List<double[]> One(double[] line)
    {
        List<double[]> list = new List<double[]>();
        list.Add(line);
        return list;
    }

    private static double Distance(Point3 a, Point3 b)
    {
        double dx = b.X - a.X, dy = b.Y - a.Y, dz = b.Z - a.Z;
        return Math.Sqrt(dx * dx + dy * dy + dz * dz);
    }
}
