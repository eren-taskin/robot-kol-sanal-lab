using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Forms;

/// <summary>
/// Görevlerin nesneleri: basket potası (direk, pano, çember, file), basket topu ve kolun tutucusundaki kalem.
/// Ölçüler Core'daki Hoop ve BasketBall sabitlerinden, konumlar canlı okumadan gelir; bu sınıf yalnız çizer.
/// </summary>
public class TaskProps3D : ModelVisual3D
{
    private readonly ModelVisual3D hoop = new ModelVisual3D();
    private readonly ModelVisual3D dropBox = new ModelVisual3D();
    private readonly ModelVisual3D ball = new ModelVisual3D();
    private readonly LinesVisual3D net = new LinesVisual3D();
    private readonly PipeVisual3D penBody = new PipeVisual3D();
    private readonly TruncatedConeVisual3D penTip = new TruncatedConeVisual3D();

    /// <summary>Nesneleri kurar; hepsi başta gizlidir.</summary>
    public TaskProps3D()
    {
        Children.Add(hoop);
        Children.Add(dropBox);
        BuildBall();
        net.Color = Color.FromArgb(235, 245, 248, 252);
        net.Thickness = 1.6;
        Children.Add(net);
        penBody.Diameter = 0.018;
        penBody.Material = Theme.Glow(Theme.Pen);
        penTip.BaseRadius = 0.009;
        penTip.TopRadius = 0.0008;
        penTip.Height = 0.016;
        penTip.Material = Theme.Material(Theme.ArmDark);
        penBody.Visible = penTip.Visible = false;
        Children.Add(penBody);
        Children.Add(penTip);
    }

    /// <summary>Potayı verilen yere kurar; null ise potayı kaldırır.</summary>
    public void SetHoop(Hoop h)
    {
        hoop.Children.Clear();
        if (h == null)
        {
            net.Points = new Point3DCollection();
            return;
        }
        double boardMidZ = 0.5 * (h.BoardBottomZ + h.BoardTopZ), poleX = h.PoleX;
        hoop.Children.Add(Pipe(new Point3D(poleX, 0, 0), new Point3D(poleX, 0, h.BoardTopZ - 0.02), 2 * Hoop.PoleRadiusM, Theme.Material(Theme.ArmDark)));
        hoop.Children.Add(Pipe(new Point3D(poleX, 0, boardMidZ), new Point3D(h.BoardX + 0.006, 0, boardMidZ), 0.012, Theme.Material(Theme.ArmDark)));
        BoxVisual3D board = new BoxVisual3D();
        board.Center = new Point3D(h.BoardX + 0.005, 0, boardMidZ);
        board.Length = 0.01;
        board.Width = 2 * Hoop.BoardHalfWidthM;
        board.Height = h.BoardTopZ - h.BoardBottomZ;
        board.Material = MaterialHelper.CreateMaterial(Color.FromArgb(225, 245, 248, 255));
        hoop.Children.Add(board);
        hoop.Children.Add(BoardSquare(h));
        TorusVisual3D rim = new TorusVisual3D();
        rim.TorusDiameter = 2 * Hoop.RimRadiusM + 2 * Hoop.RimTubeM;
        rim.TubeDiameter = 2 * Hoop.RimTubeM;
        rim.Material = Theme.Glow(Theme.Rim);
        rim.Transform = new TranslateTransform3D(h.Center.X, h.Center.Y, h.Center.Z);
        hoop.Children.Add(rim);
        hoop.Children.Add(Pipe(new Point3D(h.BoardX, 0, h.Center.Z), new Point3D(h.Center.X + Hoop.RimRadiusM, 0, h.Center.Z), 0.006, Theme.Glow(Theme.Rim)));
    }

    /// <summary>
    /// Kutuyu ve kaidesini kurar (null ise kaldırır): koyu kaide, yarı saydam cam kutu (taban ve dört duvar), ağzında
    /// parlayan kenar çizgileri ve üstünde "KUTU" yazısı. İçine düşen blok camın arkasından görünür.
    /// </summary>
    public void SetDropBox(DropBox box)
    {
        dropBox.Children.Clear();
        if (box == null)
            return;
        double o = box.OuterHalfM, cx = box.Center.X, cy = box.Center.Y;
        if (box.PedestalHeightM > 0.0)
            dropBox.Children.Add(Slab(cx, cy, box.PedestalHeightM / 2, 2 * o + 0.01, 2 * o + 0.01, box.PedestalHeightM, Theme.Material(Theme.ArmDark)));
        Material glass = MaterialHelper.CreateMaterial(Color.FromArgb(110, Theme.PadB.R, Theme.PadB.G, Theme.PadB.B));
        double wallZ = box.FloorZ + DropBox.WallHeightM / 2, w = DropBox.WallM;
        dropBox.Children.Add(Slab(cx, cy, box.PedestalHeightM + DropBox.BottomM / 2, 2 * o, 2 * o, DropBox.BottomM, glass));
        dropBox.Children.Add(Slab(cx + o - w / 2, cy, wallZ, w, 2 * o, DropBox.WallHeightM, glass));
        dropBox.Children.Add(Slab(cx - o + w / 2, cy, wallZ, w, 2 * o, DropBox.WallHeightM, glass));
        dropBox.Children.Add(Slab(cx, cy + o - w / 2, wallZ, 2 * o, w, DropBox.WallHeightM, glass));
        dropBox.Children.Add(Slab(cx, cy - o + w / 2, wallZ, 2 * o, w, DropBox.WallHeightM, glass));
        dropBox.Children.Add(RimLines(box));
        BillboardTextVisual3D label = new BillboardTextVisual3D();
        label.Text = Lang.T("KUTU");
        label.Position = new Point3D(cx, cy, box.RimZ + 0.03);
        label.FontWeight = System.Windows.FontWeights.Bold;
        label.Foreground = new SolidColorBrush(Theme.PadB);
        label.Background = Brushes.Transparent;
        dropBox.Children.Add(label);
    }

