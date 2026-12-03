using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Restoranın döşemesi (yalnız çizim): içeride ahşap zemin, örtülü masa (tabaklar, bardaklar, ortada vazo) ve beş
/// sandalye; dışarıda kaldırım, tente, duvar lambaları, saksı bitkileri ve menü tahtası (Restaurant3D.Outside.cs).
/// Masa ve sandalyelerin yerleri Core'daki RestaurantLayout'tan gelir; müşteriler bu sandalyelere oturur.
/// </summary>
public partial class Restaurant3D : ModelVisual3D
{
    private static readonly Color WoodFloor = Color.FromRgb(0x8a, 0x5a, 0x34);
    private static readonly Color DarkWood = Color.FromRgb(0x4a, 0x2e, 0x1c);
    private static readonly Color Cloth = Color.FromRgb(0xf4, 0xec, 0xdc);
    private static readonly Color Porcelain = Color.FromRgb(0xff, 0xff, 0xff);
    private static readonly Color Burgundy = Color.FromRgb(0x8c, 0x1c, 0x2c);
    private static readonly Color Leaf = Color.FromRgb(0x2f, 0x8a, 0x3c);

    private const double FloorMarginM = 0.04;     // ahşap zeminin kapıdan ve masadan taşması, m
    private const double FloorThicknessM = 0.0006; // zemin levhasının kalınlığı (ızgarayla titreşmesin diye ince), m
    private const double TopThicknessM = 0.004;   // masa tablasının kalınlığı, m
    private const double ClothDropM = 0.01;       // örtünün tabladan sarkması, m
    private const double ClothOverhangM = 0.003;  // örtünün tabladan taşması, m
    private const double LegDiameterM = 0.004;    // masa ve sandalye ayaklarının çapı, m
    private const double LegInsetM = 0.006;       // ayakların kenardan içeride olması, m
    private const double PlateRadiusM = 0.009, PlateThicknessM = 0.0015;   // tabak, m
    private const double PlateInsetM = 0.012;     // tabağın masa kenarından içeride olması, m
    private const double GlassRadiusM = 0.0028, GlassHeightM = 0.011;     // bardak, m
    private const double VaseRadiusM = 0.004, VaseHeightM = 0.014, FlowerRadiusM = 0.006;   // vazo ve çiçek, m
    private const double ChairHalfM = 0.015;      // sandalye oturağının yarı kenarı, m
    private const double ChairBackHeightM = 0.04; // sandalye arkalığının oturaktan yüksekliği, m
    private const double ChairBoardM = 0.003;     // oturak ve arkalık kalınlığı, m

    /// <summary>Döşemeyi kurar.</summary>
    public Restaurant3D()
    {
        Children.Add(Floor());
        Children.Add(Table());
        for (int k = 0; k < RestaurantLayout.SeatCount; k++)
            Children.Add(Chair(k));
        Children.Add(Outside());
    }

    // İçerideki ahşap zemin: kapı aralığından masanın arkasına dek.
    private static BoxVisual3D Floor()
    {
        Point3 c = RestaurantLayout.TableCenter;
        double x0 = SwingDoor.HingeX - FloorMarginM, x1 = c.X + RestaurantLayout.TableHalfX + 2 * FloorMarginM;
        double y0 = c.Y - RestaurantLayout.TableHalfY - 3 * FloorMarginM, y1 = SwingDoor.HingeY;
        return Box((x0 + x1) / 2, (y0 + y1) / 2, FloorThicknessM / 2, x1 - x0, y1 - y0, FloorThicknessM, Theme.Material(WoodFloor));
    }

