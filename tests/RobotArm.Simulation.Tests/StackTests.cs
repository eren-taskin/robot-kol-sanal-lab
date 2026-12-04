using RobotArm.Simulation.Contract;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Session;
using TaskKind = RobotArm.Simulation.Contract.TaskKind;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;

namespace RobotArm.Simulation.Tests;

// Yığmada oturtma yok (4 Aralık, WinForms'tan bilinçli fark; StackState): blok kavrandığı göreli konumu ve yönü korur,
// bırakıldığı yerde x, y ve yaw'ı aynı kalarak dikey iner, kütle merkezi alttaki bloğun üst yüzünün dışındaysa devrilir.
// Kulenin kayıklıkları karede (StackInfo) ve sceneText'te gelir.
//
// Kaymalı senaryolarda kol "referansı ideal izler": örneklerin eklem açıları planın referansıdır; belirli anlarda
// takım noktasına bilerek bir kayma eklenir (aynı eğimle ters kinematik). StackState bu örneklerle sürülür; böylece
// kulenin sonucu doğrudan kolun bıraktığı yere bağlanır.
public class StackTests
{
    private const double Half = DroppedBlock.HalfM;

    // ---- gerçek motor, ideal izleme ----

    [Fact]
    public void IdealTrackingStacksWithinOneMillimetre()
    {
        var engine = new RobotArmEngine(new RobotArmParameters { TaskKind = TaskKind.Stack, DurationS = 28.0, OutputIntervalS = 0.02 });
        List<Frame> frames = engine.Run().ToList();
        Frame end = frames[^1];

        StackInfo info = end.StackInfo!;
        Assert.Equal(3, info.Stacked);
        Assert.Null(info.ToppledBlock);
        Assert.Equal(2, info.OffsetsM.Length);
        Assert.All(info.OffsetsM, d => Assert.True(d < 0.001, $"kayıklık {d * 1000:0.000} mm"));
        Assert.All(info.YawDiffsRad, a => Assert.True(Math.Abs(a) < 1.0 * Math.PI / 180.0, $"açı farkı {a}"));
        Assert.True(info.MaxOffsetM < 0.001);
        Assert.Matches(@"^kulede 3/3 blok, en büyük kayıklık 0,\d mm$", end.SceneText);
        Assert.All(frames, f => Assert.NotNull(f.StackInfo)); // her karede
        Assert.Null(new RobotArmEngine(new RobotArmParameters { DurationS = 0.02 }).Run().First().StackInfo); // başka görevde yok

        // Taşınırken blok takım çerçevesinde sabit durur (kavrama anındaki göreli konum korunur, oturtma yok).
        foreach (string id in new[] { "block1", "block2", "block3" })
        {
            var held = frames.Where(f => f.SceneObjects.Single(o => o.Id == id).Carried).ToList();
            Assert.NotEmpty(held);
            double[] first = InTool(held[0], id);
            Assert.All(held, f => Assert.True(Distance(InTool(f, id), first) < 1e-9, $"{id}, t = {f.TS}"));
        }
        // Bırakılan blok bir daha kımıldamaz.
        Frame placed = frames.Last(f => f.SceneObjects.Single(o => o.Id == "block3").Carried);
        int after = frames.IndexOf(placed) + 1;
        double[] rest = frames[after].SceneObjects.Single(o => o.Id == "block3").PosM;
        Assert.All(frames.Skip(after), f => Assert.Equal(rest, f.SceneObjects.Single(o => o.Id == "block3").PosM));
    }

    // ---- kavrama: göreli konum ve açı ----

    [Fact]
    public void GraspKeepsTheRealOffsetAndAngle()
    {
        // İlk blok kavranırken tutucu bloğun 4 mm yanında (alanın yarıçapına dik): taban açısı atan(4/130) = 1,76° fazla.
        // Blok tutucunun ortasına çekilmez ve tutucuya hizalanmaz: 4 mm'yi ve −1,76°'lik açıyı tutucuyla birlikte taşır.
        Point3 src = StackPlan.Source(0);
        double a = Math.Atan2(src.Y, src.X);
        StackState s = Drive((leg, carrying, nearTower) =>
            leg == 0 && carrying && !nearTower ? (-0.004 * Math.Sin(a), 0.004 * Math.Cos(a)) : (0.0, 0.0));
        Point3 tower = StackPlan.Tower();
        Point3 b = s.Centers[0];
        Assert.Equal(0.004, Math.Sqrt((b.X - tower.X) * (b.X - tower.X) + (b.Y - tower.Y) * (b.Y - tower.Y)), 5);
        Assert.Equal(Half, b.Z, 9); // masaya dikey indi
        double expected = StackPlan.TowerAngleRad - Math.Atan2(0.004, StackPlan.SpotRadiusM);
        Assert.Equal(expected * 180.0 / Math.PI, StackState.YawOf(s.Rotations[0]) * 180.0 / Math.PI, 3);
    }

    // ---- bırakma: kayıklık ve devrilme ----

