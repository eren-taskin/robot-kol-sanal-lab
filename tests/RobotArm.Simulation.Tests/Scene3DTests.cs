using RobotArm.Simulation.Contract;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Tests;

// Sayfanın 3B çizimi için gönderilenler (sözleşme 2.4 linkFrames, sceneObjects[].rotation/dimsM, 2.6 RunInfo) ve canlı
// koşunun süresi, zil. Sayfa kinematik hesaplamaz (WEB.S.5): WinForms ArmView3D'nin çekirdekten aldığı her şey karede ya da
// RunInfo'da gelmelidir.
public class Scene3DTests
{
    private const double Tolerance = 1e-9;

    public static TheoryData<string> Runs() => new() { "varsayilan", "acik-cevrim", "ab-tasima", "kapi", "cizim" };

    private static RobotArmParameters Parameters(string name) => name switch
    {
        "varsayilan" => new RobotArmParameters { DurationS = 3.0 },
        "acik-cevrim" => new RobotArmParameters
        {
            LoopMode = LoopMode.OpenLoop, DurationS = 1.0,
            Inputs = [new JointSignal { AmplitudeNmOrV = 0.2 }, new JointSignal(), new JointSignal(), new JointSignal()],
        },
        "ab-tasima" => new RobotArmParameters { TaskKind = TaskKind.PickPlace, DurationS = 18.0, OutputIntervalS = 0.02 },
        "kapi" => new RobotArmParameters { TaskKind = TaskKind.Door, DurationS = 17.0, OutputIntervalS = 0.02 },
        "cizim" => new RobotArmParameters { TaskKind = TaskKind.Drawing, DurationS = 15.0, OutputIntervalS = 0.02 },
        _ => throw new ArgumentException(name),
    };

    private static readonly Dictionary<string, (RunInfo Info, List<Frame> Frames)> Cache = new();

    private static (RunInfo Info, List<Frame> Frames) Run(string name)
    {
        lock (Cache)
        {
            if (Cache.TryGetValue(name, out var cached)) return cached;
            var engine = new RobotArmEngine(Parameters(name));
            var run = (engine.Info, engine.Run().ToList());
            Cache[name] = run;
            return run;
        }
    }

    // ---- uzuv çerçeveleri ----

    [Theory]
    [MemberData(nameof(Runs))]
    public void LastLinkFrameIsTheToolPointAndOriginsAreTheJoints(string name)
    {
        foreach (Frame f in Run(name).Frames)
        {
            Assert.Equal(5, f.LinkFrames.Length);
            for (int k = 0; k < 5; k++)
                for (int i = 0; i < 3; i++)
                    Assert.True(Math.Abs(f.LinkFrames[k].OriginM[i] - f.JointPosM[k][i]) <= Tolerance, $"t = {f.TS}, çerçeve {k}");
            for (int i = 0; i < 3; i++)
                Assert.True(Math.Abs(f.LinkFrames[4].OriginM[i] - f.ToolPosM[i]) <= Tolerance,
                    $"t = {f.TS}: linkFrames[4].originM[{i}] = {f.LinkFrames[4].OriginM[i]}, toolPosM = {f.ToolPosM[i]}");
        }
    }

    [Theory]
    [MemberData(nameof(Runs))]
    public void EveryRotationIsOrthonormal(string name)
    {
        (RunInfo info, List<Frame> frames) = Run(name);
        foreach (Frame f in frames)
        {
            // Uzuv çerçeveleri 12 ondalığa yuvarlanarak gelir (sözleşme 2.4): RᵀR = I, 1e-11 içinde.
            foreach (LinkFrame link in f.LinkFrames) AssertRotation(link.Rotation, $"t = {f.TS}, uzuv", 1e-11);
            foreach (SceneObject o in f.SceneObjects)
                if (o.Rotation is not null) AssertRotation(o.Rotation, $"t = {f.TS}, {o.Id}", 1e-12);
        }
        foreach (SceneObject o in info.StaticObjects)
            if (o.Rotation is not null) AssertRotation(o.Rotation, o.Id, 1e-12);
    }

