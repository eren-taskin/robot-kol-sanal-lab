using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class BoxDropTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    private SegmentPlanTask Task(double pedestal)
    {
        return new SegmentPlanTask(_p, new double[4], BoxDropPlan.Create(BoxDropPlan.BoxAt(pedestal)), 2.0);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.06)]
    [InlineData(0.10)]
    public void PlanIsReachableForPedestalsUpTo10Cm(double pedestal)
    {
        Assert.Equal("", Task(pedestal).Validate());
    }

    [Fact]
    public void TooHighBoxIsReported()
    {
        Assert.Contains("erişim alanının", Task(0.25).Validate());
    }

    [Fact]
    public void ToolTiltsTo45DegreesAndBlockHangsAboveTheBoxAtRelease()
    {
        DropBox box = BoxDropPlan.BoxAt(0.06);
        SegmentPlanTask task = Task(0.06);
        double aimT = 2.0 + 1.0 + 0.5 + 1.0 + 2.2 + 0.25;   // "kutunun üstünde nişan alıyor" ortası
        Assert.Equal("kutunun üstünde nişan alıyor", task.PhaseAt(aimT));
        double[] q = task.At(aimT).Q;
        Assert.Equal(BoxDropPlan.ReleasePitchRad, ForwardKinematics.ToolPitch(q), 9);
        Point3 block = LinkFrames.Compute(_p, q)[4].Apply(PickPlacePlan.LowZM - DroppedBlock.HalfM, 0.0, 0.0);
        Assert.Equal(box.Center.X, block.X, 9);
        Assert.Equal(box.Center.Y, block.Y, 9);
        Assert.Equal(box.RimZ + BoxDropPlan.ClearanceM + DroppedBlock.HalfM, block.Z, 9);
    }

    [Fact]
    public void BlockDroppedOverTheMiddleLandsInTheBox()
    {
        DropBox box = new DropBox(0.2, 0.0, 0.06);
        DroppedBlock b = new DroppedBlock(box, 9.81);
        b.Release(new Point3(0.2, 0.0, box.RimZ + 0.05), 0.0, 0.0, 0.0, 0.0);
        b.AdvanceTo(3.0);
        Assert.True(b.Settled);
        Assert.True(b.InBox);
        Assert.Equal(box.FloorZ + DroppedBlock.HalfM, b.Position.Z, 9);
        Assert.Equal("kutuda!", b.Describe());
    }

    [Fact]
    public void BlockDroppedOnTheWallTopTipsAndBlockDroppedBesideFallsToTheTable()
    {
        DropBox box = new DropBox(0.2, 0.0, 0.06);
        DroppedBlock rim = new DroppedBlock(box, 9.81);
        rim.Release(new Point3(0.2 + DropBox.InnerHalfM + DropBox.WallM, 0.0, box.RimZ + 0.05), 0.0, 0.0, 0.0, 0.0);
        rim.AdvanceTo(3.0);
        Assert.True(rim.RimHit);
        Assert.True(rim.Settled);
        Assert.False(rim.InBox);   // duvarın dış yarısına düştü: dışarı devrildi
        DroppedBlock beside = new DroppedBlock(box, 9.81);
        beside.Release(new Point3(0.35, 0.0, 0.2), 0.0, 0.0, 0.0, 0.0);
        beside.AdvanceTo(3.0);
        Assert.Equal(DroppedBlock.HalfM, beside.Position.Z, 9);
        Assert.Equal("kutunun dışına düştü", beside.Describe());
    }

    [Fact]
    public void ClosedLoopDropsTheBlockIntoTheBox()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.BoxDrop;
        s.DurationS = System.Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed));
        Assert.Empty(s.Reset());
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.True(s.Dropped.Released);
        Assert.True(s.Dropped.InBox, s.Dropped.Describe());
        Assert.Equal("kutuda!", s.Readout().Phase);
        Assert.Equal(0.0, s.History[s.History.Count - 1].PayloadKg, 12);   // blok bırakılınca yük kalktı
    }
}
