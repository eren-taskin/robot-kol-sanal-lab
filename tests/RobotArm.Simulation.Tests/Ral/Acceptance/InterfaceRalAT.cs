namespace RobotArm.Simulation.Tests.Ral.Acceptance;

using System.Diagnostics;
using System.Globalization;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

// RAL-TST 2.1, kabul testleri AT.11, AT.21, AT.22, AT.25, AT.27: arayüzün çekirdekle yaptığı (zamanlayıcı, doğrulama,
// dosyalar, koşu durumları, okumalar). Ekranda bakılması gerekenler raporda "gösterimle" kalır. Yargı ral_at.py'de.

[Trait("Category", "RalAcceptance")]
public class RalAtInterfaceRuns
{
    [Fact(DisplayName = "RAL.AT.21 runs: edge values, wrong values, block out of reach")]
    public void AT21()
    {
        double deg = Math.PI / 180;
        var edges = new List<(string Field, string Value, Action<LabSession> Set)>
        {
            ("d1", "0 mm", s => s.Parameters.D1M = 0.0), ("d1", "300 mm", s => s.Parameters.D1M = 0.300),
            ("a2x", "0 mm", s => s.Parameters.A2xM = 0.0), ("a2x", "300 mm", s => s.Parameters.A2xM = 0.300),
            ("a2z", "0 mm", s => s.Parameters.A2zM = 0.0), ("a2z", "300 mm", s => s.Parameters.A2zM = 0.300),
            ("L3", "10 mm", s => s.Parameters.L3M = 0.010), ("L3", "500 mm", s => s.Parameters.L3M = 0.500),
            ("L4", "10 mm", s => s.Parameters.L4M = 0.010), ("L4", "500 mm", s => s.Parameters.L4M = 0.500),
            ("N", "1", s => s.Parameters.GearRatio = 1.0), ("N", "1000", s => s.Parameters.GearRatio = 1000.0),
            ("tau_max", "0.1 N m", s => s.Parameters.TorqueLimitNm = 0.1), ("tau_max", "20 N m", s => s.Parameters.TorqueLimitNm = 20.0),
            ("Jm", "0", s => s.Parameters.RotorInertiaKgM2 = 0.0), ("Jm", "1e-5 kg m2", s => s.Parameters.RotorInertiaKgM2 = 1e-5),
            ("fv", "0", s => s.Parameters.ViscousFrictionNmsPerRad = 0.0), ("fv", "1 N m s/rad", s => s.Parameters.ViscousFrictionNmsPerRad = 1.0),
            ("fc", "0", s => s.Parameters.CoulombFrictionNm = 0.0), ("fc", "1 N m", s => s.Parameters.CoulombFrictionNm = 1.0),
            ("omega_s", "0.01 rad/s", s => s.Parameters.FrictionSmoothingRadPerS = 0.01), ("omega_s", "10 rad/s", s => s.Parameters.FrictionSmoothingRadPerS = 10.0),
            ("g", "0", s => s.Environment = new GravityEnvironment("g", 0.0)), ("g", "100 m/s2", s => s.Environment = new GravityEnvironment("g", 100.0)),
            ("mp", "0", s => s.Payload = new Payload(0.0)), ("mp", "0.5 kg", s => s.Payload = new Payload(0.5)),
            ("Nenc", "16", s => Encoder(s, 16)), ("Nenc", "65536", s => Encoder(s, 65536)),
            ("sigma_n", "0", s => Encoder(s, 4096, 0.0)), ("sigma_n", "10 mrad", s => Encoder(s, 4096, 0.010)),
        };
        for (int i = 0; i < 4; i++)
        {
            int j = i;
            edges.Add(($"m{j + 1}", "1 g", s => s.Parameters.MassKg[j] = 0.001));
            edges.Add(($"m{j + 1}", "2000 g", s => s.Parameters.MassKg[j] = 2.0));
            edges.Add(($"q{j + 1} range", "-180 to 180 deg", s => { s.Parameters.LowerLimitRad[j] = -180 * deg; s.Parameters.UpperLimitRad[j] = 180 * deg; }));
        }
        var rows = edges.Select(e =>
        {
            var s = new LabSession();
            e.Set(s);
            List<string> m = s.Reset();
            return new { field = e.Field, value = e.Value, accepted = m.Count == 0, messages = m };
        }).ToList();
        RalLog.Observations("AT.21_edges", rows);

        LabSession heavy = new();
        heavy.Parameters.MassKg[1] = 3.0;
        RalRun.Start("AT.21_body_mass_3000g", heavy).Save(csv: false);
        LabSession ts = RalExperiments.Open("E1");
        ts.Closed.SamplePeriodS = 0.0021;
        RalRun.Start("AT.21_Ts_2.1ms_h_0.5ms", ts).Save(csv: false);
        LabSession low = new() { InitialQRad = [0.0, 1.0, 0.5, 0.5] };
        RalRun r = RalRun.Start("AT.21_start_pose_below_table", low);
        r.Extra["start_tool_mm"] = RalRun.Mm(ForwardKinematics.ToolPosition(low.Parameters, [0.0, 1.0, 0.5, 0.5]));
        r.Save(csv: false);
        LabSession far = RalExperiments.Open("E8");
        far.Closed.BlockStartXM = 0.300;
        far.Closed.BlockStartYM = 0.100;
        RalRun.Start("AT.21_block_300_100", far).Save(csv: false);
    }

