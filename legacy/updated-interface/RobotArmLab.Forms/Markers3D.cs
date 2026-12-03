using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Sahnedeki uyarı ve etkileşim işaretleri: engelden kaçınma görevinin engeli (turuncu, kenarları parlayan kutu),
/// çarpışma noktası (kırmızı yarı saydam küre) ve kola dürtme oku. Konumlar Core'dan (TaskGeometry, LiveReadout) gelir.
/// </summary>
public class Markers3D : ModelVisual3D
{
    private readonly ModelVisual3D obstacle = new ModelVisual3D();
    private readonly SphereVisual3D collision = new SphereVisual3D();
    private readonly ArrowVisual3D push = new ArrowVisual3D();
    private readonly ModelVisual3D blocks = new ModelVisual3D();   // kule görevinin blokları
    private readonly LinesVisual3D reach = new LinesVisual3D();    // erişim halkası (görev yapılamadığında)

    /// <summary>İşaretleri kurar; hepsi başta gizlidir.</summary>
    public Markers3D()
    {
        Children.Add(obstacle);
        collision.Radius = 0.03;
        collision.Material = MaterialHelper.CreateMaterial(Color.FromArgb(120, Theme.Rim.R, Theme.Rim.G, Theme.Rim.B));
        collision.Visible = false;
        Children.Add(collision);
        push.Diameter = 0.012;
        push.Material = Theme.Glow(Theme.Rim);
        push.Visible = false;
        Children.Add(push);
        Children.Add(blocks);
        reach.Color = Theme.Rim;
        reach.Thickness = 2.5;
        Children.Add(reach);
    }

    /// <summary>
    /// Masada kolun bloğu kavrayabildiği halkayı iki çemberle gösterir (iç ve dış yarıçap, m); NaN ise gizler. Görev
    /// yapılamadığında blok bu halkanın dışındaysa öğrenci nedenini sahnede görür.
    /// </summary>
    public void SetReach(double rMin, double rMax)
    {
        Point3DCollection p = new Point3DCollection();
        if (!double.IsNaN(rMin))
        {
            Circle(p, rMin);
            Circle(p, rMax);
        }
        reach.Points = p;
    }

    private static void Circle(Point3DCollection p, double r)
    {
        const int n = 96;
        for (int k = 0; k < n; k++)
        {
            double a0 = 2 * System.Math.PI * k / n, a1 = 2 * System.Math.PI * (k + 1) / n;
            p.Add(new Point3D(r * System.Math.Cos(a0), r * System.Math.Sin(a0), 0.002));
            p.Add(new Point3D(r * System.Math.Cos(a1), r * System.Math.Sin(a1), 0.002));
        }
    }

    /// <summary>Kule görevinin bloklarını merkezlerine koyar (null ise bloksuz); bloklar sırayla turuncu, pembe, sarı.</summary>
    public void SetBlocks(Point3[] centers)
    {
        int n = centers == null ? 0 : centers.Length;
        while (blocks.Children.Count < n)
        {
            BoxVisual3D b = new BoxVisual3D();
            b.Length = b.Width = b.Height = RobotArmLab.Core.Tasks.PickPlacePlan.BlockSizeM;
            Color[] colors = { Theme.Block, Color.FromRgb(0xec, 0x48, 0x99), Theme.Payload };
            b.Material = Theme.Material(colors[blocks.Children.Count % colors.Length]);
            blocks.Children.Add(b);
        }
        for (int k = 0; k < blocks.Children.Count; k++)
        {
            BoxVisual3D b = (BoxVisual3D)blocks.Children[k];
            b.Visible = k < n;
            if (k < n)
                b.Center = new Point3D(centers[k].X, centers[k].Y, centers[k].Z);
        }
    }

    /// <summary>Engeli kurar (null ise kaldırır): turuncu kutu ve üst kenarında parlayan çizgiler.</summary>
    public void SetObstacle(Obstacle o)
    {
        obstacle.Children.Clear();
        if (o == null)
            return;
        BoxVisual3D box = new BoxVisual3D();
        box.Center = new Point3D((o.Min.X + o.Max.X) / 2, (o.Min.Y + o.Max.Y) / 2, (o.Min.Z + o.Max.Z) / 2);
        box.Length = o.Max.X - o.Min.X;
        box.Width = o.Max.Y - o.Min.Y;
        box.Height = o.Max.Z - o.Min.Z;
        box.Material = Theme.Material(Theme.Payload);
        obstacle.Children.Add(box);
        LinesVisual3D top = new LinesVisual3D();
        top.Color = Theme.Block;
        top.Thickness = 3;
        Point3D a = new Point3D(o.Min.X, o.Min.Y, o.Max.Z), b = new Point3D(o.Max.X, o.Min.Y, o.Max.Z);
        Point3D c = new Point3D(o.Max.X, o.Max.Y, o.Max.Z), d = new Point3D(o.Min.X, o.Max.Y, o.Max.Z);
        Point3DCollection p = new Point3DCollection();
        p.Add(a); p.Add(b); p.Add(b); p.Add(c); p.Add(c); p.Add(d); p.Add(d); p.Add(a);
        top.Points = p;
        obstacle.Children.Add(top);
    }

    /// <summary>Çarpışma noktasını gösterir (null ise gizler).</summary>
    public void SetCollision(Point3 at)
    {
        collision.Visible = at != null;
        if (at != null)
            collision.Center = new Point3D(at.X, at.Y, at.Z);
    }

    /// <summary>Kola dürtme okunu kuvvetin geldiği yönden uç noktasına doğru çizer (itme yoksa gizler).</summary>
    public void SetPush(Point3 at, Point3 force)
    {
        push.Visible = at != null && force != null;
        if (!push.Visible)
            return;
        Vector3D f = new Vector3D(force.X, force.Y, force.Z);
        f.Normalize();
        Point3D tip = new Point3D(at.X, at.Y, at.Z) - f * 0.02;
        push.Point1 = tip - f * 0.11;
        push.Point2 = tip;
    }
}
