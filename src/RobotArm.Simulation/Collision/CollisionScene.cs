using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Collision;

/// <summary>
/// Oturumun o anki sahnesi çarpışma katıları olarak: masa, görevin sabit nesneleri (bant, koli, kutu, engel, pota,
/// kapı ...) ve hareketli nesneler (masadaki ya da kuledeki bloklar, bantta ve kolide kavanozlar, müşteriler). Ölçüler
/// 3B görünümün çizdiği ölçülerle aynıdır. Taşınan nesne buraya girmez; o <see cref="Carried"/> ile takım çerçevesine
/// bağlanır, böylece hem gerçek kol hem referans kol için ayrı kurulabilir.
/// </summary>
public static partial class CollisionScene
{
    /// <summary>Masanın yarı boyu, m (kolun çevresinde yeterince geniş).</summary>
    public const double TableHalfM = 0.6;

    /// <summary>Oturumun şu anki sahnesi (açık çevrimde yalnız masa).</summary>
    public static List<SceneSolid> Build(LabSession s)
    {
        List<SceneSolid> list = new List<SceneSolid>();
        list.Add(new SceneSolid("masa", OrientedBox.Aabb(-TableHalfM, -TableHalfM, -0.05, TableHalfM, TableHalfM, 0.0), SolidRole.Support));
        if (!s.ClosedLoop)
            return list;
        switch (s.Closed.Task)
        {
            case TaskKind.PickPlace:
            case TaskKind.Obstacle:
            case TaskKind.BoxDrop:
                AddBlockTask(s, list);
                break;
            case TaskKind.Stack:
                AddStack(s, list);
                break;
            case TaskKind.JamPacking:
                AddJamLine(s, list);
                break;
            case TaskKind.Basketball:
                AddHoop(s, list);
                break;
            case TaskKind.Door:
                AddDoor(s, list);
                break;
        }
        return list;
    }

    // A→B taşıma, engel ve kutu: blok (tutucuda değilse), engel, kutu ve kaidesi.
    private static void AddBlockTask(LabSession s, List<SceneSolid> list)
    {
        double half = PickPlacePlan.BlockSizeM / 2.0;
        ITaskStatus status = s.TaskStatus;
        Point3 rest = status == null ? null : status.BlockPositionAt(s.TimeS);
        bool carrying = status != null && status.CarryingAt(s.TimeS);
        if (s.Dropped != null && s.Dropped.Released)
            list.Add(new SceneSolid("blok", OrientedBox.Yawed(Vec3.From(s.Dropped.Position), 0.0, half, half, half), SolidRole.GraspTarget));
        else if (rest != null && !carrying)
            list.Add(new SceneSolid("blok", OrientedBox.Yawed(new Vec3(rest.X, rest.Y, half), Math.Atan2(rest.Y, rest.X), half, half, half),
                SolidRole.GraspTarget));
        if (s.Closed.Task == TaskKind.Obstacle)
        {
            Obstacle o = ObstaclePlan.Box(s.Closed.ObstacleHeightM);
            list.Add(new SceneSolid("engel", OrientedBox.Aabb(o.Min.X, o.Min.Y, o.Min.Z, o.Max.X, o.Max.Y, o.Max.Z), SolidRole.Obstacle));
        }
        DropBox box = TaskGeometry.DropBox(s.Closed);
        if (box != null)
            AddDropBox(box, list);
    }

    // Kutu: kaide (kutudan 5 mm geniş), cam taban ve dört cam duvar (TaskProps3D'deki gibi).
    private static void AddDropBox(DropBox box, List<SceneSolid> list)
    {
        double cx = box.Center.X, cy = box.Center.Y, o = box.OuterHalfM, w = DropBox.WallM, p = box.PedestalHeightM;
        list.Add(new SceneSolid("kaide", OrientedBox.Aabb(cx - o - 0.005, cy - o - 0.005, 0.0, cx + o + 0.005, cy + o + 0.005, p), SolidRole.Support));
        list.Add(new SceneSolid("kutu tabanı", OrientedBox.Aabb(cx - o, cy - o, p, cx + o, cy + o, box.FloorZ), SolidRole.Support));
        list.Add(new SceneSolid("kutu duvarı", OrientedBox.Aabb(cx + o - w, cy - o, box.FloorZ, cx + o, cy + o, box.RimZ), SolidRole.Obstacle));
        list.Add(new SceneSolid("kutu duvarı", OrientedBox.Aabb(cx - o, cy - o, box.FloorZ, cx - o + w, cy + o, box.RimZ), SolidRole.Obstacle));
        list.Add(new SceneSolid("kutu duvarı", OrientedBox.Aabb(cx - o, cy + o - w, box.FloorZ, cx + o, cy + o, box.RimZ), SolidRole.Obstacle));
        list.Add(new SceneSolid("kutu duvarı", OrientedBox.Aabb(cx - o, cy - o, box.FloorZ, cx + o, cy - o + w, box.RimZ), SolidRole.Obstacle));
    }

    // Kule görevi: tutucuda olmayan bloklar (masada ya da kulede; eksenlere hizalı küpler, Markers3D'deki gibi).
    // Tutucunun o anki bloğu kavranacak nesnedir; ondan öncekiler kulededir ve taşınan bloğu taşır, sonrakiler engeldir.
    private static void AddStack(LabSession s, List<SceneSolid> list)
    {
        if (s.Stack == null)
            return;
        double half = PickPlacePlan.BlockSizeM / 2.0;
        int target = StackPlan.TargetAt(StackPlanCache.Value, s.Closed.PlanApproachS, s.TimeS);
        Point3[] c = s.Stack.Centers;
        for (int k = 0; k < c.Length; k++)
        {
            if (k == s.Stack.CarriedBlock || c[k] == null)
                continue;
            SolidRole role = k == target ? SolidRole.GraspTarget : k < target ? SolidRole.Support : SolidRole.Obstacle;
            list.Add(new SceneSolid((k + 1) + ". blok", OrientedBox.Aabb(c[k].X - half, c[k].Y - half, c[k].Z - half,
                c[k].X + half, c[k].Y + half, c[k].Z + half), role));
        }
    }

    private static readonly Lazy<SegmentPlan> StackPlanCache = new Lazy<SegmentPlan>(StackPlan.Create);
}