    [Fact]
    public void SixMillimetreShiftInTheReferenceLeavesTheBlockSixMillimetresOff()
    {
        // İkinci blok kuleye taşınırken referansa bilerek 6 mm (kulenin yönünde) kayma eklenir: blok oraya bırakılır ve
        // orada kalır.
        StackState s = Drive((leg, carrying, nearTower) => leg == 1 && carrying && nearTower ? Radial(0.006) : (0.0, 0.0));
        Assert.Equal(3, s.Stacked);
        Assert.Equal(0, s.ToppledBlock);
        double[] d = s.OffsetsM;
        Assert.Equal(0.006, d[0], 4);   // 2. blok 1.'ye göre
        Assert.Equal(0.006, d[1], 4);   // 3. blok (kaymasız bırakıldı) 2.'ye göre
        Assert.Equal(0.006, s.MaxOffsetM, 4);
        Assert.All(s.YawDiffsRad, d => Assert.True(Math.Abs(d) < 1e-6)); // yön kaymadı
        Assert.Equal(s.Centers[0].Z + 2 * Half, s.Centers[1].Z, 9); // yalnız dikey indi, üstüne oturdu
        Assert.Equal("kulede 3/3 blok, en büyük kayıklık 6,0 mm", s.Describe());
    }

    [Fact]
    public void BlockWhoseCentreIsOffTheBlockBelowTopples()
    {
        // 16 mm kayma (alttaki bloğun kenarına dik): bloğun ortası alttakinin üst yüzünün dışında (yarı kenar 12,5 mm).
        // Blok devrilir ve masaya düşer.
        StackState s = Drive((leg, carrying, nearTower) => leg == 1 && carrying && nearTower ? Radial(0.016) : (0.0, 0.0));
        Assert.Equal(2, s.ToppledBlock);
        Assert.Equal("devrildi", s.StateOf(1));
        Assert.False(s.InTower(1));
        Point3 fallen = s.Centers[1], bottom = s.Centers[0];
        Assert.Equal(Half, fallen.Z, 6); // masada
        Assert.True(Math.Sqrt((fallen.X - bottom.X) * (fallen.X - bottom.X) + (fallen.Y - bottom.Y) * (fallen.Y - bottom.Y)) > 2 * Half,
            "düşen blok kulenin dışında");
        Assert.Equal(2, s.Stacked); // 3. blok 1.'nin üstüne oturdu
        Assert.StartsWith("kule devrildi (2. blok)", s.Describe(), StringComparison.Ordinal);

        Assert.True(s.InTower(2));
    }

    // Kulenin yönünde (tabandan dışarı) d metrelik yatay kayma.
    private static (double, double) Radial(double d) => (d * Math.Cos(StackPlan.TowerAngleRad), d * Math.Sin(StackPlan.TowerAngleRad));

    // ---- kurgu ----

    /// <summary>
    /// Planın referansını 10 ms'lik örneklerle üretir; shift(bacak, taşınıyor mu, takım kulenin 3 cm yakınında mı)
    /// takım noktasına eklenecek yatay kaymayı (m) verir. StackState bu örneklerle sürülür.
    /// </summary>
    private static StackState Drive(Func<int, bool, bool, (double Dx, double Dy)> shift)
    {
        ArmParameters p = ArmParameters.Default();
        const double approachS = 2.0;
        SegmentPlan plan = StackPlan.Create();
        var task = new SegmentPlanTask(p, new double[4], plan, approachS);
        var state = new StackState(StackPlan.Create(), approachS, p);
        Point3 tower = StackPlan.Tower();
        double end = approachS + plan.Segments.Sum(g => g.DurationS) + 0.5;
        var samples = new List<SimulationSample>();
        for (int n = 0; n * 0.01 <= end; n++)
        {
            double t = n * 0.01;
            double[] q = task.At(t).Q;
            Point3 tool = ForwardKinematics.ToolPosition(p, q);
            bool carrying = task.CarryingAt(t);
            bool near = Math.Sqrt((tool.X - tower.X) * (tool.X - tower.X) + (tool.Y - tower.Y) * (tool.Y - tower.Y)) < 0.03;
            (double dx, double dy) = shift(StackPlan.LegAt(plan, approachS, t), carrying, near);
            if (dx != 0.0 || dy != 0.0) q = Shifted(p, q, tool.X + dx, tool.Y + dy, tool.Z);
            samples.Add(new SimulationSample { TimeS = t, Q = q });
        }
        state.Update(samples, task);
        return state;
    }

    // Aynı eğimle kaydırılmış noktaya ters kinematik; referansa en yakın dal.
    private static double[] Shifted(ArmParameters p, double[] q, double x, double y, double z)
    {
        double pitch = ForwardKinematics.ToolPitch(q);
        double[]? best = null;
        foreach (bool up in new[] { true, false })
        {
            IkResult r = InverseKinematics.Solve(p, x, y, z, pitch, up, false);
            if (r.Success && (best is null || Diff(r.Q, q) < Diff(best, q))) best = r.Q;
        }
        Assert.NotNull(best);
        return best!;
    }

    private static double Diff(double[] a, double[] b) => a.Zip(b, (x, y) => Math.Abs(x - y)).Max();

    // Bloğun merkezi takım çerçevesinde: Rᵀ·(c − O).
    private static double[] InTool(Frame f, string id)
    {
        LinkFrame tool = f.LinkFrames[4];
        double[] c = f.SceneObjects.Single(o => o.Id == id).PosM;
        double[] d = [c[0] - tool.OriginM[0], c[1] - tool.OriginM[1], c[2] - tool.OriginM[2]];
        return [.. Enumerable.Range(0, 3).Select(j => Enumerable.Range(0, 3).Sum(i => tool.Rotation[i][j] * d[i]))];
    }

    private static double Distance(double[] a, double[] b) => Math.Sqrt(a.Zip(b, (x, y) => (x - y) * (x - y)).Sum());
}
