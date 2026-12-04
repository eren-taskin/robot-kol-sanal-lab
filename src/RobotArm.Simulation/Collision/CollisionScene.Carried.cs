using System;
using System.Collections.Generic;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Collision;

/// <summary>
/// Taşınan nesneler, verilen takım çerçevesine bağlı (gerçek kol ya da referans kol için ayrı ayrı kurulur): blok
/// (çizimdeki gibi yalnız q1 kadar döndürülmüş küp), kavanoz (takım ekseni boyunca silindir), top (takım noktasında küre)
/// ve kalem (gövde silindiri ve kesik koni uç). Taşınan nesne tutucuyla değil, sahnedeki katılarla denetlenir.
/// </summary>
public static partial class CollisionScene
{
    /// <summary>Kalemin gövde yarıçapı, ucunun boyu ve ucunun sivri yarıçapı, m (TaskProps3D).</summary>
    public const double PenRadiusM = 0.009, PenTipLengthM = 0.016, PenPointRadiusM = 0.0008;

    /// <summary>tool çerçevesine bağlı, o an taşınan nesneler (yoksa boş liste). q1: taban açısı (bloğun yönü).</summary>
    public static List<SceneSolid> Carried(LabSession s, Frame3 tool, double q1)
    {
        List<SceneSolid> list = new List<SceneSolid>();
        if (!s.ClosedLoop)
            return list;
        ITaskStatus status = s.TaskStatus;
        double t = s.TimeS;
        bool carrying = status != null && status.CarryingAt(t);
        switch (s.Closed.Task)
        {
            case TaskKind.PickPlace:
            case TaskKind.Obstacle:
            case TaskKind.BoxDrop:
            case TaskKind.Stack:
                if (carrying)
                    list.Add(CarriedBlock(tool, q1));
                break;
            case TaskKind.JamPacking:
                if (carrying)
                    list.Add(new SceneSolid("taşınan kavanoz", new DiscHullShape(Vec3.From(tool.Apply(ConveyorTask.GraspZM, 0, 0)),
                        JarLabelScale * JamPackingTask.JarRadiusM, Vec3.From(tool.Apply(ConveyorTask.GraspZM - JamPackingTask.JarHeightM, 0, 0)),
                        JarLabelScale * JamPackingTask.JarRadiusM), SolidRole.Obstacle));
                break;
            case TaskKind.Basketball:
                if (s.Ball != null && !s.Ball.Released)
                    list.Add(new SceneSolid("top", new SphereShape(Vec3.From(tool.Origin), BasketBall.RadiusM), SolidRole.Obstacle));
                break;
            case TaskKind.Drawing:
                AddPen(tool, list);
                break;
        }
        return list;
    }

    // Tutucudaki blok: merkezi takım ekseni boyunca kavrama yüksekliği eksi yarı kenar ötede.
    private static SceneSolid CarriedBlock(Frame3 tool, double q1)
    {
        double half = PickPlacePlan.BlockSizeM / 2.0;
        Vec3 c = Vec3.From(tool.Apply(PickPlacePlan.LowZM - half, 0, 0));
        return new SceneSolid("taşınan blok", OrientedBox.Yawed(c, q1, half, half, half), SolidRole.Obstacle);
    }

    // Kalem: ucu parmak uçlarının önünde (DrawingPlan.PenTipBeyondToolM), gövdesi takım ekseni boyunca geriye.
    private static void AddPen(Frame3 tool, List<SceneSolid> list)
    {
        double tip = DrawingPlan.PenTipBeyondToolM, cone = tip - PenTipLengthM;
        Vec3 point = Vec3.From(tool.Apply(tip, 0, 0)), coneBase = Vec3.From(tool.Apply(cone, 0, 0));
        Vec3 tail = Vec3.From(tool.Apply(-DrawingPlan.PenTailBehindToolM, 0, 0));
        list.Add(new SceneSolid("kalem", new DiscHullShape(tail, PenRadiusM, coneBase, PenRadiusM), SolidRole.Obstacle));
        list.Add(new SceneSolid("kalem ucu", new DiscHullShape(coneBase, PenRadiusM, point, PenPointRadiusM), SolidRole.Obstacle));
    }
}
