using System;
using System.Collections.Generic;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests.Experiments;

/// <summary>
/// Bir senaryoyu bir kontrolcüyle LabSession'da baştan sona koşturur ve ölçütleri hesaplar. Oturum 10 ms'lik
/// adımlarla ilerler; her adımdan sonra canlı çarpışma denetimi ve görevin durumu okunur. "Görevden yük bilgisi
/// (yalnız test)" ayarı hep kapalıdır: kontrolcü taşınan nesnenin kütlesini bilmez.
/// </summary>
public static class ExperimentRunner
{
    private const double StepS = 0.01;

    /// <summary>Senaryoyu kontrolcüyle koşturur.</summary>
    public static ExperimentRow Run(Scenario scenario, ControllerVariant v)
    {
        LabSession s = new LabSession();
        scenario.Configure(s);
        s.Closed.Controller = v.Kind;
        s.Closed.TaskPayloadOracle = false;
        s.Closed.PayloadSignature.FuzzyEnabled = v.Fuzzy;
        s.Closed.PayloadSignature.StartAtMax = v.StartAtMax;
        s.SpeedFactor = 1.0;
        ExperimentRow r = new ExperimentRow { Group = scenario.Group, Scenario = scenario.Name, Controller = v.Label, DurationS = s.DurationS };
        List<string> errors = s.Reset();
        if (errors.Count > 0)
        {
            r.StopS = 0.0;
            r.StopReason = string.Join(" ", errors);
            return r;
        }
        TaskTrace trace = Advance(s, r);
        FillMetrics(s, scenario, v, r);
        r.Completed = TaskOutcome.Completed(s, trace, out r.Outcome) && !r.Stopped;
        string what = r.Outcome;
        r.Outcome = r.Stopped ? "durdu" + (what.Length > 0 ? "; " + what : "") : what.Length > 0 ? what : "hareket bitti";
        return r;
    }

    // Koşuyu sonuna dek ilerletir; çarpışma sayısını ve görevin ara durumlarını toplar.
    private static TaskTrace Advance(LabSession s, ExperimentRow r)
    {
        TaskTrace trace = new TaskTrace();
        bool colliding = false;
        while (s.CanContinue)
        {
            s.Advance(StepS);
            bool now = s.Collision != null;
            if (now && !colliding)
                r.Collisions++;
            colliding = now;
            trace.Observe(s);
        }
        if (s.FirstCollision != null)
        {
            r.FirstCollision = s.FirstCollision.Describe();
            r.FirstCollisionS = s.FirstCollisionTimeS;
        }
        if (s.IsStopped)
        {
            r.StopS = s.TimeS;
            r.StopReason = s.StatusMessage;
        }
        return trace;
    }

    // Eklem ve tutucu hataları, tork ölçütleri ve PS-STSMC kestirimi.
    private static void FillMetrics(LabSession s, Scenario scenario, ControllerVariant v, ExperimentRow r)
    {
        List<SimulationSample> h = s.History;
        ControlMetrics m = ControlMetrics.Compute(h, s.Parameters, s.Parameters.TorqueLimitNm, ControlMetrics.DefaultSettlingBandRad);
        r.MaxJointErrorRad = m.MaxErrorRad;
        r.FinalToolErrorMm = m.FinalToolErrorMm;
        r.TorqueSquaredIntegral = m.TorqueSquaredIntegral;
        r.SaturationS = m.SaturationTimeS;
        r.MeanAbsDeltaTauNm = MeanAbsDeltaTau(h, s.Closed.SamplePeriodS);
        if (!double.IsNaN(scenario.TaskMetricFromS))
        {
            double worst = double.NaN;   // koşu ölçütün başlangıcından önce durduysa ölçüt yok
            foreach (SimulationSample x in h)
            {
                if (x.TimeS >= scenario.TaskMetricFromS && x.QRef != null)
                    worst = double.IsNaN(worst) ? ControlMetrics.ToolErrorMm(s.Parameters, x) : Math.Max(worst, ControlMetrics.ToolErrorMm(s.Parameters, x));
            }
            r.TaskToolErrorMm = worst;
        }
        if (v.IsPayloadSignature)
            EstimateMetrics(h, r);
    }

    /// <summary>Ortalama |Δτ|: Σ_k Σ_i |τ_cmd,i(k) − τ_cmd,i(k−1)| / (4·N), N = son an / Ts denetim örneği.</summary>
    public static double MeanAbsDeltaTau(List<SimulationSample> h, double samplePeriodS)
    {
        double sum = 0.0;
        for (int n = 1; n < h.Count; n++)
        {
            if (h[n].TauCommand == null || h[n - 1].TauCommand == null)
                continue;
            for (int i = 0; i < 4; i++)
                sum += Math.Abs(h[n].TauCommand[i] - h[n - 1].TauCommand[i]);
        }
        double controlSamples = Math.Max(1.0, Math.Round(h[h.Count - 1].TimeS / samplePeriodS));
        return sum / (4.0 * controlSamples);
    }

    // m̂'nin %5 bandına kalıcı girme süresi ve son değeri. Bant: gerçek yükün en büyüğü ile m̂(0)'ın büyüğünün %5'i.
    // Süre, m̂(0) baştan bandın dışındaysa t = 0'dan, değilse gerçek yükün ilk değiştiği andan ölçülür; m̂'nin bu andan
    // sonra bandın içine girip gerçek yük yeniden değişene (ya da koşu bitene) dek çıkmadığı ilk an alınır.
    private static void EstimateMetrics(List<SimulationSample> h, ExperimentRow r)
    {
        double est0 = h[0].EstimatedPayloadKg, true0 = h[0].PayloadKg, maxTrue = 0.0;
        foreach (SimulationSample x in h)
            maxTrue = Math.Max(maxTrue, x.PayloadKg);
        double band = 0.05 * Math.Max(maxTrue, double.IsNaN(est0) ? 0.0 : est0);
        r.EstimateFinalKg = h[h.Count - 1].EstimatedPayloadKg;
        int start = 0;
        if (!double.IsNaN(est0) && Math.Abs(est0 - true0) <= band)
        {
            start = -1;
            for (int n = 1; n < h.Count && start < 0; n++)
            {
                if (Math.Abs(h[n].PayloadKg - true0) > 1e-12)
                    start = n;
            }
        }
        if (start >= 0)
            r.EstimateSettleS = SettleTime(h, start, band);
    }

    // start'tan sonra m̂'nin bandın içinde kaldığı (gerçek yük değişene ya da koşu bitene dek) ilk an, start'tan ölçülü, s.
    private static double SettleTime(List<SimulationSample> h, int start, double band)
    {
        double load = h[start].PayloadKg, entry = double.NaN;
        for (int n = start; n < h.Count && Math.Abs(h[n].PayloadKg - load) <= 1e-12; n++)
        {
            bool inside = Math.Abs(h[n].EstimatedPayloadKg - h[n].PayloadKg) <= band;
            if (inside && double.IsNaN(entry))
                entry = h[n].TimeS;
            else if (!inside)
                entry = double.NaN;
        }
        return double.IsNaN(entry) ? double.NaN : entry - h[start].TimeS;
    }
}
