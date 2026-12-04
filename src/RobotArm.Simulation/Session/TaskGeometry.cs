using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Görevin takım uzayındaki hedefi, 3B görünümde çizilmek için: basamak ve beşinci derece görevlerinde hedef
/// açıların ileri kinematiği, Kartezyen görevde hedef nokta, çemberde 73 noktalık kapalı yol (ilk nokta sonda tekrar).
/// </summary>
public static class TaskGeometry
{
    private const int CircleSegmentCount = 72;   // çember 72 parçalı çokgenle çizilir (5°'de bir nokta)

    /// <summary>Hedef noktaları (m). Tek nokta: hedef; birden çok nokta: izlenecek yol. Ayar geçersizse boş liste.</summary>
    public static List<Point3> Path(ClosedLoopSettings s, ArmParameters parameters)
    {
        List<Point3> points = new List<Point3>();
        if (s.Task == TaskKind.Cartesian)
            points.Add(new Point3(s.CartesianTarget.X, s.CartesianTarget.Y, s.CartesianTarget.Z));
        else if (s.Task == TaskKind.Circle)
        {
            CircleTask circle = new CircleTask(parameters, new double[4], s.CircleCenter, s.CircleRadiusM, s.CirclePlane,
                s.CirclePeriodS, s.PitchRad, s.ElbowUp, s.CircleApproachS, s.CircleRampS);
            for (int k = 0; k <= CircleSegmentCount; k++)   // k = 72 noktası k = 0 ile aynıdır: yol kapanır
                points.Add(circle.PointAt(2.0 * Math.PI * k / CircleSegmentCount));
        }
        else if (s.Task == TaskKind.Door)
        {
            for (int k = 0; k <= 18; k++)   // tutamağın 0°–90° yayı, 5°'de bir nokta
                points.Add(SwingDoor.HandleAt(DoorPlan.OpenAngleRad * k / 18.0));
        }
        else if (s.Task == TaskKind.PickPlace || s.Task == TaskKind.Drawing || s.Task == TaskKind.Basketball || s.Task == TaskKind.BoxDrop
            || s.Task == TaskKind.Obstacle || s.Task == TaskKind.JamPacking || s.Task == TaskKind.Stack)
            return points;   // hedef alanları Spots ile, çizim çizgileri Guides ile ayrıca çizilir
        else if (s.TargetQRad != null && s.TargetQRad.Length == 4)
            points.Add(ForwardKinematics.ToolPosition(parameters, s.TargetQRad));
        return points;
    }

    /// <summary>
    /// Çizim görevinde kâğıda çizilecek çizgiler (kâğıt yüzeyinde, z = 0,5 mm), kılavuz olarak soluk çizilir.
    /// Diğer görevlerde veya yazı geçersizse boş liste.
    /// </summary>
    public static List<List<Point3>> Guides(ClosedLoopSettings s)
    {
        List<List<Point3>> lines = new List<List<Point3>>();
        string error;
        List<double[]> strokes = s.Task == TaskKind.Drawing ? DrawingPlan.Strokes(s.DrawingShape, s.DrawingText, s.Sketch, out error) : null;
        for (int k = 0; strokes != null && k < strokes.Count; k++)
        {
            List<Point3> line = new List<Point3>();
            for (int j = 0; j + 1 < strokes[k].Length; j += 2)
                line.Add(new Point3(strokes[k][j], strokes[k][j + 1], 0.0005));
            lines.Add(line);
        }
        return lines;
    }

    /// <summary>Masadaki hedef alanlarının ortaları (m): A→B taşımada A ve B, diğer görevlerde boş dizi.</summary>
    public static Point3[] Spots(ClosedLoopSettings s)
    {
        if (s.Task == TaskKind.PickPlace)
            return new Point3[] { s.BlockStart(), PickPlacePlan.SpotB() };
        if (s.Task == TaskKind.Obstacle)
            return new Point3[] { PickPlacePlan.SpotA(), PickPlacePlan.SpotB() };
        if (s.Task == TaskKind.Stack)
            return new Point3[] { StackPlan.Source(0), StackPlan.Source(1), StackPlan.Source(2), StackPlan.Tower() };
        if (s.Task == TaskKind.BoxDrop)
            return new Point3[] { s.BlockStart() };   // B alanında kutu durur
        return new Point3[0];
    }

