using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Tests;

public class PushTests
{
    private readonly ArmParameters _p = ArmParameters.Default();

    [Fact]
    public void PushTorquesDoTheSameVirtualWorkAsTheForce()
    {
        Random rng = new Random(3);
        for (int n = 0; n < 50; n++)
        {
            double[] q = Check.RandomQInLimits(rng, _p);
            double[] dq = Check.Uniform(rng, 1e-4);
            Point3 f = new Point3(rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5);
            double[] tau = Disturbance.TorquesFor(_p, q, f);
            double[] q1 = new double[4], q2 = new double[4];
            for (int i = 0; i < 4; i++)
            {
                q1[i] = q[i] - dq[i] / 2;   // merkezî fark: ikinci mertebe terimler birbirini götürür
                q2[i] = q[i] + dq[i] / 2;
            }
            Point3 a = ForwardKinematics.ToolPosition(_p, q1), b = ForwardKinematics.ToolPosition(_p, q2);
            double work = f.X * (b.X - a.X) + f.Y * (b.Y - a.Y) + f.Z * (b.Z - a.Z), virt = 0.0;
            for (int i = 0; i < 4; i++)
                virt += tau[i] * dq[i];
            Assert.Equal(work, virt, 11);   // F·δp = τ·δq
        }
    }

    [Fact]
    public void SidePushTurnsTheBase()
    {
        double[] tau = Disturbance.TorquesFor(_p, new double[4], new Point3(0.0, 2.0, 0.0));
        Assert.Equal(2.0 * ForwardKinematics.ToolPosition(_p, new double[4]).X, tau[0], 9);
        Assert.Equal(0.0, tau[1], 9);
    }

    private static LabSession Holding(ControllerKind kind)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Controller = kind;
        s.Closed.PushEnabled = true;
        s.Closed.PushTimeS = 4.0;   // beşinci derece hareket 2 s'de biter, kol 4 s'de hedefte durur
        s.DurationS = 7.0;
        Assert.Empty(s.Reset());
        return s;
    }

    private static double MaxErrorRad(LabSession s, double from, double to)
    {
        double m = 0.0;
        foreach (SimulationSample x in s.History)
        {
            for (int i = 0; x.TimeS >= from && x.TimeS <= to && i < 4; i++)
                m = Math.Max(m, Math.Abs(x.QRef[i] - x.Q[i]));
        }
        return m;
    }

    [Fact]
    public void ScheduledPushKnocksTheArmAndComputedTorqueRecovers()
    {
        LabSession s = Holding(ControllerKind.ComputedTorque);
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.True(MaxErrorRad(s, 3.0, 3.99) < 1e-5);              // itmeden önce hata yok
        Assert.InRange(MaxErrorRad(s, 4.0, 4.5), 0.05, 0.2);        // itme kolu birkaç derece saptırır
        Assert.True(MaxErrorRad(s, 6.5, 7.0) < 1e-4);               // sonra kol yerine döner
        Assert.Equal(1, s.Disturbance.Count);
    }

    [Fact]
    public void LivePushNeedsNoResetAndShowsInStatus()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.DurationS = 5.0;
        Assert.Empty(s.Reset());
        while (s.TimeS < 3.0)
            s.Advance(LabSession.MaxWallClockPerCallS);
        s.Push();
        s.Advance(0.02);
        LiveReadout r = s.Readout();
        Assert.NotNull(r.PushForce);
        Assert.EndsWith("kola dürtüldü", r.StatusText);
        while (s.TimeS < 3.5)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.Null(s.Readout().PushForce);   // ok itmeden 0,35 s sonra kaybolur
        Assert.True(MaxErrorRad(s, 3.0, 3.5) > 0.01);
    }
}