    [Fact]
    public void LinkFramesTurnWithTheBaseAndTheShoulder()
    {
        // q1 tabanı z çevresinde, q2 omzu y çevresinde döndürür (pozitif açı kolu öne ve aşağı yatırır; LinkFrames).
        var p = new RobotArmParameters { DurationS = 0.01, Q0Rad = [0.5, 0.3, 0.0, 0.0] };
        LinkFrame shoulder = new RobotArmEngine(p).Run().First().LinkFrames[1];
        double[] x = [shoulder.Rotation[0][0], shoulder.Rotation[1][0], shoulder.Rotation[2][0]];
        Assert.Equal(Math.Cos(0.5) * Math.Cos(0.3), x[0], 11);
        Assert.Equal(Math.Sin(0.5) * Math.Cos(0.3), x[1], 11);
        Assert.Equal(-Math.Sin(0.3), x[2], 11);
    }

    [Fact]
    public void GripperOpeningOpensAndClosesInPickPlace()
    {
        List<Frame> frames = Run("ab-tasima").Frames;
        Assert.All(frames, f => Assert.InRange(f.GripperOpening, 0.0, 1.0));
        Assert.Contains(frames, f => f.GripperOpening == 1.0);
        Assert.Contains(frames, f => f.GripperOpening < 0.2); // blok kavranmış
    }

    // ---- sahne nesneleri ----

    [Fact]
    public void CarriedBlockMovesWithTheGripper()
    {
        List<Frame> carried = Run("ab-tasima").Frames
            .Where(f => f.SceneObjects.Single(o => o.Id == "block1").Carried).ToList();
        Assert.True(carried.Count > 50, $"{carried.Count} karede taşındı");

        double half = PickPlacePlan.BlockSizeM / 2.0;
        foreach (Frame f in carried)
        {
            LinkFrame tool = f.LinkFrames[4];
            SceneObject block = f.SceneObjects.Single(o => o.Id == "block1");
            // Bloğun merkezi tutucunun (takım çerçevesinin) yerel ekseninde hep aynı yerdedir: takım ekseni boyunca.
            double[] local = Local(tool, block.PosM);
            Assert.True(Math.Abs(local[0] - (PickPlacePlan.LowZM - half)) <= Tolerance, $"t = {f.TS}: x = {local[0]}");
            Assert.True(Math.Abs(local[1]) <= Tolerance && Math.Abs(local[2]) <= Tolerance, $"t = {f.TS}: y, z = {local[1]}, {local[2]}");
            // Blok tutucuyla döner: R_blok = R_takım · Ry(−π/2) (dik tutucuda blok dik durur).
            double[][] expected = Multiply(tool.Rotation, [[0.0, 0.0, -1.0], [0.0, 1.0, 0.0], [1.0, 0.0, 0.0]]);
            Assert.NotNull(block.Rotation);
            for (int r = 0; r < 3; r++)
                for (int c = 0; c < 3; c++)
                    Assert.True(Math.Abs(block.Rotation[r][c] - expected[r][c]) <= Tolerance, $"t = {f.TS}: R[{r}][{c}]");
        }
        // Görev bloğu A→B→A taşır: taşınırken blok kavrandığı yerden en az 10 cm uzaklaşır (B'ye gider).
        double[] first = carried[0].SceneObjects.Single(o => o.Id == "block1").PosM;
        double farthest = carried.Max(f => Distance(first, f.SceneObjects.Single(o => o.Id == "block1").PosM));
        Assert.True(farthest > 0.1, $"blok tutucuyla birlikte A'dan B'ye gitmeli (en çok {farthest} m)");
    }

