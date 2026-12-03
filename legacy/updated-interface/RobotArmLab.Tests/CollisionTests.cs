using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class CollisionTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    [Fact]
    public void PointToBoxDistanceIsZeroInsideAndEuclideanOutside()
    {
        Obstacle o = new Obstacle("kutu", new Point3(0, 0, 0), new Point3(1, 1, 1));
        Assert.Equal(0.0, o.DistanceTo(new Point3(0.5, 0.5, 0.5)), 12);
        Assert.Equal(0.5, o.DistanceTo(new Point3(1.5, 0.5, 0.5)), 12);
        Assert.Equal(System.Math.Sqrt(2.0), o.DistanceTo(new Point3(2, 2, 0.5)), 12);
    }

    [Fact]
    public void ArmReachingIntoABoxIsReportedWithThePart()
    {
        double[] q = new double[4];   // kol düz uzanmış: uç (0,274; 0; 0,1875)
        Point3[] pts = ForwardKinematics.JointPositions(_p, q);
        System.Collections.Generic.List<Obstacle> near = new System.Collections.Generic.List<Obstacle>();
        near.Add(new Obstacle("pano", new Point3(0.26, -0.05, 0.15), new Point3(0.30, 0.05, 0.25)));
        CollisionHit hit = ArmCollision.Check(pts, near, null, DroppedBlock.HalfM);
        Assert.NotNull(hit);
        Assert.Equal("tutucu ↔ pano", hit.Describe());
        near[0] = new Obstacle("pano", new Point3(0.40, -0.05, 0.15), new Point3(0.45, 0.05, 0.25));
        Assert.Null(ArmCollision.Check(pts, near, null, DroppedBlock.HalfM));
    }

    [Theory]
    [InlineData(0.05)]
    [InlineData(0.10)]
    [InlineData(0.14)]
    public void OverTheTopPlanIsReachable(double height)
    {
        SegmentPlanTask t = new SegmentPlanTask(_p, new double[4], ObstaclePlan.Create(height, true), 2.0);
        Assert.Equal("", t.Validate());
    }

    private static LabSession Run(TaskKind task, bool avoid)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = task;
        s.Closed.AvoidObstacle = avoid;
        s.DurationS = System.Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed));
        Assert.Empty(s.Reset());
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.False(s.IsStopped, s.StatusMessage);
        return s;
    }

    [Fact]
    public void AvoidingTheObstacleCarriesTheBlockOverItWithoutContact()
    {
        LabSession s = Run(TaskKind.Obstacle, true);
        Assert.Null(s.FirstCollision);
        Assert.Equal("masada, B alanında", s.Readout().BlockText);
    }

    [Fact]
    public void CarryingStraightHitsTheObstacle()
    {
        LabSession s = Run(TaskKind.Obstacle, false);
        Assert.NotNull(s.FirstCollision);
        Assert.Equal("engel", s.FirstCollision.Obstacle);
        Assert.InRange(s.FirstCollisionTimeS, 2.0 + 2.5, 2.0 + 2.5 + 2.0);   // "taşıyor" sırasında
        LiveReadout r = s.Readout();
        Assert.Contains("çarpıştı: ", r.StatusText);   // çarpışma bitse de durum etiketi uyarır
        Assert.NotNull(r.CollisionAt);
    }

    [Theory]
    [InlineData(TaskKind.Basketball)]
    [InlineData(TaskKind.BoxDrop)]
    [InlineData(TaskKind.PickPlace)]
    public void OtherTasksDoNotTouchTheirScenery(TaskKind task)
    {
        Assert.Null(Run(task, true).FirstCollision);
    }
}
