using System;
using RobotArm.Simulation.Kinematics;
using RobotArm.Simulation.Simulation;

namespace RobotArm.Simulation.Tasks;

/// <summary>Kapı görevinin aşama bilgisi: durum etiketi, tutucu açıklığı ve okuma kutusu metinleri.</summary>
public partial class DoorTask
{
    /// <summary>t anındaki görev aşamasının adı.</summary>
    public string PhaseAt(double t)
    {
        if (t < approachS)
            return "kapının yanına geçiyor";
        if (double.IsNaN(cycleStartS) || t < cycleStartS)
            return "müşteri bekliyor";
        double u = t - cycleStartS;
        if (u < DoorPlan.ReachS)
            return "tutamağa uzanıyor";
        if (u < DoorPlan.ReachS + DoorPlan.InsertS)
            return "tutamağa yaklaşıyor";
        if (u < DoorPlan.GripEndS)
            return "tutamağı kavrıyor";
        if (u < DoorPlan.OpenEndS)
            return "kapıyı açıyor";
        if (double.IsNaN(closeStartS) || t < closeStartS)
            return "kapıyı açık tutuyor";
        return AfterClosePhase(t - closeStartS);
    }

    /// <summary>
    /// Tutucu açıklığı: beklerken ve yaklaşırken az açık (ApproachOpening), kavrarken kapanır, kapı tutulurken 0,
    /// bırakırken yeniden az açılır.
    /// </summary>
    public double GripperOpeningAt(double t)
    {
        double open = DoorPlan.ApproachOpening;
        if (double.IsNaN(cycleStartS) || t < cycleStartS)
            return open;
        double u = t - cycleStartS - DoorPlan.ReachS - DoorPlan.InsertS;
        if (u < 0.0)
            return open;
        if (u < DoorPlan.GripS)
            return open * (1.0 - SegmentPlan.Smooth(u / DoorPlan.GripS));
        if (double.IsNaN(closeStartS) || t < closeStartS + DoorPlan.CloseS)
            return 0.0;
        return open * SegmentPlan.Smooth(Math.Min(1.0, (t - closeStartS - DoorPlan.CloseS) / DoorPlan.ReleaseS));
    }

    /// <summary>Kapı kolun yükü değildir: tutucuda taşınan bir kütle yoktur.</summary>
    public bool CarryingAt(double t) { return false; }

    /// <summary>Bu görevde kalem yoktur.</summary>
    public bool DrawingAt(double t) { return false; }

    /// <summary>Bu görevde blok yoktur.</summary>
    public Point3 BlockPositionAt(double t) { return null; }

    /// <summary>Bu görevde blok yoktur.</summary>
    public string BlockPlaceAt(double t) { return ""; }

    /// <summary>Kapının ve müşterilerin durumu sözle, okuma kutusu için (ör. "kapı 89° açık · müşteri 1/2 içeride").</summary>
    public string DescribeScene()
    {
        double deg = Door.AngleRad * 180.0 / Math.PI;
        string door = deg < 2.0 ? "kapı kapalı" : "kapı " + Math.Round(deg).ToString("0") + "° açık";
        if (Door.Slipped)
            door += " · tutamak tutucudan kaydı!";
        if (Customers.Count == 0)
            return door;
        return door + " · müşteri " + Customers.PassedCount() + "/" + Customers.Count + " içeride";
    }

    /// <summary>Otomatik zil ile bir döngünün sığacağı koşu süresi, s (yaklaşma ve zil anı dahil, 1 s pay).</summary>
    public static double EstimatedRunS(double approachS, double autoPressS, int customers)
    {
        double start = Math.Max(approachS, Math.Max(0.0, autoPressS));
        return start + DoorPlan.CycleEstimateS(customers) + 1.0;
    }

    // Kapamanın başından v saniye sonraki aşama adı.
    private static string AfterClosePhase(double v)
    {
        if (v < DoorPlan.CloseS)
            return "kapıyı kapatıyor";
        if (v < DoorPlan.CloseS + DoorPlan.ReleaseS)
            return "tutamağı bırakıyor";
        if (v < DoorPlan.CloseS + DoorPlan.ReleaseS + DoorPlan.WithdrawS)
            return "geri çekiliyor";
        return v < DoorPlan.AfterCloseS ? "bekleme yerine dönüyor" : "müşteri bekliyor";
    }
}
