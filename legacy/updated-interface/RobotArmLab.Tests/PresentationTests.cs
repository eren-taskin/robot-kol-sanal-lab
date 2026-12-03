using RobotArmLab.Core.Session;

namespace RobotArmLab.Tests;

public class PresentationTests
{
    [Fact]
    public void EveryDefaultStepSetsUpAValidRun()
    {
        System.Collections.Generic.List<PresentationStep> steps = PresentationScript.Default();
        Assert.Equal(10, steps.Count);
        LabSession s = new LabSession();
        for (int k = 0; k < steps.Count; k++)
        {
            steps[k].ApplyTo(s);
            Assert.True(s.ClosedLoop);
            Assert.True(s.DurationS > 0.0 && s.DurationS < 60.0, steps[k].Title);
            Assert.Empty(s.Reset());
            Assert.True(steps[k].Caption.Length > 20);
        }
    }

    [Fact]
    public void RunnerTogglesGravityAndPushesOnTime()
    {
        System.Collections.Generic.List<PresentationStep> steps = PresentationScript.Default();
        LabSession s = new LabSession();
        steps[1].ApplyTo(s);   // yerçekimi adımı: 5 s'de kapat, 10 s'de aç
        Assert.Empty(s.Reset());
        PresentationRunner r = new PresentationRunner(steps[1]);
        bool sawOff = false;
        while (s.CanContinue)
        {
            s.Advance(LabSession.MaxWallClockPerCallS);
            r.ApplyDue(s);
            if (s.TimeS > 5.1 && s.TimeS < 9.9)
                sawOff |= !s.GravityFeedForward;
        }
        Assert.True(sawOff);
        Assert.True(s.GravityFeedForward);   // 10 s'de yeniden açıldı
        steps[2].ApplyTo(s);   // dürtme adımı
        Assert.Empty(s.Reset());
        r = new PresentationRunner(steps[2]);
        while (s.CanContinue)
        {
            s.Advance(LabSession.MaxWallClockPerCallS);
            r.ApplyDue(s);
        }
        Assert.Equal(1, s.Disturbance.Count);
    }
}
