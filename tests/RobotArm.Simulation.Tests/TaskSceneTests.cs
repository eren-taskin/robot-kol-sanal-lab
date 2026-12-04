using System.Text.Json;
using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation.Tests;

// Kalan sekiz görevin karesi (sözleşme 2.4): görev aşaması, sahne nesneleri, taşınan nesnenin yükü, çarpışma uyarısı ve
// görevin kuralları. Sayıların WinForms ile aynılığı TaskEqualityTests'tedir; burada karenin dolu ve sözleşmeye uygun
// geldiği denetlenir.
public class TaskSceneTests
{
    private static readonly Dictionary<TaskKind, List<Frame>> Runs = new();

    // Görevin bir turunu koşar (süre: formun hızlı görev düğmesindeki gibi plan süresi + 1 s; çemberde 12 s). Kareler
    // 20 ms'de bir; aynı görev testler arasında bir kez koşulur.
    private static List<Frame> Run(TaskKind kind, Func<TaskSettings, TaskSettings>? settings = null, double durationS = 0.0)
    {
        if (settings is null && durationS == 0.0)
            lock (Runs)
                if (Runs.TryGetValue(kind, out List<Frame>? cached)) return cached;
        double run = durationS > 0.0 ? durationS : kind switch
        {
            TaskKind.Circle => 12.0, TaskKind.Drawing => 15.0, TaskKind.Basketball => 8.0, TaskKind.BoxDrop => 12.0,
            TaskKind.Obstacle => 13.0, TaskKind.Stack => 28.0, TaskKind.JamPacking => 45.0, _ => 17.0,
        };
        var p = new RobotArmParameters
        {
            TaskKind = kind, DurationS = run, OutputIntervalS = 0.02,
            TaskSettings = (settings ?? (t => t))(new TaskSettings()),
        };
        List<Frame> frames = new RobotArmEngine(p).Run().ToList();
        if (settings is null && durationS == 0.0)
            lock (Runs) Runs[kind] = frames;
        return frames;
    }

    public static TheoryData<TaskKind, SceneObjectType[]> Scenes() => new()
    {
        { TaskKind.Circle, [SceneObjectType.Path] },
        { TaskKind.Drawing, [SceneObjectType.Pen, SceneObjectType.Path, SceneObjectType.Ink] },
        { TaskKind.Basketball, [SceneObjectType.Ball, SceneObjectType.Hoop, SceneObjectType.Net, SceneObjectType.Obstacle] },
        { TaskKind.BoxDrop, [SceneObjectType.Spot, SceneObjectType.Box, SceneObjectType.Pedestal, SceneObjectType.Block] },
        { TaskKind.Obstacle, [SceneObjectType.Spot, SceneObjectType.Obstacle, SceneObjectType.Block] },
        { TaskKind.Stack, [SceneObjectType.Spot, SceneObjectType.Block] },
        { TaskKind.JamPacking, [SceneObjectType.Belt, SceneObjectType.Crate, SceneObjectType.Jar, SceneObjectType.Obstacle] },
        { TaskKind.Door, [SceneObjectType.Door, SceneObjectType.Bell, SceneObjectType.Customer, SceneObjectType.Obstacle, SceneObjectType.Path] },
    };

    [Theory]
    [MemberData(nameof(Scenes))]
    public void EveryFrameCarriesTheTaskScene(TaskKind kind, SceneObjectType[] expected)
    {
        List<Frame> frames = Run(kind);
        var typeOf = new Dictionary<string, SceneObjectType>();
        foreach (Frame f in frames)
        {
            Assert.NotEqual("", f.TaskPhase);
            Assert.NotEqual("", f.SceneText);
            Assert.InRange(f.GripperOpening, 0.0, 1.0);
            Assert.Equal(f.SceneObjects.Length, f.SceneObjects.DistinctBy(o => o.Id).Count());
            foreach (SceneObject o in f.SceneObjects)
            {
                Assert.Equal(3, o.PosM.Length);
                Assert.Equal(3, o.SizeM.Length);
                Assert.True(o.PosM.All(double.IsFinite) && o.SizeM.All(double.IsFinite) && double.IsFinite(o.YawRad)
                    && double.IsFinite(o.PitchRad), $"{o.Id}: sonlu olmayan sayı");
                Assert.All(o.SizeM, s => Assert.True(s >= 0.0));
                bool line = o.Type is SceneObjectType.Path or SceneObjectType.Net or SceneObjectType.Ink;
                Assert.Equal(line, o.PointsM is not null);
                if (o.PointsM is not null) Assert.All(o.PointsM, pt => Assert.True(pt.Length == 3 && pt.All(double.IsFinite)));
                Assert.Equal(typeOf.TryAdd(o.Id, o.Type) ? o.Type : typeOf[o.Id], o.Type); // id'nin türü koşu boyunca aynı
            }
        }
        Assert.Subset(frames.SelectMany(f => f.SceneObjects).Select(o => o.Type).ToHashSet(), expected.ToHashSet());
    }

