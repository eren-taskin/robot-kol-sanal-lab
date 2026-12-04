using System.Diagnostics;
using RobotArm.Simulation.Session;
using RobotArm.Simulation.Tests.Integration;
using static RobotArm.Simulation.Tests.Integration.OmxLog;

namespace RobotArm.Simulation.Tests.Acceptance;

// Duvar saatine bağlı test: öbür testlerle aynı anda koşmasın (xUnit paralel koleksiyonlardan sonra koşar).
[CollectionDefinition("RealTime", DisableParallelization = true)]
public class RealTimeCollection;

// OMX.AT.17: koşu denetimi ve oynatma hızı. WinForms formunun zamanlayıcısı gibi ~30 ms'de bir, geçen gerçek süreyle
// LabSession.Advance çağrılır (formdaki Duraklat zamanlayıcıyı durdurur). Web sürümünde oynatma hızı yoktur (yalnız 1×,
// hocanın isteğiyle kaldırıldı); web'in temposu WEB bölümündeki 30 s'lik ölçümdedir.
[Trait("Category", "Acceptance")]
[Collection("RealTime")]
public class RealTimeAT
{
    [Fact(DisplayName = "OMX.AT.17 Run control and playback speed")]
    public void OMX_AT_17_RunControlAndSpeed()
    {
        LabSession s = Omx.Session(x => { Omx.S7(x); x.DurationS = 30.0; });
        Assert.Empty(s.Reset());
        var clock = Stopwatch.StartNew();
        double Drive(double wallS, double speed)
        {
            s.SpeedFactor = speed;
            double sim0 = s.TimeS, start = clock.Elapsed.TotalSeconds, last = start;
            while (last - start < wallS)
            {
                Thread.Sleep(30);
                double now = clock.Elapsed.TotalSeconds;
                s.Advance(now - last);
                last = now;
            }
            return (s.TimeS - sim0) / (last - start);
        }

        double r1 = Drive(5.0, 1.0);
        double paused1 = s.TimeS;
        Thread.Sleep(5000); // Duraklat: zamanlayıcı durur
        double paused2 = s.TimeS;
        double rQuarter = Drive(20.0, 0.25);
        double rFour = Drive(4.0, 4.0);
        double before = s.TimeS;
        s.Reset();
        bool empty = s.History.Count == 1 && s.TimeS == 0.0;
        Write("OMX.AT.17",
            $"S7, 30 s, form timer emulated (Thread.Sleep 30 ms, Advance(elapsed wall time)): 1x for 5 s: ratio {F(r1, "F4")}",
            $"paused: simulated time read twice 5 s apart: {F(paused1, "F3")} s and {F(paused2, "F3")} s (equal {paused1 == paused2})",
            $"0.25x for 20 s: ratio {F(rQuarter, "F4")} (deviation {F(100 * (rQuarter / 0.25 - 1), "F2")} %); " +
            $"4x for 4 s: ratio {F(rFour, "F4")} (deviation {F(100 * (rFour / 4 - 1), "F2")} %), limit 2 %",
            $"reset at t = {F(before, "F2")} s: history holds {s.History.Count} sample(s), t = {F(s.TimeS)} s (plots empty {empty})",
            "web version: playback speed removed (1x only, instructor's request); its pace is in the WEB section");
        Assert.Equal(paused1, paused2);
        Assert.InRange(r1, 0.98, 1.02);
        Assert.InRange(rQuarter / 0.25, 0.98, 1.02);
        Assert.InRange(rFour / 4.0, 0.98, 1.02);
        Assert.True(empty);
    }
}