    // Sunum adımının koşu süresi: adım süresi vermezse ApplyTo görev çubuğunun süresini (⌈plan⌉ + 1 s) koyar.
    private static double RunTime(PresentationStep p)
    {
        var s = new LabSession();
        p.ApplyTo(s);
        return s.DurationS;
    }

    private static void Encoder(LabSession s, int counts, double noise = 0.0)
    {
        s.ClosedLoop = true;
        s.Closed.Sensor = SensorKind.Encoder;
        s.Closed.EncoderCounts = counts;
        s.Closed.NoiseStdDevRad = noise;
    }

    [Fact(DisplayName = "RAL.AT.22 runs: save and open the changed configuration in both regions; broken files")]
    public void AT22()
    {
        var result = new Dictionary<string, object?>();
        foreach (string region in new[] { "invariant", "tr-TR" })
        {
            CultureInfo before = CultureInfo.CurrentCulture;
            try
            {
                CultureInfo.CurrentCulture = region == "tr-TR" ? CultureInfo.GetCultureInfo("tr-TR") : CultureInfo.InvariantCulture;
                var s = new LabSession();
                s.ClosedLoop = true;
                s.Closed.Task = TaskKind.Stack;
                s.Closed.Controller = ControllerKind.Pid;
                s.SpeedFactor = 2.0;
                s.Parameters.MassKg[1] = 0.140;
                s.Closed.NoiseSeed = 7;
                s.DurationS = 27.0;
                string text = RalExperiments.Save(s);
                string file = Path.Combine(RalLog.CsvFolder, $"AT.22_config_{region}.json");
                File.WriteAllText(file, text);
                var loaded = new LabSession();   // Varsayılana dön, Deney aç
                string msg = ScenarioFile.Load(new StringReader(File.ReadAllText(file)), loaded);
                result[region] = new
                {
                    file = Path.GetFileName(file),
                    message = msg,
                    same_when_saved_again = RalExperiments.Save(loaded) == text,
                    speed = loaded.SpeedFactor,
                    body2_kg = loaded.Parameters.MassKg[1],
                    seed = loaded.Closed.NoiseSeed,
                    controller = loaded.Closed.Controller.ToString(),
                    task = loaded.Closed.Task.ToString(),
                };
            }
            finally
            {
                CultureInfo.CurrentCulture = before;
            }
        }
        var broken = new List<object>();
        foreach (string f in new[] { "not_json", "missing_value", "mass_3kg", "version_99" })
        {
            LabSession s = RalExperiments.Open("E1");
            string before = RalExperiments.Save(s);
            string msg = ScenarioFile.Load(new StringReader(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "tst", "broken", f + ".json"))), s);
            broken.Add(new { file = f + ".json", message = msg, unchanged = RalExperiments.Save(s) == before });
        }
        result["broken"] = broken;
        RalLog.Observations("AT.22_files", result);
    }

    [Fact(DisplayName = "RAL.AT.25 runs: run states, pause and reset")]
    public void AT25()
    {
        LabSession s = RalExperiments.Open("E8");
        s.Closed.Controller = ControllerKind.ComputedTorque;
        RalRun r = RalRun.Start("AT.25_E8_CT", s);
        r.RunTo(3.0);
        LiveReadout a = s.Readout();
        Thread.Sleep(5000);   // Duraklat: zamanlayıcı durur; 5 s sonra yeniden okunur
        LiveReadout b = s.Readout();
        r.Extra["paused"] = new
        {
            t1 = a.TimeS, t2 = b.TimeS, tool1 = RalRun.Mm(a.Tool), tool2 = RalRun.Mm(b.Tool),
            status1 = a.StatusText, status2 = b.StatusText, kind = b.Status.ToString(),
            equal = a.TimeS == b.TimeS && a.Tool.X == b.Tool.X && a.Tool.Y == b.Tool.Y && a.Tool.Z == b.Tool.Z && a.StatusText == b.StatusText,
        };
        r.Note("paused 5 s, resumed");
        r.RunTo();
        int before = s.History.Count;
        List<string> e = s.Reset();   // Sıfırla
        r.Note("Sıfırla");
        r.Extra["reset"] = new { samples_before = before, samples_after = s.History.Count, messages = e, status = s.Readout().StatusText };
        r.Save(csv: false);
    }

    [Fact(DisplayName = "RAL.AT.27 runs: tool reading at q = 0; presentation script")]
    public void AT27()
    {
        var s = new LabSession();
        LiveReadout r = s.Readout();
        List<PresentationStep> steps = PresentationScript.Default();
        RalLog.Observations("AT.27_readings", new
        {
            q0_tool_mm = RalRun.Mm(r.Tool),
            q0_status = r.StatusText,
            q0_kind = r.Status.ToString(),
            presentation = steps.Select(p => new
            {
                title = p.Title, caption = p.Caption, text_chars = p.Text.Length, duration_s = RunTime(p), speed = p.Speed,
                task = p.Task.ToString(), events = p.Events.Select(x => new { t = x.TimeS, kind = x.Kind.ToString() }).ToList(),
            }).ToList(),
        });
    }
}

