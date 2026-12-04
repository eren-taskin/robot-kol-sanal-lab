using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Uç noktasının izi: son birkaç saniyede uç noktasının geçtiği yerler (3B görünümde gittikçe solan çizgi) ve
/// çizim görevinde kalemin kâğıda bıraktığı mürekkep (kalıcı çizgiler). Sıfırla'da boşaltılır.
/// </summary>
public class ToolTrail
{
    /// <summary>İzdeki iki nokta arasındaki en kısa süre, s.</summary>
    public const double TrailSpacingS = 0.03;

    /// <summary>İzde tutulan en çok nokta (≈ 4,8 s).</summary>
    public const int MaxTrailPoints = 160;

    /// <summary>Mürekkepteki iki nokta arasındaki en kısa süre, s.</summary>
    public const double InkSpacingS = 0.01;

    /// <summary>Mürekkebin kâğıt üstündeki yüksekliği, m (kâğıtla üst üste binip titremesin diye).</summary>
    public const double InkZM = 0.0006;

    private const double TimeToleranceS = 1e-9;   // örnek zamanları k·h toplamıdır; tam 30 ms yerine 29,999999 ms çıkabilir

    private double lastTrailS = double.NegativeInfinity;
    private double lastInkS = double.NegativeInfinity;
    private bool wasDrawing;

    private bool pathEnabled = true;

    /// <summary>
    /// Uç izi tutulsun mu. Çizim görevlerinde kapalıdır: kâğıtta yalnız mürekkep görünsün, kolun havadaki yolu
    /// yazının üstüne karışmasın. Kapatılınca eldeki iz noktaları silinir.
    /// </summary>
    public bool PathEnabled
    {
        get { return pathEnabled; }
        set
        {
            pathEnabled = value;
            if (!value)
                Points.Clear();
        }
    }

    /// <summary>Oturumun görevi için uç izinin gösterilip gösterilmeyeceği: çizim görevinde hayır, diğerlerinde evet.</summary>
    public static bool ShowsPath(LabSession s)
    {
        return !(s.ClosedLoop && s.Closed.Task == TaskKind.Drawing);
    }

    /// <summary>İz noktaları, en eskisi başta.</summary>
    public List<Point3> Points { get; } = new List<Point3>();

    /// <summary>Mürekkep çizgileri; kalem her inişte yeni bir çizgi başlar.</summary>
    public List<List<Point3>> Ink { get; } = new List<List<Point3>>();

    /// <summary>İzi ve mürekkebi boşaltır.</summary>
    public void Clear()
    {
        Points.Clear();
        Ink.Clear();
        lastTrailS = double.NegativeInfinity;
        lastInkS = double.NegativeInfinity;
        wasDrawing = false;
    }

    /// <summary>Yeni örnekleri ekler. status null değilse kalem kâğıttayken mürekkep de bırakılır.</summary>
    public void Append(List<SimulationSample> samples, ITaskStatus status)
    {
        for (int n = 0; n < samples.Count; n++)
        {
            SimulationSample s = samples[n];
            if (pathEnabled && s.TimeS >= lastTrailS + TrailSpacingS - TimeToleranceS)
            {
                lastTrailS = s.TimeS;
                Points.Add(new Point3(s.ToolX, s.ToolY, s.ToolZ));
                if (Points.Count > MaxTrailPoints)
                    Points.RemoveAt(0);
            }
            bool drawing = status != null && status.DrawingAt(s.TimeS);
            if (drawing && !wasDrawing)
                Ink.Add(new List<Point3>());
            if (drawing && (!wasDrawing || s.TimeS >= lastInkS + InkSpacingS - TimeToleranceS))
            {
                lastInkS = s.TimeS;
                Ink[Ink.Count - 1].Add(new Point3(s.ToolX, s.ToolY, InkZM));
            }
            wasDrawing = drawing;
        }
    }
}