    [Fact]
    public void ReferenceMotionsHaveOnlyTheTargetAndOpenLoopHasNoScene()
    {
        // Referans harekette karede yalnız hedef (tür 19) gelir: canlı SetReference onu taşır (sözleşme 2.4).
        SceneObject only = Assert.Single(new RobotArmEngine(new RobotArmParameters { DurationS = 0.1 }).Run().Last().SceneObjects);
        Assert.Equal(SceneObjectType.Target, only.Type);
        Assert.Empty(new RobotArmEngine(new RobotArmParameters { LoopMode = LoopMode.OpenLoop, DurationS = 0.1 }).Run().Last().SceneObjects);
    }

    // Taşınan nesne (blok, kavanoz, top) tutucudayken karedeki yüke eklenir, değilken eklenmez.
    [Theory]
    [InlineData(TaskKind.BoxDrop, SceneObjectType.Block, 0.1)]
    [InlineData(TaskKind.Obstacle, SceneObjectType.Block, 0.1)]
    [InlineData(TaskKind.Stack, SceneObjectType.Block, 0.1)]
    [InlineData(TaskKind.JamPacking, SceneObjectType.Jar, 0.1)]
    [InlineData(TaskKind.Basketball, SceneObjectType.Ball, 0.03)]
    public void CarriedObjectIsInThePayload(TaskKind kind, SceneObjectType type, double massKg)
    {
        List<Frame> frames = Run(kind);
        Assert.Contains(frames, f => f.SceneObjects.Any(o => o.Type == type && o.Carried));
        foreach (Frame f in frames)
        {
            int carried = f.SceneObjects.Count(o => o.Carried && o.Type == type);
            Assert.InRange(carried, 0, 1);
            Assert.Equal(carried * massKg, f.PayloadKg, 12);
        }
    }

    [Fact]
    public void StackBuildsATowerOfThreeBlocks()
    {
        Frame end = Run(TaskKind.Stack)[^1];
        Assert.Equal(["block1", "block2", "block3"], end.SceneObjects.Where(o => o.Type == SceneObjectType.Block).Select(o => o.Id));
        Assert.All(end.SceneObjects.Where(o => o.Type == SceneObjectType.Block), o => Assert.Equal("kulede", o.StateText));
        Assert.Equal(["spot1", "spot2", "spot3", "spotK"], end.SceneObjects.Where(o => o.Type == SceneObjectType.Spot).Select(o => o.Id));
        Assert.StartsWith("kulede 3/3 blok, en büyük kayıklık ", end.SceneText, StringComparison.Ordinal); // ayrıntı: StackTests
    }

    [Fact]
    public void JarsAppearOnlyOnceTheyLeaveTheFiller()
    {
        List<Frame> frames = Run(TaskKind.JamPacking);
        Assert.DoesNotContain(frames[0].SceneObjects, o => o.Id == "jar4"); // son kavanoz başta makinede
        Assert.True(frames.FindIndex(f => f.SceneObjects.Any(o => o.Id == "jar4")) > 0);
        Frame end = frames[^1];
        Assert.Equal(4, end.SceneObjects.Count(o => o.Type == SceneObjectType.Jar && o.StateText == "kolide"));
        Assert.Equal("kolide 4/4 kavanoz", end.SceneObjects.Single(o => o.Id == "crate").StateText);
    }

    [Fact]
    public void DrawingLeavesInkWhileThePenIsDown()
    {
        List<Frame> frames = Run(TaskKind.Drawing);
        Assert.Contains(frames, f => f.PenDown);
        Assert.All(frames, f => Assert.Equal(f.PenDown ? "kâğıtta" : "havada", f.SceneObjects.Single(o => o.Id == "pen").StateText));
        Assert.DoesNotContain(frames.TakeWhile(f => !f.PenDown), f => f.SceneObjects.Any(o => o.Type == SceneObjectType.Ink));
        SceneObject[] ink = frames[^1].SceneObjects.Where(o => o.Type == SceneObjectType.Ink).ToArray();
        Assert.NotEmpty(ink);
        Assert.All(ink.SelectMany(o => o.PointsM!), p => Assert.InRange(p[2], 0.0, 0.001)); // kâğıdın üstünde
    }

