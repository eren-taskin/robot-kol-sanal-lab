using System.Globalization;
using System.Text;
using RobotArm.Simulation.Contract;
using Legacy = RobotArmLab.Core.Session;
using LegacyKinematics = RobotArmLab.Core.Kinematics;
using LegacyModel = RobotArmLab.Core.Model;
using LegacyTasks = RobotArmLab.Core.Tasks;

namespace RobotArm.Simulation.Tests;

// Kılavuz Tablo 6, adım 2, kalan sekiz görev: çember, çizim, basket, kutuya bırakma, engel, yığma, reçel, kapı. Her set
// web motorunda (RobotArmEngine, 10 ms'lik kareler) ve WinForms çekirdeğinde (legacy LabSession, formun zamanlayıcısı
// gibi 20–50 ms'lik dilimler) aynı ayarla koşulur. Beklenen: son eklem durumu farkı < 1e-9, durma nedeni, görev aşaması
// ve görevin sonucu (okuma şeridindeki nesne kutusu: "kolide 4/4 kavanoz", "top Basket!" …) aynı; çizimde kâğıttaki
// mürekkep de aynı. Koşunun süresi, formun hızlı görev düğmesinin seçtiği süredir: ⌈plan süresi⌉ + 1 s (çemberde 12 s).
// Her setin satırları bin/.../esitlik_gorev_<set>.md dosyasına yazılır (docs/web_olcumler.md, "Adım 2: kalan görevler").
public class TaskEqualityTests
{
    private const double Tolerance = 1e-9;

    // Çemberin plan süresi yoktur (sürekli döner; form kendi süre kutusunu kullanır): yaklaşma 2 s, yumuşak başlama 2 s,
    // iki tur 2 × 4 s.
    private const double CircleRunS = 12.0;

    public static TheoryData<string> Sets() => new()
    {
        "cember", "cizim-yildiz", "cizim-yazi", "cizim-serbest", "basket", "basket-50g-45cm", "kutu", "kutu-kaide10-blok015",
        "engel-kacinma-acik", "engel-kacinma-kapali", "yigma", "recel", "recel-25mms", "kapi", "kapi-3-musteri-zil-2s",
    };

    [Theory]
    [MemberData(nameof(Sets))]
    public void WebAndWinFormsRunTheTaskAlike(string set)
    {
        (TaskKind kind, Func<TaskSettings, TaskSettings> web, Action<Legacy.ClosedLoopSettings> legacy, string title) = Build(set);

        // WinForms yolu: formun hızlı görev düğmesi gibi süre = ⌈plan süresi⌉ + 1 s; zamanlayıcının her tıkında Advance ve
        // uç izi (mürekkep) güncellemesi.
        var old = new Legacy.LabSession();
        old.ClosedLoop = true;
        old.Closed.Controller = Legacy.ControllerKind.PayloadSignature;
        old.Closed.PayloadSignature.FuzzyEnabled = true;
        old.Closed.Task = (Legacy.TaskKind)(int)kind;
        legacy(old.Closed);
        double planS = Legacy.ClosedLoopBuilder.PlanDurationS(old.Closed);
        double durationS = double.IsNaN(planS) ? CircleRunS : Math.Ceiling(planS) + 1.0;
        old.DurationS = durationS;
        Assert.Empty(old.Reset());
        var trail = new Legacy.ToolTrail { PathEnabled = false };
        trail.Append(old.History, old.TaskStatus);
        var clock = new Random(20261204);
        int calls = 0;
        while (old.CanContinue)
        {
            trail.Append(old.Advance(0.02 + 0.03 * clock.NextDouble()), old.TaskStatus);
            calls++;
        }
        Legacy.LiveReadout oldEnd = old.Readout();

        // Web yolu
        var parameters = new RobotArmParameters { TaskKind = kind, DurationS = durationS, TaskSettings = web(new TaskSettings()) };
        Assert.Empty(parameters.Problems());
        var engine = new RobotArmEngine(parameters);
        List<Frame> frames = engine.Run().ToList();

        // Her kare WinForms geçmişinin aynı andaki örneğiyle karşılaştırılır (geçmişin k. örneği k·h anındadır).
        double h = parameters.StepS, worstQ = 0.0, worstQd = 0.0;
        foreach (Frame f in frames)
        {
            var sample = old.History[(int)Math.Round(f.TS / h)];
            Assert.Equal(sample.TimeS, f.TS, 12);
            worstQ = Math.Max(worstQ, MaxAbsDiff(sample.Q, f.QRad));
            worstQd = Math.Max(worstQd, MaxAbsDiff(sample.Qd, f.QDotRad));
        }

        var last = old.History[^1];
        Frame end = frames[^1];
        Assert.Equal(last.TimeS, end.TS, 12);
        Assert.True(MaxAbsDiff(last.Q, end.QRad) < Tolerance, $"son q farkı {MaxAbsDiff(last.Q, end.QRad)}");
        Assert.True(MaxAbsDiff(last.Qd, end.QDotRad) < Tolerance, $"son q̇ farkı {MaxAbsDiff(last.Qd, end.QDotRad)}");
        Assert.Equal(old.IsStopped ? old.StatusMessage : null, engine.StopReason);
        Assert.Equal(oldEnd.Phase, end.TaskPhase);
        if (kind == TaskKind.Stack)
        {
            // WinForms ile BİLİNÇLİ FARK (4 Aralık, hocanın isteği): WinForms çekirdeği bloğu kavrayınca tutucunun ortasına
            // çeker, bırakınca kuleye oturturdu; web'de blok kavrandığı göreli konumu korur ve bırakıldığı yerde kalır
            // (StackState). Kolun hareketi (q, q̇, aşama) aynıdır, çünkü blokların yeri dinamiğe girmez; yalnız sonuç
            // metni farklıdır: aynı sonuç ve ardından kulenin en büyük kayıklığı ("kulede 3/3 blok, en büyük kayıklık
            // 0,0 mm"). İdeal izlemede kule yine kurulur ve kayıklık 1 mm'den azdır (StackTests).
            Assert.StartsWith(oldEnd.BlockText + ", en büyük kayıklık ", end.SceneText, StringComparison.Ordinal);
            Assert.True(end.StackInfo!.MaxOffsetM < 0.001, $"kayıklık {end.StackInfo.MaxOffsetM}");
        }
        else Assert.Equal(oldEnd.BlockText, end.SceneText);
        if (kind == TaskKind.Drawing) SameInk(trail.Ink, end);

        string Collision(string? text, double t) => text is null ? "yok" : $"{text} (t = {t.ToString("0.00", CultureInfo.InvariantCulture)} s)";
        Frame? hit = frames.FirstOrDefault(f => f.Collision is not null);
        WriteRow(set, title, durationS, last.Q, end.QRad, last.Qd, end.QDotRad, worstQ, worstQd,
            $"{calls} Advance; {(old.IsStopped ? old.StatusMessage : "süre doldu")}",
            $"{frames.Count} kare; {engine.StopReason ?? "süre doldu"}",
            $"{oldEnd.Phase} · {oldEnd.BlockText}", $"{end.TaskPhase} · {end.SceneText}",
            Collision(old.FirstCollision?.Describe(), old.FirstCollisionTimeS), Collision(hit?.Collision?.Text, hit?.TS ?? 0.0));
    }

