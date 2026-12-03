using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Forms;

/// <summary>
/// Reçel imalathanesinin nesneleri: bandın başındaki dolum makinesi (kavanozlar buradan çıkar), masadaki 2×2 bölmeli
/// karton koli ve kavanozlar (cam gövde, içinde koyu kırmızı reçel, krem etiket, kırmızı kapak). Ölçüler ve yerler
/// Core'daki JamPackingTask'tan, kavanozların anlık yerleri canlı okumadan gelir; bu sınıf yalnız çizer.
/// </summary>
public class Jam3D : ModelVisual3D
{
    private static readonly Color Cardboard = Color.FromRgb(0xb0, 0x7a, 0x45);
    private static readonly Color Jam = Color.FromRgb(0x9f, 0x12, 0x39);
    private static readonly Color Lid = Color.FromRgb(0xdc, 0x26, 0x26);
    private static readonly Color Label = Color.FromRgb(0xfe, 0xf3, 0xc7);

    private readonly ModelVisual3D fixedParts = new ModelVisual3D();
    private readonly ModelVisual3D[] jars = new ModelVisual3D[JamPackingTask.Count];

    /// <summary>Nesneleri kurar; görev seçilene dek hepsi gizlidir.</summary>
    public Jam3D()
    {
        Children.Add(fixedParts);
        for (int k = 0; k < jars.Length; k++)
        {
            jars[k] = BuildJar();
            Children.Add(jars[k]);
        }
        SetJars(null);
    }

    /// <summary>Dolum makinesini ve koliyi gösterir ya da kaldırır.</summary>
    public void SetLine(bool on)
    {
        fixedParts.Children.Clear();
        if (!on)
            return;
        fixedParts.Children.Add(Filler());
        fixedParts.Children.Add(Crate());
    }

    /// <summary>Kavanozları alt yüzlerinin ortalarına koyar (null olanlar ve dizi null ise hepsi gizli).</summary>
    public void SetJars(Point3[] bottoms)
    {
        for (int k = 0; k < jars.Length; k++)
        {
            Point3 b = bottoms != null && k < bottoms.Length ? bottoms[k] : null;
            jars[k].Transform = b == null ? new TranslateTransform3D(0, 0, -10) : new TranslateTransform3D(b.X, b.Y, b.Z);
        }
    }

    // Kavanoz: cam gövde, reçel, etiket bandı ve kapak; alt yüzün ortası orijindedir.
    private static ModelVisual3D BuildJar()
    {
        double r = JamPackingTask.JarRadiusM, h = JamPackingTask.JarHeightM;
        ModelVisual3D jar = new ModelVisual3D();
        jar.Children.Add(Cylinder(0.0005, 0.74 * h, 0.92 * r, Theme.Material(Jam)));
        jar.Children.Add(Cylinder(0.26 * h, 0.58 * h, 1.02 * r, Theme.Material(Label)));
        jar.Children.Add(Cylinder(0.0, 0.86 * h, r, MaterialHelper.CreateMaterial(Color.FromArgb(70, 230, 240, 255))));
        jar.Children.Add(Cylinder(0.86 * h, h, r, Theme.Material(Lid)));   // kapak 7 mm; parmaklar onu sarar
        return jar;
    }

    // Dolum makinesi: bandın başını örten koyu gövde, önünde kavanozların çıktığı ağız ve "REÇEL" yazısı.
    private static ModelVisual3D Filler()
    {
        double x = ConveyorTask.BeltX, y = JamPackingTask.FillerY + 0.05;
        ModelVisual3D m = new ModelVisual3D();
        m.Children.Add(Box(x, y, 0.05, 0.11, 0.10, 0.10, Theme.Material(Theme.ArmDark)));
        m.Children.Add(Box(x, y - 0.051, 0.032, 0.04, 0.003, 0.06, Theme.Glow(Lid)));
        m.Children.Add(Cylinder3(new Point3D(x, y, 0.10), new Point3D(x, y, 0.14), 0.05, Theme.Material(Jam)));
        BillboardTextVisual3D label = new BillboardTextVisual3D();
        label.Text = Lang.T("REÇEL");
        label.Position = new Point3D(x, y, 0.17);
        label.FontWeight = System.Windows.FontWeights.Bold;
        label.Foreground = new SolidColorBrush(Lid);
        label.Background = Brushes.Transparent;
        m.Children.Add(label);
        return m;
    }

    // Koli: karton taban, dört duvar ve bölmeleri ayıran iki ara duvar; kolinin eksenleri taban yönüne döndürülür.
    private static ModelVisual3D Crate()
    {
        double half = JamPackingTask.CellPitchM, wall = JamPackingTask.CrateBoardM, h = JamPackingTask.CrateWallM, z = h / 2;
        double div = JamPackingTask.DividerFraction;
        Material m = Theme.Material(Cardboard);
        ModelVisual3D crate = new ModelVisual3D();
        crate.Children.Add(Box(0, 0, JamPackingTask.CrateFloorM / 2, 2 * half, 2 * half, JamPackingTask.CrateFloorM, m));
        crate.Children.Add(Box(half, 0, z, wall, 2 * half, h, m));
        crate.Children.Add(Box(-half, 0, z, wall, 2 * half, h, m));
        crate.Children.Add(Box(0, half, z, 2 * half, wall, h, m));
        crate.Children.Add(Box(0, -half, z, 2 * half, wall, h, m));
        crate.Children.Add(Box(0, 0, z * div, wall, 2 * half, div * h, m));
        crate.Children.Add(Box(0, 0, z * div, 2 * half, wall, div * h, m));
        Point3 c = JamPackingTask.CrateCenter();
        Transform3DGroup g = new Transform3DGroup();
        g.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), JamPackingTask.CrateAngleRad * 180.0 / Math.PI)));
        g.Children.Add(new TranslateTransform3D(c.X, c.Y, 0));
        crate.Transform = g;
        return crate;
    }

    private static PipeVisual3D Cylinder(double z0, double z1, double radius, Material m)
    {
        return Cylinder3(new Point3D(0, 0, z0), new Point3D(0, 0, z1), 2 * radius, m);
    }

    private static PipeVisual3D Cylinder3(Point3D a, Point3D b, double diameter, Material m)
    {
        PipeVisual3D p = new PipeVisual3D();
        p.Point1 = a;
        p.Point2 = b;
        p.Diameter = diameter;
        p.Material = m;
        return p;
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
