using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Figürün duruşları (yalnız çizim; yer ve yön Core'dan gelir): ayakta, yürürken (adım evresi alınan yoldan: ayak
/// kaymaz; bacaklar ve kollar karşılıklı sallanır, geri giden bacağın dizi bükülür, gövde adımla hafifçe iner kalkar)
/// ve sandalyede otururken (uyluklar yatay, baldırlar dik, kollar masaya uzanır, kalça oturak yüksekliğinde).
/// </summary>
public partial class Human3D
{
    private const double StrideM = 0.13;        // bir yürüyüş çevriminde (iki adım) alınan yol, m (gerçekte ≈ 1,3 m)
    private const double LegSwingDeg = 24.0;    // uyluğun öne ve arkaya en çok sallanması, °
    private const double ArmSwingDeg = 20.0;    // kolun sallanması, °
    private const double KneeBendDeg = 30.0;    // geri giden bacağın dizinin en çok bükülmesi, °
    private const double ElbowRestDeg = -10.0;  // ayaktayken dirseğin hafif bükümü (eksi: ön kol öne), °
    private const double BobF = 0.012;          // yürürken gövdenin adımla inip kalkması, boyun kesri
    private const double SitHipDeg = -90.0, SitKneeDeg = 90.0;          // otururken: uyluk yatay öne, baldır dik
    private const double SitShoulderDeg = -35.0, SitElbowDeg = -55.0;  // otururken kollar masaya uzanır
    private const double MovedM = 1e-6;         // iki kare arasında bundan çok yer değiştiren figür yürüyordur, m
    private const double HiddenZ = -10.0;       // gizlenen figürün konduğu, görüş alanının dışındaki yükseklik, m

    private double lastX = double.NaN, lastY = double.NaN;
    private double phase;   // yürüyüş evresi, rad

    /// <summary>
    /// Figürü yerleştirir: feet ayakların ortası (oturuyorsa sandalyenin ortası, m), headingRad yüzün baktığı yön
    /// (x ekseninden, rad), seated sandalyede mi.
    /// </summary>
    public void Pose(Point3 feet, double headingRad, bool seated)
    {
        double moved = double.IsNaN(lastX) ? 0.0 : Math.Sqrt((feet.X - lastX) * (feet.X - lastX) + (feet.Y - lastY) * (feet.Y - lastY));
        lastX = feet.X;
        lastY = feet.Y;
        bool walking = !seated && moved > MovedM;
        if (walking)
            phase += 2.0 * Math.PI * moved / StrideM;
        yaw.Angle = (headingRad + Math.PI / 2.0) * 180.0 / Math.PI;   // yerel çerçevede figür −y'ye bakar
        double lift = 0.0;
        if (seated)
        {
            SetLimbs(SitHipDeg, SitHipDeg, SitKneeDeg, SitKneeDeg, SitShoulderDeg, SitElbowDeg);
            lift = RestaurantLayout.SeatHeightM - HipF * h;   // kalça oturakta
        }
        else if (walking)
        {
            double s = Math.Sin(phase);
            SetLimbs(-LegSwingDeg * s, LegSwingDeg * s, KneeBendDeg * Math.Max(0.0, -s), KneeBendDeg * Math.Max(0.0, s),
                0.0, ElbowRestDeg);
            shoulder[0].Angle = ArmSwingDeg * s;    // kol karşı bacakla birlikte sallanır
            shoulder[1].Angle = -ArmSwingDeg * s;
            lift = -BobF * h * (1.0 - Math.Abs(Math.Cos(phase)));
        }
        else
            SetLimbs(0.0, 0.0, 0.0, 0.0, 0.0, ElbowRestDeg);
        place.OffsetX = feet.X;
        place.OffsetY = feet.Y;
        place.OffsetZ = feet.Z + lift;
    }

    /// <summary>Figürü gizler (gruptaki müşteri sayısından fazlası); yürüyüş evresi sıfırlanır.</summary>
    public void Hide()
    {
        place.OffsetZ = HiddenZ;
        lastX = double.NaN;
        phase = 0.0;
    }

    // Eklem açıları, °: sol ve sağ kalça, sol ve sağ diz; iki omuz ve iki dirsek aynı.
    private void SetLimbs(double hipL, double hipR, double kneeL, double kneeR, double shoulders, double elbows)
    {
        hip[0].Angle = hipL;
        hip[1].Angle = hipR;
        knee[0].Angle = kneeL;
        knee[1].Angle = kneeR;
        for (int s = 0; s < 2; s++)
        {
            shoulder[s].Angle = shoulders;
            elbow[s].Angle = elbows;
        }
    }

    private static PipeVisual3D Pipe(Point3D a, Point3D b, double diameter, Material m)
    {
        PipeVisual3D p = new PipeVisual3D();
        p.Point1 = a;
        p.Point2 = b;
        p.Diameter = diameter;
        p.Material = m;
        return p;
    }

    private static SphereVisual3D Sphere(Point3D c, double r, Material m)
    {
        SphereVisual3D s = new SphereVisual3D();
        s.Center = c;
        s.Radius = r;
        s.Material = m;
        return s;
    }

    private static EllipsoidVisual3D Ellipsoid(Point3D c, double rx, double ry, double rz, Material m)
    {
        EllipsoidVisual3D e = new EllipsoidVisual3D();
        e.Center = c;
        e.RadiusX = rx;
        e.RadiusY = ry;
        e.RadiusZ = rz;
        e.Material = m;
        return e;
    }

    private static BoxVisual3D Box(double x, double y, double z, double lx, double ly, double lz, Material m)
    {
        BoxVisual3D b = new BoxVisual3D();
        b.Center = new Point3D(x, y, z);
        b.Length = lx;
        b.Width = ly;
        b.Height = lz;
        b.Material = m;
        return b;
    }
}
