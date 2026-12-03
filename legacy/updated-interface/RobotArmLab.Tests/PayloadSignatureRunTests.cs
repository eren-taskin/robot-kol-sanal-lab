using System;
using RobotArmLab.Core.Controllers;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;

namespace RobotArmLab.Tests;

/// <summary>
/// RAL.IT.28, PS-STSMC'nin kapalı çevrim koşuları. Referans hareket RAL-NMP'deki gibidir: q0 = [0, −0,6, 0,3, 0,6] rad,
/// 2 s'lik beşinci derece eğriyle [0,5, −0,2, 0,2, 0,8] rad'a, RK4 h = 0,5 ms, Ts = 2 ms.
/// </summary>
public class PayloadSignatureRunTests
{
    [Theory(DisplayName = "RAL.IT.28: referans hareket (Dünya, 3 s), yanlış modelle başlayınca yükü öğrenir")]
    [InlineData(0.3, 0.0)]
    [InlineData(0.0, 0.3)]
    public void RAL_IT_28_ReferenceMoveLearnsThePayload(double armKg, double modelKg)
    {
        LabSession s = ReferenceMove(armKg, modelKg, 3.0, 9.81, true);
        RunToEnd(s);
        Assert.False(s.IsStopped, s.StatusMessage);
        double tool = ControlMetrics.ToolErrorMm(s.Parameters, s.History[s.History.Count - 1]);
        Assert.True(tool <= 0.5, $"final tool error {tool:F3} mm");
        foreach (SimulationSample x in s.History)
            if (x.TimeS >= 1.0)
                Assert.True(Math.Abs(x.EstimatedPayloadKg - armKg) <= 0.03, $"m̂ = {x.EstimatedPayloadKg:F4} kg at t = {x.TimeS:F3} s");
    }

    [Fact(DisplayName = "RAL.IT.28: yörüngede (g = 0) hareketsiz kol, m̂ değişmez")]
    public void RAL_IT_28_EstimateHoldsAtRestInOrbit()
    {
        LabSession s = ReferenceMove(0.3, 0.1, 2.0, 0.0, true);
        s.Closed.TargetQRad = (double[])s.InitialQRad.Clone();   // referans sabit: kol kıpırdamaz
        Assert.Empty(s.Reset());
        RunToEnd(s);
        Assert.False(s.IsStopped, s.StatusMessage);
        foreach (SimulationSample x in s.History)
            Assert.Equal(0.1, x.EstimatedPayloadKg);
    }

    [Fact(DisplayName = "RAL.IT.28: kapı görevi, m̂ 0'da kalır (≤ 0,01 kg)")]
    public void RAL_IT_28_DoorForcesAreNotMistakenForPayload()
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Door;
        s.Closed.Controller = ControllerKind.PayloadSignature;
        s.Closed.DoorAutoPressS = 1.0;
        s.DurationS = ClosedLoopBuilder.PlanDurationS(s.Closed);
        Assert.Empty(s.Reset());
        double worst = 0.0;
        while (s.CanContinue)
            foreach (SimulationSample x in s.Advance(LabSession.MaxWallClockPerCallS))
                worst = Math.Max(worst, x.EstimatedPayloadKg);
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.Equal(1, s.DoorTask.CompletedCycles);
        Assert.True(worst <= 0.01, $"m̂ rose to {worst:F4} kg");
    }

    [Fact(DisplayName = "RAL.IT.28: bulanık açık / kapalı (kol 0,3 / model 0, 6 s)")]
    public void RAL_IT_28_FuzzySupervisorCalmsTheSteadyState()
    {
        double[] on = Measures(ReferenceMove(0.3, 0.0, 6.0, 9.81, true));
        double[] off = Measures(ReferenceMove(0.3, 0.0, 6.0, 9.81, false));
        string text = $"after 3 s {on[0]:E2} / {off[0]:E2} rad, mean |Δτ| {on[1]:E2} / {off[1]:E2} N·m, peak {on[2]:E3} / {off[2]:E3} rad";
        Assert.True(on[0] < off[0], text);
        Assert.True(on[1] < off[1], text);
        Assert.True(on[2] <= 1.1 * off[2], text);
    }

    [Fact(DisplayName = "RAL.IT.28: canlı okuma m̂, γ ve gerçek yükü verir; durum etiketinde PS-STSMC yazar")]
    public void RAL_IT_28_ReadoutShowsTheEstimate()
    {
        Assert.Equal(ClosedLoopBuilder.DisplayNames().Length, LiveReadout.ShortControllerNames.Length);
        LabSession s = ReferenceMove(0.3, 0.0, 3.0, 9.81, true);
        LiveReadout start = s.Readout();
        Assert.Equal(0.0, start.EstimatedPayloadKg);   // ayarlardaki tahmini yükten başlar
        Assert.Equal(1.0, start.GainScale);
        Assert.Contains("PS-STSMC", start.StatusText);
        RunToEnd(s);
        LiveReadout r = s.Readout();
        Assert.Equal(0.3, r.TruePayloadKg);
        Assert.InRange(r.EstimatedPayloadKg, 0.27, 0.33);
        Assert.InRange(r.GainScale, FuzzyGainSupervisor.LowScale, FuzzyGainSupervisor.FullScale);
        s.Closed.Controller = ControllerKind.SuperTwisting;   // yükü kestirmeyen kontrolcüde kutu boş kalır
        Assert.Empty(s.Reset());
        Assert.True(double.IsNaN(s.Readout().EstimatedPayloadKg));
        Assert.True(double.IsNaN(s.History[0].EstimatedPayloadKg));
    }

    // Koşar ve verir: [3 s sonrası en büyük eklem hatası (rad), ortalama |Δτ| (N·m; denetim örneği ve eklem başına),
    // tepe eklem hatası (rad)].
    private static double[] Measures(LabSession s)
    {
        RunToEnd(s);
        Assert.False(s.IsStopped, s.StatusMessage);
        double late = 0.0, peak = 0.0, variation = 0.0;
        for (int n = 0; n < s.History.Count; n++)
        {
            SimulationSample x = s.History[n];
            for (int i = 0; i < 4; i++)
            {
                double e = Math.Abs(x.QRef[i] - x.Q[i]);
                peak = Math.Max(peak, e);
                if (x.TimeS >= 3.0)
                    late = Math.Max(late, e);
                if (n > 0)
                    variation += Math.Abs(x.TauCommand[i] - s.History[n - 1].TauCommand[i]);
            }
        }
        double samples = Math.Round(s.TimeS / s.Closed.SamplePeriodS);
        return new double[] { late, variation / (4.0 * samples), peak };
    }

    private static LabSession ReferenceMove(double armKg, double modelKg, double durationS, double gravity, bool fuzzy)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Controller = ControllerKind.PayloadSignature;
        s.Closed.Task = TaskKind.JointQuintic;
        s.InitialQRad = new double[] { 0.0, -0.6, 0.3, 0.6 };
        s.DurationS = durationS;
        s.Payload = new Payload(armKg);
        s.Closed.EstimatedPayloadKg = modelKg;
        s.Environment = new GravityEnvironment("g", gravity);
        s.Closed.PayloadSignature.FuzzyEnabled = fuzzy;
        Assert.Empty(s.Reset());
        return s;
    }

    private static void RunToEnd(LabSession s)
    {
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
    }
}