    // Masa: dört ayak, tabla, sarkan örtü, her sandalyenin önünde tabak ve bardak, ortada vazo ve çiçek.
    private static ModelVisual3D Table()
    {
        Point3 c = RestaurantLayout.TableCenter;
        double hx = RestaurantLayout.TableHalfX, hy = RestaurantLayout.TableHalfY, top = RestaurantLayout.TableHeightM;
        ModelVisual3D t = new ModelVisual3D();
        Material wood = Theme.Material(DarkWood);
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                t.Children.Add(Pipe(new Point3D(c.X + i * (hx - LegInsetM), c.Y + j * (hy - LegInsetM), 0),
                    new Point3D(c.X + i * (hx - LegInsetM), c.Y + j * (hy - LegInsetM), top - TopThicknessM), LegDiameterM, wood));
        t.Children.Add(Box(c.X, c.Y, top - TopThicknessM / 2, 2 * hx, 2 * hy, TopThicknessM, wood));
        t.Children.Add(Box(c.X, c.Y, top - ClothDropM / 2 + 0.0005, 2 * (hx + ClothOverhangM), 2 * (hy + ClothOverhangM), ClothDropM,
            Theme.Material(Cloth)));   // 0,5 mm: örtü tablanın üstünü kapatsın
        for (int k = 0; k < RestaurantLayout.SeatCount; k++)
            AddPlace(t, k, top + 0.0005);
        t.Children.Add(Pipe(new Point3D(c.X, c.Y, top), new Point3D(c.X, c.Y, top + VaseHeightM), 2 * VaseRadiusM, Theme.Material(Burgundy)));
        t.Children.Add(Sphere(new Point3D(c.X, c.Y, top + VaseHeightM + FlowerRadiusM * 0.6), FlowerRadiusM,
            Theme.Material(Colors.Gold)));   // çiçek vazonun ağzına oturur
        return t;
    }

    // k. sandalyenin önüne tabak ve bardak koyar.
    private static void AddPlace(ModelVisual3D t, int k, double z)
    {
        Point3 c = RestaurantLayout.TableCenter, s = RestaurantLayout.Seat(k);
        double ux = c.X - s.X, uy = c.Y - s.Y, d = Math.Sqrt(ux * ux + uy * uy);
        ux /= d;
        uy /= d;
        double edge = Math.Abs(ux) > 0.5 ? RestaurantLayout.TableHalfX : RestaurantLayout.TableHalfY;   // |ux| > 0,5: masanın kısa kenarı
        double px = c.X - ux * (edge - PlateInsetM), py = c.Y - uy * (edge - PlateInsetM);
        if (Math.Abs(ux) < 0.5)
            px = s.X;   // uzun kenardaki tabak sandalyenin hizasında
        t.Children.Add(Pipe(new Point3D(px, py, z), new Point3D(px, py, z + PlateThicknessM), 2 * PlateRadiusM, Theme.Material(Porcelain)));
        double gx = px + uy * PlateRadiusM * 1.4 + ux * PlateRadiusM, gy = py - ux * PlateRadiusM * 1.4 + uy * PlateRadiusM;   // tabağın sağ önü
        PipeVisual3D glass = Pipe(new Point3D(gx, gy, z), new Point3D(gx, gy, z + GlassHeightM), 2 * GlassRadiusM,
            MaterialHelper.CreateMaterial(Color.FromArgb(110, 0xd8, 0xee, 0xff)));
        glass.BackMaterial = glass.Material;
        t.Children.Add(glass);
    }

    // k. sandalye: dört ayak, oturak ve masanın karşı yanında arkalık; masaya döndürülür.
    private static ModelVisual3D Chair(int k)
    {
        Material wood = Theme.Material(DarkWood), seat = Theme.Material(Burgundy);
        double z = RestaurantLayout.SeatHeightM, a = ChairHalfM - LegInsetM / 2;
        ModelVisual3D ch = new ModelVisual3D();   // yerel çerçevede +x masaya bakar
        for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                ch.Children.Add(Pipe(new Point3D(i * a, j * a, 0), new Point3D(i * a, j * a, z - ChairBoardM), LegDiameterM, wood));
        ch.Children.Add(Box(0, 0, z - ChairBoardM / 2, 2 * ChairHalfM, 2 * ChairHalfM, ChairBoardM, seat));
        ch.Children.Add(Box(-ChairHalfM + ChairBoardM / 2, 0, z + ChairBackHeightM / 2, ChairBoardM, 2 * ChairHalfM, ChairBackHeightM, wood));
        Point3 s = RestaurantLayout.Seat(k);
        Transform3DGroup g = new Transform3DGroup();
        g.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), RestaurantLayout.SeatFacingRad(k) * 180.0 / Math.PI)));
        g.Children.Add(new TranslateTransform3D(s.X, s.Y, 0));
        ch.Transform = g;
        return ch;
    }
}
