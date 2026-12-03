using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class BasketballTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    [Fact]
    public void ToolVelocityOfBaseRotationIsTangential()
    {
        Point3 v = ForwardKinematics.ToolVelocity(_p, new double[4], new double[] { 2.0, 0.0, 0.0, 0.0 });
        double r = ForwardKinematics.ToolPosition(_p, new double[4]).X;   // q = 0: kol düz, r = 0,274 m
        Assert.Equal(0.0, v.X, 9);
        Assert.Equal(2.0 * r, v.Y, 9);
        Assert.Equal(0.0, v.Z, 9);
    }

    [Theory]
    [InlineData(0.35, 0.20)]
    [InlineData(0.40, 0.25)]
    [InlineData(0.45, 0.25)]
    public void NominalThrowPassesThroughHoopCenter(double distance, double height)
    {
        Hoop hoop = new Hoop(distance, height);
        double T = BasketballTask.SolveThrowDuration(_p, hoop, 9.81);
        Assert.False(double.IsNaN(T));
        double vx, vz;
        Point3 p0 = BasketballTask.ReleaseState(_p, T, out vx, out vz);
        Assert.Equal(distance, BasketballTask.CrossingX(p0, vx, vz, height, 9.81, BasketBall.DefaultMassKg), 4);
        Assert.InRange(Math.Atan2(vz, vx) * 180.0 / Math.PI, 30.0, 65.0);   // kafa üstünden, yukarı doğru atış
    }

    [Fact]
    public void UnreachableHoopIsReported()
    {
        BasketballTask t = new BasketballTask(_p, new double[4], new Hoop(0.8, 0.25), 9.81, 2.0);   // 4,8 rad/s yetmez
        Assert.Contains("erişilemiyor", t.Validate());
        Assert.True(BasketballTask.MinThrowDuration() * BasketballTask.MaxJointSpeedRadPerS >= 1.875 * 1.45 - 1e-9);
    }

    [Fact]
    public void BallDroppedThroughTheMiddleScoresAndSettles()
    {
        BasketBall ball = new BasketBall(new Hoop(0.5, 0.25), 9.81);
        ball.Launch(new Point3(0.5, 0.0, 0.4), 0.0, 0.0, 0.0, 0.0);
        ball.AdvanceTo(5.0);
        Assert.True(ball.Scored);
        Assert.Equal(0, ball.RimHits);
        Assert.True(ball.Settled);
        Assert.Equal(BasketBall.RadiusM, ball.Position.Z, 9);
        Assert.Equal("Basket!", ball.Describe());
    }

    [Fact]
    public void BallDroppedOnTheRimBouncesOffAndMisses()
    {
        BasketBall ball = new BasketBall(new Hoop(0.5, 0.25), 9.81);
        ball.Launch(new Point3(0.5 - Hoop.RimRadiusM - 0.01, 0.0, 0.4), 0.0, 0.0, 0.0, 0.0);   // telin biraz dışı
        ball.AdvanceTo(5.0);
        Assert.True(ball.RimHits > 0);
        Assert.False(ball.Scored);
        Assert.StartsWith("Kaçtı", ball.Describe());
    }

    [Fact]
    public void BallThrownAtTheBoardBouncesBack()
    {
        Hoop hoop = new Hoop(0.5, 0.25);
        BasketBall ball = new BasketBall(hoop, 9.81);
        ball.Launch(new Point3(0.4, 0.0, 0.32), 2.0, 0.0, 0.0, 0.0);   // panoya doğru yatay
        ball.AdvanceTo(0.2);
        Assert.True(ball.BoardHit);
        Assert.True(ball.Vx < 0.0);
    }

    [Fact]
    public void ClosedLoopThrowWithComputedTorqueScores()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Basketball;
        s.DurationS = ClosedLoopBuilder.PlanDurationS(s.Closed);
        Assert.Empty(s.Reset());
        Assert.False(s.Ball.Released);
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.True(s.Ball.Released);
        Assert.True(s.Ball.Scored, s.Ball.Describe() + ", hız " + s.Ball.LaunchSpeedMps);
        Assert.StartsWith("Basket!", s.Readout().Phase);
        Assert.StartsWith("top Basket!", s.Readout().BlockText);
    }

    [Fact]
    public void PidLagsBehindTheSwingAndMisses()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Basketball;
        s.Closed.Controller = ControllerKind.Pid;
        s.DurationS = 7.0;
        Assert.Empty(s.Reset());
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.True(s.Ball.Released);
        Assert.False(s.Ball.Scored);   // PID savurmada geride kalır: top yavaş çıkar, kısa düşer
        Assert.True(s.Ball.LaunchSpeedMps < 2.4);
    }

    [Fact]
    public void SessionFinishesWhenDurationIsNotAMultipleOfTheSamplePeriod()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.DurationS = 0.1003;   // Ts = 2 ms'nin tam katı değil
        Assert.Empty(s.Reset());
        for (int k = 0; k < 10 && s.CanContinue; k++)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.True(s.IsFinished);
    }

    [Fact]
    public void TaskGeometryGivesTheHoopOnlyForBasketball()
    {
        ClosedLoopSettings c = new ClosedLoopSettings();
        Assert.Null(TaskGeometry.Hoop(c));
        c.Task = TaskKind.Basketball;
        Assert.Equal(c.HoopDistanceM, TaskGeometry.Hoop(c).Center.X, 12);
        Assert.Equal(c.HoopHeightM, TaskGeometry.Hoop(c).Center.Z, 12);
    }
}
