using RobotArmLab.Core.Controllers;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class ScenarioFileTests
{
    private static LabSession Customised()
    {
        LabSession s = new LabSession();
        s.Parameters.L3M = 0.13;
        s.Environment = GravityEnvironment.Moon();
        s.Payload = new Payload(0.2);
        s.Solver = SolverKind.Heun;
        s.Inputs[1].Amplitude = 0.7;
        s.ClosedLoop = true;
        s.Closed.Controller = ControllerKind.PdGravity;
        s.Closed.PdGravity.Kp[2] = 9.5;
        s.Closed.Task = TaskKind.Drawing;
        s.Closed.DrawingShape = DrawingShape.Freehand;
        s.Closed.Sketch.Add(new double[] { 0.14, -0.05, 0.18, 0.05 });
        s.Closed.CartesianTarget = new Point3(0.21, -0.03, 0.12);
        s.Closed.PushEnabled = true;
        s.DurationS = 12.5;
        return s;
    }

    [Fact]
    public void SaveThenLoadRestoresEverySetting()
    {
        StringWriter w = new StringWriter();
        ScenarioFile.Save(Customised(), w);
        string json = w.ToString();
        Assert.Contains("\"Controller\": \"PdGravity\"", json);
        Assert.Contains("Ay", json);   // Türkçe adlar kaçışsız yazılır
        LabSession t = new LabSession();
        Assert.Equal("", ScenarioFile.Load(new StringReader(json), t));
        Assert.Equal(0.13, t.Parameters.L3M, 12);
        Assert.Equal("Ay", t.Environment.Name);
        Assert.Equal(1.62, t.Environment.GravityMps2, 12);
        Assert.Equal(0.2, t.Payload.MassKg, 12);
        Assert.Equal(SolverKind.Heun, t.Solver);
        Assert.Equal(0.7, t.Inputs[1].Amplitude, 12);
        Assert.Equal(ControllerKind.PdGravity, t.Closed.Controller);
        Assert.Equal(9.5, t.Closed.PdGravity.Kp[2], 12);
        Assert.Equal(DrawingShape.Freehand, t.Closed.DrawingShape);
        Assert.Equal(new double[] { 0.14, -0.05, 0.18, 0.05 }, t.Closed.Sketch[0]);
        Assert.Equal(-0.03, t.Closed.CartesianTarget.Y, 12);
        Assert.True(t.Closed.PushEnabled);
        Assert.Equal(12.5, t.DurationS, 12);
        Assert.Empty(t.Reset());
    }

    [Fact]
    public void LoadedScenarioRunsExactlyLikeTheOriginal()
    {
        LabSession a = new LabSession();
        a.ClosedLoop = true;
        a.Closed.Task = TaskKind.Circle;
        a.DurationS = 1.0;
        StringWriter w = new StringWriter();
        ScenarioFile.Save(a, w);
        LabSession b = new LabSession();
        Assert.Equal("", ScenarioFile.Load(new StringReader(w.ToString()), b));
        Assert.Empty(a.Reset());
        Assert.Empty(b.Reset());
        while (a.CanContinue) a.Advance(LabSession.MaxWallClockPerCallS);
        while (b.CanContinue) b.Advance(LabSession.MaxWallClockPerCallS);
        Assert.Equal(a.History.Count, b.History.Count);
        Assert.Equal(a.History[a.History.Count - 1].Q[2], b.History[b.History.Count - 1].Q[2], 15);
    }

    [Fact]
    public void BrokenFileLeavesTheSessionUntouched()
    {
        LabSession s = new LabSession();
        Assert.Contains("okunamadı", ScenarioFile.Load(new StringReader("{ bozuk"), s));
        Assert.Contains("eksik", ScenarioFile.Load(new StringReader("{}"), s));
        Assert.Equal(9.81, s.Environment.GravityMps2, 12);
    }
}
