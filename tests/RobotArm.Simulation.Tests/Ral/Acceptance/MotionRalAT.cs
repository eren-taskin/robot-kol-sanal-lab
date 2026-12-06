namespace RobotArm.Simulation.Tests.Ral.Acceptance;

using System.Globalization;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

// RAL-TST 2.1, kabul testleri AT.1–AT.5, AT.8–AT.10, AT.23, AT.24, AT.26, AT.29: koşular ve dışa aktarımlar.
// Bu testler yalnız koşuları yapar ve kaydeder; adımların yargısı docs/test_raporu/araclar/ral_at.py'dedir
// (tst/evaluate.py ile CSV'den). Bir koşu kurulamazsa (beklenmeyen bir hata) test düşer.

[Trait("Category", "RalAcceptance")]
public class RalAtMotionRuns
{
    private static LabSession E(string name, ControllerKind? controller = null)
    {
        LabSession s = RalExperiments.Open(name);
        if (controller is { } c) s.Closed.Controller = c;
        return s;
    }

    [Fact(DisplayName = "RAL.AT.1 runs: E5, presets, no-friction Earth and Moon, orbit with 10 N m")]
    public void AT01()
    {
        RalRun.Start("AT.1_E5", E("E5")).RunTo().Save();
        RalLog.Observations("AT.1_presets", GravityEnvironment.Presets().Select(p => new { name = p.Name, g = p.GravityMps2 }).ToList());
        foreach (GravityEnvironment env in new[] { GravityEnvironment.Earth(), GravityEnvironment.Moon() })
        {
            LabSession s = E("E5");
            s.Parameters.ViscousFrictionNmsPerRad = 0.0;
            s.Parameters.CoulombFrictionNm = 0.0;
            s.Environment = env;
            RalRun.Start("AT.1_E5_nofriction_" + (env.GravityMps2 > 5 ? "Earth" : "Moon"), s).RunTo().Save();
        }
        var d = new LabSession { Environment = GravityEnvironment.Orbit(), DurationS = 0.5 };   // Varsayılana dön, yörünge
        d.Inputs[0].Shape = InputShape.Constant;
        d.Inputs[0].Amplitude = 10.0;
        RalRun.Start("AT.1_orbit_10Nm", d).RunTo().Save();
    }

    [Fact(DisplayName = "RAL.AT.2 runs: 12 V on the base; motor model with a 0.5 ms step")]
    public void AT02()
    {
        var v = new LabSession { Mode = InputMode.Voltage, Environment = GravityEnvironment.Orbit(), StepSizeS = 0.0002, DurationS = 3.0 };
        foreach (JointInput u in v.Inputs) { u.Shape = InputShape.Constant; u.Amplitude = 0.0; }
        v.Inputs[0].Amplitude = 12.0;
        RalRun.Start("AT.2_voltage_12V", v).RunTo().Save();

        LabSession c = E("E1");
        c.Closed.Actuator = ActuatorKind.Motor;
        c.StepSizeS = 0.0005;
        RalRun.Start("AT.2_closed_motor_0.5ms", c).RunTo().Save(csv: false);

        var o = new LabSession { Mode = InputMode.Voltage, StepSizeS = 0.0005, DurationS = 1.0 };
        RalRun.Start("AT.2_open_motor_0.5ms", o).RunTo().Save(csv: false);
    }

    [Fact(DisplayName = "RAL.AT.3/AT.4/AT.5/AT.8 runs: E1 and E2 with the PID and super-twisting; unknown payload")]
    public void AT03to08()
    {
        RalRun.Start("AT.3_E1_PID", E("E1", ControllerKind.Pid)).RunTo().Save();
        RalRun.Start("AT.4_E2_PID", E("E2", ControllerKind.Pid)).RunTo().Save();
        LabSession p = E("E1", ControllerKind.Pid);
        p.Payload = new Payload(0.3);
        p.Closed.EstimatedPayloadKg = 0.0;
        RalRun.Start("AT.5_E1_PID_0.3-0", p).RunTo().Save();
        LabSession ct = E("E1", ControllerKind.ComputedTorque);
        ct.Payload = new Payload(0.0);
        ct.Closed.EstimatedPayloadKg = 0.3;
        RalRun.Start("AT.5_E1_CT_0-0.3", ct).RunTo().Save();
        RalRun.Start("AT.8_E1_STSMC", E("E1", ControllerKind.SuperTwisting)).RunTo().Save();
        RalRun.Start("AT.8_E2_STSMC", E("E2", ControllerKind.SuperTwisting)).RunTo().Save();
    }

    [Fact(DisplayName = "RAL.AT.9 run: PD+G with the gravity feed-forward cleared at 4 s and ticked at 6 s")]
    public void AT09()
    {
        LabSession s = E("E1", ControllerKind.PdGravity);
        s.DurationS = 8.0;
        RalRun r = RalRun.Start("AT.9_E1_PDG_toggle", s);
        r.RunTo(4.0);
        s.GravityFeedForward = false;
        r.Extra["off_s"] = s.TimeS;
        r.Note("feed-forward cleared");
        r.RunTo(6.0);
        s.GravityFeedForward = true;
        r.Extra["on_s"] = s.TimeS;
        r.Note("feed-forward ticked");
        r.RunTo().Save();
    }

