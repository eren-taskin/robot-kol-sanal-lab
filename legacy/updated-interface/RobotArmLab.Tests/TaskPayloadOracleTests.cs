using System;
using RobotArmLab.Core.Session;

namespace RobotArmLab.Tests;

/// <summary>
/// "Görevden yük bilgisi (yalnız test)": varsayılan kapalıdır; açıkken yalnız modeline yük yazılan kontrolcüleri (CT,
/// STSMC, FF-STSMC, PD+G) etkiler. PS-STSMC yükü kendisi kestirir; ayar onun koşusunu hiç değiştirmez.
/// </summary>
public class TaskPayloadOracleTests
{
    private static double[] RunPickPlace(ControllerKind controller, bool oracle)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.PickPlace;
        s.Closed.Controller = controller;
        s.Closed.TaskPayloadOracle = oracle;
        s.DurationS = 6.0;   // blok t = 3,0 s'de kavranır, 5,5 s'de taşınıyor
        Assert.Empty(s.Reset());
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        return s.CurrentQRad();
    }

    [Fact]
    public void OracleIsOffByDefault()
    {
        Assert.False(new ClosedLoopSettings().TaskPayloadOracle);
    }

    [Fact]
    public void OracleDoesNotTouchThePayloadEstimatingController()
    {
        double[] off = RunPickPlace(ControllerKind.PayloadSignature, false), on = RunPickPlace(ControllerKind.PayloadSignature, true);
        for (int i = 0; i < 4; i++)
            Assert.Equal(off[i], on[i], 15);
    }

    [Fact]
    public void OracleChangesTheComputedTorqueModelWhileCarrying()
    {
        double[] off = RunPickPlace(ControllerKind.ComputedTorque, false), on = RunPickPlace(ControllerKind.ComputedTorque, true);
        double diff = 0.0;
        for (int i = 0; i < 4; i++)
            diff = Math.Max(diff, Math.Abs(off[i] - on[i]));
        Assert.True(diff > 1e-6, "yük bilgisi CT koşusunu değiştirmedi");
    }
}