    [Fact]
    public void TheDoorOpensForTheCustomersAndCloses()
    {
        List<Frame> frames = Run(TaskKind.Door);
        Assert.Contains(frames, f => f.SceneObjects.Single(o => o.Id == "bell").StateText == "yanıyor");
        Assert.True(frames.Max(f => f.SceneObjects.Single(o => o.Id == "door").YawRad) > 1.4); // ≈ 90° açılır
        Frame end = frames[^1];
        Assert.True(end.SceneObjects.Single(o => o.Id == "door").YawRad < 0.05);
        Assert.Equal(2, end.SceneObjects.Count(o => o.Type == SceneObjectType.Customer));
        Assert.Contains("müşteri 2/2 içeride", end.SceneText);
    }

    [Fact]
    public void ObstacleWithoutAvoidanceIsReportedAsACollision()
    {
        List<Frame> avoid = Run(TaskKind.Obstacle);
        Assert.All(avoid, f => Assert.Null(f.Collision));
        List<Frame> straight = Run(TaskKind.Obstacle, t => t with { Obstacle = t.Obstacle with { Avoid = false } }, 11.0);
        CollisionWarning hit = straight.First(f => f.Collision is not null).Collision!;
        Assert.Contains("engel", hit.Text);
        Assert.Equal(3, hit.PosM.Length);
        Assert.Equal(11.0, straight[^1].TS, 9); // çarpışma koşuyu durdurmaz
    }

    [Fact]
    public void BallScoresAndBoxDropLands()
    {
        Assert.Equal("top Basket!", Run(TaskKind.Basketball)[^1].SceneText);
        Assert.False(Run(TaskKind.Basketball)[^1].SceneObjects.Single(o => o.Id == "ball").Carried);
        Assert.Equal("blok kutuda!", Run(TaskKind.BoxDrop)[^1].SceneText);
    }

    // Her görevin kuralı, alanın JSON adıyla başlayan bir mesaj verir (sözleşme 1, WEB.S.8).
    public static TheoryData<string, string> BadSettings() => new()
    {
        { "circle.radiusM", "taskSettings.circle.radiusM" },
        { "circle.unreachable", "taskSettings.circle.centerM" },
        { "drawing.text.long", "taskSettings.drawing.text" },
        { "drawing.text.char", "taskSettings.drawing.text" },
        { "drawing.sketch.empty", "taskSettings.drawing.sketchXyM" },
        { "drawing.sketch.odd", "taskSettings.drawing.sketchXyM[0]" },
        { "basketball.hoopDistanceM", "taskSettings.basketball.hoopDistanceM" },
        { "basketball.ballMassKg", "taskSettings.basketball.ballMassKg" },
        { "boxDrop.pedestalM", "taskSettings.boxDrop.pedestalM" },
        { "boxDrop.blockStartXyM", "taskSettings.boxDrop.blockStartXyM" },
        { "obstacle.heightM", "taskSettings.obstacle.heightM" },
        { "stack.blockMassKg", "taskSettings.stack.blockMassKg" },
        { "jamPacking.beltSpeedMps", "taskSettings.jamPacking.beltSpeedMps" },
        { "jamPacking.jarMassKg", "taskSettings.jamPacking.jarMassKg" },
        { "door.customerCount", "taskSettings.door.customerCount" },
        { "door.solver", "solver" },
    };

    [Theory]
    [MemberData(nameof(BadSettings))]
    public void TaskRulesNameTheField(string set, string field)
    {
        RobotArmParameters p = Bad(set);
        List<string> problems = p.Problems();
        Assert.NotEmpty(problems);
        Assert.Contains(problems, m => m.StartsWith(field + ":", StringComparison.Ordinal));
        Assert.Throws<ArgumentException>(() => new RobotArmEngine(p));
    }

