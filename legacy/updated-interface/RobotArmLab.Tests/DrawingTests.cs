using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class DrawingTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    [Theory]
    [InlineData(DrawingShape.Square, "")]
    [InlineData(DrawingShape.Triangle, "")]
    [InlineData(DrawingShape.Star, "")]
    [InlineData(DrawingShape.Text, "KON445E")]
    [InlineData(DrawingShape.Text, "itü robot")]
    [InlineData(DrawingShape.Text, "0123456789")]
    public void EveryShapeIsReachable(DrawingShape shape, string text)
    {
        string error;
        SegmentPlan plan = DrawingPlan.Create(shape, text, out error);
        Assert.Equal("", error);
        Assert.Equal("", new SegmentPlanTask(_p, new double[4], plan, 2.0).Validate());
    }

    [Fact]
    public void FontCoversLettersDigitsAndTurkishCharacters()
    {
        string all = "ABCDEFGHIJKLMNOPRSTUVYZ0123456789 -çğıöşüÇĞİÖŞÜ";
        for (int k = 0; k < all.Length; k++)
            Assert.True(StrokeFont.Supports(all[k]), all[k].ToString());
        Assert.False(StrokeFont.Supports('Q'));
        Assert.False(StrokeFont.Supports('?'));
    }

    [Fact]
    public void InvalidTextIsReportedInTurkish()
    {
        string error;
        Assert.Null(DrawingPlan.Create(DrawingShape.Text, "Q?", out error));
        Assert.Contains("çizilemiyor", error);
        Assert.Null(DrawingPlan.Create(DrawingShape.Text, "  ", out error));
        Assert.Null(DrawingPlan.Create(DrawingShape.Text, "ABCDEFGHIJK", out error));   // 11 karakter
    }

    [Fact]
    public void PenIsDownOnlyWhileDrawingAndSquareCornersAreVisited()
    {
        string error;
        SegmentPlanTask task = new SegmentPlanTask(_p, new double[4], DrawingPlan.Create(DrawingShape.Square, "", out error), 2.0);
        Assert.False(task.DrawingAt(1.0));                 // yaklaşma
        Assert.Equal("kalemi indiriyor", task.PhaseAt(2.2));
        Assert.True(task.DrawingAt(2.0 + 0.4 + 0.5));      // ilk kenar 1,6 s sürer
        Assert.Equal(DrawingPlan.PenDownZM, task.PointAt(2.0 + 0.4 + 1.6).Z, 12);
        Assert.Equal(DrawingPlan.CenterXM - 0.04, task.PointAt(2.0 + 0.4 + 1.6).X, 12);   // köşe
        Assert.Equal("bitti", task.PhaseAt(2.0 + task.CycleS + 1.0));
        Assert.False(task.DrawingAt(2.0 + task.CycleS + 1.0));
    }

    [Fact]
    public void ClosedLoopDrawsStarWithoutFault()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Drawing;
        s.Closed.DrawingShape = DrawingShape.Star;
        s.DurationS = 8.0;
        Assert.Empty(s.Reset());
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.True(ControlMetrics.ToolErrorMm(s.Parameters, s.History[s.History.Count - 1]) < 1.0);
        Assert.Single(TaskGeometry.Guides(s.Closed));
    }

    [Fact]
    public void PlanDurationCoversApproachAndOneFullPlan()
    {
        ClosedLoopSettings c = new ClosedLoopSettings();
        Assert.True(double.IsNaN(ClosedLoopBuilder.PlanDurationS(c)));   // varsayılan görev plan görevi değil
        c.Task = TaskKind.PickPlace;
        Assert.Equal(2.0 + 14.8, ClosedLoopBuilder.PlanDurationS(c), 9);
        c.Task = TaskKind.Drawing;
        c.DrawingShape = DrawingShape.Square;
        Assert.Equal(2.0 + 0.4 + 4 * 1.6 + 0.4 + 2.0, ClosedLoopBuilder.PlanDurationS(c), 9);   // indir, 4 kenar, kaldır, kenara çekil
        c.DrawingShape = DrawingShape.Text;
        c.DrawingText = "?";
        Assert.True(double.IsNaN(ClosedLoopBuilder.PlanDurationS(c)));
    }

    [Fact]
    public void PenParksBesideThePaperWhenDone()
    {
        string error;
        SegmentPlan plan = DrawingPlan.Create(DrawingShape.Text, "KON445E", out error);
        PlanSegment last = plan.Segments[plan.Segments.Count - 1];
        Assert.False(last.Drawing);
        Assert.True(last.End.Y < -0.1);   // kâğıdın yanında, yazının üstünde değil
        Assert.Equal(DrawingPlan.ParkZM, last.End.Z, 12);
        Assert.Equal("", new SegmentPlanTask(_p, new double[4], plan, 2.0).Validate());
    }

    [Fact]
    public void ToolPathIsHiddenOnlyForDrawing()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Drawing;
        Assert.False(ToolTrail.ShowsPath(s));
        s.Closed.Task = TaskKind.PickPlace;
        Assert.True(ToolTrail.ShowsPath(s));
        ToolTrail t = new ToolTrail();
        t.Points.Add(new Point3(0.1, 0.0, 0.1));
        t.PathEnabled = false;
        Assert.Empty(t.Points);
    }
}
