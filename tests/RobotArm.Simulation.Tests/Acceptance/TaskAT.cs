using RobotArm.Simulation.Contract;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Tasks;
using RobotArm.Simulation.Tests.Integration;
using static RobotArm.Simulation.Tests.Integration.OmxLog;
using CoreTask = RobotArm.Simulation.Session.TaskKind;

namespace RobotArm.Simulation.Tests.Acceptance;

// OMX.AT.12–14: görevler (S9 çizim, S10 yazı, S11 taşıma). Kontrolcü CT, model kolla aynı.
[Trait("Category", "Acceptance")]
public class TaskAT
{
    // Çizim görevi; süre WinForms'un hızlı görev düğmesindeki gibi ⌈bir tur⌉ + 1 s.
    private static ExperimentRun Drawing(string code, DrawingShape shape, string text)
    {
        var settings = new ClosedLoopSettings { Task = CoreTask.Drawing, DrawingShape = shape, DrawingText = text };
        double duration = Math.Ceiling(ClosedLoopBuilder.PlanDurationS(settings)) + 1.0;
        return Experiment.Run(code, s =>
        {
            Omx.S7(s);
            s.Closed.Task = CoreTask.Drawing;
            s.Closed.DrawingShape = shape;
            s.Closed.DrawingText = text;
            s.DurationS = duration;
        }, WebScenario.S7() with
        {
            TaskKind = Contract.TaskKind.Drawing,
            DurationS = duration,
            TaskSettings = new TaskSettings { Drawing = new DrawingSettings { Shape = (DrawingShapeType)(int)shape, Text = text } },
        });
    }

    // Kalem kâğıttayken takım noktasının komut edilen çizgilere en büyük uzaklığı, kalemin indiği aralık sayısı.
    private static (double Worst, int DownSamples, int Strokes) PenDownError(ExperimentRun r, DrawingShape shape, string text)
    {
        Point3[][] path = DrawingPlan.Strokes(shape, text, out _).Select(Paths.Polyline).ToArray();
        ITaskStatus status = r.Session.TaskStatus;
        double worst = 0.0;
        int down = 0, strokes = 0;
        bool before = false;
        foreach (SimulationSample x in r.Session.History)
        {
            bool now = status.DrawingAt(x.TimeS);
            if (now && !before) strokes++;
            before = now;
            if (!now) continue;
            down++;
            worst = Math.Max(worst, Paths.Distance(new Point3(x.ToolX, x.ToolY, x.ToolZ), path));
        }
        return (worst, down, strokes);
    }

    [Fact(DisplayName = "OMX.AT.12 Drawing a shape")]
    public void OMX_AT_12_DrawingAShape()
    {
        ExperimentRun r = Drawing("OMX.AT.12", DrawingShape.Square, "");
        (double worst, int down, _) = PenDownError(r, DrawingShape.Square, "");
        Write("OMX.AT.12",
            "S9 with the application's square (80 mm side, centre (170, 0) mm; the document's 60 mm at (200, 0) mm is not a setting), CT, exact model",
            $"run {F(r.TimeS, "F2")} s, \"{r.Status}\", last phase \"{r.Ticks[^1].Phase}\"; {down} samples with the pen down",
            $"largest distance of the tool to the commanded path while the pen is down: {F(worst * 1000, "F4")} mm (limit 1 mm)",
            Experiment.WebCheck(r));
        Assert.False(r.Session.IsStopped);
        Assert.True(down > 0);
        Assert.True(worst <= 0.001);
    }

    [Fact(DisplayName = "OMX.AT.13 Writing text")]
    public void OMX_AT_13_WritingText()
    {
        var lines = new List<string> { $"S10, letter height {F(DrawingPlan.LetterHeightM * 1000)} mm (fixed in the application; document: 40 mm)" };
        bool ok = true;
        foreach (string word in new[] { "ITU", "KON" })
        {
            ExperimentRun r = Drawing("OMX.AT.13_" + word, DrawingShape.Text, word);
            (double worst, int down, int strokes) = PenDownError(r, DrawingShape.Text, word);
            int planned = DrawingPlan.Strokes(DrawingShape.Text, word, out _).Count;
            ok &= !r.Session.IsStopped && down > 0 && worst <= 0.001 && strokes == planned;
            lines.Add($"\"{word}\": run {F(r.TimeS, "F2")} s, \"{r.Status}\", last phase \"{r.Ticks[^1].Phase}\"; {strokes} pen-down strokes " +
                $"(planned {planned}, pen lifted between them); largest tool distance to the path while the pen is down " +
                $"{F(worst * 1000, "F4")} mm (limit 1 mm); {Experiment.WebCheck(r)}");
        }
        lines.Add("readability of both words in the 3D view: to be verified by demonstration");
        Write("OMX.AT.13", lines.ToArray());
        Assert.True(ok);
    }

    [Fact(DisplayName = "OMX.AT.14 Pick and place")]
    public void OMX_AT_14_PickAndPlace()
    {
        ExperimentRun r = Experiment.Run("OMX.AT.14", s => { Omx.S7(s); s.Closed.Task = CoreTask.PickPlace; s.DurationS = 18.0; },
            WebScenario.S7() with { TaskKind = Contract.TaskKind.PickPlace, DurationS = 18.0 });
        List<string> phases = Distinct(r.Ticks.Select(t => t.Phase));
        List<string> blocks = Distinct(r.Ticks.Select(t => t.Block));
        string[] leg = ["uzanıyor", "kavrıyor", "kaldırıyor", "taşıyor", "indiriyor", "bırakıyor", "geri çekiliyor"];
        bool inOrder = IsSubsequence([.. leg, .. leg], phases);
        // Belgenin yöntemi: blok A'ya dönene dek izlenir. Her bacağın bırakmasından sonraki ilk "geri çekiliyor" karesi.
        List<Tick> retreats = r.Ticks.Where((t, k) => t.Phase == "geri çekiliyor" && r.Ticks[k - 1].Phase != "geri çekiliyor").ToList();
        string atB = retreats[0].Block, end = retreats.Count > 1 ? retreats[1].Block : "(ikinci bacak yok)";
        Write("OMX.AT.14",
            $"S11 (CT, 18 s): run to {F(r.TimeS, "F2")} s, \"{r.Status}\"",
            $"status-label phases in order: {string.Join(" > ", phases)}",
            $"both legs show reach down, close gripper, lift, carry, lower, open gripper, retreat in order: {inOrder}",
            $"block readout sequence: {string.Join(" > ", blocks)}; after leg 1 (t = {F(retreats[0].TimeS, "F2")} s) \"{atB}\", " +
            $"after leg 2 (t = {F(retreats[^1].TimeS, "F2")} s, block back at A) \"{end}\"; the plan then starts a third cycle",
            Experiment.WebCheck(r));
        Assert.False(r.Session.IsStopped);
        Assert.True(inOrder);
        Assert.Equal("masada, B alanında", atB);
        Assert.Equal("masada, A alanında", end);
        Assert.Contains("tutucuda", blocks);
    }

    private static List<string> Distinct(IEnumerable<string> values)
    {
        var list = new List<string>();
        foreach (string v in values)
            if (list.Count == 0 || list[^1] != v) list.Add(v);
        return list;
    }

    private static bool IsSubsequence(string[] wanted, List<string> seen)
    {
        int k = 0;
        foreach (string s in seen)
            if (k < wanted.Length && s == wanted[k]) k++;
        return k == wanted.Length;
    }
}
