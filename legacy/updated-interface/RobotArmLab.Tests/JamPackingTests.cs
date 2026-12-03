using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class JamPackingTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    [Fact]
    public void CrateCellsAreDistinctReachableAndApart()
    {
        for (int k = 0; k < JamPackingTask.Count; k++)
        {
            Point3 c = JamPackingTask.Cell(k);
            double rMin, rMax;
            Assert.True(TaskFeasibility.GraspRange(_p, out rMin, out rMax));
            Assert.InRange(Reach.RadiusOf(c), rMin, rMax);
            for (int j = 0; j < k; j++)
            {
                Point3 o = JamPackingTask.Cell(j);
                double d = System.Math.Sqrt((c.X - o.X) * (c.X - o.X) + (c.Y - o.Y) * (c.Y - o.Y));
                Assert.True(d >= JamPackingTask.CellPitchM - 1e-9);
            }
        }
    }

    [Fact]
    public void LegsFollowEachOtherAndJarsComeOneByOne()
    {
        JamPackingTask t = new JamPackingTask(_p, new double[4], 0.04, 2.0);
        Assert.Equal("", t.Validate());
        for (int k = 1; k < JamPackingTask.Count; k++)
        {
            Assert.True(t.Leg(k).GraspStartS > t.Leg(k - 1).TotalS);
            Assert.True(t.Leg(k).StartY > t.Leg(k - 1).StartY);   // sonraki kavanoz bantta daha geride
        }
        Assert.Equal(1, t.LegAt(t.Leg(0).TotalS + 0.1));
        Assert.StartsWith("kavanoz 2/4 · ", t.PhaseAt(t.Leg(1).GraspStartS - 0.1));
    }

    [Theory]
    [InlineData(ControllerKind.ComputedTorque)]
    [InlineData(ControllerKind.PdGravity)]   // en çok sarkan kontrolcü de koliye ve kavanozlara değmez
    public void ControllerPacksAllFourJarsIntoTheirCellsWithoutTouchingTheCrate(ControllerKind controller)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.JamPacking;
        s.Closed.Controller = controller;
        s.DurationS = System.Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed));
        Assert.Empty(s.Reset());
        Assert.Null(s.Readout().Jars[3]);   // son kavanoz henüz dolum makinesinde
        System.Collections.Generic.HashSet<string> hit = new System.Collections.Generic.HashSet<string>();
        while (s.CanContinue)
        {
            s.Advance(LabSession.MaxWallClockPerCallS);
            if (s.Collision != null)
                hit.Add(s.Collision.Describe());
        }
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.Equal(4, s.Jam.Packed(s.TimeS));
        Assert.Equal(0, s.Jam.MissedCount());
        foreach (string pair in hit)   // koliye (taban, duvar, ara duvar) ve kavanozlara hiçbir kontrolcüde çarpma yok
        {
            string solid = pair.Substring(pair.IndexOf('↔') + 2);
            Assert.False(solid.StartsWith("koli") || solid.EndsWith("kavanoz"), "çarpışma: " + pair);
        }
        if (controller == ControllerKind.PdGravity)
            Assert.Contains("taşınan kavanoz ↔ bant", hit);   // PD+G'nin bilinen sınırı: kavrarken sarkıp kavanozu banda bastırır; denetim bunu görür
        else
            Assert.Null(s.FirstCollision);
        Assert.Equal("kolide 4/4 kavanoz", s.Readout().BlockText);
        Point3[] jars = s.Readout().Jars;
        for (int k = 0; k < JamPackingTask.Count; k++)
            Assert.Equal(JamPackingTask.Cell(k).X, jars[k].X, 9);
    }

    [Fact]
    public void TooFastBeltIsRefused()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.JamPacking;
        s.Closed.BeltSpeedMps = 0.2;
        s.DurationS = 40.0;
        Assert.Contains(s.Reset(), e => e.Contains("Bant hızı"));
    }
}
