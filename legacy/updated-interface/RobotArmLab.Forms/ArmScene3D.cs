using System.Collections.Generic;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Forms;

/// <summary>
/// Kolun çevresindeki sahne: masa, A ve B hedef alanları (etiketleriyle), taşınan blok, çizim kâğıdı, çizilecek
/// çizgiler (soluk kılavuz), mürekkep, uç noktasının gittikçe solan izi, tek noktalı hedef ve çember yolu.
/// Konumların hepsi Core'dan gelir (TaskGeometry, LiveReadout, ToolTrail); bu sınıf yalnız çizer.
/// </summary>
public class ArmScene3D : ModelVisual3D
{
    private const int TrailBuckets = 4;   // iz dört parçaya bölünür; eski parçalar daha soluk çizilir

    private readonly ModelVisual3D pads = new ModelVisual3D();
    private readonly BoxVisual3D block = new BoxVisual3D();
    private readonly SphereVisual3D payload = new SphereVisual3D();   // uçtaki yük (Ortam ve yük sekmesi), sarı küre
    private readonly RectangleVisual3D paper = new RectangleVisual3D();
    private readonly LinesVisual3D guides = new LinesVisual3D();
    private readonly LinesVisual3D ink = new LinesVisual3D();
    private readonly LinesVisual3D[] trail = new LinesVisual3D[TrailBuckets];
    private readonly SphereVisual3D target = new SphereVisual3D();
    private readonly TubeVisual3D path = new TubeVisual3D();

    /// <summary>Sahneyi kurar; görev çizimleri başta gizlidir.</summary>
    public ArmScene3D()
    {
        Children.Add(CreateTable());
        Children.Add(pads);
        paper.Origin = new Point3D(DrawingPlan.CenterXM, 0, 0.0003);
        paper.Normal = new Vector3D(0, 0, 1);
        paper.LengthDirection = new Vector3D(1, 0, 0);
        paper.Length = 0.14;
        paper.Width = 0.26;
        paper.Fill = new SolidColorBrush(Theme.Paper);
        paper.Visible = false;
        Children.Add(paper);
        guides.Color = Theme.Guide;
        guides.Thickness = 1.5;
        Children.Add(guides);
        ink.Color = Theme.InkLine;
        ink.Thickness = 3;
        Children.Add(ink);
        for (int b = 0; b < TrailBuckets; b++)
        {
            trail[b] = new LinesVisual3D();
            trail[b].Thickness = 2.0 + b * 0.8;
            Color c = Theme.Trail;
            trail[b].Color = Color.FromArgb((byte)(45 + 70 * b), c.R, c.G, c.B);
            Children.Add(trail[b]);
        }
        SetUpObjects();
    }

    // Blok, uçtaki yük küresi, tek noktalı hedef ve çember yolu; hepsi başta gizlidir.
    private void SetUpObjects()
    {
        block.Length = block.Width = block.Height = PickPlacePlan.BlockSizeM;
        block.Material = Theme.Material(Theme.Block);
        block.Visible = false;
        Children.Add(block);
        payload.Radius = 0.018;
        payload.Material = Theme.Material(Theme.Payload);
        payload.Visible = false;
        Children.Add(payload);
        target.Radius = 0.007;
        target.Material = Theme.Glow(Theme.Target);
        target.Visible = false;
        Children.Add(target);
        path.Diameter = 0.003;
        path.Material = Theme.Glow(Theme.Target);
        path.Visible = false;
        Children.Add(path);
    }

    /// <summary>
    /// Görevin sabit çizimlerini kurar: adlarıyla hedef alanları (sonuncusu hedef renginde), çizilecek çizgiler ve hedef
    /// (tek nokta küre, çok nokta yol).
    /// </summary>
    public void SetTask(Point3[] spots, string[] names, List<List<Point3>> guideLines, List<Point3> targetPath)
    {
        pads.Children.Clear();
        for (int k = 0; k < spots.Length; k++)
            AddPad(spots[k], k < names.Length ? names[k] : "", k == spots.Length - 1 && k > 0 ? Theme.PadB : Theme.Pad);
        paper.Visible = guideLines.Count > 0;
        guides.Points = Segments(guideLines);
        target.Visible = targetPath.Count == 1;
        path.Visible = targetPath.Count > 1;
        if (targetPath.Count == 1)
            target.Center = ToWpf(targetPath[0]);
        Point3DCollection line = new Point3DCollection();
        for (int k = 0; targetPath.Count > 1 && k < targetPath.Count; k++)
            line.Add(ToWpf(targetPath[k]));
        path.Path = line;
    }