    /// <summary>Topu canlı okumadaki yerine koyar (görevde top yoksa gizler).</summary>
    public void SetBall(Point3 center)
    {
        if (center == null)
        {
            ball.Transform = new TranslateTransform3D(0, 0, -10);   // görüş alanının dışına
            return;
        }
        ball.Transform = new TranslateTransform3D(center.X, center.Y, center.Z);
    }

    /// <summary>Fileyi Core'un verdiği anlık ip çizgilerinden çizer (null ise değiştirmez).</summary>
    public void SetNet(System.Collections.Generic.List<Point3> lines)
    {
        if (lines == null)
            return;
        Point3DCollection p = new Point3DCollection(lines.Count);
        for (int k = 0; k < lines.Count; k++)
            p.Add(new Point3D(lines[k].X, lines[k].Y, lines[k].Z));
        net.Points = p;
    }

    /// <summary>Kalemi ucu ve arka ucu arasına çizer (çizim görevi dışında gizler).</summary>
    public void SetPen(Point3 tip, Point3 tail)
    {
        penBody.Visible = penTip.Visible = tip != null;
        if (tip == null)
            return;
        Vector3D axis = new Vector3D(tip.X - tail.X, tip.Y - tail.Y, tip.Z - tail.Z);
        axis.Normalize();
        Point3D coneBase = new Point3D(tip.X, tip.Y, tip.Z) - axis * penTip.Height;
        penBody.Point1 = new Point3D(tail.X, tail.Y, tail.Z);
        penBody.Point2 = coneBase;
        penTip.Origin = coneBase;
        penTip.Normal = axis;
    }

    // Top: turuncu parlak küre ve üstünde basket topu dikişlerini andıran iki koyu halka.
    private void BuildBall()
    {
        SphereVisual3D s = new SphereVisual3D();
        s.Radius = BasketBall.RadiusM;
        s.Material = Theme.Material(Theme.Ball);
        ball.Children.Add(s);
        for (int k = 0; k < 2; k++)
        {
            TorusVisual3D seam = new TorusVisual3D();
            seam.TorusDiameter = 2 * BasketBall.RadiusM + 0.0004;
            seam.TubeDiameter = 0.0012;
            seam.Material = Theme.Material(Color.FromRgb(0x1f, 0x13, 0x0c));
            if (k == 1)
                seam.Transform = new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), 90));
            ball.Children.Add(seam);
        }
        SetBall(null);
        Children.Add(ball);
    }

    // Panonun önündeki kırmızı nişan karesi (çemberin hemen üstünde).
    private static LinesVisual3D BoardSquare(Hoop h)
    {
        double x = h.BoardX - 0.0008, z0 = h.Center.Z + 0.005, z1 = h.Center.Z + 0.05, y = 0.035;
        LinesVisual3D sq = new LinesVisual3D();
        sq.Color = Theme.Rim;
        sq.Thickness = 2.5;
        Point3DCollection p = new Point3DCollection();
        Point3D a = new Point3D(x, -y, z0), b = new Point3D(x, y, z0), c = new Point3D(x, y, z1), d = new Point3D(x, -y, z1);
        p.Add(a); p.Add(b); p.Add(b); p.Add(c); p.Add(c); p.Add(d); p.Add(d); p.Add(a);
        sq.Points = p;
        return sq;
    }

    // Kutu ağzının dış ve iç kenarında parlayan kare çizgiler.
    private static LinesVisual3D RimLines(DropBox box)
    {
        LinesVisual3D lines = new LinesVisual3D();
        lines.Color = Theme.PadB;
        lines.Thickness = 2.5;
        Point3DCollection p = new Point3DCollection();
        double[] halves = { box.OuterHalfM, DropBox.InnerHalfM };
        for (int h = 0; h < 2; h++)
        {
            double a = halves[h], x = box.Center.X, y = box.Center.Y, z = box.RimZ;
            Point3D[] c = { new Point3D(x - a, y - a, z), new Point3D(x + a, y - a, z), new Point3D(x + a, y + a, z), new Point3D(x - a, y + a, z) };
            for (int k = 0; k < 4; k++)
            {
                p.Add(c[k]);
                p.Add(c[(k + 1) % 4]);
            }
        }
        lines.Points = p;
        return lines;
    }

    private static BoxVisual3D Slab(double x, double y, double z, double lx, double ly, double lz, Material m)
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
        PipeVisual3D pipe = new PipeVisual3D();
        pipe.Point1 = a;
        pipe.Point2 = b;
        pipe.Diameter = diameter;
        pipe.Material = m;
        return pipe;
    }
}
