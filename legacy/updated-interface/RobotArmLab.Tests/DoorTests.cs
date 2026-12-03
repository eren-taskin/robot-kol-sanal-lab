using System;
using System.Collections.Generic;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Model;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

public class DoorTests
{
    private const double Deg = Math.PI / 180.0;
    private readonly ArmParameters _p = ArmParameters.Default();

    [Fact]
    public void ToolJacobianMatchesFiniteDifferencesOfForwardKinematics()
    {
        Random rng = new Random(3);
        for (int n = 0; n < 50; n++)
        {
            double[] q = Check.RandomQInLimits(rng, _p);
            double[,] j = ToolJacobian.Compute(_p, q);
            for (int k = 0; k < 4; k++)
            {
                double[] qp = (double[])q.Clone(), qm = (double[])q.Clone();
                qp[k] += 1e-6;
                qm[k] -= 1e-6;
                Point3 a = ForwardKinematics.ToolPosition(_p, qp), b = ForwardKinematics.ToolPosition(_p, qm);
                Assert.Equal((a.X - b.X) / 2e-6, j[0, k], 1e-7);
                Assert.Equal((a.Y - b.Y) / 2e-6, j[1, k], 1e-7);
                Assert.Equal((a.Z - b.Z) / 2e-6, j[2, k], 1e-7);
            }
        }
    }

    [Fact]
    public void ForceTorqueMappingConservesPower()
    {
        // Sanal iş: τ · q̇ = F · v, v = J q̇.
        Random rng = new Random(4);
        double[] q = Check.RandomQInLimits(rng, _p);
        double[] qd = Check.Uniform(rng, 1.0);
        Point3 v = ToolJacobian.Velocity(_p, q, qd);
        double[] tau = ToolJacobian.TorqueFromForce(_p, q, 0.3, -0.2, 0.7);
        double power = 0.0;
        for (int k = 0; k < 4; k++)
            power += tau[k] * qd[k];
        Assert.Equal(0.3 * v.X - 0.2 * v.Y + 0.7 * v.Z, power, 1e-12);
    }

    [Fact]
    public void ReleasedDoorClosesByItselfAndStaysWithinItsStops()
    {
        SwingDoor door = new SwingDoor();
        door.Set(80.0 * Deg, 0.0);
        for (int n = 0; n < 4000; n++)   // 2 s, 0,5 ms adım
        {
            door.ForceFromGripper(new Point3(0.0, 0.0, 0.0), new Point3(0.0, 0.0, 0.0));
            door.Advance(0.0005);
            Assert.InRange(door.AngleRad, 0.0, SwingDoor.OpenStopRad);
        }
        Assert.True(door.AngleRad < 1.0 * Deg, $"door still open at {door.AngleRad / Deg:F2}°");
    }

    [Fact]
    public void GripperGraspsOnlyNearTheHandleAndLosesItWhenPulledAway()
    {
        SwingDoor door = new SwingDoor();
        Point3 h = SwingDoor.HandleAt(0.0);
        Assert.False(door.TryGrasp(new Point3(h.X - 0.03, h.Y, h.Z)));
        Assert.True(door.TryGrasp(new Point3(h.X - 0.005, h.Y, h.Z + 0.02)));
        Point3 f = door.ForceFromGripper(new Point3(h.X - 0.005, h.Y, h.Z), new Point3(0.0, 0.0, 0.0));
        Assert.Equal(-SwingDoor.GripStiffnessNPerM * 0.005, f.X, 1e-9);   // yay çubuğu tutucuya doğru çeker
        door.ForceFromGripper(new Point3(h.X - 0.05, h.Y, h.Z), new Point3(0.0, 0.0, 0.0));
        Assert.True(door.Slipped);
        Assert.False(door.Grasped);
    }

    [Fact]
    public void WholeHandleArcIsReachableWithMarginFromFullStretch()
    {
        DoorTask t = new DoorTask(_p, new double[4], 2.0, 1.0, 2);
        Assert.Equal("", t.Validate());
        Assert.NotEqual("", new DoorTask(_p, new double[4], 2.0, 1.0, 6).Validate());
    }

    [Fact]
    public void ReferenceToolPointFollowsTheHandleArc()
    {
        DoorTask t = new DoorTask(_p, new double[4], 2.0, 1.0, 2);
        t.Update(1.0, DoorPlan.Home());   // zil
        t.Update(2.0, DoorPlan.Home());   // döngü başlar
        for (double time = 2.0; time < 9.0; time += 0.29)
        {
            Point3 want = t.PointAt(time);
            Point3 got = ForwardKinematics.ToolPosition(_p, t.At(time).Q);
            Assert.Equal(want.X, got.X, 1e-9);
            Assert.Equal(want.Y, got.Y, 1e-9);
            Assert.Equal(want.Z, got.Z, 1e-9);
        }
        Assert.Equal(90.0 * Deg, t.ReferenceAngleAt(2.0 + DoorPlan.OpenEndS + 0.5), 1e-12);
    }

