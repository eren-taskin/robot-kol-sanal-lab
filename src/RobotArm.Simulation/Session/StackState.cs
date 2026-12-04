using System;
using System.Collections.Generic;
using System.Globalization;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Kule görevinde blokların durumu. Bloklar başta kendi alanlarında, alanın karesiyle hizalı durur (yaw = alanın açısı,
/// tutucunun o alana indiği açı; A→B'deki masadaki blok gibi).
/// <para>
/// <b>WinForms'tan bilinçli fark (4 Aralık, web):</b> WinForms çekirdeği bloğu kavrayınca tutucunun ortasına çekiyor ve
/// tutucunun yönüne döndürüyordu; bırakınca alttaki bloğa oturtuyordu. Böylece kulenin düzgünlüğü kontrolcünün takip
/// başarısına bağlı değildi. Burada oturtma yoktur:
/// </para>
/// <list type="bullet">
/// <item>Kavrama: blok, tutucuya alındığı andaki gerçek göreli konumunu ve yönünü (takım çerçevesinde) korur; taşınırken
/// takımla birlikte gider.</item>
/// <item>Bırakma: blok, bırakıldığı andaki x, y'sini ve yaw'ını korur; yalnız dikey olarak altındaki yüzeye (kule boşsa
/// masaya, değilse kulenin en üstteki bloğuna) iner.</item>
/// <item>Kütle merkezi (bloğun ortası) alttaki bloğun üst yüzünün (kendi yaw'ıyla dönmüş kare) dışındaysa blok devrilir:
/// <see cref="DroppedBlock"/> ile, kaydığı yöne itilerek masaya düşer; sonuç "kule devrildi".</item>
/// <item>Kuledeki her bloğun alttakine göre yatay kayıklığı (m) ve yaw farkı (rad, küpün 90° bakışımıyla ±45°'ye
/// indirilmiş) her güncellemede hesaplanır.</item>
/// </list>
/// Bu sınıf yalnız sahneyi izler; kolun dinamiğine girmez (taşınan kütle planın kavrama anlarından gelir).
/// </summary>
public class StackState
{
    /// <summary>Devrilen bloğun kaydığı yöne itilme hızı, m/s (DroppedBlock'un kenardan devrilme itişiyle aynı).</summary>
    public const double TopplePushMps = 0.15;

    private readonly SegmentPlan plan;
    private readonly double approachS;
    private readonly ArmParameters parameters;
    private readonly double gravityMps2;
    private readonly Point3[] centers = new Point3[StackPlan.Count];
    private readonly double[][] rotations = new double[StackPlan.Count][];   // dünya yönü, satır satır 3×3
    private readonly double[][] relative = new double[StackPlan.Count][];    // tutucudayken takım çerçevesinde: konum (3) + yön (9)
    private readonly List<int> tower = new List<int>();                      // kuledeki bloklar, alttan üste
    private readonly DroppedBlock[] falling = new DroppedBlock[StackPlan.Count];
    private bool wasCarrying;

    /// <summary>Kule görevinin planı, kol parametreleri ve yerçekimi ivmesiyle (m/s²) blokları ilk yerlerine koyar.</summary>
    public StackState(SegmentPlan plan, double approachS, ArmParameters parameters, double gravityMps2 = 9.81)
    {
        this.plan = plan;
        this.approachS = approachS;
        this.parameters = parameters;
        this.gravityMps2 = gravityMps2;
        for (int k = 0; k < StackPlan.Count; k++)
        {
            Point3 s = StackPlan.Source(k);
            centers[k] = new Point3(s.X, s.Y, DroppedBlock.HalfM);
            rotations[k] = Yawed(Math.Atan2(s.Y, s.X));   // alanın karesiyle hizalı
        }
    }

    /// <summary>Kuleye sağlam oturan blok sayısı.</summary>
    public int Stacked { get { return tower.Count; } }

    /// <summary>İlk devrilen blok varsa sırası (1'den), yoksa 0.</summary>
    public int ToppledBlock { get; private set; }

    /// <summary>Şu an tutucudaki blok (yoksa −1).</summary>
    public int CarriedBlock { get; private set; } = -1;

    /// <summary>Blokların merkezleri, m.</summary>
    public Point3[] Centers { get { return centers; } }

    /// <summary>Blokların dünya yönleri (satır satır 3×3; sütunlar bloğun x, y, z eksenleri).</summary>
    public double[][] Rotations { get { return rotations; } }

    /// <summary>Kuledeki bloklar, alttan üste (blok sıraları, 0'dan).</summary>
    public IReadOnlyList<int> Tower { get { return tower; } }

    /// <summary>k. blok kulede mi.</summary>
    public bool InTower(int k) { return tower.Contains(k); }

    /// <summary>Kuledeki her bloğun (ikinciden başlayarak) alttakine göre yatay kayıklığı, m.</summary>
    public double[] OffsetsM
    {
        get
        {
            double[] d = new double[Math.Max(0, tower.Count - 1)];
            for (int i = 1; i < tower.Count; i++)
            {
                Point3 a = centers[tower[i - 1]], b = centers[tower[i]];
                d[i - 1] = Math.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));
            }
            return d;
        }
    }

    /// <summary>Kuledeki her bloğun (ikinciden başlayarak) alttakine göre yaw farkı, rad, [−π/4; π/4] (küp 90°'de aynıdır).</summary>
    public double[] YawDiffsRad
    {
        get
        {
            double[] d = new double[Math.Max(0, tower.Count - 1)];
            for (int i = 1; i < tower.Count; i++)
                d[i - 1] = FoldQuarter(YawOf(rotations[tower[i]]) - YawOf(rotations[tower[i - 1]]));
            return d;
        }
    }

    /// <summary>Kuledeki en büyük kayıklık, m; kulede iki blok yoksa NaN.</summary>
    public double MaxOffsetM
    {
        get
        {
            double[] d = OffsetsM;
            double max = double.NaN;
            foreach (double x in d)
                max = double.IsNaN(max) ? x : Math.Max(max, x);
            return max;
        }
    }

    /// <summary>Kulenin durumu sözle, ör. "kulede 3/3 blok, en büyük kayıklık 2,4 mm".</summary>
    public string Describe()
    {
        double max = MaxOffsetM;
        string offset = double.IsNaN(max) ? "" : ", en büyük kayıklık "
            + (max * 1000.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " mm";
        if (ToppledBlock > 0)
            return "kule devrildi (" + ToppledBlock + ". blok)" + offset;
        string held = CarriedBlock >= 0 ? " · " + (CarriedBlock + 1) + ". blok tutucuda" : "";
        return "kulede " + Stacked + "/" + StackPlan.Count + " blok" + offset + held;
    }

    /// <summary>k. bloğun durumu sözle: "tutucuda", "kulede", "devrildi", "masada".</summary>
    public string StateOf(int k)
    {
        if (k == CarriedBlock)
            return "tutucuda";
        if (tower.Contains(k))
            return "kulede";
        return falling[k] != null ? "devrildi" : "masada";
    }

    /// <summary>Yeni örneklerle blokları günceller: kavrayınca tutucuya alır, bırakınca yüzeye indirir ya da devirir.</summary>
    public void Update(List<SimulationSample> samples, ITaskStatus status)
    {
        for (int n = 0; n < samples.Count; n++)
        {
            SimulationSample s = samples[n];
            for (int k = 0; k < StackPlan.Count; k++)
                if (falling[k] != null && !falling[k].Settled)
                {
                    falling[k].AdvanceTo(s.TimeS);
                    centers[k] = falling[k].Position;
                }
            bool carrying = status.CarryingAt(s.TimeS);
            int leg = StackPlan.LegAt(plan, approachS, s.TimeS);
            Frame3 tool = LinkFrames.Compute(parameters, s.Q)[4];
            if (carrying)
            {
                if (!wasCarrying || CarriedBlock != leg)
                    Grasp(leg, tool);
                CarriedBlock = leg;
                Hold(leg, tool);
            }
            else if (wasCarrying && CarriedBlock >= 0)
            {
                Release(CarriedBlock, centers[CarriedBlock], YawOf(rotations[CarriedBlock]), s.TimeS);
                CarriedBlock = -1;
            }
            wasCarrying = carrying;
        }
    }

    // Kavrama anı: bloğun takım çerçevesindeki gerçek konumu ve yönü saklanır (tutucunun ortasına çekilmez).
    private void Grasp(int k, Frame3 tool)
    {
        tower.Remove(k);
        falling[k] = null;
        double[] r = tool.Rotation;
        Point3 c = centers[k];
        double dx = c.X - tool.Origin.X, dy = c.Y - tool.Origin.Y, dz = c.Z - tool.Origin.Z;
        double[] rel = new double[12];
        // konum: Rᵀ·(c − O)
        rel[0] = r[0] * dx + r[3] * dy + r[6] * dz;
        rel[1] = r[1] * dx + r[4] * dy + r[7] * dz;
        rel[2] = r[2] * dx + r[5] * dy + r[8] * dz;
        // yön: Rᵀ·R_blok
        double[] b = rotations[k];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                rel[3 + 3 * i + j] = r[i] * b[j] + r[3 + i] * b[3 + j] + r[6 + i] * b[6 + j];
        relative[k] = rel;
    }

    // Tutucudayken: blok = takım çerçevesi · kavramadaki göreli konum ve yön.
    private void Hold(int k, Frame3 tool)
    {
        double[] rel = relative[k];
        double[] r = tool.Rotation;
        centers[k] = tool.Apply(rel[0], rel[1], rel[2]);
        double[] b = new double[9];
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                b[3 * i + j] = r[3 * i] * rel[3 + j] + r[3 * i + 1] * rel[6 + j] + r[3 * i + 2] * rel[9 + j];
        rotations[k] = b;
    }

    /// <summary>
    /// k. blok, merkezi released ve yaw'ı yawRad iken t anında bırakıldı. x, y ve yaw korunur; blok dikey olarak altındaki
    /// yüzeye iner. Kütle merkezi kulenin en üstteki bloğunun üst yüzünün dışındaysa devrilir ve masaya düşer.
    /// </summary>
    public void Release(int k, Point3 released, double yawRad, double t)
    {
        rotations[k] = Yawed(yawRad);
        if (tower.Count == 0)
        {
            centers[k] = new Point3(released.X, released.Y, DroppedBlock.HalfM);
            tower.Add(k);
            return;
        }
        int top = tower[tower.Count - 1];
        Point3 below = centers[top];
        double dx = released.X - below.X, dy = released.Y - below.Y, yawBelow = YawOf(rotations[top]);
        double cb = Math.Cos(yawBelow), sb = Math.Sin(yawBelow);
        double lx = cb * dx + sb * dy, ly = -sb * dx + cb * dy;   // alttaki bloğun çerçevesinde
        var onTop = new Point3(released.X, released.Y, below.Z + 2.0 * DroppedBlock.HalfM);
        if (Math.Abs(lx) <= DroppedBlock.HalfM && Math.Abs(ly) <= DroppedBlock.HalfM)
        {
            centers[k] = onTop;
            tower.Add(k);
            return;
        }
        // Devrilir: üst yüzün kenarından, kaydığı yöne itilerek masaya düşer (yerçekimsiz ortamda olduğu yerde kalır).
        if (ToppledBlock == 0)
            ToppledBlock = k + 1;
        centers[k] = onTop;
        if (gravityMps2 <= 0.0)
            return;
        double d = Math.Sqrt(dx * dx + dy * dy), ux = d > 1e-9 ? dx / d : 1.0, uy = d > 1e-9 ? dy / d : 0.0;
        var block = new DroppedBlock(FarBox, gravityMps2);
        block.Release(onTop, ux * TopplePushMps, uy * TopplePushMps, 0.0, t);
        falling[k] = block;
    }

    // Yalnız masaya çarpılsın diye çok uzaktaki bir kutu (DroppedBlock bir kutu ister; yığmada kutu yoktur).
    private static readonly DropBox FarBox = new DropBox(1000.0, 1000.0, 0.0);

    /// <summary>Düşey eksende yaw kadar dönmüş yön, satır satır 3×3.</summary>
    public static double[] Yawed(double yawRad)
    {
        double c = Math.Cos(yawRad), s = Math.Sin(yawRad);
        return new double[] { c, -s, 0.0, s, c, 0.0, 0.0, 0.0, 1.0 };
    }

    /// <summary>Yönün yaw'ı: bloğun x ekseninin yatay düzlemdeki açısı, rad.</summary>
    public static double YawOf(double[] r)
    {
        return Math.Atan2(r[3], r[0]);
    }

    // Açıyı küpün 90° bakışımıyla [−π/4; π/4]'e indirir.
    private static double FoldQuarter(double a)
    {
        double q = Math.PI / 2.0;
        return a - q * Math.Round(a / q);
    }
}
