using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;

namespace RobotArm.Simulation.Tasks;

/// <summary>
/// Reçel imalathanesi: dolum makinesinden çıkan kavanozlar bantta sırayla akar; kol her kavanoza yetişip hızını eşler,
/// onunla birlikte iner, kapağından kavrar, kaldırır ve masadaki kolinin 2×2 bölmelerinden sıradakine dik olarak
/// yerleştirir; parmaklar koli duvarlarının ve komşu kavanozların üstünde ve yanında en az 10 mm uzak kalır.
/// Bölmeler, taşınan kavanoz hiç dolu bölmenin üstünden geçmeyecek sırayla doldurulur (bkz. <see cref="Cell"/>).
/// Banttan yakalama ile al-bırak birleşir. Her kavanoz bir bant bacağıdır (ConveyorTask): bacak bitince kol banda döner
/// ve bir sonraki kavanozu bekler. Kavanozlar bantta, her biri tam kendi kavrama anında kolun önüne gelecek
/// aralıklarla dizilidir.
/// </summary>
public class JamPackingTask : IReferenceTask, ITaskStatus
{
    /// <summary>Kavanoz sayısı (koli 2×2).</summary>
    public const int Count = 4;

    /// <summary>
    /// Kolideki bölmelerin aralığı, m (koli 2 × 62 = 124 mm). Bu kolun bileği kendi ekseninde dönemez, parmaklar hep
    /// tabana dik yönde açılır; kapalı parmak uçlarının dışı eksenden 37 mm uzaktadır. Yan bölmedeki kavanoza en az 10 mm
    /// kalsın diye aralık 62 mm'dir.
    /// </summary>
    public const double CellPitchM = 0.062;

    /// <summary>
    /// Kolinin ortasının tabana uzaklığı (m) ve açısı (rad, bandın karşı yanında). Kavanoz koli duvarlarının 2 cm
    /// üstünden taşınırken takım noktası 106 mm'dedir; dik tutucu bu yüksekliğe yalnız tabandan 8–15 cm uzakta
    /// erişir. Dört bölmenin hepsi bu halkaya düşsün diye 11,3 cm.
    /// </summary>
    public const double CrateRadiusM = 0.113, CrateAngleRad = 70.0 * Math.PI / 180.0;

    /// <summary>Koli duvarlarının yüksekliği ve tabanının kalınlığı, m.</summary>
    public const double CrateWallM = 0.025, CrateFloorM = 0.002;

    /// <summary>Koli duvarlarının ve ara duvarların kalınlığı, m; ara duvarlar duvar boyunun <see cref="DividerFraction"/>'ı kadardır.</summary>
    public const double CrateBoardM = 0.003, DividerFraction = 0.8;

    /// <summary>Kavanozun yarıçapı ve boyu, m (gövde ve kapak 25 mm: parmaklar kapağı sarar).</summary>
    public const double JarRadiusM = 0.0125, JarHeightM = 0.05;

    /// <summary>Dolum makinesinin bant üstündeki çıkışı (y), m: kavanozlar burada görünür.</summary>
    public const double FillerY = 0.30;

    /// <summary>Bir kavanozu koliye koyduktan sonra banda dönüş süresi, s.</summary>
    public const double ReturnS = 1.5;

    private readonly ConveyorTask[] legs = new ConveyorTask[Count];

    /// <summary>Görevi kurar: her bacak bir öncekinin bittiği duruştan başlar.</summary>
    public JamPackingTask(ArmParameters p, double[] start, double beltSpeedMps, double approachS)
    {
        double from = 0.0, at = approachS;
        double[] q = start;
        for (int k = 0; k < Count; k++)
        {
            legs[k] = new ConveyorTask(p, q, beltSpeedMps, from, at, Cell(k));
            from = legs[k].TotalS;
            at = from + ReturnS;
            q = legs[k].At(from).Q;
        }
    }

    /// <summary>k. kavanozun bacağı.</summary>
    public ConveyorTask Leg(int k) { return legs[k]; }

    /// <summary>Görevin toplam süresi, s (son kavanoz kolide, kol yukarıda).</summary>
    public double TotalS { get { return legs[Count - 1].TotalS; } }

    /// <summary>Kolinin ortası (masada), m.</summary>
    public static Point3 CrateCenter()
    {
        return new Point3(CrateRadiusM * Math.Cos(CrateAngleRad), CrateRadiusM * Math.Sin(CrateAngleRad), 0.0);
    }

    /// <summary>
    /// k. bölmenin ortası (masada), m: önce tabana yakın sıra, sonra uzak sıra; her sırada önce banttan uzak yan. Kavanoz
    /// koliye bant yanından, sırasının yayı üzerinden girer; uzak yan önce dolunca hiç dolu bölmenin üstünden geçmez.
    /// </summary>
    public static Point3 Cell(int k)
    {
        double radial = (k / 2 == 0 ? -0.5 : 0.5) * CellPitchM, side = (k % 2 == 0 ? 0.5 : -0.5) * CellPitchM;
        double ux = Math.Cos(CrateAngleRad), uy = Math.Sin(CrateAngleRad);   // tabandan dışarı
        Point3 c = CrateCenter();
        return new Point3(c.X + radial * ux - side * uy, c.Y + radial * uy + side * ux, 0.0);
    }

    /// <summary>t anında çalışan bacağın sırası.</summary>
    public int LegAt(double t)
    {
        for (int k = 0; k < Count - 1; k++)
        {
            if (t < legs[k].TotalS)
                return k;
        }
        return Count - 1;
    }

    /// <summary>Bacakların hepsi kolun erişim alanında mı; değilse Türkçe neden.</summary>
    public string Validate()
    {
        for (int k = 0; k < Count; k++)
        {
            string e = legs[k].Validate();
            if (e.Length > 0)
                return (k + 1) + ". kavanoz: " + e;
        }
        return "";
    }

    /// <summary>t anındaki referans (çalışan bacağın).</summary>
    public JointReference At(double t) { return legs[LegAt(t)].At(t); }

    /// <summary>Görev aşaması: "kavanoz 2/4 · kavanoza yetişiyor".</summary>
    public string PhaseAt(double t)
    {
        int k = LegAt(t);
        string phase = legs[k].PhaseAt(t);
        return phase == "bitti" ? "bitti" : "kavanoz " + (k + 1) + "/" + Count + " · " + phase;
    }

    /// <summary>Tutucu açıklığı (çalışan bacağın).</summary>
    public double GripperOpeningAt(double t) { return legs[LegAt(t)].GripperOpeningAt(t); }

    /// <summary>Kavanoz tutucuda mı (çalışan bacağın planına göre).</summary>
    public bool CarryingAt(double t) { return legs[LegAt(t)].CarryingAt(t); }

    /// <summary>Bu görevde kalem yoktur.</summary>
    public bool DrawingAt(double t) { return false; }

    /// <summary>Tek blok yoktur: kavanozları JamLine (oturum) yerleştirir.</summary>
    public Point3 BlockPositionAt(double t) { return null; }

    /// <summary>Kolideki kavanoz sayısı, plana göre.</summary>
    public string BlockPlaceAt(double t)
    {
        int packed = 0;
        for (int k = 0; k < Count; k++)
        {
            if (t >= legs[k].GraspStartS && !legs[k].CarryingAt(t))
                packed++;
        }
        return "kolide " + packed + "/" + Count + " kavanoz";
    }
}