    [Fact]
    public void DoorTurnsAboutItsHingeAndCustomersFaceTheirHeading()
    {
        foreach (Frame f in Run("kapi").Frames)
        {
            SceneObject door = f.SceneObjects.Single(o => o.Id == "door");
            Assert.NotNull(door.DimsM);
            Assert.Equal(0.08, door.DimsM["handleXM"], 12);
            double[][] r = door.Rotation ?? [[1.0, 0.0, 0.0], [0.0, 1.0, 0.0], [0.0, 0.0, 1.0]];
            // Kanadın yerel köşesi (−w/2, −t/2, −h/2) menteşenin dibidir: kapı ne kadar açılırsa açılsın yerinde kalır.
            double[] hinge = Apply(door.PosM, r, [-door.SizeM[0] / 2.0, -door.SizeM[1] / 2.0, -door.SizeM[2] / 2.0]);
            Assert.True(Distance(hinge, [Simulation.SwingDoor.HingeX, Simulation.SwingDoor.HingeY, 0.0]) <= Tolerance, $"t = {f.TS}");
            foreach (SceneObject c in f.SceneObjects.Where(o => o.Type == SceneObjectType.Customer))
            {
                double[][] cr = c.Rotation ?? [[1.0, 0.0, 0.0], [0.0, 1.0, 0.0], [0.0, 0.0, 1.0]];
                Assert.Equal(Math.Cos(c.YawRad), cr[0][0], 12);
                Assert.Equal(Math.Sin(c.YawRad), cr[1][0], 12);
            }
        }
    }

    [Fact]
    public void BoxCrateAndBeltCarryTheirExtraSizes()
    {
        var box = new RobotArmEngine(new RobotArmParameters { TaskKind = TaskKind.BoxDrop, DurationS = 0.02 }).Run().First();
        Assert.Equal(Simulation.DropBox.WallM, box.SceneObjects.Single(o => o.Id == "box").DimsM!["wallM"]);
        var jam = new RobotArmEngine(new RobotArmParameters { TaskKind = TaskKind.JamPacking, DurationS = 0.02 }).Run().First();
        SceneObject crate = jam.SceneObjects.Single(o => o.Id == "crate");
        Assert.Equal(JamPackingTask.CrateBoardM, crate.DimsM!["boardM"]);
        Assert.Equal(Math.Cos(JamPackingTask.CrateAngleRad), crate.Rotation![0][0], 12);
        Assert.Equal(5, jam.SceneObjects.Single(o => o.Id == "belt").DimsM!.Count);
    }

    // ---- koşunun başında bir kez gidenler ----

    [Fact]
    public void StaticObjectsComeOnceAndNeverInTheFrames()
    {
        SceneObjectType[] onlyStatic = [SceneObjectType.Table, SceneObjectType.Paper, SceneObjectType.Decor];
        foreach (string name in new[] { "varsayilan", "acik-cevrim", "ab-tasima", "kapi", "cizim" })
        {
            (RunInfo info, List<Frame> frames) = Run(name);
            Assert.Contains(info.StaticObjects, o => o.Id == "table" && o.Type == SceneObjectType.Table);
            Assert.All(info.StaticObjects, o => Assert.Contains(o.Type, onlyStatic));
            Assert.All(frames, f => Assert.DoesNotContain(f.SceneObjects, o => onlyStatic.Contains(o.Type)));
            var ids = info.StaticObjects.Select(o => o.Id).ToHashSet();
            Assert.Equal(info.StaticObjects.Length, ids.Count);
            Assert.All(frames, f => Assert.DoesNotContain(f.SceneObjects, o => ids.Contains(o.Id)));
        }
        Assert.Contains(Run("cizim").Info.StaticObjects, o => o.Id == "paper");
        Assert.False(Run("cizim").Info.TrailShown); // çizimde uç izi yok, yalnız mürekkep
        Assert.True(Run("ab-tasima").Info.TrailShown);
        Assert.Contains(Run("kapi").Info.StaticObjects, o => o.Id == "doorHinge");
        Assert.Single(Run("acik-cevrim").Info.StaticObjects); // açık çevrimde yalnız masa
    }