    /// <summary>Hedef alanlarının adları, Spots sırasıyla: çoğu görevde A ve B; kulede 1, 2, 3 ve K (kule).</summary>
    public static string[] SpotNames(ClosedLoopSettings s)
    {
        return s.Task == TaskKind.Stack ? new string[] { "1", "2", "3", "K" } : new string[] { "A", "B" };
    }

    /// <summary>
    /// Görevin engelleri (çarpışma denetimi için): basket potasının direği ve panosu, kutu ve kaidesi, engel.
    /// Kavranacak blok ve masadaki alanlar engel değildir.
    /// </summary>
    public static List<Obstacle> Obstacles(ClosedLoopSettings s)
    {
        List<Obstacle> list = new List<Obstacle>();
        Hoop h = Hoop(s);
        if (h != null)
        {
            double pole = h.BoardX + 0.035;
            list.Add(new Obstacle("pota direği", new Point3(pole - 0.011, -0.011, 0.0), new Point3(pole + 0.011, 0.011, h.BoardTopZ)));
            list.Add(new Obstacle("pano", new Point3(h.BoardX, -Simulation.Hoop.BoardHalfWidthM, h.BoardBottomZ),
                new Point3(h.BoardX + 0.01, Simulation.Hoop.BoardHalfWidthM, h.BoardTopZ)));
        }
        if (s.Task == TaskKind.JamPacking)
            list.Add(CrateObstacle());
        DropBox box = DropBox(s);
        if (box != null)
        {
            double o = box.OuterHalfM;
            list.Add(new Obstacle("kutu", new Point3(box.Center.X - o, box.Center.Y - o, 0.0), new Point3(box.Center.X + o, box.Center.Y + o, box.RimZ)));
        }
        if (s.Task == TaskKind.Obstacle)
            list.Add(ObstaclePlan.Box(s.ObstacleHeightM));
        return list;
    }

    /// <summary>Kutuya bırakma görevinde kutu (ve kaidesi); diğer görevlerde null.</summary>
    public static DropBox DropBox(ClosedLoopSettings s)
    {
        return s.Task == TaskKind.BoxDrop ? BoxDropPlan.BoxAt(s.BoxPedestalM) : null;
    }

    /// <summary>Basket görevinde pota (çember ve pano); diğer görevlerde null.</summary>
    public static Hoop Hoop(ClosedLoopSettings s)
    {
        return s.Task == TaskKind.Basketball ? new Hoop(s.HoopDistanceM, s.HoopHeightM) : null;
    }

    /// <summary>
    /// Reçel kolisi engel olarak: döndürülmüş kolinin eksenlere hizalı çevreleyen kutusu, duvar yüksekliğinde. Kol ya da
    /// tutucu buna değerse çarpışma uyarısı çıkar (kavanoz kapağından tutulduğu için tutucu duvarların üstünde kalır).
    /// </summary>
    public static Obstacle CrateObstacle()
    {
        double half = JamPackingTask.CellPitchM, a = JamPackingTask.CrateAngleRad;
        double ext = half * (Math.Abs(Math.Cos(a)) + Math.Abs(Math.Sin(a)));
        Point3 c = JamPackingTask.CrateCenter();
        return new Obstacle("koli", new Point3(c.X - ext, c.Y - ext, 0.0), new Point3(c.X + ext, c.Y + ext, JamPackingTask.CrateWallM));
    }

    /// <summary>
    /// Reçel paketlemede bandın başladığı y konumu, m (kavanozların çıktığı dolum makinesi; bant oradan bandın sonuna
    /// dek çizilir); diğer görevlerde NaN.
    /// </summary>
    public static double BeltStartY(ClosedLoopSettings s)
    {
        return s.Task == TaskKind.JamPacking ? JamPackingTask.FillerY : double.NaN;
    }
}
