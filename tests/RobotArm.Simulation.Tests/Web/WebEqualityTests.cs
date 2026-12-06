using RobotArm.Simulation.Contract;
using static RobotArm.Simulation.Tests.Integration.OmxLog;
using Legacy = RobotArmLab.Core.Session;

namespace RobotArm.Simulation.Tests.Web;

// OMX-TRP, WEB bölümü: WinForms ile eşitlik, EqualityTests ve TaskEqualityTests'in kapsamadığı iki görev (eklem basamağı ve
// Kartezyen hedef). Yol EqualityTests'teki gibidir: WinForms yolu legacy LabSession, 20–50 ms'lik değişen dilimlerle
// Advance; web yolu RobotArmEngine.Run, 10 ms'lik kareler. Her karede t, q, q̇ ve τ bit bit aynı olmalıdır.
[Trait("Category", "Web")]
public class WebEqualityTests
{
    [Theory(DisplayName = "WEB.1 Equality with WinForms")]
    [InlineData("JointStep")]
    [InlineData("Cartesian")]
    public void WebMatchesWinForms(string task)
    {
        var web = new RobotArmParameters
        {
            TaskKind = task == "JointStep" ? TaskKind.JointStep : TaskKind.Cartesian,
            DurationS = 4.0,
        };
        var old = new Legacy.LabSession { ClosedLoop = true, DurationS = 4.0 };
        old.Closed.Controller = Legacy.ControllerKind.PayloadSignature;
        old.Closed.PayloadSignature.FuzzyEnabled = true;
        old.Closed.Task = task == "JointStep" ? Legacy.TaskKind.JointStep : Legacy.TaskKind.Cartesian;
        Assert.Empty(old.Reset());
        var clock = new Random(20261205);
        int calls = 0;
        while (old.CanContinue)
        {
            old.Advance(0.02 + 0.03 * clock.NextDouble());
            calls++;
        }
        var engine = new RobotArmEngine(web);
        List<Frame> frames = engine.Run().ToList();
        int differing = frames.Count(f =>
        {
            var x = old.History[(int)Math.Round(f.TS / web.StepS)];
            return !(x.TimeS == f.TS && x.Q.SequenceEqual(f.QRad) && x.Qd.SequenceEqual(f.QDotRad) && x.Tau.SequenceEqual(f.TauNm));
        });
        var last = old.History[^1];
        Write("WEB.1_" + task,
            $"{task} (PS-STSMC, fuzzy on, 4 s): WinForms {calls} Advance calls, web {frames.Count} frames; frames differing in t, q, qd, tau: {differing}",
            $"final q WinForms {V(last.Q, "R")} / web {V(frames[^1].QRad, "R")}; end: \"{old.StatusMessage}\" / {engine.StopReason ?? "süre doldu"}");
        Assert.Equal(0, differing);
        Assert.Equal(last.Q, frames[^1].QRad);
        Assert.Equal(last.TimeS, frames[^1].TS);
    }
}
