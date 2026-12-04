using System.Globalization;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Simulation;
using RobotArm.Simulation.Solvers;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Integration;

// OMX.IT.16–18: durma nedenleri ve ayar denetimi (OMX.F.9, F.17).
[Trait("Category", "Integration")]
public class StopIT
{
    private static readonly CultureInfo Tr = CultureInfo.GetCultureInfo("tr-TR");

    [Fact(DisplayName = "OMX.IT.16 Non-finite state")]
    public void OMX_IT_16_NonFiniteState()
    {
        // Test dublörü tesis: 0,5 s'den sonra türevler NaN olur (dış tork NaN).
        var plant = new OpenLoopSimulator(ArmParameters.Default(), GravityEnvironment.Orbit(), new Payload(0.0), new Rk4Solver())
        {
            StepSizeS = 0.0005,
            FrameTimeS = 0.0005,
        };
        plant.Reset(ArmState.AtRest(0.0, 0.0, 0.0, 0.0));
        plant.BeforeSolverStep = sim => { if (sim.TimeS >= 0.5 - 1e-12) sim.ExternalTorque[1] = double.NaN; };
        int steps = 0;
        while (!plant.IsStopped && steps < 4000) { plant.Step(); steps++; }
        double stopS = plant.TimeS;
        StopReason reason = plant.StopReason;
        string message = plant.StopMessage;
        int extra = 0;
        for (int k = 0; k < 10; k++) extra += plant.Step().Count; // durduktan sonra adım atılmaz

        plant.BeforeSolverStep = null;
        plant.ExternalTorque[1] = 0.0;
        plant.Reset(ArmState.AtRest(0.0, 0.0, 0.0, 0.0));
        int again = 0;
        for (int k = 0; k < 200; k++) again += plant.Step().Count;
        bool restarted = !plant.IsStopped && again == 200 && plant.State.ToVector().All(double.IsFinite);
        Write("OMX.IT.16",
            $"derivatives NaN from 0.5 s, h = 0.5 ms: stopped after {steps} steps at t = {F(stopS, "F4")} s " +
            $"({F((stopS - 0.5) * 1000, "F2")} ms after 0.5 s, limit one step = 0.5 ms), reason {reason}, message \"{message}\"",
            $"samples produced after the stop: {extra}; new run after Reset: {again} steps, finite and running = {restarted}",
            "note: the stop time is reported as the time of the run (last sample); the NaN message itself carries no time");
        Assert.Equal(StopReason.NotFinite, reason);
        Assert.True(Math.Abs(stopS - 0.5) <= 0.0005 + 1e-12);
        Assert.False(string.IsNullOrWhiteSpace(message));
        Assert.Equal(0, extra);
        Assert.True(restarted);
    }

    [Fact(DisplayName = "OMX.IT.17 Stops")]
    public void OMX_IT_17_Stops()
    {
        LabSession s1 = Omx.Session(x => x.DurationS = 2.0);
        Assert.Empty(s1.Reset());
        Omx.RunToEnd(s1);
        LabSession s6 = Omx.Session(x =>
        {
            x.Environment = GravityEnvironment.Orbit();
            x.Inputs[0].Amplitude = 10.0;
            x.InitialQRad[0] = Omx.Deg(-170.0);
            x.DurationS = 1.0;
        });
        Assert.Empty(s6.Reset());
        Omx.RunToEnd(s6);
        (int outside1, double worst1) = OutsideLimits(s1);
        (int outside6, double worst6) = OutsideLimits(s6);
        string csv = (outside1 > 0 ? Path.GetFileName(SaveCsv("OMX.IT.17_S1", s1)) + " " : "")
            + (outside6 > 0 ? Path.GetFileName(SaveCsv("OMX.IT.17_S6", s6)) : "");
        Write("OMX.IT.17",
            $"S1 Earth: stop reason {s1.StopReason} at {F(s1.TimeS, "F4")} s, \"{s1.StatusMessage}\"",
            $"S6: stop reason {s6.StopReason} at {F(s6.TimeS, "F4")} s, \"{s6.StatusMessage}\"",
            $"logged samples outside the joint limits: S1 {outside1} of {s1.History.Count}, S6 {outside6} of {s6.History.Count} " +
            $"(largest excess {F(Math.Max(worst1, worst6) * 1000, "F3")} mrad)" + (csv == "" ? "" : $"; CSV {csv.Trim()}"));
        Assert.Equal(StopReason.Floor, s1.StopReason);
        Assert.Equal(StopReason.JointLimit, s6.StopReason);
        Assert.Contains("Eklem 1", s6.StatusMessage);
        Assert.Equal(0, outside1 + outside6);
    }

    [Fact(DisplayName = "OMX.IT.18 Settings validation")]
    public void OMX_IT_18_SettingsValidation()
    {
        var cases = new (string Name, string Keyword, string Entered, Action<LabSession> Bad)[]
        {
            ("negative link mass", "Uzuv 2 kütlesi", "-0,1", s => s.Parameters.MassKg[1] = -0.1),
            ("payload 0.6 kg", "Yük kütlesi", "0,6", s => s.Payload.MassKg = 0.6),
            ("h = 0", "Adım boyu h", "0", s => s.StepSizeS = 0.0),
            ("h < 0", "Adım boyu h", "-0,5", s => s.StepSizeS = -0.0005),
            ("Ts not a multiple of h", "Ts", "2,2", s => { s.ClosedLoop = true; s.Closed.SamplePeriodS = 0.0022; }),
            ("initial angle outside the limits", "Eklem 2 başlangıç açısı", "114,592", s => s.InitialQRad[1] = 2.0),
        };
        var lines = new List<string>();
        int ok = 0;
        foreach (var c in cases)
        {
            LabSession s = Omx.Session();
            s.Advance(0.05); // koşmakta olan bir oturum
            double t = s.TimeS;
            int count = s.History.Count;
            double[] q = s.CurrentQRad();
            c.Bad(s);
            List<string> errors = Throws(s);
            string msg = string.Join(" ", errors);
            bool named = msg.Contains(c.Keyword), turkish = msg.IndexOfAny("çğıöşüÇĞİÖŞÜ".ToCharArray()) >= 0;
            bool unchanged = s.TimeS == t && s.History.Count == count && s.CurrentQRad().SequenceEqual(q);
            if (errors.Count > 0 && named && turkish && unchanged) ok++;
            lines.Add($"{c.Name}: \"{msg}\" - names the setting {named}, quotes the entered value {msg.Contains(c.Entered)}, " +
                $"Turkish {turkish}, run in use unchanged {unchanged}");
        }
        lines.Insert(0, $"{ok} of {cases.Length} invalid settings rejected with a Turkish message naming the setting, run unchanged");
        Write("OMX.IT.18", lines.ToArray());
        Assert.Equal(cases.Length, ok);
    }

    private static List<string> Throws(LabSession s)
    {
        CultureInfo saved = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = Tr;
        try { return s.Reset(); }
        finally { CultureInfo.CurrentCulture = saved; }
    }

    private static (int Count, double Worst) OutsideLimits(LabSession s)
    {
        int count = 0;
        double worst = 0.0;
        foreach (SimulationSample x in s.History)
        {
            double excess = 0.0;
            for (int i = 0; i < 4; i++)
                excess = Math.Max(excess, Math.Max(s.Parameters.LowerLimitRad[i] - x.Q[i], x.Q[i] - s.Parameters.UpperLimitRad[i]));
            if (excess > 0.0) { count++; worst = Math.Max(worst, excess); }
        }
        return (count, worst);
    }
}
