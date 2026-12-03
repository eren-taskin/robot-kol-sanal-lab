using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Tests;

public class HoopNetTests
{
    [Fact]
    public void NetHangsStillAsADiamondMeshUntilTouched()
    {
        HoopNet net = new HoopNet(new Hoop(0.4, 0.25));
        Assert.Equal((HoopNet.Rings - 1) * HoopNet.Strands * 4, net.Segments().Count);
        Assert.Equal(0.0, net.Motion());
        Point3 top = net.Node(0, 0), bottom = net.Node(HoopNet.Rings - 1, 0);
        Assert.Equal(0.25, top.Z, 12);
        Assert.Equal(0.25 - HoopNet.DepthM, bottom.Z, 12);
        Assert.True(HoopNet.BottomRadiusM < BasketBall.RadiusM);   // alt ağız toptan dar: top fileye sürtünür
    }

    [Fact]
    public void BallSwishesThroughTheNetSlowerThanFreeFallAndTheNetSettles()
    {
        Hoop hoop = new Hoop(0.4, 0.25);
        BasketBall ball = new BasketBall(hoop, 9.81);
        ball.Launch(new Point3(0.41, 0.0, 0.40), 0.0, 0.0, 0.0, 0.0);   // 1 cm kenardan: file topu sıyırır
        double t = 0.0;
        while (ball.Position.Z > 0.25 - HoopNet.DepthM - 0.03)
        {
            t += 0.001;
            ball.AdvanceTo(t);
        }
        Assert.True(ball.Scored);
        Assert.True(ball.Net.EverTouched);
        double freeFall = System.Math.Sqrt(2 * 9.81 * (0.40 - ball.Position.Z));
        Assert.True(-ball.Vz < 0.9 * freeFall, "file topu yavaşlatmalı");
        Assert.True(ball.Net.Motion() > 0.002, "file oynamalı");
        ball.AdvanceTo(t + 4.0);
        Assert.True(ball.Net.Motion() < 0.0005, "file durulmalı");
        Assert.StartsWith("Basket!", ball.Describe());
    }

    [Fact]
    public void BallFallingOnTheArmBouncesOff()
    {
        ArmParameters p = ArmParameters.Default();
        Point3[] arm = ForwardKinematics.JointPositions(p, new double[4]);   // kol düz, yatay
        BasketBall ball = new BasketBall(new Hoop(0.6, 0.25), 9.81);
        ball.Launch(new Point3(0.2, 0.0, 0.40), 0.0, 0.0, 0.0, 0.0);
        double lowest = 1.0;
        for (int k = 1; k <= 60; k++)
        {
            ball.AdvanceTo(0.01 * k);
            ball.CollideArm(arm, arm, 0.01);
            lowest = System.Math.Min(lowest, ball.Position.Z);
        }
        Assert.True(ball.ArmHit);
        Assert.True(lowest > arm[3].Z, "top kolun içinden geçmemeli");
        Assert.Contains("kola çarptı", ball.Describe());
    }

    [Fact]
    public void AirDragSlowsTheBallALittle()
    {
        BasketBall ball = new BasketBall(new Hoop(5.0, 0.25), 9.81);
        ball.Launch(new Point3(0.0, 0.0, 1.0), 3.0, 0.0, 0.0, 0.0);
        ball.AdvanceTo(0.2);
        Assert.InRange(ball.Vx, 2.85, 2.995);
    }

    [Fact]
    public void BallRollingUnderTheBoardBouncesOffThePole()
    {
        Hoop hoop = new Hoop(0.4, 0.25);
        BasketBall ball = new BasketBall(hoop, 9.81);
        ball.Launch(new Point3(0.4, 0.0, 0.05), 1.0, 0.0, 0.0, 0.0);   // çemberin altından direğe doğru
        ball.AdvanceTo(0.3);   // top durmadan önce
        Assert.True(ball.Vx < 0.0, "top direkten geri sekmeli");
        Assert.True(ball.Position.X < hoop.PoleX - Hoop.PoleRadiusM);
    }
}
