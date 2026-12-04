using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation.Tests;

// Canlı girişler (sözleşme 4.1 ve 5): kuyruğa girer, bir sonraki kareden önce uygulanır, o anki kareyi değiştirmez.
public class LiveInputTests
{
    private static readonly RobotArmParameters Ct = new() { Controller = ControllerType.ComputedTorque, DurationS = 6.0 };

    // Run'ı n kare ilerletir.
    private static IEnumerator<Frame> Skip(RobotArmEngine engine, int frames)
    {
        IEnumerator<Frame> run = engine.Run().GetEnumerator();
        for (int k = 0; k <= frames; k++) Assert.True(run.MoveNext());
        return run;
    }

    [Fact]
    public void JointStepReferenceTakesEffectAtTheNextFrame()
    {
        var engine = new RobotArmEngine(Ct);
        using IEnumerator<Frame> run = Skip(engine, 50);
        double[] before = run.Current.QRefRad!;
        engine.SetReference(TaskKind.JointStep, new ReferenceSettings { TargetQRad = [0.1, 0.2, 0.3, 0.4] });
        Assert.Equal(before, run.Current.QRefRad);
        Assert.True(run.MoveNext());
        Assert.Equal(new double[] { 0.1, 0.2, 0.3, 0.4 }, run.Current.QRefRad);
        Assert.Equal("hedefte tutuyor", run.Current.TaskPhase);
    }

    [Fact]
    public void QuinticReferenceStartsFromTheReferenceOfThatMoment()
    {
        var engine = new RobotArmEngine(Ct);
        using IEnumerator<Frame> run = Skip(engine, 300); // t = 3 s: ilk hareket bitti, referans hedefte
        double[] held = run.Current.QRefRad!;
        engine.SetReference(TaskKind.JointQuintic, new ReferenceSettings { TargetQRad = [0.0, 0.0, 0.0, 0.0], MotionDurationS = 1.0 });
        Assert.True(run.MoveNext());
        double[] next = run.Current.QRefRad!;
        for (int i = 0; i < 4; i++) Assert.True(Math.Abs(next[i] - held[i]) < 1e-3); // sıçrama yok
        Assert.NotEqual(held, next);                                                // ama hareket başladı
        Assert.Equal("hedefe gidiyor", run.Current.TaskPhase);
        for (int k = 0; k < 110; k++) Assert.True(run.MoveNext());                  // 1,1 s sonra hedefte
        for (int i = 0; i < 4; i++) Assert.Equal(0.0, run.Current.QRefRad![i], 12);
    }

    [Fact]
    public void CartesianReferenceBringsTheToolToThePoint()
    {
        var engine = new RobotArmEngine(Ct);
        using IEnumerator<Frame> run = Skip(engine, 50);
        engine.SetReference(TaskKind.Cartesian, new ReferenceSettings { TargetPosM = [0.18, -0.06, 0.12], MotionDurationS = 1.0 });
        for (int k = 0; k < 200; k++) Assert.True(run.MoveNext());
        double[] tool = run.Current.ToolPosM;
        Assert.Equal(0.18, tool[0], 3);
        Assert.Equal(-0.06, tool[1], 3);
        Assert.Equal(0.12, tool[2], 3);
    }

    [Fact]
    public void ReferenceIsIgnoredInOpenLoopAndInPlanTasks()
    {
        var open = new RobotArmEngine(new RobotArmParameters { LoopMode = LoopMode.OpenLoop, DurationS = 0.1 });
        using IEnumerator<Frame> a = Skip(open, 1);
        open.SetReference(TaskKind.JointStep, new ReferenceSettings());
        Assert.True(a.MoveNext());
        Assert.Null(a.Current.QRefRad);

        // Plan görevinde (A→B) referans değişmez: aynı koşunun girişsiz ikiziyle aynı kalır.
        var pick = new RobotArmEngine(Ct with { TaskKind = TaskKind.PickPlace });
        var twin = new RobotArmEngine(Ct with { TaskKind = TaskKind.PickPlace });
        using IEnumerator<Frame> b = Skip(pick, 1);
        using IEnumerator<Frame> c = Skip(twin, 1);
        pick.SetReference(TaskKind.JointStep, new ReferenceSettings { TargetQRad = [0.1, 0.2, 0.3, 0.4] });
        Assert.True(b.MoveNext());
        Assert.True(c.MoveNext());
        Assert.Equal(c.Current.QRefRad, b.Current.QRefRad);
    }

    // Canlı hedeften sonra hedef nesnesi (tür 19) sonraki karede yeni yerdedir; sayfa eklem hedefinin yerini hesaplamaz.
    [Fact]
    public void CartesianTargetObjectMovesAtTheNextFrame()
    {
        var engine = new RobotArmEngine(Ct);
        using IEnumerator<Frame> run = Skip(engine, 50);
        double[] before = Target(run.Current).PosM;
        engine.SetReference(TaskKind.Cartesian, new ReferenceSettings { TargetPosM = [0.18, -0.06, 0.12], MotionDurationS = 1.0 });
        Assert.Equal(before, Target(run.Current).PosM); // o anki kare değişmez
        Assert.True(run.MoveNext());
        Assert.Equal(new double[] { 0.18, -0.06, 0.12 }, Target(run.Current).PosM);
        for (int k = 0; k < 150; k++) Assert.True(run.MoveNext());
        Assert.Equal(new double[] { 0.18, -0.06, 0.12 }, Target(run.Current).PosM);
    }

