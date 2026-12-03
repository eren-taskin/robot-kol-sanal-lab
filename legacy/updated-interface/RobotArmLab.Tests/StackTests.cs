using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class StackTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    [Fact]
    public void ThreeBlockTowerIsReachable()
    {
        Assert.Equal("", new SegmentPlanTask(_p, new double[4], StackPlan.Create(), 2.0).Validate());
    }

    [Fact]
    public void LegIndexFollowsTheGrasps()
    {
        SegmentPlan plan = StackPlan.Create();
        Assert.Equal(0, StackPlan.LegAt(plan, 2.0, 1.0));       // yaklaşma
        Assert.Equal(0, StackPlan.LegAt(plan, 2.0, 2.0 + 1.2)); // ilk "kavrıyor"
        double firstLeg = 1.0 + 0.5 + 1.0 + 2.0 + 1.0 + 0.5 + 1.0;
        Assert.Equal(1, StackPlan.LegAt(plan, 2.0, 2.0 + firstLeg + 1.6 + 1.2));
        Assert.Equal(2, StackPlan.LegAt(plan, 2.0, 1000.0));
    }

    [Fact]
    public void OffsetBlockTopplesAndCenteredBlockStays()
    {
        StackState s = new StackState(StackPlan.Create(), 2.0, _p);
        Point3 t = StackPlan.Tower();
        s.Release(0, new Point3(t.X, t.Y, 0.05));
        s.Release(1, new Point3(t.X + 0.008, t.Y, 0.08));   // 8 mm kaymış: oturur
        Assert.Equal(2, s.Stacked);
        Assert.Equal(3 * DroppedBlock.HalfM, s.Centers[1].Z, 12);
        s.Release(2, new Point3(t.X + 0.008 + 0.02, t.Y, 0.1));   // alttakinden 20 mm kaymış: devrilir
        Assert.Equal(3, s.ToppledBlock);
        Assert.Equal(DroppedBlock.HalfM, s.Centers[2].Z, 12);
        Assert.Equal("kule devrildi (3. blok)", s.Describe());
    }

    [Fact]
    public void ComputedTorqueBuildsTheTower()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Stack;
        s.DurationS = System.Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed));
        Assert.Empty(s.Reset());
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.Equal(3, s.Stack.Stacked);
        Assert.Equal(0, s.Stack.ToppledBlock);
        Assert.Equal(5 * DroppedBlock.HalfM, s.Stack.Centers[2].Z, 9);
        Assert.Equal("kulede 3/3 blok", s.Readout().BlockText);
        Assert.Null(s.FirstCollision);
    }

    // Görev sekmesindeki ipucu: 2. blok bırakılmadan hemen önce (15,88 s) dürtülürse STSMC kuleyi devirir, CT düzeltir.
    [Theory]
    [InlineData(ControllerKind.SuperTwisting, 2)]
    [InlineData(ControllerKind.ComputedTorque, 0)]
    public void PushJustBeforeSecondReleaseTopplesOnlyWithSuperTwisting(ControllerKind controller, int toppled)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Stack;
        s.Closed.Controller = controller;
        s.Closed.PushEnabled = true;
        s.Closed.PushTimeS = 15.88;
        s.DurationS = 17.0;
        Assert.Empty(s.Reset());
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.Equal(toppled, s.Stack.ToppledBlock);
    }
}
