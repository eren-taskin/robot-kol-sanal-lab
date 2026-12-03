using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>Kapı sahnesinin sabit parçaları: cam duvar, kapı aralığının çerçevesi, menteşe ve takoz; çizim yardımcıları.</summary>
public partial class DoorProps3D
{
    // Yalnız çizim ölçüleri (fiziğe girmez); kapı ve müşteri ölçüleri Core'daki sabitlerdendir.
    private const byte WallAlpha = 38;              // cam duvarın saydamlığı (0–255): dışarıdaki müşteriler görünsün
    private const byte WindowAlpha = 90;            // kapı penceresinin saydamlığı (0–255)
    private const double WindowZ = 0.72;            // pencerenin ortası, kapı boyunun kesri
    private const double WindowWidth = 0.6;         // pencerenin genişliği, kapı genişliğinin kesri
    private const double WindowHeight = 0.32;       // pencerenin boyu, kapı boyunun kesri
    private const double HandleLegFraction = 0.8;   // tutamak ayaklarının çubuk ortasına uzaklığı, yarı boyun kesri
    private const double HingeDiameterM = 0.006;    // menteşe borusunun çapı, m
    private const double StopDiameterM = 0.012;     // duvar takozunun çapı, m
    private const double StopHeightM = 0.015;       // duvar takozunun boyu, m
    private const double BellPlateM = 0.003;        // zil plakasının kalınlığı, m
    private const double BellPlateScale = 3.0;      // zil plakasının kenarı, düğme yarıçapının katı
    private const double BellDepthM = 0.004;        // zil düğmesinin plakadan çıkıntısı, m
    private const double FrameThickness = 2.5;      // kapı aralığı çerçeve çizgisinin kalınlığı, piksel
    private const double PlinthM = 0.03;            // camın altındaki taş süpürgeliğin yüksekliği, m
    private const double PaneM = 0.075;             // bir cam bölmesinin yaklaşık genişliği, m
    private const double MullionM = 0.004;          // cam bölmeleri arasındaki dikey kaydın genişliği, m
    private const double MullionProudM = 0.002;     // kaydın camdan taşması, m
    private const double FasciaProudM = 0.004;      // tabela bandının duvardan dışarı taşması, m
    private static readonly Color PlinthColor = Color.FromRgb(0x3a, 0x3f, 0x46);   // koyu taş
    private static readonly Color FasciaColor = Color.FromRgb(0x1f, 0x4d, 0x3a);   // koyu yeşil tabela

    // Dükkân cephesi: altta taş süpürgelik, ortada cam ve dikey kayıtlar, üstte bütün genişlikte tabela bandı. İç yüz
    // y = HingeY, kalınlık dışa (+y) doğru. Kapı aralığı (menteşeden serbest kenara, kapının boyuna dek) boştur.
    private static ModelVisual3D Walls()
    {
        double y = SwingDoor.HingeY + DoorScene.WallThicknessM / 2, t = DoorScene.WallThicknessM, top = DoorScene.WallHeightM;
        double left = SwingDoor.HingeX, right = SwingDoor.HingeX + SwingDoor.WidthM, h = SwingDoor.HeightM;
        double[] x0 = { DoorScene.WallMinX, right }, x1 = { left, DoorScene.WallMaxX };
        Material glass = GlassMaterial(WallAlpha), plinth = Theme.Material(PlinthColor), frame = Theme.Material(Theme.ArmDark);
        ModelVisual3D walls = new ModelVisual3D();
        walls.Children.Add(Box((DoorScene.WallMinX + DoorScene.WallMaxX) / 2, y, (h + top) / 2, DoorScene.WallMaxX - DoorScene.WallMinX,
            t + FasciaProudM, top - h, Theme.Material(FasciaColor)));
        for (int k = 0; k < 2; k++)
        {
            double w = x1[k] - x0[k], cx = (x0[k] + x1[k]) / 2;
            walls.Children.Add(Box(cx, y, PlinthM / 2, w, t, PlinthM, plinth));
            walls.Children.Add(Box(cx, y, (PlinthM + h) / 2, w, t, h - PlinthM, glass));
            int panes = Math.Max(1, (int)Math.Round(w / PaneM));
            for (int i = 0; i <= panes; i++)
                walls.Children.Add(Box(x0[k] + i * w / panes, y, (PlinthM + h) / 2, MullionM, t + MullionProudM, h - PlinthM, frame));
        }
        return walls;
    }

    // Kapı aralığının iç ve dış yüzdeki parlayan çerçevesi.
    private static LinesVisual3D FrameLines()
    {
        LinesVisual3D lines = new LinesVisual3D();
        lines.Color = Theme.PadB;
        lines.Thickness = FrameThickness;
        Point3DCollection p = new Point3DCollection();
        double[] faces = { SwingDoor.HingeY, SwingDoor.HingeY + DoorScene.WallThicknessM };
        double x0 = SwingDoor.HingeX, x1 = SwingDoor.HingeX + SwingDoor.WidthM, h = SwingDoor.HeightM;
        for (int f = 0; f < faces.Length; f++)
        {
            Point3D a = new Point3D(x0, faces[f], 0), b = new Point3D(x0, faces[f], h);
            Point3D c = new Point3D(x1, faces[f], h), d = new Point3D(x1, faces[f], 0);
            p.Add(a); p.Add(b); p.Add(b); p.Add(c); p.Add(c); p.Add(d);
        }
        lines.Points = p;
        return lines;
    }

    // Menteşe: kapının dönme ekseninde ince koyu boru.
    private static PipeVisual3D Hinge()
    {
        return Pipe(new Point3D(SwingDoor.HingeX, SwingDoor.HingeY, 0), new Point3D(SwingDoor.HingeX, SwingDoor.HingeY, SwingDoor.HeightM),
            HingeDiameterM, Theme.Material(Theme.ArmDark));
    }

    // Duvar takozu: kapı en çok açıldığında serbest kenarının değdiği yerde lastik silindir.
    private static PipeVisual3D Stop()
    {
        Point3 e = SwingDoor.EdgeAt(SwingDoor.OpenStopRad);
        return Pipe(new Point3D(e.X, e.Y, 0), new Point3D(e.X, e.Y, StopHeightM), StopDiameterM, Theme.Material(Theme.ArmDark));
    }

    // Cam: koyu temada açık buz mavisi, açık temada (açık zeminde kaybolmasın diye) koyu çelik mavisi.
    private static Material GlassMaterial(byte alpha)
    {
        Color tint = Theme.Dark ? Color.FromRgb(0xd6, 0xec, 0xf8) : Color.FromRgb(0x4a, 0x7a, 0xa0);
        return MaterialHelper.CreateMaterial(Color.FromArgb(alpha, tint.R, tint.G, tint.B));
    }

    private static BoxVisual3D Box(double x, double y, double z, double lx, double ly, double lz, Material m)
    {
        BoxVisual3D b = new BoxVisual3D();
        b.Center = new Point3D(x, y, z);
        b.Length = lx;
        b.Width = ly;
        b.Height = lz;
        b.Material = m;
        b.BackMaterial = m;   // HelixToolkit'in varsayılan arka yüzü opak açık mavidir: ince camı opak gösterirdi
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
}