    [Fact]
    public void JointTargetObjectIsWhereTheArmArrives()
    {
        var engine = new RobotArmEngine(Ct);
        using IEnumerator<Frame> run = Skip(engine, 300); // t = 3 s: ilk hedefte
        double[] first = Target(run.Current).PosM;
        engine.SetReference(TaskKind.JointQuintic, new ReferenceSettings { TargetQRad = [-0.6, 0.3, -0.2, 0.9], MotionDurationS = 1.0 });
        Assert.True(run.MoveNext());
        double[] moved = Target(run.Current).PosM;
        Assert.True(Distance(first, moved) > 0.05, "hedef nesnesi yeni hedefe taşınmalı");
        for (int k = 0; k < 250; k++) Assert.True(run.MoveNext()); // 2,5 s sonra kol hedefte
        Assert.True(Distance(moved, run.Current.ToolPosM) < 1e-3, "kol hedef nesnesinin yerine varmalı");
        Assert.Equal(moved, Target(run.Current).PosM);
    }

    [Fact]
    public void UnreachableCartesianTargetLeavesTheTargetObject()
    {
        var engine = new RobotArmEngine(Ct);
        using IEnumerator<Frame> run = Skip(engine, 50);
        double[] before = Target(run.Current).PosM;
        engine.SetReference(TaskKind.Cartesian, new ReferenceSettings { TargetPosM = [0.9, 0.0, 0.1] }); // erişilemez
        Assert.True(run.MoveNext());
        Assert.Equal(before, Target(run.Current).PosM);
    }

    private static SceneObject Target(Frame f) => f.SceneObjects.Single(o => o.Id == "target" && o.Type == SceneObjectType.Target);

    private static double Distance(double[] a, double[] b) =>
        Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]) + (a[2] - b[2]) * (a[2] - b[2]));

    [Fact]
    public void PayloadTakesEffectAtTheNextFrameInOpenLoop()
    {
        var engine = new RobotArmEngine(new RobotArmParameters { LoopMode = LoopMode.OpenLoop, Environment = EnvironmentType.Orbit });
        using IEnumerator<Frame> run = Skip(engine, 3);
        engine.SetPayload(0.2);
        Assert.Equal(0.0, run.Current.PayloadKg);
        Assert.True(run.MoveNext());
        Assert.Equal(0.2, run.Current.PayloadKg);
    }

    [Fact]
    public void PayloadAddsToTheCarriedBlock()
    {
        var engine = new RobotArmEngine(Ct with { TaskKind = TaskKind.PickPlace, DurationS = 20.0 });
        IEnumerator<Frame> run = engine.Run().GetEnumerator();
        while (run.MoveNext() && !run.Current.SceneObjects.Single(o => o.Id == "block1").Carried) { }
        Assert.Equal(0.1, run.Current.PayloadKg, 12);
        engine.SetPayload(0.2);
        Assert.True(run.MoveNext());
        Assert.True(run.Current.SceneObjects.Single(o => o.Id == "block1").Carried);
        Assert.Equal(0.3, run.Current.PayloadKg, 12);
        run.Dispose();
    }

    [Fact]
    public void EstimatorFollowsTheNewPayloadButTheModelPayloadDoesNotChange()
    {
        var engine = new RobotArmEngine(new RobotArmParameters { DurationS = 6.0 }); // PS-STSMC, bulanık açık
        using IEnumerator<Frame> run = Skip(engine, 250);
        double before = run.Current.EstimatedPayloadKg!.Value;
        Assert.True(before < 0.05);
        engine.SetPayload(0.3);
        for (int k = 0; k < 200; k++) Assert.True(run.MoveNext());
        Assert.Equal(0.3, run.Current.PayloadKg);
        Assert.InRange(run.Current.EstimatedPayloadKg!.Value, 0.2, 0.4); // kestirim 2 s'de yeni yüke gelir
    }

    [Fact]
    public void InvalidPayloadIsIgnored()
    {
        var engine = new RobotArmEngine(Ct);
        using IEnumerator<Frame> run = Skip(engine, 3);
        engine.SetPayload(0.7);
        Assert.True(run.MoveNext());
        Assert.Equal(0.0, run.Current.PayloadKg);
    }

    [Fact]
    public void GainScaleIsOneWhenFuzzyIsOff()
    {
        var p = new RobotArmParameters { PayloadSignature = new PayloadSignatureSettings { FuzzyEnabled = false } };
        Assert.All(new RobotArmEngine(p).Run().Take(100), f => Assert.Equal(1.0, f.GainScale));
    }
}
