using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class FeasibilityTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    private static LabSession Session(TaskKind task)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = task;
        s.DurationS = 20.0;
        return s;
    }

    [Fact]
    public void GraspRangeStartsOutsideTheBaseAndCoversTheDefaultSpots()
    {
        double rMin, rMax;
        Assert.True(TaskFeasibility.GraspRange(_p, out rMin, out rMax));
        Assert.Equal(TaskFeasibility.BaseClearanceM, rMin, 9);
        Assert.InRange(PickPlacePlan.SpotRadiusM, rMin, rMax);
        Assert.InRange(rMax, 0.15, 0.25);
    }

    [Fact]
    public void BlockCanStartAnywhereReachableAndIsCarriedFromThere()
    {
        LabSession s = Session(TaskKind.PickPlace);
        s.Closed.BlockStartXM = 0.10;
        s.Closed.BlockStartYM = 0.12;
        Assert.Empty(s.Reset());
        Assert.Equal(0.10, TaskGeometry.Spots(s.Closed)[0].X, 12);
        while (s.CanContinue && s.TimeS < 8.0)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.Equal("masada, B alanında", s.Readout().BlockText);
    }

    [Theory]
    [InlineData(0.30, 0.10, "uzanamıyor")]
    [InlineData(0.04, 0.02, "tabana çok yakın")]
    [InlineData(0.13, -0.10, "B alanına çok yakın")]
    public void ImpossibleBlockPlacesAreRefusedWithAReason(double x, double y, string reason)
    {
        LabSession s = Session(TaskKind.PickPlace);
        s.Closed.BlockStartXM = x;
        s.Closed.BlockStartYM = y;
        System.Collections.Generic.List<string> errors = s.Reset();
        Assert.Single(errors);
        Assert.Contains(reason, errors[0]);
        Assert.Contains("mm", errors[0]);
    }

    [Fact]
    public void TooHighBoxAndTooTallObstacleTellTheLimit()
    {
        ClosedLoopSettings c = new ClosedLoopSettings();
        c.Task = TaskKind.BoxDrop;
        c.BoxPedestalM = 0.2;
        Assert.Contains("en çok", TaskFeasibility.Explain(c, _p));
        c.BoxPedestalM = 0.06;
        Assert.Equal("", TaskFeasibility.Explain(c, _p));
        c.BlockStartXM = 0.12;
        c.BlockStartYM = -0.08;   // kutunun hemen yanında
        Assert.Contains("kutuya çok yakın", TaskFeasibility.Explain(c, _p));
        c = new ClosedLoopSettings();
        c.Task = TaskKind.Obstacle;
        c.ObstacleHeightM = 0.25;
        Assert.Contains("Engel çok yüksek", TaskFeasibility.Explain(c, _p));
        c.AvoidObstacle = false;   // kaçınma kapalı: kol çarpar ama görev kurulur
        Assert.Equal("", TaskFeasibility.Explain(c, _p));
    }

    [Fact]
    public void CartesianTargetBelowTheTableOrOutOfReachIsExplained()
    {
        ClosedLoopSettings c = new ClosedLoopSettings();
        c.Task = TaskKind.Cartesian;
        c.CartesianTarget = new Point3(0.2, 0.0, -0.05);
        Assert.Contains("masanın altında", TaskFeasibility.Explain(c, _p));
        c.CartesianTarget = new Point3(0.5, 0.0, 0.1);
        string why = TaskFeasibility.Explain(c, _p);
        Assert.Contains("500 mm uzakta", why);
        Assert.Contains("arasına uzanır", why);
        c.CartesianTarget = new Point3(0.2, 0.05, 0.15);
        Assert.Equal("", TaskFeasibility.Explain(c, _p));
    }

    [Fact]
    public void LoadTooHeavyForTheMotorsIsRefusedWithTheMaximum()
    {
        ArmParameters weak = ArmParameters.Default();
        weak.TorqueLimitNm = 0.6;   // zayıf motorlar
        ClosedLoopSettings c = new ClosedLoopSettings();
        c.Task = TaskKind.PickPlace;
        c.BlockMassKg = 0.4;
        string why = TaskFeasibility.Explain(c, weak, 9.81, 0.0);
        Assert.Contains("Yük çok ağır", why);
        Assert.Contains("en çok", why);
        Assert.Equal("", TaskFeasibility.Explain(c, _p, 9.81, 0.0));   // gerçek motorlar 0,4 kg'ı tutar
    }
}
