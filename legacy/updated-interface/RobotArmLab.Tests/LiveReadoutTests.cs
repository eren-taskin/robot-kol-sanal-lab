using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class LiveReadoutTests
{
    private static LabSession PickPlace(ControllerKind kind)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Controller = kind;
        s.Closed.Task = TaskKind.PickPlace;
        s.DurationS = 20.0;
        Assert.Empty(s.Reset());
        return s;
    }

    private static void RunTo(LabSession s, double t)
    {
        while (s.TimeS < t - 1e-9 && s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
    }

    [Fact]
    public void OpenLoopReadoutHasToolPositionButNoError()
    {
        LabSession s = new LabSession();
        LiveReadout r = s.Readout();
        Point3 tool = ForwardKinematics.ToolPosition(s.Parameters, new double[4]);
        Assert.Equal(tool.X, r.Tool.X, 12);
        Assert.Equal(tool.Z, r.Tool.Z, 12);
        Assert.True(double.IsNaN(r.ShoulderErrorRad));
        Assert.Equal("girişler uygulanıyor", r.Phase);
        Assert.Equal("blok yok", r.BlockText);
        Assert.Null(r.BlockCenter);
        Assert.Equal(StatusKind.Idle, r.Status);
        Assert.StartsWith("Hazır · Açık çevrim", r.StatusText);
    }

    [Fact]
    public void CarriedBlockSitsBetweenTheFingersAndStatusShowsPhase()
    {
        LabSession s = PickPlace(ControllerKind.ComputedTorque);
        RunTo(s, 5.5);
        LiveReadout r = s.Readout();
        Assert.Equal("taşıyor", r.Phase);
        Assert.Equal("tutucuda", r.BlockText);
        Assert.Equal(StatusKind.Good, r.Status);
        Assert.Equal("CT · taşıyor", r.StatusText);
        // Takım dik aşağı bakar: blok uç noktasının (kavrama yüksekliği − yarı kenar) altında, aynı x ve y'de.
        Assert.Equal(r.Tool.X, r.BlockCenter.X, 4);
        Assert.Equal(r.Tool.Y, r.BlockCenter.Y, 4);
        Assert.Equal(r.Tool.Z - (PickPlacePlan.LowZM - PickPlacePlan.BlockSizeM / 2.0), r.BlockCenter.Z, 3);
        RunTo(s, 9.0);
        r = s.Readout();
        Assert.Equal("masada, B alanında", r.BlockText);
        Assert.Equal(PickPlacePlan.BlockSizeM / 2.0, r.BlockCenter.Z, 12);
        Assert.Equal(PickPlacePlan.SpotB().Y, r.BlockCenter.Y, 12);
    }

    [Fact]
    public void PdGravityStatusWarnsWhenFeedForwardIsOff()
    {
        LabSession s = PickPlace(ControllerKind.PdGravity);
        RunTo(s, 1.0);
        Assert.Equal(StatusKind.Good, s.Readout().Status);
        s.GravityFeedForward = false;
        RunTo(s, 1.2);
        LiveReadout r = s.Readout();
        Assert.Equal(StatusKind.Warn, r.Status);
        Assert.Equal("PD+G · yerçekimi ileri besleme kapalı · başlangıç noktasına gidiyor", r.StatusText);
        Assert.False(double.IsNaN(r.ShoulderErrorRad));
    }

    [Fact]
    public void SimplePhaseNamesEachTaskKind()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.JointQuintic;   // t0 = 0, T = 2 s
        Assert.Equal("hedefe gidiyor", LiveReadout.SimplePhase(s, 1.0));
        Assert.Equal("hedefte tutuyor", LiveReadout.SimplePhase(s, 3.0));
        s.Closed.Task = TaskKind.Circle;         // yaklaşma 2 s
        Assert.Equal("çembere yaklaşıyor", LiveReadout.SimplePhase(s, 1.0));
        Assert.Equal("çember çiziyor", LiveReadout.SimplePhase(s, 3.0));
        s.Closed.Task = TaskKind.Drawing;
        Assert.Equal("başlangıç noktasına gidiyor", LiveReadout.SimplePhase(s, 0.0));
    }

    [Fact]
    public void FaultIsReportedAsFault()
    {
        LabSession s = new LabSession();   // açık çevrim, yerçekimi: kol düşer ve zemine çarpar
        s.Reset();
        RunTo(s, 1.0);
        Assert.Equal(StatusKind.Fault, s.Readout().Status);
        Assert.Contains("zemine çarptı", s.Readout().StatusText);
    }

    [Fact]
    public void TrailIsSpacedAndCappedAndInkFollowsThePen()
    {
        ToolTrail trail = new ToolTrail();
        List<SimulationSample> samples = new List<SimulationSample>();
        for (int k = 0; k <= 10000; k++)   // 10 s, 1 ms aralık
            samples.Add(new SimulationSample { TimeS = k * 0.001, ToolX = k, ToolY = 0, ToolZ = 0.01 });
        trail.Append(samples, new PenEveryOtherSecond());
        Assert.Equal(ToolTrail.MaxTrailPoints, trail.Points.Count);
        Assert.Equal(9990.0, trail.Points[trail.Points.Count - 1].X);
        Assert.Equal(5, trail.Ink.Count);   // kalem 0–1, 2–3, 4–5, 6–7, 8–9 s'de kâğıtta
        Assert.Equal(ToolTrail.InkZM, trail.Ink[0][0].Z);
        trail.Clear();
        Assert.Empty(trail.Points);
        Assert.Empty(trail.Ink);
    }

    private class PenEveryOtherSecond : ITaskStatus
    {
        public string PhaseAt(double t) { return ""; }
        public double GripperOpeningAt(double t) { return 0.0; }
        public bool CarryingAt(double t) { return false; }
        public bool DrawingAt(double t) { return ((int)Math.Floor(t)) % 2 == 0 && t < 10.0; }
        public Point3 BlockPositionAt(double t) { return null; }
        public string BlockPlaceAt(double t) { return ""; }
    }
}