    /// <summary>Bloğu okumadaki yerine koyar (görevde blok yoksa gizler).</summary>
    public void SetBlock(LiveReadout r)
    {
        block.Visible = r.BlockCenter != null;
        if (r.BlockCenter == null)
            return;
        Transform3DGroup g = new Transform3DGroup();
        g.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), r.BlockYawRad * 180.0 / System.Math.PI)));
        g.Children.Add(new TranslateTransform3D(r.BlockCenter.X, r.BlockCenter.Y, r.BlockCenter.Z));
        block.Transform = g;
    }

    /// <summary>
    /// Uçtaki yükü sarı küre olarak gösterir (yük kütlesi sıfırdan büyükse). Blok, kavanoz ya da top taşınan
    /// görevlerde nesne zaten göründüğü için küre gizlenir.
    /// </summary>
    public void SetPayload(LiveReadout r, double payloadKg)
    {
        payload.Visible = payloadKg > 0.0 && r.BlockCenter == null && r.Jars == null && r.BallCenter == null;   // taşınan nesne görünüyorsa küre yok
        payload.Center = ToWpf(r.Tool);
    }

    /// <summary>Uç izini (dört soluklukta) ve mürekkebi yeniden çizer.</summary>
    public void SetTrail(ToolTrail t)
    {
        int n = t.Points.Count;
        for (int b = 0; b < TrailBuckets; b++)
        {
            Point3DCollection seg = new Point3DCollection();
            int from = n * b / TrailBuckets, to = n * (b + 1) / TrailBuckets;
            for (int k = System.Math.Max(1, from); k <= to && k < n; k++)
            {
                seg.Add(ToWpf(t.Points[k - 1]));
                seg.Add(ToWpf(t.Points[k]));
            }
            trail[b].Points = seg;
        }
        ink.Points = Segments(t.Ink);
    }

    // Kırık çizgileri LinesVisual3D'nin istediği nokta çiftlerine çevirir.
    private static Point3DCollection Segments(List<List<Point3>> lines)
    {
        Point3DCollection pts = new Point3DCollection();
        for (int i = 0; i < lines.Count; i++)
            for (int k = 1; k < lines[i].Count; k++)
            {
                pts.Add(ToWpf(lines[i][k - 1]));
                pts.Add(ToWpf(lines[i][k]));
            }
        return pts;
    }

    // Hedef alanı: 6 cm'lik parlayan renkli kare, yanında aynı renkte harfi (A mor, B camgöbeği).
    private void AddPad(Point3 c, string name, Color color)
    {
        double ang = System.Math.Atan2(c.Y, c.X);
        Vector3D u = new Vector3D(System.Math.Cos(ang), System.Math.Sin(ang), 0);
        RectangleVisual3D pad = new RectangleVisual3D();
        pad.Origin = new Point3D(c.X, c.Y, 0.0004);
        pad.Normal = new Vector3D(0, 0, 1);
        pad.LengthDirection = u;
        pad.Length = pad.Width = 0.06;
        pad.Material = Theme.Glow(Color.FromArgb(200, color.R, color.G, color.B));
        pads.Children.Add(pad);
        BillboardTextVisual3D label = new BillboardTextVisual3D();
        label.Text = name;
        label.Position = new Point3D(c.X + u.X * 0.055, c.Y + u.Y * 0.055, 0.01);
        label.FontSize = 16;
        label.FontWeight = System.Windows.FontWeights.Bold;
        label.Foreground = new SolidColorBrush(color);
        label.Background = Brushes.Transparent;
        pads.Children.Add(label);
    }

    // Masa: üst yüzü z = 0'da, 110 cm × 100 cm, 2 cm kalın, koyu ve parlak; üstünde 5 cm aralıklı ışıltılı ızgara,
    // kenarında renk geçişini andıran ince ışık şeridi.
    private static ModelVisual3D CreateTable()
    {
        ModelVisual3D table = new ModelVisual3D();
        BoxVisual3D top = new BoxVisual3D();
        top.Center = new Point3D(0.2, 0, -0.0101);
        top.Length = 1.1;
        top.Width = 1.0;
        top.Height = 0.02;
        top.Material = Theme.Material(Theme.Table);
        table.Children.Add(top);
        table.Children.Add(TableEdge());
        GridLinesVisual3D grid = new GridLinesVisual3D();
        grid.Center = new Point3D(0.2, 0, 0.0001);
        grid.Width = 1.1;
        grid.Length = 1.0;
        grid.MinorDistance = 0.05;
        grid.MajorDistance = 0.1;
        grid.Thickness = 0.0008;
        grid.Normal = new Vector3D(0, 0, 1);
        grid.LengthDirection = new Vector3D(0, 1, 0);
        grid.Fill = new SolidColorBrush(Theme.GridGlow);
        table.Children.Add(grid);
        return table;
    }

    // Masanın üst kenarında mor ve camgöbeği ışık şeridi.
    private static ModelVisual3D TableEdge()
    {
        ModelVisual3D edge = new ModelVisual3D();
        double x0 = -0.35, x1 = 0.75, y = 0.5;
        Point3D[] corners = { new Point3D(x0, -y, 0), new Point3D(x1, -y, 0), new Point3D(x1, y, 0), new Point3D(x0, y, 0) };
        for (int k = 0; k < 4; k++)
        {
            LinesVisual3D side = new LinesVisual3D();
            side.Color = k % 2 == 0 ? Theme.Pad : Theme.PadB;
            side.Thickness = 2.5;
            Point3DCollection p = new Point3DCollection();
            p.Add(corners[k]);
            p.Add(corners[(k + 1) % 4]);
            side.Points = p;
            edge.Children.Add(side);
        }
        return edge;
    }

    private static Point3D ToWpf(Point3 p)
    {
        return new Point3D(p.X, p.Y, p.Z);
    }
}