    [Fact]
    public void TargetIsWhereTheArmArrives()
    {
        (RunInfo info, List<Frame> frames) = Run("varsayilan"); // 2 s'lik beşinci derece, 3 s
        Assert.DoesNotContain(info.StaticObjects, o => o.Type == SceneObjectType.Target); // hedef karelerde gelir
        Assert.All(frames, f => Assert.Single(f.SceneObjects, o => o.Id == "target" && o.Type == SceneObjectType.Target));
        SceneObject target = frames[^1].SceneObjects.Single(o => o.Id == "target");
        Assert.True(Distance(target.PosM, frames[^1].ToolPosM) < 1e-3, "kol hedefe varmalı");
        Assert.Equal(3.0, info.RunDurationS);
        Assert.Null(info.PlanDurationS);
        Assert.Equal(0.0595, info.ArmGeometry.D1M, 12);
    }

    // ---- koşunun süresi ----

    [Fact]
    public void JamLiveRunLastsOneRoundPlusOneSecond()
    {
        var p = new RobotArmParameters { TaskKind = TaskKind.JamPacking }; // durationS 5: bir tura yetmez
        double plan = p.PlanDurationS()!.Value;
        Assert.InRange(plan, 43.7, 43.9); // sözleşme 2.2: 43,8 s
        Assert.Equal(Math.Ceiling(plan) + 1.0, p.LiveRunDurationS()); // WinForms: ⌈tur⌉ + 1 s = 45 s
        Assert.True(p.LiveRunDurationS() >= plan + 1.0);
        Assert.Equal(60.0, (p with { DurationS = 60.0 }).LiveRunDurationS()); // uzun süre kısaltılmaz

        RobotArmParameters live = p.ForLiveRun() with { OutputIntervalS = 0.02 };
        var engine = new RobotArmEngine(live);
        Assert.Equal(45.0, engine.Info.RunDurationS);
        Assert.Equal(plan, engine.Info.PlanDurationS);
        List<Frame> frames = engine.Run().ToList();
        Assert.Equal(45.0, frames[^1].TS, 9);
        Assert.Null(engine.StopReason);
        Assert.Equal("kolide 4/4 kavanoz", frames[^1].SceneText);
    }

    [Fact]
    public void OtherRunsKeepTheirDuration()
    {
        Assert.Equal(5.0, new RobotArmParameters().LiveRunDurationS());
        Assert.Null(new RobotArmParameters().PlanDurationS());
        Assert.Null(new RobotArmParameters { TaskKind = TaskKind.Circle }.PlanDurationS()); // çember süresiz döner
        Assert.Equal(5.0, new RobotArmParameters { TaskKind = TaskKind.Circle }.LiveRunDurationS());
        Assert.Equal(28.0, new RobotArmParameters { TaskKind = TaskKind.Stack }.LiveRunDurationS()); // tur 26,7 s
        Assert.Equal(17.0, new RobotArmParameters { TaskKind = TaskKind.Door }.LiveRunDurationS()); // tur 15,75 s
        var manual = new RobotArmParameters { TaskKind = TaskKind.Door, TaskSettings = new TaskSettings { Door = new DoorSettings { AutoPressS = -1.0 } } };
        Assert.Equal(RobotArmParameters.ManualDoorRunS, manual.LiveRunDurationS()); // zile elle: WinForms'taki gibi 60 s
        var open = new RobotArmParameters { LoopMode = LoopMode.OpenLoop, TaskKind = TaskKind.JamPacking };
        Assert.Equal(5.0, open.LiveRunDurationS()); // açık çevrimde görev yok
    }

    [Fact]
    public void ExtendedRunMustStayWithinTheFrameLimit()
    {
        // Reçelin turu 45 s; 0,0005 s kare aralığıyla 90 000 kare olurdu (en çok 60 000).
        var p = new RobotArmParameters { TaskKind = TaskKind.JamPacking, SampleTimeS = 0.0005, OutputIntervalS = 0.0005 };
        Assert.Empty(p.Problems());
        Assert.Contains(p.LiveRunProblems(), m => m.StartsWith("outputIntervalS:", StringComparison.Ordinal));
        Assert.Empty(new RobotArmParameters { TaskKind = TaskKind.JamPacking }.LiveRunProblems());
    }

    // ---- zil ----

