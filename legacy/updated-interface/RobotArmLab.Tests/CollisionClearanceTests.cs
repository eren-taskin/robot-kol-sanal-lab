using System;
using System.Collections.Generic;
using RobotArmLab.Core.Collision;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

/// <summary>
/// RAL.IT.29: her görevde kol, tutucu ve taşınan nesne sahnedeki hiçbir katının içinden geçmez. Görev CT ile ve
/// "Görevden yük bilgisi (yalnız test)" açıkken koşar (kontrolcünün modeli taşınan kütleyi bilir; yolların geometrisi
/// denetlenir). Üç şey denetlenir: planlanan referans yol (ileri kinematikle) hiçbir katıyla çakışmaz ve engellere en az
/// 10 mm uzak kalır; gerçek koşuda çarpışma olmaz; görev tamamlanır. Eklem hızı, tork ve eklem sınırları aşılmaz.
/// "Engelden kaçın" kapalıyken blok bilerek engele çarpar (öğretici); bu ayrıca denetlenir.
/// </summary>
public class CollisionClearanceTests
{
    private const double StepS = 0.01;

    private static LabSession Session(TaskKind task, bool avoid)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = task;
        s.Closed.Controller = ControllerKind.ComputedTorque;
        s.Closed.TaskPayloadOracle = true;
        s.Closed.AvoidObstacle = avoid;
        double plan = ClosedLoopBuilder.PlanDurationS(s.Closed);
        if (!double.IsNaN(plan))
            s.DurationS = Math.Ceiling(plan) + 1.0;
        return s;
    }

    [Theory(DisplayName = "RAL.IT.29: planlanan yol ve CT koşusu sahnenin içinden geçmez, görev tamamlanır")]
    [InlineData(TaskKind.JointStep)]
    [InlineData(TaskKind.JointQuintic)]
    [InlineData(TaskKind.Cartesian)]
    [InlineData(TaskKind.Circle)]
    [InlineData(TaskKind.PickPlace)]
    [InlineData(TaskKind.Obstacle)]
    [InlineData(TaskKind.BoxDrop)]
    [InlineData(TaskKind.Stack)]
    [InlineData(TaskKind.Drawing)]
    [InlineData(TaskKind.Basketball)]
    [InlineData(TaskKind.JamPacking)]
    [InlineData(TaskKind.Door)]
    public void RAL_IT_29_PathAndRunClearTheScene(TaskKind task)
    {
        LabSession s = Session(task, true);
        HashSet<string> places = new HashSet<string>();
        bool drew = false;
        CollisionAudit a = CollisionAudit.Run(s, StepS, x =>
        {
            ITaskStatus st = x.TaskStatus;
            if (st != null)
            {
                places.Add(st.BlockPlaceAt(x.TimeS));
                drew |= st.DrawingAt(x.TimeS);
            }
        });
        Assert.Equal("", a.Problem);
        Assert.False(a.Reference.Collided, "referans yol çarpışıyor: " + Pairs(a.Reference));
        double least = a.Reference.ClosestMargin.DistanceM;
        Assert.True(least >= SafeHeight.MinClearanceM, "referans yolda en küçük açıklık " + Mm(least) + " mm: "
            + a.Reference.ClosestMargin.Describe());
        Assert.False(a.Actual.Collided, "CT koşusu çarpışıyor: " + Pairs(a.Actual));
        AssertLimits(s);
        AssertCompleted(task, s, places, drew);
    }

    [Fact(DisplayName = "RAL.IT.29: kaçınma kapalıyken blok bilerek engele çarpar, başka hiçbir şeye değmez")]
    public void RAL_IT_29_AvoidanceOffHitsOnlyTheObstacle()
    {
        LabSession s = Session(TaskKind.Obstacle, false);
        CollisionAudit a = CollisionAudit.Run(s, StepS);
        Assert.Equal("", a.Problem);
        Assert.True(a.Reference.Collided);
        Assert.Contains("taşınan blok ↔ engel", a.Reference.CollidingPairs.Keys);
        foreach (string pair in a.Reference.CollidingPairs.Keys)
            Assert.EndsWith("↔ engel", pair);
        foreach (string pair in a.Actual.CollidingPairs.Keys)
            Assert.EndsWith("↔ engel", pair);
        Assert.InRange(a.Reference.FirstCollisionS, 2.0 + 2.5, 2.0 + 2.5 + 2.0);   // "taşıyor" sırasında
        AssertLimits(s);
    }

    // Eklem hızı (referans), tork ve eklem sınırları koşu boyunca aşılmaz.
    private static void AssertLimits(LabSession s)
    {
        double maxSpeed = BasketballTask.MaxJointSpeedRadPerS, maxTau = s.Parameters.TorqueLimitNm;
        foreach (SimulationSample m in s.History)
        {
            for (int i = 0; i < 4; i++)
            {
                if (m.QdRef != null)
                    Assert.True(Math.Abs(m.QdRef[i]) <= maxSpeed, "eklem " + (i + 1) + " hızı " + m.QdRef[i] + " rad/s (t = " + m.TimeS + ")");
                Assert.True(Math.Abs(m.Tau[i]) <= maxTau + 1e-9, "eklem " + (i + 1) + " torku " + m.Tau[i] + " N·m");
                Assert.InRange(m.Q[i], s.Parameters.LowerLimitRad[i], s.Parameters.UpperLimitRad[i]);
            }
        }
        Assert.False(s.IsStopped, s.StatusMessage);
    }

    // Görev tamamlandı mı: göreve özgü sonuç.
    private static void AssertCompleted(TaskKind task, LabSession s, HashSet<string> places, bool drew)
    {
        switch (task)
        {
            case TaskKind.JointStep:
            case TaskKind.JointQuintic:
                for (int i = 0; i < 4; i++)
                    Assert.Equal(s.Closed.TargetQRad[i], s.CurrentQRad()[i], 2);
                break;
            case TaskKind.Cartesian:
                Point3 tool = ForwardKinematics.ToolPosition(s.Parameters, s.CurrentQRad()), goal = s.Closed.CartesianTarget;
                Assert.True(Distance(tool, goal) < 0.002, "Kartezyen hedefe " + Mm(Distance(tool, goal)) + " mm");
                break;
            case TaskKind.Circle:
                Assert.True(s.IsFinished);
                break;
            case TaskKind.PickPlace:
                Assert.Contains("masada, B alanında", places);
                Assert.Contains("masada, A alanında", places);
                break;
            case TaskKind.Obstacle:
                Assert.Equal("masada, B alanında", s.TaskStatus.BlockPlaceAt(s.TimeS));
                break;
            default:
                AssertSceneTask(task, s, drew);
                break;
        }
    }

    private static void AssertSceneTask(TaskKind task, LabSession s, bool drew)
    {
        switch (task)
        {
            case TaskKind.BoxDrop:
                Assert.True(s.Dropped.Settled && s.Dropped.InBox, s.Dropped.Describe());
                break;
            case TaskKind.Stack:
                Assert.Equal(3, s.Stack.Stacked);
                Assert.Equal(0, s.Stack.ToppledBlock);
                break;
            case TaskKind.Drawing:
                Assert.True(drew);
                Assert.Equal("bitti", s.TaskStatus.PhaseAt(s.TimeS));
                break;
            case TaskKind.Basketball:
                Assert.True(s.Ball.Scored, s.Ball.Describe());
                break;
            case TaskKind.JamPacking:
                Assert.Equal(4, s.Jam.Packed(s.TimeS));
                Assert.Equal(0, s.Jam.MissedCount());
                break;
            case TaskKind.Door:
                Assert.Equal(1, s.DoorTask.CompletedCycles);
                break;
        }
    }

    private static string Pairs(AuditTrack t)
    {
        List<string> list = new List<string>();
        foreach (KeyValuePair<string, double[]> p in t.CollidingPairs)
            list.Add(p.Key + " (t = " + p.Value[0].ToString("0.00") + " s, " + Mm(p.Value[1]) + " mm)");
        return string.Join("; ", list);
    }

    private static double Distance(Point3 a, Point3 b)
    {
        return Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y) + (a.Z - b.Z) * (a.Z - b.Z));
    }

    private static string Mm(double m) { return (m * 1000.0).ToString("0.0"); }
}
