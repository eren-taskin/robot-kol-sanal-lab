using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Collision;

/// <summary>
/// Reçel hattının katıları (Belt3D ve Jam3D'deki ölçülerle): bant kayışı, iki yan ray, iki uç merdanesi, dolum makinesi,
/// koli (taban, dört duvar, iki ara duvar; kolinin açısıyla döndürülmüş) ve tutucuda olmayan kavanozlar.
/// </summary>
public static partial class CollisionScene
{
    /// <summary>Kavanozun çizilen en büyük yarıçapının (etiket bandı) gövdeye oranı.</summary>
    public const double JarLabelScale = 1.02;

    /// <summary>Bandın başladığı y'si, m (çizimdeki gibi: dolum makinesinin 4 cm ötesi, en az 12 cm).</summary>
    public static double BeltStartY() { return Math.Max(JamPackingTask.FillerY + 0.04, 0.12); }

    // Bant, makine, koli ve kavanozlar.
    private static void AddJamLine(LabSession s, List<SceneSolid> list)
    {
        double x = ConveyorTask.BeltX, y0 = BeltStartY(), y1 = ConveyorTask.EndY, h = ConveyorTask.BeltHalfWidthM;
        list.Add(new SceneSolid("bant", OrientedBox.Aabb(x - h, y1, 0.0, x + h, y0, ConveyorTask.BeltTopM), SolidRole.Support));
        for (int side = -1; side <= 1; side += 2)
        {
            double rx = x + side * (h + ConveyorTask.RailGapM), w = ConveyorTask.RailWidthM / 2;
            list.Add(new SceneSolid("bant rayı", OrientedBox.Aabb(rx - w, y1, 0.0, rx + w, y0, ConveyorTask.RailHeightM),
                SolidRole.Obstacle));
        }
        foreach (double y in new[] { y0, y1 })
            list.Add(new SceneSolid("bant merdanesi", new DiscHullShape(new Vec3(x - h, y, ConveyorTask.RollerZM), ConveyorTask.RollerRadiusM,
                new Vec3(x + h, y, ConveyorTask.RollerZM), ConveyorTask.RollerRadiusM), SolidRole.Obstacle));
        double fy = JamPackingTask.FillerY + 0.05;
        list.Add(new SceneSolid("dolum makinesi", OrientedBox.Aabb(x - 0.055, fy - 0.05, 0.0, x + 0.055, fy + 0.05, 0.10), SolidRole.Obstacle));
        list.Add(new SceneSolid("dolum makinesi", DiscHullShape.Upright(new Vec3(x, fy, 0.10), 0.025, 0.04), SolidRole.Obstacle));
        AddCrate(list);
        AddJars(s, list);
    }

    // Koli: taban (taşıyan yüzey), dört duvar ve iki ara duvar, kolinin ortası çevresinde kolinin açısıyla döndürülmüş.
    private static void AddCrate(List<SceneSolid> list)
    {
        double half = JamPackingTask.CellPitchM, wall = JamPackingTask.CrateWallM;
        double t = JamPackingTask.CrateBoardM, fl = JamPackingTask.CrateFloorM, div = JamPackingTask.DividerFraction * wall;
        list.Add(CratePart("koli tabanı", 0, 0, half, half, 0.0, fl, SolidRole.Support));
        list.Add(CratePart("koli duvarı", half, 0, t / 2, half, 0.0, wall, SolidRole.Obstacle));
        list.Add(CratePart("koli duvarı", -half, 0, t / 2, half, 0.0, wall, SolidRole.Obstacle));
        list.Add(CratePart("koli duvarı", 0, half, half, t / 2, 0.0, wall, SolidRole.Obstacle));
        list.Add(CratePart("koli duvarı", 0, -half, half, t / 2, 0.0, wall, SolidRole.Obstacle));
        list.Add(CratePart("koli ara duvarı", 0, 0, t / 2, half, 0.0, div, SolidRole.Obstacle));
        list.Add(CratePart("koli ara duvarı", 0, 0, half, t / 2, 0.0, div, SolidRole.Obstacle));
    }

    // Kolinin kendi ekseninde (u: tabandan dışarı, v: yanına) verilen kutu.
    private static SceneSolid CratePart(string name, double u, double v, double hu, double hv, double z0, double z1, SolidRole role)
    {
        double a = JamPackingTask.CrateAngleRad, c = Math.Cos(a), s = Math.Sin(a);
        Point3 o = JamPackingTask.CrateCenter();
        Vec3 center = new Vec3(o.X + u * c - v * s, o.Y + u * s + v * c, (z0 + z1) / 2);
        return new SceneSolid(name, OrientedBox.Yawed(center, a, hu, hv, (z1 - z0) / 2), role);
    }

    // Tutucuda olmayan kavanozlar: bantta ya da kolide. Çalışan bacağın kavanozu kavranacak nesnedir.
    private static void AddJars(LabSession s, List<SceneSolid> list)
    {
        if (s.Jam == null)
            return;
        Frame3 tool = s.CurrentLinkFrames()[4];
        Point3[] bottoms = s.Jam.JarBottoms(s.TimeS, tool);
        int leg = TaskLeg(s);
        for (int k = 0; k < bottoms.Length; k++)
        {
            if (bottoms[k] == null || s.Jam.Catch(k).CarryingAt(s.TimeS))
                continue;
            SolidRole role = k == leg ? SolidRole.GraspTarget : SolidRole.Obstacle;
            list.Add(new SceneSolid((k + 1) + ". kavanoz", DiscHullShape.Upright(Vec3.From(bottoms[k]),
                JarLabelScale * JamPackingTask.JarRadiusM, JamPackingTask.JarHeightM), role));
        }
    }

    // Reçel görevinde çalışan bacağın sırası.
    private static int TaskLeg(LabSession s)
    {
        JamPackingTask task = new JamPackingTask(s.Parameters, s.InitialQRad, s.Closed.BeltSpeedMps, s.Closed.PlanApproachS);
        return task.LegAt(s.TimeS);
    }
}