// RAL.AT.11: gerçek zaman. MainForm'un zamanlayıcısı (30 ms) gibi: her tıkta geçen duvar saati kadar Advance, uç izi ve
// okumalar; ekrandaki zaman alanı session.TimeS'tir. Yeniden çizim sayısı ekran kaydı ister (gösterimle).
[Trait("Category", "RalAcceptance")]
[Collection("RalSerial")]
public class RalAt11RealTimeRuns
{
    [Fact(DisplayName = "RAL.AT.11 runs: E8 with CT, 60 s, at 1x, 0.25x and 4x against the wall clock")]
    public void AT11()
    {
        var parts = new List<object>();
        foreach ((double speed, double wallS) in new[] { (1.0, 61.0), (0.25, 20.5), (4.0, 20.5) })
        {
            LabSession s = RalExperiments.Open("E8");
            s.Closed.Controller = ControllerKind.ComputedTorque;
            s.DurationS = 60.0;
            s.SpeedFactor = speed;
            Assert.Empty(s.Reset());
            var trail = new ToolTrail();
            var wall = Stopwatch.StartNew();
            var clock = Stopwatch.StartNew();
            var points = new List<double[]>();
            int ticks = 0;
            double nextMark = 1.0;
            while (s.CanContinue && wall.Elapsed.TotalSeconds < wallS)
            {
                Thread.Sleep(30);
                double dt = clock.Elapsed.TotalSeconds;
                clock.Restart();
                trail.Append(s.Advance(dt), s.TaskStatus);
                s.Readout();
                ticks++;
                double w = wall.Elapsed.TotalSeconds;
                if (w >= nextMark)
                {
                    points.Add([Math.Round(w, 4), Math.Round(s.TimeS, 4)]);
                    nextMark += 1.0;
                }
            }
            parts.Add(new { speed, wall_s = wall.Elapsed.TotalSeconds, sim_s = s.TimeS, finished = s.IsFinished, ticks, points });
        }
        RalLog.Observations("AT.11_realtime", parts);
    }
}
