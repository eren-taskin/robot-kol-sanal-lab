using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class PickPlaceTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    private SegmentPlanTask Task() { return new SegmentPlanTask(_p, new double[4], PickPlacePlan.Create(), 2.0); }

    [Fact]
    public void WholePlanIsReachableWithinJointLimits()
    {
        Assert.Equal("", Task().Validate());
    }

    [Fact]
    public void PhasesGripperAndBlockFollowThePlan()
    {
        SegmentPlanTask t = Task();
        Assert.Equal(14.8, t.CycleS, 9);
        Assert.Equal("başlangıç noktasına gidiyor", t.PhaseAt(1.0));
        Assert.Equal("uzanıyor", t.PhaseAt(2.5));
        Assert.Equal("kavrıyor", t.PhaseAt(3.2));
        Assert.Equal("taşıyor", t.PhaseAt(5.5));
        Assert.True(t.CarryingAt(5.5));
        Assert.Equal("tutucuda", t.BlockPlaceAt(5.5));
        Assert.Equal(0.0, t.GripperOpeningAt(5.5), 12);
        Assert.Equal("masada, A alanında", t.BlockPlaceAt(2.5));
        Assert.Equal("masada, B alanında", t.BlockPlaceAt(9.0));   // ilk bacak 7,4 s'de biter
        Assert.Equal(PickPlacePlan.SpotB().Y, t.BlockPositionAt(9.0).Y, 12);
        Assert.Equal("masada, A alanında", t.BlockPlaceAt(2.0 + 14.8 + 0.5));   // döngü başa döndü
    }

    [Fact]
    public void ReferenceToolPointMatchesPlanPoint()
    {
        SegmentPlanTask t = Task();
        for (double time = 2.0; time < 17.0; time += 0.37)
        {
            Point3 want = t.PointAt(time);
            Point3 got = ForwardKinematics.ToolPosition(_p, t.At(time).Q);
            Assert.Equal(want.X, got.X, 1e-9);
            Assert.Equal(want.Y, got.Y, 1e-9);
            Assert.Equal(want.Z, got.Z, 1e-9);
        }
    }

    [Fact]
    public void ClosedLoopCarriesTheBlockAndReleasesIt()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.PickPlace;
        s.DurationS = 10.0;
        Assert.Empty(s.Reset());
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.Equal(0.1, PayloadAt(s, 5.5), 12);   // taşıyor
        Assert.Equal(0.0, PayloadAt(s, 9.0), 12);   // B'ye bırakıldı
        Assert.True(ControlMetrics.ToolErrorMm(s.Parameters, s.History[s.History.Count - 1]) < 2.0);
    }

    private static double PayloadAt(LabSession s, double t)
    {
        for (int n = 0; n < s.History.Count; n++)
        {
            if (s.History[n].TimeS >= t)
                return s.History[n].PayloadKg;
        }
        return double.NaN;
    }
}
