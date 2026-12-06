namespace RobotArm.Simulation.Tests.Ral.Acceptance;

using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

// RAL-TST 2.1, kabul testleri AT.13–AT.20: görev koşuları (deney dosyası, kontrolcü, ayar), dışa aktarım ve gözlemler.
// Yargı docs/test_raporu/araclar/ral_at.py'de.

[Trait("Category", "RalAcceptance")]
public class RalAtTaskRuns
{
    // RAL.F.27–F.29'un beş kontrolcüsü.
    private static readonly (string Name, ControllerKind Kind)[] Five =
    [
        ("PID", ControllerKind.Pid), ("CT", ControllerKind.ComputedTorque), ("STSMC", ControllerKind.SuperTwisting),
        ("FF-STSMC", ControllerKind.FeedForwardSuperTwisting), ("PDG", ControllerKind.PdGravity),
    ];

    private static LabSession E(string name, ControllerKind k)
    {
        LabSession s = RalExperiments.Open(name);
        s.Closed.Controller = k;
        return s;
    }

    private static void TaskBarDuration(LabSession s) => s.DurationS = Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed)) + 1.0;

    // İlk kavrama (grasp: true) ya da ilk bırakma (false) örneği: görevin CarryingAt'i değiştiği ilk kayıt.
    private static int Carry(LabSession s, bool grasp)
    {
        ITaskStatus? st = s.TaskStatus;
        if (st == null) return -1;
        bool was = false;
        for (int n = 0; n < s.History.Count; n++)
        {
            bool now = st.CarryingAt(s.History[n].TimeS);
            if (grasp && now) return n;
            if (!grasp && was && !now) return n;
            was = now;
        }
        return -1;
    }

    // Tutucudaki bloğun merkezi, ürünün yaptığı gibi: takım çerçevesinde LowZM - HalfM ileride.
    private static Point3 BlockCenter(LabSession s, int n) =>
        LinkFrames.Compute(s.Parameters, s.History[n].Q)[4].Apply(PickPlacePlan.LowZM - DroppedBlock.HalfM, 0.0, 0.0);

    [Fact(DisplayName = "RAL.AT.13 runs: star, KON445E, text Q, empty sketch pad, heart")]
    public void AT13()
    {
        RalRun.Start("AT.13_E6_CT", E("E6", ControllerKind.ComputedTorque)).RunTo().Save();
        RalRun.Start("AT.13_E7_CT", E("E7", ControllerKind.ComputedTorque)).RunTo().Save();
        LabSession q = E("E7", ControllerKind.ComputedTorque);
        q.Closed.DrawingText = "Q";
        RalRun.Start("AT.13_text_Q", q).RunTo().Save(csv: false);
        LabSession empty = E("E6", ControllerKind.ComputedTorque);
        empty.Closed.DrawingShape = DrawingShape.Freehand;
        empty.Closed.Sketch = [];
        RalRun.Start("AT.13_empty_pad", empty).RunTo().Save(csv: false);
        LabSession heart = E("E6", ControllerKind.ComputedTorque);
        heart.Closed.DrawingShape = DrawingShape.Freehand;
        heart.Closed.Sketch = Heart();
        TaskBarDuration(heart);
        RalRun.Start("AT.13_heart_CT", heart).RunTo().Save();
    }

    // Çizim penceresinin "♥ Kalp" örneği (RobotArmLab.Forms/SketchDialog.cs, Heart()), aynen.
    private static List<double[]> Heart()
    {
        double[] s = new double[2 * 121];
        for (int k = 0; k <= 120; k++)
        {
            double t = 2 * Math.PI * k / 120;
            double hx = 16 * Math.Pow(Math.Sin(t), 3), hy = 13 * Math.Cos(t) - 5 * Math.Cos(2 * t) - 2 * Math.Cos(3 * t) - Math.Cos(4 * t);
            s[2 * k] = 0.158 - hy * 0.0022;
            s[2 * k + 1] = hx * 0.0022;
        }
        return [s];
    }

    [Fact(DisplayName = "RAL.AT.14 runs: E8 with CT, PID and the block at (100, 120) mm")]
    public void AT14()
    {
        foreach ((string n, ControllerKind k, bool moved) in new[] { ("CT", ControllerKind.ComputedTorque, false), ("PID", ControllerKind.Pid, false), ("CT_block_100_120", ControllerKind.ComputedTorque, true) })
        {
            LabSession s = E("E8", k);
            if (moved) { s.Closed.BlockStartXM = 0.100; s.Closed.BlockStartYM = 0.120; }
            RalRun r = RalRun.Start("AT.14_E8_" + n, s);
            r.RunTo(7.5);
            LiveReadout at = s.Readout();
            r.Extra["at_7_5"] = new { t = s.TimeS, block = at.BlockText, phase = at.Phase, center_mm = at.BlockCenter == null ? null : RalRun.Mm(at.BlockCenter) };
            r.Extra["block_start_mm"] = new[] { 1000 * s.Closed.BlockStartXM, 1000 * s.Closed.BlockStartYM };
            r.RunTo();
            int g = Carry(s, true);
            r.Extra["grasp"] = g < 0 ? null : new { t = s.History[g].TimeS, block_center_mm = RalRun.Mm(BlockCenter(s, g)) };
            r.Save();
        }
    }

    [Fact(DisplayName = "RAL.AT.15 runs: throw with CT at 300, 350, 400 mm, PID at 400 mm, hoop at 700 mm")]
    public void AT15()
    {
        foreach ((string n, ControllerKind k, double d) in new[] { ("CT_300", ControllerKind.ComputedTorque, 0.30), ("CT_350", ControllerKind.ComputedTorque, 0.35), ("CT_400", ControllerKind.ComputedTorque, 0.40), ("PID_400", ControllerKind.Pid, 0.40), ("CT_700", ControllerKind.ComputedTorque, 0.70) })
        {
            LabSession s = E("E9", k);
            s.Closed.HoopDistanceM = d;   // E9'un süresi (görev çubuğu, 400 mm) kalır
            s.SpeedFactor = 0.25;
            RalRun r = RalRun.Start("AT.15_E9_" + n, s).RunTo();
            r.Extra["ball"] = s.Ball == null ? null : new { scored = s.Ball.Scored, text = s.Ball.Describe() };
            r.Save(csv: r.Started);
        }
    }

    [Fact(DisplayName = "RAL.AT.16 runs: box drop at pedestals 0, 60, 100 mm with CT and PID; 120 mm")]
    public void AT16()
    {
        foreach (double h in new[] { 0.0, 0.06, 0.10, 0.12 })
            foreach ((string n, ControllerKind k) in new[] { ("CT", ControllerKind.ComputedTorque), ("PID", ControllerKind.Pid) })
            {
                if (h > 0.11 && k == ControllerKind.Pid) continue;
                LabSession s = E("E10", k);
                s.Closed.BoxPedestalM = h;
                TaskBarDuration(s);
                RalRun r = RalRun.Start($"AT.16_E10_{1000 * h:0}mm_{n}", s);
                double rim = new DropBox(0, 0, h).RimZ;
                r.RunTo();
                int rel = Carry(s, false);   // bırakma örneği: LabSession.UpdateDrop gibi, tutucudan çıktığı ilk örnek
                if (rel >= 0)
                {
                    Point3 c = BlockCenter(s, rel);
                    r.Extra["release_s"] = s.History[rel].TimeS;
                    r.Extra["block_center_above_rim_mm"] = 1000 * (c.Z - rim);
                    r.Extra["block_bottom_above_rim_mm"] = 1000 * (c.Z - DroppedBlock.HalfM - rim);
                    r.Extra["tool_above_rim_mm"] = 1000 * (s.History[rel].ToolZ - rim);
                    r.Extra["tool_pitch_deg"] = ForwardKinematics.ToolPitch(s.History[rel].Q) * 180 / Math.PI;
                    r.Extra["planned_clearance_mm"] = 1000 * BoxDropPlan.ClearanceM;
                }
                r.Extra["rim_z_mm"] = 1000 * rim;
                r.Extra["in_box"] = s.Dropped?.InBox;
                r.Extra["dropped"] = s.Dropped?.Describe();
                r.Save(csv: r.Started);
            }
    }

    [Fact(DisplayName = "RAL.AT.17 runs: obstacle with the five controllers; CT with avoidance off")]
    public void AT17()
    {
        foreach ((string n, ControllerKind k) in Five)
            Contact(RalRun.Start("AT.17_E11_" + n, E("E11", k)).RunTo()).Save();
        LabSession off = E("E11", ControllerKind.ComputedTorque);
        off.Closed.AvoidObstacle = false;
        Contact(RalRun.Start("AT.17_E11_CT_avoid_off", off).RunTo()).Save();
    }

    private static RalRun Contact(RalRun r)
    {
        r.Extra["first_contact_s"] = r.S.FirstCollision == null ? null : r.S.FirstCollisionTimeS;
        r.Extra["first_contact"] = r.S.FirstCollision?.Describe();
        r.Extra["contact_mark_mm"] = r.S.FirstCollision == null ? null : RalRun.Mm(r.S.FirstCollision.At);
        return r;
    }

    [Fact(DisplayName = "RAL.AT.18 runs: stack with the five controllers")]
    public void AT18()
    {
        foreach ((string n, ControllerKind k) in Five)
            RalRun.Start("AT.18_E12_" + n, E("E12", k)).RunTo().Save(csv: false);
    }

    [Fact(DisplayName = "RAL.AT.19 runs: packing with the five controllers; belt at 200 mm/s")]
    public void AT19()
    {
        foreach ((string n, ControllerKind k) in Five)
        {
            RalRun r = Contact(RalRun.Start("AT.19_E13_" + n, E("E13", k)).RunTo());
            r.Extra["crate"] = r.S.Jam?.Describe(r.S.TimeS);
            r.Extra["plan_duration_s"] = ClosedLoopBuilder.PlanDurationS(r.S.Closed);
            r.Save(csv: false);
        }
        // Bilgi için (yargılanmaz): CT, görev çubuğunun süresiyle (⌈plan⌉ + 1 s).
        LabSession bar = E("E13", ControllerKind.ComputedTorque);
        TaskBarDuration(bar);
        RalRun info = Contact(RalRun.Start("AT.19_E13_CT_taskbar_duration_info", bar).RunTo());
        info.Extra["crate"] = info.S.Jam?.Describe(info.S.TimeS);
        info.Save(csv: false);
        LabSession fast = E("E13", ControllerKind.ComputedTorque);
        fast.Closed.BeltSpeedMps = 0.200;
        RalRun.Start("AT.19_E13_200mmps", fast).RunTo().Save(csv: false);
    }

    [Fact(DisplayName = "RAL.AT.20 runs: door with the five controllers; bell by hand; Dormand-Prince")]
    public void AT20()
    {
        foreach ((string n, ControllerKind k) in Five)
        {
            RalRun r = RalRun.Start("AT.20_E14_" + n, E("E14", k));
            double widest = 0.0;
            r.RunTo(each: x => widest = Math.Max(widest, x.S.Readout().DoorAngleRad));
            Door(r, widest).Save();
        }

        LabSession m = E("E14", ControllerKind.ComputedTorque);
        m.Closed.DoorAutoPressS = -1.0;   // "Zile ben basacağım": otomatik zil yok
        m.DurationS = 60.0;               // MainForm.ManualDoorRunS
        RalRun bell = RalRun.Start("AT.20_E14_CT_manual_bell", m);
        bell.RunTo(3.0);
        bool first = m.PressDoorButton();
        bell.Extra["press1"] = new { t = m.TimeS, accepted = first };
        bell.Note("bell pressed: " + (first ? "accepted" : "refused"));
        double maxDeg = 0.0;
        bell.RunTo(each: x =>
        {
            double deg = x.S.Readout().DoorAngleRad * 180 / Math.PI;
            maxDeg = Math.Max(maxDeg, deg);
            if (!x.Extra.ContainsKey("press2") && deg > 60.0)
            {
                bool second = x.S.PressDoorButton();
                x.Extra["press2"] = new { t = x.S.TimeS, door_deg = deg, accepted = second };
                x.Note("bell pressed again: " + (second ? "accepted" : "refused"));
            }
        });
        Door(bell, maxDeg * Math.PI / 180).Save(csv: false);

        LabSession dp = E("E14", ControllerKind.ComputedTorque);
        dp.Solver = SolverKind.DormandPrince;
        RalRun.Start("AT.20_E14_DormandPrince", dp).RunTo().Save(csv: false);
    }

    private static RalRun Door(RalRun r, double widestRad)
    {
        DoorTask? d = r.S.DoorTask;
        r.Extra["door_max_deg"] = widestRad * 180 / Math.PI;
        r.Extra["scene"] = d?.DescribeScene();
        r.Extra["cycles"] = d?.CompletedCycles;
        return r;
    }
}