    [Fact]
    public void PressBellOpensTheDoor()
    {
        var p = new RobotArmParameters
        {
            TaskKind = TaskKind.Door, OutputIntervalS = 0.02,
            TaskSettings = new TaskSettings { Door = new DoorSettings { AutoPressS = -1.0 } }, // yalnız düğmeyle
        }.ForLiveRun();
        var engine = new RobotArmEngine(p);
        double pressedAt = double.NaN, widest = 0.0;
        bool lit = false;
        foreach (Frame f in engine.Run())
        {
            SceneObject door = f.SceneObjects.Single(o => o.Id == "door");
            SceneObject bell = f.SceneObjects.Single(o => o.Id == "bell");
            if (double.IsNaN(pressedAt))
            {
                Assert.True(Math.Abs(door.YawRad) < 1e-6, $"t = {f.TS}: zile basılmadan kapı açılmamalı");
                Assert.Equal("sönük", bell.StateText);
                if (f.TS >= 6.0)
                {
                    engine.PressBell();
                    pressedAt = f.TS;
                }
                continue;
            }
            lit |= bell.StateText == "yanıyor";
            widest = Math.Max(widest, door.YawRad);
            if (f.TS > pressedAt + 12.0) break;
        }
        Assert.True(lit, "basılan zil yanmalı");
        Assert.True(widest > 1.4, $"kapı açılmalı (en çok {widest} rad)");
    }

    [Fact]
    public void PressBellOutsideTheDoorTaskChangesNothing()
    {
        var p = new RobotArmParameters { DurationS = 1.0 };
        var pressed = new RobotArmEngine(p);
        List<Frame> withBell = [];
        foreach (Frame f in pressed.Run())
        {
            withBell.Add(f);
            if (withBell.Count == 10) pressed.PressBell();
        }
        Frame plain = new RobotArmEngine(p).Run().Last();
        Assert.Equal(plain.QRad, withBell[^1].QRad);
    }

    // ---- yardımcılar ----

    private static void AssertRotation(double[][] r, string where, double tolerance)
    {
        Assert.Equal(3, r.Length);
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(3, r[i].Length);
            for (int j = 0; j < 3; j++)
            {
                double dot = r[0][i] * r[0][j] + r[1][i] * r[1][j] + r[2][i] * r[2][j]; // (RᵀR)ᵢⱼ
                Assert.True(Math.Abs(dot - (i == j ? 1.0 : 0.0)) <= tolerance, $"{where}: (RᵀR)[{i}][{j}] = {dot}");
            }
        }
        double det = r[0][0] * (r[1][1] * r[2][2] - r[1][2] * r[2][1]) - r[0][1] * (r[1][0] * r[2][2] - r[1][2] * r[2][0])
                     + r[0][2] * (r[1][0] * r[2][1] - r[1][1] * r[2][0]);
        Assert.True(Math.Abs(det - 1.0) <= tolerance, $"{where}: det = {det}");
    }

    // p'nin çerçevedeki yerel koordinatları: Rᵀ(p − o).
    private static double[] Local(LinkFrame f, double[] p)
    {
        double[] d = [p[0] - f.OriginM[0], p[1] - f.OriginM[1], p[2] - f.OriginM[2]];
        return new[] { 0, 1, 2 }.Select(c => f.Rotation[0][c] * d[0] + f.Rotation[1][c] * d[1] + f.Rotation[2][c] * d[2]).ToArray();
    }

    private static double[] Apply(double[] origin, double[][] r, double[] v) =>
        new[] { 0, 1, 2 }.Select(i => origin[i] + r[i][0] * v[0] + r[i][1] * v[1] + r[i][2] * v[2]).ToArray();

    private static double[][] Multiply(double[][] a, double[][] b) =>
        new[] { 0, 1, 2 }.Select(i => new[] { 0, 1, 2 }.Select(j => a[i][0] * b[0][j] + a[i][1] * b[1][j] + a[i][2] * b[2][j]).ToArray()).ToArray();

    private static double Distance(double[] a, double[] b) =>
        Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]) + (a[2] - b[2]) * (a[2] - b[2]));
}
