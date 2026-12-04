using System;
using System.Collections.Generic;
using RobotArm.Simulation.Collision;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Oturumun çarpışma denetimi: kapalı çevrimde her ilerlemenin sonunda kolun parçaları (<see cref="ArmBody"/>) ve
/// taşınan nesne, sahnenin bütün katılarıyla (<see cref="CollisionScene"/>: masa, bant, koli, kavanozlar, bloklar, kutu,
/// engel, pota, kapı, müşteriler ...) karşılaştırılır. Çarpışma simülasyonu durdurmaz; ilk çarpışma ve şu anki çarpışma
/// kaydedilir, durum etiketinde gösterilir. Taşınan nesnenin taşıyan yüzeye (masa, koli tabanı, kuledeki blok) ve
/// tutucunun kavranan nesneye batması <see cref="LiveContactToleranceM"/>'e kadar değme sayılır: kontrolcü taşınan
/// kütleyi bilmezse kol kavrayınca birkaç milimetre çöker, tesiste yüzeyin karşı kuvveti yoktur.
/// </summary>
public partial class LabSession
{
    /// <summary>Canlı denetimde taşıyan yüzeye ve kavranan nesneye izin verilen batma, m.</summary>
    public const double LiveContactToleranceM = 0.003;

    /// <summary>Son ilerlemenin sonundaki çarpışma; çarpışma yoksa null.</summary>
    public CollisionHit Collision { get; private set; }

    /// <summary>Bu koşudaki ilk çarpışma; hiç çarpışma olmadıysa null.</summary>
    public CollisionHit FirstCollision { get; private set; }

    /// <summary>İlk çarpışmanın anı, s.</summary>
    public double FirstCollisionTimeS { get; private set; }

    // Reset'te kayıtları siler.
    private void StartCollisions()
    {
        Collision = null;
        FirstCollision = null;
        FirstCollisionTimeS = double.NaN;
    }

    // İlerlemenin sonunda (bütün nesneler güncellendikten sonra) şu anı ölçer.
    private void UpdateCollisions(List<SimulationSample> samples)
    {
        if (loop == null || samples.Count == 0)
            return;
        ITaskStatus status = TaskStatus;
        double[] q = simulator.State.Q;
        double opening = status != null ? status.GripperOpeningAt(TimeS) : 1.0;
        Frame3 tool = LinkFrames.Compute(simulator.Parameters, q)[4];
        ClearanceProbe p = ClearanceProbe.Measure(ArmBody.At(simulator.Parameters, q, opening),
            CollisionScene.Carried(this, tool, q[0]), CollisionScene.Build(this), LiveContactToleranceM);
        Collision = p.Collisions.Count == 0 ? null : ToHit(p.Collisions[0]);
        if (Collision != null && FirstCollision == null)
        {
            FirstCollision = Collision;
            FirstCollisionTimeS = TimeS;
        }
    }

    private static CollisionHit ToHit(PairReading r)
    {
        CollisionHit h = new CollisionHit();
        h.Part = r.Part;
        h.Obstacle = r.Solid;
        h.At = r.At;
        return h;
    }
}
