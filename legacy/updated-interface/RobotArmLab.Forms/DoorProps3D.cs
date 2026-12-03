using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Restoran kapısı görevinin sahnesi: cam vitrin duvar ve kapı aralığının parlayan çerçevesi, menteşe çevresinde dönen
/// ahşap kapı kanadı ve metal tutamağı, duvar takozu, dışarıdaki zil ve müşteri figürleri. Ölçüler Core'daki SwingDoor,
/// CustomerGroup ve DoorScene sabitlerinden, kapı açısı ve müşterilerin yerleri canlı okumadan gelir. Geometri kurucuda
/// bir kez kurulur; her karede yalnız kapının dönme açısı, figürlerin yeri ve zilin malzemesi değişir.
/// </summary>
public partial class DoorProps3D : ModelVisual3D
{
    private readonly ModelVisual3D root = new ModelVisual3D();
    private readonly AxisAngleRotation3D swing = new AxisAngleRotation3D(new Vector3D(0, 0, 1), 0.0);
    private readonly PipeVisual3D bell = new PipeVisual3D();
    private readonly Human3D[] people = new Human3D[CustomerGroup.MaxCount];
    private readonly Material bellLit = Theme.Glow(Theme.ToWpf(Theme.Warn));
    private readonly Material bellOff = Theme.Material(Theme.ArmDark);
    private bool shown;

    /// <summary>Sahneyi kurar; görev seçilene dek gizlidir.</summary>
    public DoorProps3D()
    {
        root.Children.Add(new Restaurant3D());
        root.Children.Add(Decor());
        root.Children.Add(Leaf());
        root.Children.Add(Hinge());
        root.Children.Add(Stop());
        root.Children.Add(Bell());
        for (int k = 0; k < people.Length; k++)
        {
            people[k] = new Human3D(k, Theme.ToWpf(Theme.Series[k % Theme.Series.Length]));
            people[k].Hide();
            root.Children.Add(people[k]);
        }
        root.Children.Add(FrameLines());
        root.Children.Add(Walls());   // yarı saydam cam en son çizilir: arkasındaki müşterileri örtmesin
    }

    /// <summary>Sahneyi gösterir ya da kaldırır (kapalı çevrimde kapı görevi seçiliyse gösterilir).</summary>
    public void Show(bool on)
    {
        if (on == shown)
            return;
        shown = on;
        if (on)
            Children.Add(root);
        else
            Children.Remove(root);
    }

    /// <summary>Kapıyı açısına döndürür, müşterileri yerlerine koyar (yürüyen hafifçe seker), zil lambasını yakıp söndürür.</summary>
    public void Update(LiveReadout r)
    {
        if (double.IsNaN(r.DoorAngleRad))
            return;
        swing.Angle = -r.DoorAngleRad * 180.0 / Math.PI;   // kapı +x'ten −y'ye açılır: yukarıdan bakınca saat yönü
        PlaceFigures(r);
        UpdateBell(r);
    }

    // Kapı kanadı: menteşenin yerel çerçevesinde, kapı kapalıyken kurulur (yerel x kapı boyunca, yerel −y kola bakan iç
    // yüz); önce menteşe ekseni çevresinde döndürülür, sonra menteşenin yerine taşınır.
    private ModelVisual3D Leaf()
    {
        double w = SwingDoor.WidthM, h = SwingDoor.HeightM, t = DoorScene.PanelThicknessM;
        ModelVisual3D leaf = new ModelVisual3D();
        leaf.Children.Add(Box(w / 2, t / 2, h / 2, w, t, h, Theme.Material(Theme.Wood)));
        leaf.Children.Add(Box(w / 2, t / 2, WindowZ * h, WindowWidth * w, t * 1.2, WindowHeight * h, GlassMaterial(WindowAlpha)));
        Material metal = Theme.Material(Theme.Metal);
        double x = SwingDoor.HandleRadiusM, y = -SwingDoor.HandleOffsetM, zc = SwingDoor.HandleZM, half = SwingDoor.HandleHalfLengthM;
        leaf.Children.Add(Pipe(new Point3D(x, y, zc - half), new Point3D(x, y, zc + half), DoorScene.HandleDiameterM, metal));
        for (int side = -1; side <= 1; side += 2)
        {
            double z = zc + side * HandleLegFraction * half;
            leaf.Children.Add(Pipe(new Point3D(x, y, z), new Point3D(x, 0, z), DoorScene.HandleDiameterM, metal));
        }
        Transform3DGroup g = new Transform3DGroup();
        g.Children.Add(new RotateTransform3D(swing));
        g.Children.Add(new TranslateTransform3D(SwingDoor.HingeX, SwingDoor.HingeY, 0));
        leaf.Transform = g;
        return leaf;
    }

    // Zil: duvarın dış yüzünde küçük bir plaka ve üstünde dışarı (+y) bakan yuvarlak düğme.
    private ModelVisual3D Bell()
    {
        ModelVisual3D b = new ModelVisual3D();
        double x = DoorScene.ButtonX, y = DoorScene.ButtonY, z = DoorScene.ButtonZ, r = DoorScene.ButtonRadiusM;
        b.Children.Add(Box(x, y + BellPlateM / 2, z, BellPlateScale * r, BellPlateM, BellPlateScale * r, Theme.Material(Theme.Metal)));
        bell.Point1 = new Point3D(x, y + BellPlateM, z);
        bell.Point2 = new Point3D(x, y + BellPlateM + BellDepthM, z);
        bell.Diameter = 2 * r;
        bell.Material = bellOff;
        b.Children.Add(bell);
        return b;
    }
}
