using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;

namespace RobotArmLab.Forms;

/// <summary>
/// Kolun 3B gövdesi. Önce ROBOTIS'in OpenMANIPULATOR-X parça modelleri (Assets/OpenManipulatorX/*.stl, Apache-2.0)
/// yüklenir; bulunamazsa gerçek boyutlarda kutu ve silindirlerden bir yedek gövde kurulur. Her parça bir uzuv
/// çerçevesine bağlıdır (Core'daki LinkFrames); bu sınıf açı hesaplamaz, yalnız çerçeveleri parçalara uygular.
/// </summary>
public class ArmModel3D : ModelVisual3D
{
    private const double MmToM = 0.001;
    private const double FingerX = GripperGeometry.FingerX, FingerY = GripperGeometry.FingerY;   // Core'daki ölçüler

    private readonly List<ModelVisual3D> parts = new List<ModelVisual3D>();
    private readonly List<int> frameOf = new List<int>();        // −1: sabit taban; 0..3: LinkFrames çerçevesi
    private readonly List<Transform3D> localOf = new List<Transform3D>();
    private readonly List<int> fingerSide = new List<int>();     // 0: parmak değil; +1 sol, −1 sağ

    /// <summary>Parça modelleri yüklendi mi (false: yedek kutu-silindir gövde kullanılıyor).</summary>
    public bool UsesMeshes { get; private set; }

    /// <summary>Gövdeyi kurar: STL dosyaları varsa onları, yoksa yedek gövdeyi yükler.</summary>
    public ArmModel3D(ArmParameters p)
    {
        string folder = Path.Combine(AppContext.BaseDirectory, "Assets", "OpenManipulatorX");
        UsesMeshes = File.Exists(Path.Combine(folder, "link5.stl"));
        if (UsesMeshes)
            LoadMeshes(folder);
        else
            BuildFallback(p);
    }

    /// <summary>Parçaları çerçevelere oturtur; opening (0..1) parmakların açıklığıdır.</summary>
    public void SetPose(Frame3[] frames, double opening)
    {
        double d = GripperGeometry.FingerShift(opening);
        for (int k = 0; k < parts.Count; k++)
        {
            Transform3DGroup g = new Transform3DGroup();
            g.Children.Add(localOf[k]);
            if (fingerSide[k] != 0)
                g.Children.Add(new TranslateTransform3D(0, fingerSide[k] * d, 0));
            if (frameOf[k] >= 0)
                g.Children.Add(new MatrixTransform3D(ToMatrix(frames[frameOf[k]])));
            parts[k].Transform = g;
        }
    }

    // STL parçaları: kaymalar URDF'tendir (Assets/OpenManipulatorX/README.md'deki tablo).
    private void LoadMeshes(string folder)
    {
        Material light = Theme.Material(Theme.ArmLight), dark = Theme.Material(Theme.ArmDark);
        AddMesh(folder, "link1.stl", dark, -1, -0.012, 0, 0, 0);
        AddMesh(folder, "link2.stl", light, 0, 0, 0, 0.019, 0);
        AddMesh(folder, "link3.stl", light, 1, 0, 0, 0, 0);
        AddMesh(folder, "link4.stl", light, 2, 0, 0, 0, 0);
        AddMesh(folder, "link5.stl", dark, 3, 0, 0, 0, 0);
        AddMesh(folder, "gripper_left_palm.stl", dark, 3, FingerX, FingerY, 0, 1);
        AddMesh(folder, "gripper_right_palm.stl", dark, 3, FingerX, -FingerY, 0, -1);
    }

    private void AddMesh(string folder, string file, Material material, int frame, double x, double y, double z, int side)
    {
        StLReader reader = new StLReader();
        reader.DefaultMaterial = material;
        ModelVisual3D model = new ModelVisual3D();
        model.Content = reader.Read(Path.Combine(folder, file));
        Transform3DGroup local = new Transform3DGroup();
        local.Children.Add(new ScaleTransform3D(MmToM, MmToM, MmToM));
        local.Children.Add(new TranslateTransform3D(x, y, z));
        Add(model, frame, local, side);
    }

    // Yedek gövde: uzuv boyları parametrelerden, kesitler gerçek kola yakın (≈ 3–5 cm). Uzuv 2 L biçimlidir.
    private void BuildFallback(ArmParameters p)
    {
        Material light = Theme.Material(Theme.ArmLight), dark = Theme.Material(Theme.ArmDark);
        Add(Cylinder(new Point3D(0, 0, 0), new Point3D(0, 0, 0.04), 0.06, dark), -1, Transform3D.Identity, 0);
        Add(Box(0, 0, 0.045, 0.045, 0.045, 0.03, light), 0, Transform3D.Identity, 0);
        Add(Box(0, 0, p.A2zM / 2, 0.03, 0.04, p.A2zM + 0.03, light), 1, Transform3D.Identity, 0);
        Add(Box(p.A2xM / 2, 0, p.A2zM, p.A2xM + 0.03, 0.04, 0.03, light), 1, Transform3D.Identity, 0);
        Add(Box(p.L3M / 2, 0, 0, p.L3M + 0.03, 0.04, 0.03, light), 2, Transform3D.Identity, 0);
        Add(Box(0.04, 0, 0, 0.08, 0.05, 0.035, dark), 3, Transform3D.Identity, 0);
        for (int side = -1; side <= 1; side += 2)
            Add(Box(FingerX + 0.025, side * (FingerY - 0.0085), 0, 0.045, 0.006, 0.02, dark), 3, Transform3D.Identity, side);
        for (int f = 1; f <= 3; f++)
            Add(Cylinder(new Point3D(0, -0.026, 0), new Point3D(0, 0.026, 0), 0.036, dark), f, Transform3D.Identity, 0);
    }

    private void Add(ModelVisual3D v, int frame, Transform3D local, int side)
    {
        parts.Add(v);
        frameOf.Add(frame);
        localOf.Add(local);
        fingerSide.Add(side);
        Children.Add(v);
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

    private static PipeVisual3D Cylinder(Point3D a, Point3D b, double diameter, Material m)
    {
        PipeVisual3D c = new PipeVisual3D();
        c.Point1 = a;
        c.Point2 = b;
        c.Diameter = diameter;
        c.Material = m;
        return c;
    }

    /// <summary>
    /// Core'daki çerçeveyi WPF matrisine çevirir. WPF satır vektörü kullanır (p' = p·M): matrisin satırları
    /// dönme matrisinin sütunlarıdır (uzvun x, y, z eksenleri), son satır başlangıç noktasıdır.
    /// </summary>
    public static Matrix3D ToMatrix(Frame3 f)
    {
        double[] r = f.Rotation;
        return new Matrix3D(r[0], r[3], r[6], 0, r[1], r[4], r[7], 0, r[2], r[5], r[8], 0,
            f.Origin.X, f.Origin.Y, f.Origin.Z, 1);
    }
}
