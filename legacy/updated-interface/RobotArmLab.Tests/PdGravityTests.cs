using RobotArmLab.Core.Controllers;
using RobotArmLab.Core.Dynamics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Tests;

public class PdGravityTests
{
    // Kol q0 = [0; −0,4; 0,3; 0,6] pozunda başlar ve aynı pozu tutar (basamak hedefi = başlangıç).
    private static readonly double[] Pose = { 0.0, -0.4, 0.3, 0.6 };

    private static LabSession HoldSession(bool feedForward)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.InitialQRad = (double[])Pose.Clone();
        s.Closed.Controller = ControllerKind.PdGravity;
        s.Closed.Task = TaskKind.JointStep;
        s.Closed.TargetQRad = (double[])Pose.Clone();
        s.Closed.GravityFeedForward = feedForward;
        s.DurationS = 6.0;
        Assert.Empty(s.Reset());
        return s;
    }

    private static double ShoulderErrorRad(LabSession s)
    {
        var last = s.History[s.History.Count - 1];
        return last.QRef[1] - last.Q[1];
    }

    [Fact]
    public void ComputeAddsModelGravityOnlyWhenFeedForwardIsOn()
    {
        ArmParameters p = ArmParameters.Default();
        PdGravityController c = new PdGravityController(new ArmDynamics(p, 9.81), PdGravityGains.Default());
        double[] q = { 0.0, 0.5, 0.2, 0.1 };
        double[] g = new ArmDynamics(p, 9.81).GravityVector(q);
        double[] on = c.Compute(0.0, q, new double[4], q, new double[4], new double[4]);
        c.GravityFeedForward = false;
        double[] off = c.Compute(0.0, q, new double[4], q, new double[4], new double[4]);
        for (int i = 0; i < 4; i++)
        {
            Assert.Equal(g[i], on[i], 12);
            Assert.Equal(0.0, off[i], 12);
        }
    }

    [Fact]
    public void WithoutFeedForwardTheShoulderSagsByAboutGOverKp()
    {
        LabSession on = HoldSession(true), off = HoldSession(false);
        while (on.TimeS < 3.0) on.Advance(LabSession.MaxWallClockPerCallS);
        while (off.TimeS < 3.0) off.Advance(LabSession.MaxWallClockPerCallS);
        double g2 = new ArmDynamics(on.Parameters, 9.81).GravityVector(Pose)[1];
        Assert.True(Math.Abs(ShoulderErrorRad(on)) < 1e-3, "ileri besleme açıkken hata " + ShoulderErrorRad(on));
        Assert.True(Math.Abs(ShoulderErrorRad(off)) > 0.01, "ileri besleme kapalıyken hata " + ShoulderErrorRad(off));
        // Yalnız omuzun sarkması g2/Kp2 değil: diğer eklemler de sarkar ve omuzun yükü değişir; mertebe tutmalı.
        Assert.InRange(Math.Abs(ShoulderErrorRad(off)), 0.3 * Math.Abs(g2) / 6.0, 3.0 * Math.Abs(g2) / 6.0);
    }

    [Fact]
    public void ToggleTakesEffectDuringTheRunWithoutReset()
    {
        LabSession s = HoldSession(true);
        while (s.TimeS < 2.0) s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.True(s.UsesGravityToggle);
        double before = Math.Abs(ShoulderErrorRad(s));
        s.GravityFeedForward = false;
        while (s.TimeS < 4.0) s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.True(Math.Abs(ShoulderErrorRad(s)) > 10.0 * before + 0.01);
        s.GravityFeedForward = true;
        while (s.CanContinue) s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.True(Math.Abs(ShoulderErrorRad(s)) < 1e-3);
    }

    [Fact]
    public void ComparisonListsPdGravityAsFifthController()
    {
        Assert.Equal(6, ClosedLoopBuilder.DisplayNames().Length);   // PS-STSMC altıncı olarak eklendi (RAL-NMP); PD+G beşinci kalır
        Assert.Equal("PD + yerçekimi (PD+G)", ClosedLoopBuilder.DisplayNames()[(int)ControllerKind.PdGravity]);
    }
}