    [Theory]
    [InlineData(ControllerKind.ComputedTorque, 8.0)]
    [InlineData(ControllerKind.Pid, 8.0)]
    [InlineData(ControllerKind.SuperTwisting, 0.5)]
    public void ArmOpensHoldsAndClosesTheDoorForTheCustomers(ControllerKind kind, double maxToolErrorMm)
    {
        LabSession s = DoorSession(kind, 1.0);
        DoorTask t = s.DoorTask;
        double toolError = 0.0;
        while (s.CanContinue)
        {
            foreach (SimulationSample x in s.Advance(LabSession.MaxWallClockPerCallS))
            {
                string phase = t.PhaseAt(x.TimeS);
                if (phase == "kapıyı açık tutuyor" || phase == "kapıyı kapatıyor")
                    toolError = Math.Max(toolError, ControlMetrics.ToolErrorMm(s.Parameters, x));
                if (phase == "kapıyı kapatıyor")
                    Assert.False(t.Customers.AnyInDoorZone(), $"door closing on a customer at t = {x.TimeS:F3} s");
            }
        }
        Assert.False(s.IsStopped, s.StatusMessage);
        Assert.False(t.Door.Slipped);
        Assert.True(t.Door.MaxAngleRad > 85.0 * Deg, $"door opened only to {t.Door.MaxAngleRad / Deg:F1}°");
        Assert.True(t.Door.AngleRad < 1.0 * Deg);
        Assert.Equal(1, t.CompletedCycles);
        Assert.Equal(2, t.Customers.PassedCount());
        Assert.True(toolError < maxToolErrorMm, $"tool error {toolError:F2} mm");
    }

    [Fact]
    public void CustomersWalkOnlyThroughAWideOpenDoor()
    {
        LabSession s = DoorSession(ControllerKind.ComputedTorque, 1.0);
        DoorTask t = s.DoorTask;
        bool walked = false;
        while (s.CanContinue)
        {
            s.Advance(0.02);
            for (int k = 0; k < t.Customers.Count; k++)
            {
                bool justLeft = t.Customers.StateOf(k) == CustomerState.Walking && t.Customers.PositionOf(k).Y > CustomerGroup.StartY - 0.01;
                if (justLeft)
                    Assert.True(t.Door.AngleRad >= CustomerGroup.PassAngleRad, $"customer {k} left at {t.Door.AngleRad / Deg:F1}°");
                walked |= t.Customers.StateOf(k) != CustomerState.Waiting;
            }
        }
        Assert.True(walked);
    }

    [Fact]
    public void ArmStaysInsideTheWallAndClearOfTheCustomers()
    {
        // Kolun eksen çizgisi (eklem noktaları arası) duvarın iç yüzünden en az 15 mm, müşteri figürlerinden en az 30 mm uzak.
        LabSession s = DoorSession(ControllerKind.ComputedTorque, 1.0);
        double wall = double.MaxValue, people = double.MaxValue;
        while (s.CanContinue)
        {
            s.Advance(0.02);
            Point3[] j = s.CurrentJointPositions();
            for (int a = 0; a + 1 < j.Length; a++)
                for (double f = 0.0; f <= 1.0; f += 0.1)
                {
                    double x = j[a].X + (j[a + 1].X - j[a].X) * f, y = j[a].Y + (j[a + 1].Y - j[a].Y) * f;
                    wall = Math.Min(wall, SwingDoor.HingeY - y);
                    for (int k = 0; k < s.DoorTask.Customers.Count; k++)
                    {
                        Point3 c = s.DoorTask.Customers.PositionOf(k);
                        people = Math.Min(people, Math.Sqrt((x - c.X) * (x - c.X) + (y - c.Y) * (y - c.Y)) - CustomerGroup.RadiusM);
                    }
                }
        }
        Assert.True(wall > 0.015, $"arm {wall * 1000:F1} mm from the wall");
        Assert.True(people > 0.030, $"arm {people * 1000:F1} mm from a customer");
    }

    [Fact]
    public void WithoutTheButtonTheArmWaitsAndTheButtonStartsTheCycle()
    {
        LabSession s = DoorSession(ControllerKind.ComputedTorque, -1.0);
        s.DurationS = 20.0;
        Assert.Empty(s.Reset());
        while (s.TimeS < 5.0)
            s.Advance(0.02);
        Assert.Equal("müşteri bekliyor", s.DoorTask.PhaseAt(s.TimeS));
        Assert.True(s.DoorTask.Door.AngleRad < 0.1 * Deg);
        Assert.True(s.PressDoorButton());
        Assert.False(s.PressDoorButton());   // ikinci basış döngü bitene dek sayılmaz
        while (s.CanContinue)
            s.Advance(LabSession.MaxWallClockPerCallS);
        Assert.Equal(1, s.DoorTask.CompletedCycles);
    }

    [Fact]
    public void DoorTaskNeedsAFixedStepSolverAndAValidCustomerCount()
    {
        LabSession s = DoorSession(ControllerKind.ComputedTorque, 1.0);
        s.Solver = SolverKind.DormandPrince;
        Assert.NotEmpty(s.Reset());
        s = DoorSession(ControllerKind.ComputedTorque, 1.0);
        s.Closed.DoorCustomers = 0;
        Assert.NotEmpty(s.Reset());
    }

    [Fact]
    public void OtherTasksFeelNoExternalTorque()
    {
        OpenLoopSimulator plant = new OpenLoopSimulator(_p, GravityEnvironment.Earth(), new Payload(0.0), new RobotArmLab.Core.Solvers.Rk4Solver());
        plant.Step();
        Assert.Equal(new double[4], plant.ExternalTorque);
    }

    private static LabSession DoorSession(ControllerKind kind, double autoPressS)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Door;
        s.Closed.Controller = kind;
        s.Closed.DoorAutoPressS = autoPressS;
        s.DurationS = ClosedLoopBuilder.PlanDurationS(s.Closed);
        if (autoPressS >= 0.0)
            Assert.Empty(s.Reset());
        return s;
    }
}
