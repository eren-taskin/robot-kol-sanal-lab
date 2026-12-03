using System;
using RobotArmLab.Core.Kinematics;
using RobotArmLab.Core.Session;
using RobotArmLab.Core.Simulation;
using RobotArmLab.Core.Tasks;

namespace RobotArmLab.Tests;

/// <summary>
/// Kol kapının içinden geçmesin: koşu boyunca kolun gerçek parça modellerinin hiçbir köşesi kapı kanadının ya da
/// duvarın iç yüzünü geçmemelidir (kontrolcünün izleme hatası dahil).
/// </summary>
public class DoorClearanceTests
{
    private static readonly ArmMesh Mesh = new ArmMesh(2);

    // Köşenin kapı kanadının (θ) ya da duvarın iç yüzüne uzaklığı, m (eksi: içinden geçmiş); kanat ve duvar dışında +∞.
    private static double Clearance(Point3 p, double th)
    {
        double best = double.PositiveInfinity;
        double dx = p.X - SwingDoor.HingeX, dy = p.Y - SwingDoor.HingeY;
        double u = dx * Math.Cos(th) - dy * Math.Sin(th);   // kapı boyunca
        double w = dx * Math.Sin(th) + dy * Math.Cos(th);   // iç yüzden dışa
        if (u > 0.0 && u < SwingDoor.WidthM && p.Z > 0.0 && p.Z < SwingDoor.HeightM)
            best = -w;
        bool opening = p.X > SwingDoor.HingeX && p.X < SwingDoor.HingeX + SwingDoor.WidthM && p.Z < SwingDoor.HeightM;
        if (!opening && p.Z < DoorScene.WallHeightM && p.X > DoorScene.WallMinX && p.X < DoorScene.WallMaxX)
            best = Math.Min(best, SwingDoor.HingeY - p.Y);
        return best;
    }

    [Theory]
    [InlineData(ControllerKind.ComputedTorque)]
    [InlineData(ControllerKind.Pid)]
    public void ArmNeverPassesThroughTheDoorOrTheWall(ControllerKind controller)
    {
        LabSession s = new LabSession();
        s.ClosedLoop = true;
        s.Closed.Task = TaskKind.Door;
        s.Closed.Controller = controller;
        s.DurationS = Math.Ceiling(ClosedLoopBuilder.PlanDurationS(s.Closed));
        Assert.Empty(s.Reset());
        double least = double.PositiveInfinity;
        while (s.CanContinue)
        {
            s.Advance(0.05);
            double th = s.DoorTask.Door.AngleRad, opening = s.DoorTask.GripperOpeningAt(s.TimeS);
            Mesh.Visit(s.CurrentQRad(), opening, p => least = Math.Min(least, Clearance(p, th)));
        }
        Assert.Equal(1, s.DoorTask.CompletedCycles);
        Assert.True(least > 0.005, "kol kapıya ya da duvara " + (least * 1000).ToString("0.0") + " mm yaklaştı");
    }

    [Fact]
    public void OldLayoutWouldHavePutTheFingersIntoTheDoor()
    {
        // Eski yerleşimde tutamak kapıdan 2 cm uzaktaydı ve parmaklar tam açık yaklaşıyordu: sol parmak kapıya girerdi.
        double[] q = InverseKinematics.Solve(RobotArmLab.Core.Model.ArmParameters.Default(), 0.26, 0.08, 0.10,
            30.0 * Math.PI / 180.0, true, true).Q;
        double least = double.PositiveInfinity;
        Mesh.Visit(q, 1.0, p => least = Math.Min(least, p.X > 0.18 && p.X < 0.28 && p.Y >= 0.10 ? 0.10 - p.Y : double.PositiveInfinity));
        Assert.True(least < -0.02);
    }
}
