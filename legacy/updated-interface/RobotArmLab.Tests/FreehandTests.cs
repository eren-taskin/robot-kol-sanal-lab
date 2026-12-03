using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class FreehandTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    private static double[] Line(double x0, double y0, double x1, double y1, int n)
    {
        double[] s = new double[2 * n];
        for (int k = 0; k < n; k++)
        {
            s[2 * k] = x0 + (x1 - x0) * k / (n - 1);
            s[2 * k + 1] = y0 + (y1 - y0) * k / (n - 1);
        }
        return s;
    }

    [Fact]
    public void StraightLineCollapsesToItsEndsAndOutsidePointsAreClamped()
    {
        List<double[]> raw = new List<double[]>();
        raw.Add(Line(0.13, -0.05, 0.20, 0.05, 200));
        raw.Add(new double[] { 0.30, 0.30, 0.0, -0.30 });     // bölge dışı: köşelere kırpılır
        raw.Add(new double[] { 0.15, 0.0, 0.1501, 0.0001 });  // 3 mm'den kısa: atılır
        List<double[]> s = FreehandSketch.Simplify(raw);
        Assert.Equal(2, s.Count);
        Assert.Equal(4, s[0].Length);
        Assert.Equal(new double[] { FreehandSketch.MaxX, FreehandSketch.HalfY, FreehandSketch.MinX, -FreehandSketch.HalfY }, s[1]);
    }

    [Fact]
    public void CircleKeepsItsShapeWithinTolerance()
    {
        double[] c = new double[2 * 361];
        for (int k = 0; k <= 360; k++)
        {
            c[2 * k] = 0.165 + 0.03 * Math.Cos(k * Math.PI / 180);
            c[2 * k + 1] = 0.03 * Math.Sin(k * Math.PI / 180);
        }
        double[] s = FreehandSketch.Simplify(new List<double[]> { c })[0];
        Assert.InRange(s.Length / 2, 12, 60);   // 361 noktadan birkaç düzineye
        for (int j = 0; j + 1 < s.Length; j += 2)
            Assert.Equal(0.03, Math.Sqrt((s[j] - 0.165) * (s[j] - 0.165) + s[j + 1] * s[j + 1]), 6);
    }

    [Fact]
    public void SketchReachingTheCornersIsDrawable()
    {
        List<double[]> raw = new List<double[]>();
        raw.Add(Line(FreehandSketch.MinX, -FreehandSketch.HalfY, FreehandSketch.MaxX, FreehandSketch.HalfY, 50));
        raw.Add(Line(FreehandSketch.MaxX, -FreehandSketch.HalfY, FreehandSketch.MinX, FreehandSketch.HalfY, 50));
        string error;
        SegmentPlan plan = DrawingPlan.Create(DrawingShape.Freehand, "", raw, out error);
        Assert.Equal("", error);
        Assert.Equal("", new SegmentPlanTask(_p, new double[4], plan, 2.0).Validate());
        Assert.Null(DrawingPlan.Create(DrawingShape.Freehand, "", new List<double[]>(), out error));
        Assert.Contains("boş", error);
    }

    [Fact]
    public void ClosedLoopInksEverySketchStroke()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Drawing;
        s.Closed.DrawingShape = DrawingShape.Freehand;
        s.Closed.Sketch.Add(Line(0.14, -0.06, 0.18, 0.0, 30));
        s.Closed.Sketch.Add(Line(0.18, 0.02, 0.14, 0.06, 30));
        ClosedLoopSettings copy = s.Closed.Clone();
        copy.Sketch[0][0] = 9.0;
        Assert.Equal(0.14, s.Closed.Sketch[0][0], 12);   // kopya derin: asıl çizim değişmez
        s.DurationS = System.Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed));
        Assert.Empty(s.Reset());
        ToolTrail trail = new ToolTrail();
        while (s.CanContinue)
            trail.Append(s.Advance(LabSession.MaxWallClockPerCallS), s.TaskStatus);
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.Equal(2, trail.Ink.Count);
        Assert.Equal(0.14, trail.Ink[0][0].X, 3);
        Assert.Equal(-0.06, trail.Ink[0][0].Y, 3);
    }
}