    // Web karesindeki kalem izi (ink1, ink2 …), WinForms'un mürekkebinin aynı çizgileridir: çizgi sayısı aynı, her çizginin
    // ilk ve son noktası aynı, aradaki noktalar WinForms çizgisinin noktalarından sırayla seçilmiş (2 mm'de bir).
    private static void SameInk(List<List<LegacyKinematics.Point3>> ink, Frame end)
    {
        SceneObject[] web = end.SceneObjects.Where(o => o.Type == SceneObjectType.Ink).ToArray();
        Assert.NotEmpty(web);
        Assert.Equal(ink.Count(s => s.Count > 0), web.Length);
        for (int k = 0; k < web.Length; k++)
        {
            Assert.Equal($"ink{k + 1}", web[k].Id);
            List<LegacyKinematics.Point3> stroke = ink[k];
            double[][] points = web[k].PointsM!;
            Assert.Equal(Xyz(stroke[0]), points[0]);
            Assert.Equal(Xyz(stroke[^1]), points[^1]);
            int j = 0;
            foreach (double[] p in points)
            {
                while (j < stroke.Count && !Xyz(stroke[j]).SequenceEqual(p)) j++;
                Assert.True(j < stroke.Count, $"ink{k + 1}: nokta WinForms çizgisinde yok");
            }
        }
    }

