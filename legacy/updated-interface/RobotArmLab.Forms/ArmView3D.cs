using System.Collections.Generic;
using System.Windows.Forms;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Kolun 3B görünümü. HelixToolkit (bir WPF kütüphanesi) çizimi yapar; WPF denetimi Windows Forms penceresine
/// ElementHost ile gömülür. Gövde <see cref="ArmModel3D"/> (ROBOTIS parça modelleri), çevre <see cref="ArmScene3D"/>
/// (masa, A/B alanları, blok, iz) sınıfındadır. Bu sınıf kinematik hesaplamaz: Core'dan gelen uzuv çerçevelerini ve
/// canlı okumaları iletir. Fare: sol tuşla sürükle = döndür, sağ tuşla sürükle = kaydır, tekerlek = yakınlaştır.
/// </summary>
public class ArmView3D : UserControl
{
    private readonly HelixViewport3D viewport = new HelixViewport3D();
    private readonly ArmModel3D arm;
    private readonly ArmScene3D scene = new ArmScene3D();
    private readonly TaskProps3D props = new TaskProps3D();
    private readonly Markers3D markers = new Markers3D();
    private readonly Belt3D belt = new Belt3D();
    private readonly Jam3D jam = new Jam3D();
    private readonly DoorProps3D door = new DoorProps3D();

    /// <summary>
    /// Sahneyi kurar: ışıklar, masa ve görev çizimleri, kol gövdesi ve kamera. HelixToolkit yüklenemezse bu kurucu
    /// istisna atar; MainForm bunu yakalayıp yalnız 2B görünümle devam eder.
    /// </summary>
    public ArmView3D(ArmParameters parameters)
    {
        viewport.Background = new LinearGradientBrush(Theme.SceneTop, Theme.SceneBottom, 90.0);
        viewport.Children.Add(CreateLights());
        viewport.Children.Add(scene);
        viewport.Children.Add(props);
        viewport.Children.Add(door);
        viewport.Children.Add(markers);
        viewport.Children.Add(belt);
        viewport.Children.Add(jam);
        arm = new ArmModel3D(parameters);
        viewport.Children.Add(arm);
        SetUpCamera();
        viewport.Loaded += delegate { SetUpCamera(); };   // WPF yüklenirken kamerayı sıfırlayabilir; yeniden kurulur
        ElementHost host = new ElementHost();
        host.Dock = DockStyle.Fill;
        host.Child = viewport;
        Controls.Add(host);
    }

    /// <summary>Parça modelleri yüklendi mi (false: yedek kutu-silindir gövde).</summary>
    public bool UsesMeshes { get { return arm.UsesMeshes; } }

    /// <summary>Kolu çerçevelere oturtur; tutucu açıklığını, bloğu ve uçtaki yükü (kg) gösterir.</summary>
    public void SetPose(Frame3[] frames, LiveReadout readout, double payloadKg)
    {
        arm.SetPose(frames, readout.GripperOpening);
        scene.SetBlock(readout);
        scene.SetPayload(readout, payloadKg);
        props.SetBall(readout.BallCenter);
        props.SetNet(readout.NetLines);
        props.SetPen(readout.PenTip, readout.PenTail);
        markers.SetPush(readout.PushAt, readout.PushForce);
        markers.SetCollision(readout.CollisionAt);
        markers.SetBlocks(readout.Blocks);
        belt.SetTime(readout.TimeS);
        jam.SetJars(readout.Jars);
        door.Update(readout);
    }

    /// <summary>
    /// Görevin sabit çizimleri: hedef alanları, çizilecek çizgiler, hedef nokta veya yol ve basket potası
    /// kutuya bırakma kutusu ve engel (TaskGeometry'den; yoksa null).
    /// </summary>
    public void SetTask(Point3[] spots, string[] names, List<List<Point3>> guides, List<Point3> targetPath, Hoop hoop, DropBox box,
        Obstacle obstacle)
    {
        markers.SetObstacle(obstacle);
        scene.SetTask(spots, names, guides, targetPath);
        props.SetHoop(hoop);
        props.SetDropBox(box);
    }

    /// <summary>Restoran kapısının sahnesini (duvar, kapı, zil, müşteriler) gösterir ya da kaldırır.</summary>
    public void SetDoorScene(bool on)
    {
        door.Show(on);
    }

    /// <summary>Reçel hattının dolum makinesini ve kolisini gösterir ya da kaldırır.</summary>
    public void SetJamLine(bool on)
    {
        jam.SetLine(on);
    }

    /// <summary>Kolun bloğu kavrayabildiği halkayı gösterir (iç ve dış yarıçap, m); NaN ise gizler.</summary>
    public void SetReach(double rMin, double rMax)
    {
        markers.SetReach(rMin, rMax);
    }

    /// <summary>Reçel hattının bandını kurar: bandın başladığı y (m, NaN ise bant yok) ve bant hızı (m/s).</summary>
    public void SetBelt(double startYM, double speedMps)
    {
        belt.SetBelt(startYM, speedMps);
    }

    // Işıklar: yumuşak ortam ışığı, sağ önden beyaz ana ışık, soldan sıcak dolgu ışığı ve arkadan camgöbeği kenar ışığı
    // (parlak uzuvların kenarlarında renkli bir parıltı bırakır).
    private static ModelVisual3D CreateLights()
    {
        Model3DGroup g = new Model3DGroup();
        g.Children.Add(new AmbientLight(Theme.Dark ? Color.FromRgb(0x3a, 0x40, 0x55) : Color.FromRgb(0x70, 0x74, 0x80)));
        g.Children.Add(new DirectionalLight(Color.FromRgb(0xf2, 0xf2, 0xff), new Vector3D(-0.6, 0.8, -1.0)));
        g.Children.Add(new DirectionalLight(Color.FromRgb(0x70, 0x58, 0x48), new Vector3D(0.7, 0.9, -0.4)));
        g.Children.Add(new DirectionalLight(Color.FromRgb(0x30, 0x7a, 0x9a), new Vector3D(-0.9, -0.6, 0.3)));
        ModelVisual3D lights = new ModelVisual3D();
        lights.Content = g;
        return lights;
    }

    /// <summary>Uç izini ve mürekkebi yeniden çizer.</summary>
    public void SetTrail(ToolTrail trail)
    {
        scene.SetTrail(trail);
    }

    // Kamera kolun önüne, sağına ve yukarısına konur (hocanın sayfasındaki açıya yakın), masadaki çalışma alanına bakar.
    // z ekseni yukarıdır (taban çerçevesi).
    private void SetUpCamera()
    {
        viewport.ModelUpDirection = new Vector3D(0, 0, 1);
        viewport.ShowViewCube = true;
        viewport.ShowCoordinateSystem = false;
        viewport.ZoomExtentsWhenLoaded = false;
        viewport.RotateGesture = new MouseGesture(MouseAction.LeftClick);
        viewport.PanGesture = new MouseGesture(MouseAction.RightClick);
        PerspectiveCamera camera = new PerspectiveCamera();
        Point3D look = new Point3D(0.16, 0, 0.09);
        camera.Position = new Point3D(0.80, -0.78, 0.55);
        camera.LookDirection = look - camera.Position;
        camera.UpDirection = new Vector3D(0, 0, 1);
        camera.FieldOfView = 45;
        viewport.Camera = camera;
        viewport.DefaultCamera = camera.Clone();   // görünümü sıfırlama (ör. görünüm küpü) bu açıya döner
    }
}