    [Fact(DisplayName = "RAL.AT.10 runs: E3 with CT and PID; push button at 3 s")]
    public void AT10()
    {
        foreach ((string n, ControllerKind k) in new[] { ("CT", ControllerKind.ComputedTorque), ("PID", ControllerKind.Pid) })
        {
            RalRun r = RalRun.Start("AT.10_E3_" + n, E("E3", k));
            r.Extra["push_s"] = r.S.Closed.PushTimeS;
            r.RunTo().Save();
        }
        LabSession b = E("E3", ControllerKind.ComputedTorque);
        b.Closed.PushEnabled = false;
        RalRun button = RalRun.Start("AT.10_E3_CT_button", b);
        button.RunTo(3.0);
        b.Push();
        button.Extra["push_s"] = b.TimeS;
        button.Note("push button");
        button.RunTo().Save();
    }

    [Fact(DisplayName = "RAL.AT.23 run: E1 with CT exported in the invariant and the Turkish region")]
    public void AT23()
    {
        RalRun r = RalRun.Start("AT.23_E1_CT", E("E1", ControllerKind.ComputedTorque)).RunTo().Save();
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("tr-TR");
            r.S.SaveCsv(RalLog.CsvPath("AT.23_E1_CT_trTR"));
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact(DisplayName = "RAL.AT.24 runs: E1 with PID and encoder noise, twice, at 4x with two pauses, and seed 2")]
    public void AT24()
    {
        LabSession Setup(int seed)
        {
            LabSession s = E("E1", ControllerKind.Pid);
            s.Closed.Sensor = SensorKind.Encoder;
            s.Closed.NoiseStdDevRad = 0.001;
            s.Closed.NoiseSeed = seed;
            return s;
        }
        RalRun.Start("AT.24_run1", Setup(1)).RunTo().Save();
        RalRun.Start("AT.24_run2", Setup(1)).RunTo().Save();

        // 4×, arayüzün zamanlayıcısı gibi düzensiz duvar saati tıklarıyla, iki duraklatmayla (zamanlayıcı durur, saat yeniden başlar).
        LabSession f = Setup(1);
        f.SpeedFactor = 4.0;
        RalRun r = RalRun.Start("AT.24_run3_4x_paused", f);
        var rng = new Random(445);
        int pauses = 0;
        while (f.CanContinue)
        {
            f.Advance(0.010 + 0.025 * rng.NextDouble());
            if ((pauses == 0 && f.TimeS >= 1.0) || (pauses == 1 && f.TimeS >= 2.0))
            {
                pauses++;
                r.Note($"pause {pauses} at t = {f.TimeS:0.000} s; resumed");
            }
        }
        r.Extra["pauses"] = pauses;
        r.Note();
        r.Save();
        RalRun.Start("AT.24_run4_seed2", Setup(2)).RunTo().Save();
    }

    [Fact(DisplayName = "RAL.AT.26 run: comparison of the six controllers on E1")]
    public void AT26()
    {
        LabSession s = E("E1");
        List<ComparisonResult> rows = s.CompareControllers(Enum.GetValues<ControllerKind>().ToList());
        using (var w = new StreamWriter(RalLog.CsvPath("AT.26_comparison")))
            ComparisonCsv.Write(rows, w);
        RalLog.Observations("AT.26_comparison", rows.Select(r => new
        {
            name = r.Name,
            values = r.Metrics == null ? null : ComparisonCsv.Values(r.Metrics),
            rms = r.Metrics?.RmsErrorRad,
            tool_error_points = r.ToolErrorMm.Count,
        }).ToList());
    }

    [Fact(DisplayName = "RAL.AT.29 runs: E1 with PS-STSMC, fuzzy off and on, 0.3/0 and 0/0.3 kg")]
    public void AT29()
    {
        foreach (bool fuzzy in new[] { false, true })
            foreach ((double arm, double model) in new[] { (0.3, 0.0), (0.0, 0.3) })
            {
                LabSession s = E("E1", ControllerKind.PayloadSignature);
                s.Payload = new Payload(arm);
                s.Closed.EstimatedPayloadKg = model;
                s.Closed.PayloadSignature.FuzzyEnabled = fuzzy;
                RalRun r = RalRun.Start($"AT.29_E1_PS_{(fuzzy ? "fuzzy" : "nofuzzy")}_{arm:0.0}-{model:0.0}", s);
                var shown = new List<double[]>();
                r.RunTo(each: x =>
                {
                    LiveReadout o = x.S.Readout();
                    shown.Add([Math.Round(x.S.TimeS, 4), o.EstimatedPayloadKg, o.TruePayloadKg]);
                });
                r.Extra["estimate_shown"] = shown;   // [t, m^ shown, payload the arm carries shown]
                r.Extra["estimate_min"] = s.History.Min(h => h.EstimatedPayloadKg);
                r.Extra["estimate_max"] = s.History.Max(h => h.EstimatedPayloadKg);
                r.Extra["estimate_series"] = s.History.Where((_, i) => i % 4 == 0).Select(h => new[] { h.TimeS, h.EstimatedPayloadKg }).ToList();
                r.Save();
            }
    }
}
