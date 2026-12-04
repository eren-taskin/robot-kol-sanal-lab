using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation.Tests;

// Motorun kalıcı davranışı: kare zamanları, kuyruk, iptal. Sahte motorun sayıları denetlenmez; bu testler gerçek
// çekirdek bağlanınca da geçmelidir.
public class EngineTests
{
    private static readonly RobotArmParameters Closed = new() { Controller = ControllerType.ComputedTorque, DurationS = 1.0 };

    [Fact]
    public void FramesCoverTheRunAtTheOutputInterval()
    {
        var frames = new RobotArmEngine(Closed).Run().ToList();
        Assert.Equal(101, frames.Count);
        for (int i = 0; i < frames.Count; i++) Assert.Equal(i * 0.01, frames[i].TS, 9);
    }

    [Fact]
    public void FrameShapesFollowTheContract()
    {
        Frame f = new RobotArmEngine(Closed).Run().First();
        Assert.All([f.QRad, f.QDotRad, f.QRefRad!, f.ErrorRad!, f.TauNm], a => Assert.Equal(4, a.Length));
        Assert.Equal(3, f.ToolPosM.Length);
        Assert.Equal(5, f.JointPosM.Length);
        Assert.All(f.JointPosM, p => Assert.Equal(3, p.Length));
        Assert.Null(f.EstimatedPayloadKg);
        Assert.Null(f.GainScale);
        Assert.Equal(SceneObjectType.Target, Assert.Single(f.SceneObjects).Type); // referans harekette yalnız hedef
        Assert.Null(f.Collision);
        Assert.False(f.PenDown);
        Assert.NotEqual("", f.TaskPhase);
    }

    [Fact]
    public void PickPlaceCarriesTheBlock()
    {
        var frames = new RobotArmEngine(Closed with { TaskKind = TaskKind.PickPlace, DurationS = 10.0 }).Run().ToList();
        Assert.All(frames, f => Assert.Single(f.SceneObjects, o => o.Type == SceneObjectType.Block));
        Assert.All(frames, f => Assert.Equal(f.SceneObjects.Length, f.SceneObjects.DistinctBy(o => o.Id).Count()));
        Assert.All(frames, f => Assert.InRange(f.GripperOpening, 0.0, 1.0));
        Frame Block(bool carried) => frames.First(f => f.SceneObjects.Any(o => o.Carried) == carried);
        Assert.Equal(0.0, Block(false).PayloadKg, 9);
        Assert.Equal(0.1, Block(true).PayloadKg, 9); // blok yüke eklenir
        double[] start = frames[0].SceneObjects.Single(o => o.Type == SceneObjectType.Block).PosM;
        double[] end = frames.Last(f => !f.SceneObjects.Any(o => o.Carried)).SceneObjects.Single(o => o.Type == SceneObjectType.Block).PosM;
        Assert.True(start[1] > 0.0 && end[1] < 0.0); // A (+40°) → B (−40°)
    }

    [Fact]
    public void OpenLoopHasNoReference()
    {
        Frame f = new RobotArmEngine(new RobotArmParameters { LoopMode = LoopMode.OpenLoop }).Run().First();
        Assert.Null(f.QRefRad);
        Assert.Null(f.ErrorRad);
        Assert.Null(f.MaxErrorRad);
    }

    [Fact]
    public void OnlyPayloadSignatureEstimates()
    {
        Frame f = new RobotArmEngine(Closed with { Controller = ControllerType.PayloadSignature }).Run().First();
        Assert.NotNull(f.EstimatedPayloadKg);
        Assert.NotNull(f.GainScale);
    }

    [Fact]
    public void LiveInputIsAppliedBeforeTheNextFrame()
    {
        var engine = new RobotArmEngine(Closed);
        using var frames = engine.Run().GetEnumerator();
        frames.MoveNext();
        Assert.Equal(0.0, frames.Current.PayloadKg);
        engine.SetPayload(0.3);
        Assert.Equal(0.0, frames.Current.PayloadKg);
        frames.MoveNext();
        Assert.Equal(0.3, frames.Current.PayloadKg);
    }

    [Fact]
    public void CancelEndsTheRun()
    {
        using var cancel = new CancellationTokenSource();
        int count = 0;
        foreach (Frame _ in new RobotArmEngine(Closed).Run(cancel.Token))
            if (++count == 5) cancel.Cancel();
        Assert.Equal(5, count);
    }

    [Fact]
    public void InvalidParametersAreRefused() =>
        Assert.Throws<ArgumentException>(() => new RobotArmEngine(Closed with { StepS = 0 }));
}
