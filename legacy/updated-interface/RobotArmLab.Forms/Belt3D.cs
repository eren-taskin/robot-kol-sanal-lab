using System;
using System.Windows.Media;
using System.Windows.Media.Media3D;
using HelixToolkit.Wpf;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Forms;

/// <summary>
/// Reçel hattının bandı: masanın üstünde koyu bir kayış, iki yanında parlayan raylar, uçlarında
/// silindirler ve kayışın üstünde bandın hızıyla akan ok işaretleri (akış yönü −y). Konum ve hız Core'dan gelir.
/// </summary>
public class Belt3D : ModelVisual3D
{
    private const double ChevronStepM = 0.04;  // ok işaretleri arası, m

    private readonly ModelVisual3D body = new ModelVisual3D();
    private readonly LinesVisual3D chevrons = new LinesVisual3D();
    private double startY = double.NaN, speed;

    /// <summary>Bandı kurar; görev yoksa gizlidir.</summary>
    public Belt3D()
    {
        Children.Add(body);
        chevrons.Color = Theme.PadB;
        chevrons.Thickness = 2;
        Children.Add(chevrons);
    }

    /// <summary>Bandı kurar: başlangıç y'si (m, NaN ise bant yok) ve hızı (m/s).</summary>
    public void SetBelt(double startYM, double speedMps)
    {
        body.Children.Clear();
        startY = startYM;
        speed = speedMps;
        if (double.IsNaN(startY))
        {
            chevrons.Points = new Point3DCollection();
            return;
        }
        double y0 = Math.Max(startY + 0.04, 0.12), y1 = ConveyorTask.EndY, x = ConveyorTask.BeltX;
        body.Children.Add(Slab(x, (y0 + y1) / 2, ConveyorTask.BeltTopM / 2, 2 * ConveyorTask.BeltHalfWidthM, y0 - y1, ConveyorTask.BeltTopM, Theme.Material(Theme.ArmDark)));
        for (int side = -1; side <= 1; side += 2)
            body.Children.Add(Slab(x + side * (ConveyorTask.BeltHalfWidthM + ConveyorTask.RailGapM), (y0 + y1) / 2, ConveyorTask.RailHeightM / 2,
                ConveyorTask.RailWidthM, y0 - y1, ConveyorTask.RailHeightM, Theme.Glow(Theme.PadB)));
        double[] ends = { y0, y1 };
        for (int k = 0; k < 2; k++)
        {
            PipeVisual3D roller = new PipeVisual3D();
            roller.Point1 = new Point3D(x - ConveyorTask.BeltHalfWidthM, ends[k], ConveyorTask.RollerZM);
            roller.Point2 = new Point3D(x + ConveyorTask.BeltHalfWidthM, ends[k], ConveyorTask.RollerZM);
            roller.Diameter = 2 * ConveyorTask.RollerRadiusM;
            roller.Material = Theme.Material(Theme.ArmLight);
            body.Children.Add(roller);
        }
    }

    /// <summary>Ok işaretlerini t anına göre kaydırır (bant hareket ediyor görünür).</summary>
    public void SetTime(double t)
    {
        if (double.IsNaN(startY))
            return;
        double y0 = Math.Max(startY + 0.04, 0.12), y1 = ConveyorTask.EndY, x = ConveyorTask.BeltX;
        double shift = (speed * t) % ChevronStepM;
        Point3DCollection p = new Point3DCollection();
        for (double y = y0 - shift; y > y1 + 0.02; y -= ChevronStepM)
        {
            Point3D tip = new Point3D(x, y - 0.012, ConveyorTask.BeltTopM + 0.0004);
            p.Add(new Point3D(x - 0.02, y, ConveyorTask.BeltTopM + 0.0004));
            p.Add(tip);
            p.Add(tip);
            p.Add(new Point3D(x + 0.02, y, ConveyorTask.BeltTopM + 0.0004));
        }
        chevrons.Points = p;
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
}
