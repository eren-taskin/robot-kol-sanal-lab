using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>Restoranın dışı: taş kaldırım, kapının üstünde çizgili tente, iki duvar lambası, saksı bitkileri, menü tahtası.</summary>
public partial class Restaurant3D
{
    private static readonly Color Stone = Color.FromRgb(0x9a, 0x9e, 0xa6);
    private static readonly Color Terracotta = Color.FromRgb(0xb8, 0x5c, 0x38);
    private static readonly Color Slate = Color.FromRgb(0x26, 0x2b, 0x30);
    private static readonly Color WarmLight = Color.FromRgb(0xff, 0xd2, 0x7a);

    private const double SidewalkDepthM = 0.20;      // kaldırımın duvardan dışarı genişliği, m
    private const double AwningTopZ = 0.235;         // tentenin duvara tutturulduğu yükseklik, m
    private const double AwningDropM = 0.03;         // tentenin ön kenarının düşüşü, m
    private const double AwningDepthM = 0.07;        // tentenin duvardan dışarı uzanması, m
    private const double AwningOverhangM = 0.02;     // tentenin kapı aralığından iki yana taşması, m
    private const int AwningStripes = 7;             // tentedeki şerit sayısı
    private const double AwningSheetM = 0.002;       // tente kumaşının kalınlığı, m
    private const double ValanceM = 0.012;           // tentenin ön sarkan saçağı, m
    private const double LampZ = 0.165, LampOutM = 0.012, LampRadiusM = 0.005, LampSideM = 0.018;   // duvar lambası, m
    private const double PotHeightM = 0.03, PotTopRadiusM = 0.012, PotBottomRadiusM = 0.009;       // saksı, m
    private const double PlantRadiusM = 0.012, PlantOutM = 0.03, PlantSideM = 0.045;                // bitki, m
    private const double MenuX = 0.36, MenuOutM = 0.07, MenuWidthM = 0.035, MenuHeightM = 0.05, MenuLeanDeg = 12.0;  // menü tahtası

    // Dışarıdaki her şey (duvarın dış yüzünden, y = HingeY + duvar kalınlığı, ileride).
    private static ModelVisual3D Outside()
    {
        double face = SwingDoor.HingeY + DoorScene.WallThicknessM;
        ModelVisual3D o = new ModelVisual3D();
        o.Children.Add(Box((DoorScene.WallMinX + DoorScene.WallMaxX) / 2, face + SidewalkDepthM / 2, FloorThicknessM / 2,
            DoorScene.WallMaxX - DoorScene.WallMinX, SidewalkDepthM, FloorThicknessM, Theme.Material(Stone)));
        o.Children.Add(Awning(face));
        double[] lampX = { SwingDoor.HingeX - LampSideM, SwingDoor.HingeX + SwingDoor.WidthM + LampSideM };
        double[] plantX = { SwingDoor.HingeX - PlantSideM, SwingDoor.HingeX + SwingDoor.WidthM + PlantSideM };
        for (int k = 0; k < 2; k++)
        {
            o.Children.Add(Sphere(new Point3D(lampX[k], face + LampOutM, LampZ), LampRadiusM, Theme.Glow(WarmLight)));
            o.Children.Add(Pipe(new Point3D(lampX[k], face, LampZ), new Point3D(lampX[k], face + LampOutM, LampZ), LegDiameterM,
                Theme.Material(Slate)));
            o.Children.Add(Plant(plantX[k], face + PlantOutM));
        }
        o.Children.Add(MenuBoard(face));
        return o;
    }

    // Tente: kapı aralığının üstünde duvardan dışarı ve aşağı eğik, bordo ve krem şeritli; önünde sarkan saçak.
    private static ModelVisual3D Awning(double face)
    {
        double x0 = SwingDoor.HingeX - AwningOverhangM, x1 = SwingDoor.HingeX + SwingDoor.WidthM + AwningOverhangM;
        double w = (x1 - x0) / AwningStripes, len = Math.Sqrt(AwningDepthM * AwningDepthM + AwningDropM * AwningDropM);
        double slopeDeg = -Math.Atan2(AwningDropM, AwningDepthM) * 180.0 / Math.PI;
        ModelVisual3D a = new ModelVisual3D();
        for (int k = 0; k < AwningStripes; k++)
        {
            Material m = Theme.Material(k % 2 == 0 ? Burgundy : Cloth);
            BoxVisual3D stripe = Box(0, 0, 0, w, len, AwningSheetM, m);
            Transform3DGroup g = new Transform3DGroup();
            g.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), slopeDeg)));   // dışarı doğru iner
            g.Children.Add(new TranslateTransform3D(x0 + (k + 0.5) * w, face + AwningDepthM / 2, AwningTopZ - AwningDropM / 2));
            stripe.Transform = g;
            a.Children.Add(stripe);
            a.Children.Add(Box(x0 + (k + 0.5) * w, face + AwningDepthM, AwningTopZ - AwningDropM - ValanceM / 2, w, AwningSheetM, ValanceM, m));
        }
        return a;
    }

    // Saksı bitkisi: toprak rengi saksı ve üstünde üç yaprak kümesi.
    private static ModelVisual3D Plant(double x, double y)
    {
        ModelVisual3D p = new ModelVisual3D();
        TruncatedConeVisual3D pot = new TruncatedConeVisual3D();
        pot.Origin = new Point3D(x, y, 0);
        pot.Normal = new Vector3D(0, 0, 1);
        pot.Height = PotHeightM;
        pot.BaseRadius = PotBottomRadiusM;
        pot.TopRadius = PotTopRadiusM;
        pot.Material = Theme.Material(Terracotta);
        p.Children.Add(pot);
        Material leaf = Theme.Material(Leaf);
        double z = PotHeightM + PlantRadiusM * 0.6;   // yapraklar saksının ağzına oturur
        p.Children.Add(Sphere(new Point3D(x, y, z + PlantRadiusM * 0.8), PlantRadiusM, leaf));
        p.Children.Add(Sphere(new Point3D(x - PlantRadiusM * 0.6, y, z), PlantRadiusM * 0.85, leaf));
        p.Children.Add(Sphere(new Point3D(x + PlantRadiusM * 0.6, y, z), PlantRadiusM * 0.85, leaf));
        return p;
    }

    // Menü tahtası: kaldırımda, kapıya doğru hafifçe eğik duran kara tahta ve ahşap çerçevesi.
    private static ModelVisual3D MenuBoard(double face)
    {
        ModelVisual3D m = new ModelVisual3D();
        m.Children.Add(Box(0, 0, MenuHeightM / 2, MenuWidthM, ChairBoardM, MenuHeightM, Theme.Material(Slate)));
        m.Children.Add(Box(0, -ChairBoardM, MenuHeightM * 0.85, MenuWidthM * 0.7, ChairBoardM / 2, MenuHeightM * 0.08,
            Theme.Material(Colors.WhiteSmoke)));   // tahtadaki yazı çizgisi
        Transform3DGroup g = new Transform3DGroup();
        g.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), MenuLeanDeg)));
        g.Children.Add(new TranslateTransform3D(MenuX, face + MenuOutM, 0));
        m.Transform = g;
        return m;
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
}