    private static RobotArmParameters Bad(string set)
    {
        var p = new RobotArmParameters();
        TaskSettings t = p.TaskSettings;
        return set switch
        {
            "circle.radiusM" => p with { TaskKind = TaskKind.Circle, TaskSettings = t with { Circle = t.Circle with { RadiusM = 0.0 } } },
            "circle.unreachable" => p with { TaskKind = TaskKind.Circle, TaskSettings = t with { Circle = t.Circle with { CenterM = [0.6, 0.0, 0.15] } } },
            "drawing.text.long" => p with { TaskKind = TaskKind.Drawing, TaskSettings = t with { Drawing = t.Drawing with { Shape = DrawingShapeType.Text, Text = "KON445E-2026" } } },
            "drawing.text.char" => p with { TaskKind = TaskKind.Drawing, TaskSettings = t with { Drawing = t.Drawing with { Shape = DrawingShapeType.Text, Text = "A@B" } } },
            "drawing.sketch.empty" => p with { TaskKind = TaskKind.Drawing, TaskSettings = t with { Drawing = t.Drawing with { Shape = DrawingShapeType.Freehand } } },
            "drawing.sketch.odd" => p with { TaskKind = TaskKind.Drawing, TaskSettings = t with { Drawing = t.Drawing with { SketchXyM = [[0.15, 0.0, 0.16]] } } },
            "basketball.hoopDistanceM" => p with { TaskKind = TaskKind.Basketball, TaskSettings = t with { Basketball = t.Basketball with { HoopDistanceM = 0.1 } } },
            "basketball.ballMassKg" => p with { TaskKind = TaskKind.Basketball, PayloadKg = 0.48, TaskSettings = t with { Basketball = t.Basketball with { BallMassKg = 0.03 } } },
            "boxDrop.pedestalM" => p with { TaskKind = TaskKind.BoxDrop, TaskSettings = t with { BoxDrop = t.BoxDrop with { PedestalM = 0.31 } } },
            "boxDrop.blockStartXyM" => p with { TaskKind = TaskKind.BoxDrop, TaskSettings = t with { BoxDrop = t.BoxDrop with { BlockStartXyM = [0.4, 0.3] } } },
            "obstacle.heightM" => p with { TaskKind = TaskKind.Obstacle, TaskSettings = t with { Obstacle = t.Obstacle with { HeightM = -0.01 } } },
            "stack.blockMassKg" => p with { TaskKind = TaskKind.Stack, PayloadKg = 0.45, TaskSettings = t with { Stack = t.Stack with { BlockMassKg = 0.1 } } },
            "jamPacking.beltSpeedMps" => p with { TaskKind = TaskKind.JamPacking, TaskSettings = t with { JamPacking = t.JamPacking with { BeltSpeedMps = 0.2 } } },
            "jamPacking.jarMassKg" => p with { TaskKind = TaskKind.JamPacking, TaskSettings = t with { JamPacking = t.JamPacking with { JarMassKg = -0.1 } } },
            "door.customerCount" => p with { TaskKind = TaskKind.Door, TaskSettings = t with { Door = t.Door with { CustomerCount = 6 } } },
            "door.solver" => p with { TaskKind = TaskKind.Door, Solver = SolverType.DormandPrince },
            _ => throw new ArgumentException(set),
        };
    }

    [Fact]
    public void LivePayloadCountsTheCarriedObjectOfEveryTask()
    {
        var jam = new RobotArmParameters { TaskKind = TaskKind.JamPacking };
        Assert.Empty(jam.PayloadProblems(0.4));
        Assert.Contains(jam.PayloadProblems(0.45), m => m.StartsWith("taskSettings.jamPacking.jarMassKg:", StringComparison.Ordinal));
        var basket = new RobotArmParameters { TaskKind = TaskKind.Basketball };
        Assert.Empty(basket.PayloadProblems(0.47));
        Assert.NotEmpty(basket.PayloadProblems(0.48));
        Assert.Empty(new RobotArmParameters { TaskKind = TaskKind.Door }.PayloadProblems(0.5)); // kapıda taşınan nesne yok
    }

    // Çizimde kare en büyüktür: kılavuz çizgileri ve büyüyen kalem izi her karede gider. JSON boyu ölçülür
    // (docs/web_olcumler.md); sınır, bir yığının (7 kare) 1 MB'ı aşmamasıdır.
    [Fact]
    public void DrawingFramesStaySmall()
    {
        var p = new RobotArmParameters
        {
            TaskKind = TaskKind.Drawing, DurationS = 26.0,
            TaskSettings = new TaskSettings { Drawing = new DrawingSettings { Shape = DrawingShapeType.Text, Text = "KON445E" } },
        };
        var web = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        int largest = new RobotArmEngine(p).Run().Max(f => JsonSerializer.SerializeToUtf8Bytes(f, web).Length);
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "kare_boyu_cizim_yazi.txt"), largest.ToString());
        Assert.InRange(largest, 1, 1_000_000 / 7);
    }
}
