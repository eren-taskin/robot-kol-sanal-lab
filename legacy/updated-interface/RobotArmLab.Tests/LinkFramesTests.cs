using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;

namespace RobotArmLab.Tests;

public class LinkFramesTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    [Fact]
    public void FrameOriginsMatchForwardKinematicsForRandomPoses()
    {
        Random rng = new Random(7);
        for (int n = 0; n < 200; n++)
        {
            double[] q = Check.RandomQInLimits(rng, _p);
            Point3[] pts = ForwardKinematics.JointPositions(_p, q);
            Frame3[] frames = LinkFrames.Compute(_p, q);
            for (int k = 0; k < 5; k++)
            {
                Assert.Equal(pts[k].X, frames[k].Origin.X, 1e-12);
                Assert.Equal(pts[k].Y, frames[k].Origin.Y, 1e-12);
                Assert.Equal(pts[k].Z, frames[k].Origin.Z, 1e-12);
            }
        }
    }

    [Fact]
    public void RotationsAreOrthonormal()
    {
        Frame3[] frames = LinkFrames.Compute(_p, new double[] { 0.7, -0.4, 0.9, 0.3 });
        for (int k = 0; k < 5; k++)
        {
            double[] r = frames[k].Rotation;
            for (int a = 0; a < 3; a++)
                for (int b = 0; b < 3; b++)
                {
                    double dot = r[a] * r[b] + r[3 + a] * r[3 + b] + r[6 + a] * r[6 + b];   // sütun a · sütun b
                    Assert.Equal(a == b ? 1.0 : 0.0, dot, 1e-12);
                }
        }
    }

    [Fact]
    public void ToolFrameXAxisFollowsToolPitch()
    {
        double[] q = { 0.0, 0.3, 0.4, 0.5 };   // ψ = 1,2 rad: takım yatayın 1,2 rad altına bakar
        Frame3 tool = LinkFrames.Compute(_p, q)[4];
        Assert.Equal(Math.Cos(1.2), tool.Rotation[0], 12);
        Assert.Equal(-Math.Sin(1.2), tool.Rotation[6], 12);
    }
}