    // Ayar setleri: görev, web ayarı ve aynısının eski oturuma (formun görev sayfalarının yazdığı alanlara) yazılışı.
    // Yazılmayan her ayar iki tarafta da varsayılandır; kontrolcü iki tarafta da PS-STSMC (bulanık açık), yük 0.
    private static (TaskKind, Func<TaskSettings, TaskSettings>, Action<Legacy.ClosedLoopSettings>, string) Build(string set) => set switch
    {
        "cember" => (TaskKind.Circle, t => t, _ => { }, "Çember (r = 30 mm, düşey, tur 4 s)"),
        "cizim-yildiz" => (TaskKind.Drawing, t => t, _ => { }, "Çizim: yıldız"),
        "cizim-yazi" => (TaskKind.Drawing,
            t => t with { Drawing = t.Drawing with { Shape = DrawingShapeType.Text, Text = "KON445E" } },
            c => { c.DrawingShape = LegacyTasks.DrawingShape.Text; c.DrawingText = "KON445E"; },
            "Çizim: yazı \"KON445E\""),
        "cizim-serbest" => (TaskKind.Drawing,
            t => t with { Drawing = t.Drawing with { Shape = DrawingShapeType.Freehand, SketchXyM = Sketch() } },
            c => { c.DrawingShape = LegacyTasks.DrawingShape.Freehand; c.Sketch = Sketch().ToList(); },
            "Çizim: serbest (iki çizgi)"),
        "basket" => (TaskKind.Basketball, t => t, _ => { }, "Basket (pota 400 mm, çember 250 mm, top 30 g)"),
        "basket-50g-45cm" => (TaskKind.Basketball,
            t => t with { Basketball = t.Basketball with { HoopDistanceM = 0.45, BallMassKg = 0.05 } },
            c => { c.HoopDistanceM = 0.45; c.BallMassKg = 0.05; },
            "Basket (pota 450 mm, top 50 g)"),
        "kutu" => (TaskKind.BoxDrop, t => t, _ => { }, "Kutuya bırakma (kaide 60 mm, blok 0,1 kg)"),
        "kutu-kaide10-blok015" => (TaskKind.BoxDrop,
            t => t with { BoxDrop = t.BoxDrop with { PedestalM = 0.10, BlockMassKg = 0.15 } },
            c => { c.BoxPedestalM = 0.10; c.BlockMassKg = 0.15; },
            "Kutuya bırakma (kaide 100 mm, blok 0,15 kg)"),
        "engel-kacinma-acik" => (TaskKind.Obstacle, t => t, _ => { }, "Engel 100 mm, kaçınma açık"),
        "engel-kacinma-kapali" => (TaskKind.Obstacle,
            t => t with { Obstacle = t.Obstacle with { Avoid = false } },
            c => c.AvoidObstacle = false,
            "Engel 100 mm, kaçınma kapalı"),
        "yigma" => (TaskKind.Stack, t => t, _ => { }, "Yığma (3 blok, 0,1 kg)"),
        "recel" => (TaskKind.JamPacking, t => t, _ => { }, "Reçel paketleme (bant 40 mm/s, kavanoz 0,1 kg)"),
        "recel-25mms" => (TaskKind.JamPacking,
            t => t with { JamPacking = t.JamPacking with { BeltSpeedMps = 0.025, JarMassKg = 0.05 } },
            c => { c.BeltSpeedMps = 0.025; c.BlockMassKg = 0.05; },
            "Reçel paketleme (bant 25 mm/s, kavanoz 0,05 kg)"),
        "kapi" => (TaskKind.Door, t => t, _ => { }, "Kapı (zil 1 s, 2 müşteri)"),
        "kapi-3-musteri-zil-2s" => (TaskKind.Door,
            t => t with { Door = t.Door with { CustomerCount = 3, AutoPressS = 2.0 } },
            c => { c.DoorCustomers = 3; c.DoorAutoPressS = 2.0; },
            "Kapı (zil 2 s, 3 müşteri)"),
        _ => throw new ArgumentException(set),
    };

    // Serbest çizim: çizim bölgesinde (x 12–20 cm, y ±9 cm) bir V ve bir yatay çizgi, taban çerçevesinde x, y çiftleri.
    private static double[][] Sketch() =>
    [
        [0.14, -0.05, 0.15, -0.04, 0.16, -0.03, 0.17, -0.02, 0.18, -0.01, 0.17, 0.0, 0.16, 0.01, 0.15, 0.02, 0.14, 0.03],
        [0.19, -0.06, 0.19, -0.03, 0.19, 0.0, 0.19, 0.03, 0.19, 0.06],
    ];

    private static double[] Xyz(LegacyKinematics.Point3 p) => [p.X, p.Y, p.Z];

    private static double MaxAbsDiff(double[] a, double[] b) => a.Select((x, i) => Math.Abs(x - b[i])).Max();

    private static void WriteRow(string set, string title, double durationS, double[] qOld, double[] qWeb, double[] qdOld,
        double[] qdWeb, double worstQ, double worstQd, string endOld, string endWeb, string resultOld, string resultWeb,
        string hitOld, string hitWeb)
    {
        var md = new StringBuilder();
        md.AppendLine($"| {title}; {R(durationS)} s | q (rad) | {R(qOld)} | {R(qWeb)} | {R(MaxAbsDiff(qOld, qWeb))} |");
        md.AppendLine($"| | q̇ (rad/s) | {R(qdOld)} | {R(qdWeb)} | {R(MaxAbsDiff(qdOld, qdWeb))} |");
        md.AppendLine($"| | her karede en büyük fark | | | q {R(worstQ)}, q̇ {R(worstQd)} |");
        md.AppendLine($"| | bitiş | {endOld} | {endWeb} | |");
        md.AppendLine($"| | aşama · sonuç | {resultOld} | {resultWeb} | aynı |");
        md.AppendLine($"| | ilk çarpışma | {hitOld} | {hitWeb} | |");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, $"esitlik_gorev_{set}.md"), md.ToString());
    }

    private static string R(double v) => v.ToString("R", CultureInfo.InvariantCulture);

    private static string R(double[] v) => "[" + string.Join(", ", v.Select(R)) + "]";
}
