using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class ConveyorTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    private ConveyorTask Leg(double speed) { return new ConveyorTask(_p, new double[4], speed, 0.0, 2.0, JamPackingTask.Cell(0)); }

    [Theory]
    [InlineData(0.02)]
    [InlineData(0.06)]
    [InlineData(0.10)]
    public void JarReachesTheCatchPointExactlyAtGraspTime(double speed)
    {
        ConveyorTask t = Leg(speed);
        Assert.Equal("", t.Validate());
        Assert.Equal(ConveyorTask.CatchYM, t.BlockY(t.GraspStartS), 12);
        Assert.Equal(speed * t.GraspStartS, t.StartY, 12);
    }

    [Fact]
    public void ToolRidesWithTheJarAndGripsItByTheLid()
    {
        ConveyorTask t = Leg(0.05);
        double from = t.GraspStartS - ConveyorTask.DescendS, to = t.GraspStartS + ConveyorTask.GraspS;
        for (double time = from; time <= to; time += 0.05)
        {
            Point3 tool = ForwardKinematics.ToolPosition(_p, t.At(time).Q);
            Assert.Equal(ConveyorTask.BeltX, tool.X, 9);
            Assert.Equal(t.BlockY(time), tool.Y, 9);
        }
        double z = ForwardKinematics.ToolPosition(_p, t.At(t.GraspStartS).Q).Z;
        Assert.Equal(ConveyorTask.GraspZM, z, 9);
        double fingertips = z - ConveyorTask.FingertipReachM;   // parmaklar yalnız kapağı ve boynu sarar
        Assert.Equal(JamPackingTask.JarHeightM - ConveyorTask.LidGripM, fingertips, 9);
    }

    [Fact]
    public void ToolMatchesTheBeltSpeedAfterCatchingUp()
    {
        ConveyorTask t = Leg(0.05);
        JointReference r = t.At(t.GraspStartS - ConveyorTask.DescendS);   // yetişmenin sonu
        Point3 v = ForwardKinematics.ToolVelocity(_p, r.Q, r.Qd);
        Assert.Equal(-0.05, v.Y, 4);
        Assert.Equal(0.0, v.X, 4);
        JointReference wait = t.At(2.2);   // beklerken kol durur
        Assert.Equal(0.0, ForwardKinematics.ToolVelocity(_p, wait.Q, wait.Qd).Y, 6);
    }

    [Fact]
    public void MissedJarKeepsRidingAndFallsOffTheEnd()
    {
        ConveyorTask t = Leg(0.05);
        ConveyorCatch c = new ConveyorCatch(t);
        System.Collections.Generic.List<SimulationSample> s = new System.Collections.Generic.List<SimulationSample>();
        s.Add(new SimulationSample { TimeS = t.GraspStartS, ToolX = ConveyorTask.BeltX, ToolY = 0.03, ToolZ = ConveyorTask.GraspZM });
        c.Update(s);
        Assert.True(c.Missed);
        Assert.False(c.CarryingAt(t.GraspStartS + 1.0));
        Assert.Equal("kaçırdı", c.PhaseAt(t.GraspStartS + 1.0));
        Assert.Equal("bantta (kaçtı)", c.BlockPlaceAt(t.GraspStartS + 1.0));
        Assert.Equal(t.BlockY(t.GraspStartS + 1.0), c.BlockPositionAt(t.GraspStartS + 1.0).Y, 12);
        Assert.Equal("banttan düştü", c.BlockPlaceAt(t.GraspStartS + 10.0));
    }

    [Fact]
    public void FingertipsStayAboveTheCrateWallsThroughoutTheTask()
    {
        JamPackingTask t = new JamPackingTask(_p, new double[4], 0.04, 2.0);
        Obstacle crate = TaskGeometry.CrateObstacle();
        double lowestOverCrate = double.PositiveInfinity;
        for (double time = 0.0; time <= t.TotalS; time += 0.02)
        {
            Point3 tip = LinkFrames.Compute(_p, t.At(time).Q)[4].Apply(ConveyorTask.FingertipReachM, 0.0, 0.0);
            bool over = tip.X > crate.Min.X - 0.03 && tip.X < crate.Max.X + 0.03 && tip.Y > crate.Min.Y - 0.03 && tip.Y < crate.Max.Y + 0.03;
            if (over)
                lowestOverCrate = System.Math.Min(lowestOverCrate, tip.Z);
        }
        Assert.True(lowestOverCrate >= JamPackingTask.CrateWallM + 0.01, "parmak uçları koliye giriyor: " + lowestOverCrate);
        Assert.True(lowestOverCrate < JamPackingTask.CrateWallM + 0.02);   // yerleştirirken duvarların hemen üstüne iner
    }
}
