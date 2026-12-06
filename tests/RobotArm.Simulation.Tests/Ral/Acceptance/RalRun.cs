namespace RobotArm.Simulation.Tests.Ral.Acceptance;

using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

// RAL-TST 2.1, kabul testleri: ürünün çekirdeğiyle (legacy/updated-interface/RobotArmLab.Core) pencere olmadan bir koşu.
// Arayüzün yaptığını yapar: Başlat'ta Reset (doğrulama ve uygulanabilirlik mesajları), zamanlayıcının her tıkında Advance,
// uç izi ve mürekkep (ToolTrail.Append), ekrandaki okumalar (Readout). Ekranda görülen ama dışa aktarımda olmayan her
// şey (durum etiketi ve rengi, aşama, nesne okuması, çarpışma, mesajlar) değiştikçe zaman çizelgesine yazılır; koşu
// bitince CSV kaydet (RAL.F.48) ve bu gözlemler ral/csv/<ad>.csv ve <ad>.obs.json olur. Yargıyı tst/evaluate.py ve
// docs/test_raporu/araclar/ral_at.py verir.
internal sealed class RalRun
{
    public const double Tick = 0.01;   // simüle zamanda tık, s (arayüzün zamanlayıcısı 1×'te ≈ 15 ms)

    private readonly List<Dictionary<string, object?>> timeline = [];
    private string lastKey = "";

    public string Name { get; }
    public LabSession S { get; }
    public List<string> Errors { get; } = [];
    public ToolTrail Trail { get; } = new();
    public Dictionary<string, object?> Extra { get; } = [];
    public bool Started => Errors.Count == 0;

    private RalRun(string name, LabSession s)
    {
        Name = name;
        S = s;
    }

    // Başlat: Reset'in mesajları varsa koşu başlamaz (arayüz mesajı gösterir, hiçbir şey uygulanmaz).
    public static RalRun Start(string name, LabSession s)
    {
        var r = new RalRun(name, s);
        r.Errors.AddRange(s.Reset());
        r.Note();
        return r;
    }

    // Simüle zamanı until'e (ya da sona) kadar ilerletir; her tıktan sonra each çağrılır (canlı girişler için).
    public RalRun RunTo(double until = double.PositiveInfinity, Action<RalRun>? each = null)
    {
        while (Started && S.CanContinue && S.TimeS < until - 1e-9)
        {
            List<SimulationSample> fresh = S.Advance(Tick / S.SpeedFactor);
            Trail.Append(fresh, S.TaskStatus);
            Note();
            each?.Invoke(this);
        }
        return this;
    }

    // Ekrandaki okumalardan değişen olursa zaman çizelgesine bir satır.
    public void Note(string? evt = null)
    {
        LiveReadout r = S.Readout();
        string key = string.Join("|", r.Phase, r.BlockText, r.Status, Strip(r.StatusText), r.CollisionText, evt);
        if (key == lastKey && evt == null) return;
        lastKey = key;
        timeline.Add(new()
        {
            ["t"] = Math.Round(S.TimeS, 6),
            ["phase"] = r.Phase,
            ["block"] = r.BlockText,
            ["kind"] = r.Status.ToString(),
            ["status"] = r.StatusText,
            ["collision"] = r.CollisionText,
            ["gripper"] = Math.Round(r.GripperOpening, 4),
            ["push_arrow"] = r.PushForce != null,
            ["event"] = evt,
        });
    }

    // Sayılar (zaman, açı) her tıkta değişir; durum satırını yalnız sözcükleri değişince yeni sayarız.
    private static string Strip(string s) => new(s.Where(c => !char.IsDigit(c)).ToArray());

    // CSV kaydet ve gözlemleri yaz. csv: false ise yalnız gözlemler (dışa aktarılmayan koşular).
    public RalRun Save(bool csv = true)
    {
        if (csv && S.History.Count > 0) S.SaveCsv(RalLog.CsvPath(Name));
        LiveReadout r = S.Readout();
        ClosedLoopSettings c = S.Closed;
        RalLog.Observations(Name, new Dictionary<string, object?>
        {
            ["name"] = Name,
            ["started"] = Started,
            ["errors"] = Errors,
            ["settings"] = new Dictionary<string, object?>
            {
                ["closed_loop"] = S.ClosedLoop,
                ["controller"] = S.ClosedLoop ? LiveReadout.ShortControllerNames[(int)c.Controller] : "open loop",
                ["task"] = S.ClosedLoop ? c.Task.ToString() : "",
                ["duration_s"] = S.DurationS,
                ["speed"] = S.SpeedFactor,
                ["solver"] = S.Solver.ToString(),
                ["step_s"] = S.StepSizeS,
                ["sample_s"] = c.SamplePeriodS,
                ["gravity"] = S.Environment.GravityMps2,
                ["payload_kg"] = S.Payload.MassKg,
                ["controller_payload_kg"] = c.EstimatedPayloadKg,
                ["task_payload_oracle"] = c.TaskPayloadOracle,
                ["actuator"] = c.Actuator.ToString(),
                ["mode"] = S.Mode.ToString(),
            },
            ["status_message"] = S.StatusMessage,
            ["stopped"] = S.IsStopped,
            ["stop_reason"] = S.StopReason.ToString(),
            ["finished"] = S.IsFinished,
            ["t_end"] = S.TimeS,
            ["samples"] = S.History.Count,
            ["final"] = new Dictionary<string, object?>
            {
                ["phase"] = r.Phase,
                ["block"] = r.BlockText,
                ["kind"] = r.Status.ToString(),
                ["status"] = r.StatusText,
                ["collision"] = r.CollisionText,
                ["tool_mm"] = r.Tool == null ? null : new[] { 1000 * r.Tool.X, 1000 * r.Tool.Y, 1000 * r.Tool.Z },
                ["estimate_kg"] = r.EstimatedPayloadKg,
                ["gain_scale"] = r.GainScale,
                ["true_payload_kg"] = r.TruePayloadKg,
            },
            ["ink_strokes"] = Trail.Ink.Count(k => k.Count > 1),
            ["ink_points"] = Trail.Ink.Sum(k => k.Count),
            ["timeline"] = timeline,
            ["extra"] = Extra,
        });
        return this;
    }

    public static double[] Mm(Point3 p) => [1000 * p.X, 1000 * p.Y, 1000 * p.Z];
}
