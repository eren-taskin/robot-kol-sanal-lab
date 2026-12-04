using System;
using RobotArm.Simulation.Kinematics;

namespace RobotArm.Simulation.Simulation;

/// <summary>
/// Restoranın iç düzeni (1:10 maket): kapının iç sağında dikdörtgen bir masa ve çevresinde beş sandalye (kuzeyde iki,
/// güneyde iki, batı başında bir). Müşteri kapıdan geçince kendi sandalyesine giden yolu izler: sandalyelerin arkasındaki
/// koridora iner, koridor boyunca sandalyesinin hizasına yürür, sandalyenin önüne geçip masaya dönük oturur. Yollar
/// kolun çalışma alanından (masanın batısı ve kapının sol yanı) uzak tutulur. Arayüz masayı ve sandalyeleri buradan çizer.
/// </summary>
public static class RestaurantLayout
{
    /// <summary>Masanın ortası (masada), m: kapı aralığının sağında, kolun erişiminin dışında.</summary>
    public static readonly Point3 TableCenter = new Point3(0.36, -0.03, 0.0);

    /// <summary>Masanın x ve y boyunca yarı boyları, m (gerçekte 1,0 m × 0,6 m).</summary>
    public const double TableHalfX = 0.05, TableHalfY = 0.03;

    /// <summary>Masanın yüksekliği, m (gerçekte 75 cm).</summary>
    public const double TableHeightM = 0.075;

    /// <summary>Sandalye oturağının yüksekliği, m (gerçekte 45 cm).</summary>
    public const double SeatHeightM = 0.045;

    /// <summary>Sandalye ortasının masa kenarına uzaklığı, m.</summary>
    public const double ChairOffsetM = 0.022;

    /// <summary>Sandalyelerin arkasındaki koridorun sandalye ortasına uzaklığı, m (müşteri sandalyeye buradan girer).</summary>
    public const double AisleM = 0.03;

    private static readonly double[] SeatDx = { 0.025, -0.025, 0.025, -0.025, 0.0 };   // sandalyenin masa ortasına göre x kayması
    private static readonly int[] SeatSide = { 1, 1, -1, -1, 0 };                      // +1 kuzey, −1 güney, 0 batı başı

    /// <summary>Sandalye sayısı (gruptaki en çok müşteri kadar).</summary>
    public const int SeatCount = 5;

    /// <summary>k. sandalyenin ortası (yerde), m.</summary>
    public static Point3 Seat(int k)
    {
        Point3 c = TableCenter;
        if (SeatSide[k] == 0)
            return new Point3(c.X - TableHalfX - ChairOffsetM, c.Y, 0.0);
        return new Point3(c.X + SeatDx[k], c.Y + SeatSide[k] * (TableHalfY + ChairOffsetM), 0.0);
    }

    /// <summary>k. sandalyede oturanın baktığı yön, rad (x ekseninden; masanın ortasına doğru).</summary>
    public static double SeatFacingRad(int k)
    {
        Point3 s = Seat(k);
        return SeatSide[k] == 0 ? 0.0 : Math.Atan2(TableCenter.Y - s.Y, 0.0);
    }

    /// <summary>
    /// k. müşterinin kapıdan geçtikten sonraki yolu (yerde, m): koridora iniş, koridor boyunca sandalye hizası,
    /// sandalye. Yürüyüş kapı aralığının ortasından (PathX) başlar.
    /// </summary>
    public static Point3[] Route(int k)
    {
        Point3 s = Seat(k);
        double aisleY = SeatSide[k] == 0 ? s.Y : s.Y + SeatSide[k] * AisleM;
        double aisleX = SeatSide[k] == 0 ? s.X - AisleM : s.X;
        return new Point3[] { new Point3(CustomerGroup.PathX, aisleY, 0.0), new Point3(aisleX, aisleY, 0.0), s };
    }
}
