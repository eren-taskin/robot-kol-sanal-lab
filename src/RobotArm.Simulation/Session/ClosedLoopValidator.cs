using System;
using System.Collections.Generic;
using System.Globalization;
using RobotArm.Simulation.Controllers;
using RobotArm.Simulation.Model;
using RobotArm.Simulation.Simulation;

namespace RobotArm.Simulation.Session;

/// <summary>
/// Kapalı çevrim ayarlarını denetler (SettingsValidator'ın devamı) ve her sorunu Türkçe bir cümleyle bildirir.
/// Parametre, ortam ve başlangıç durumu geçerliyken çağrılır.
/// </summary>
public static class ClosedLoopValidator
{
    // Motor eyleyicisinde sabit adımlı çözücülerin en büyük adım boyu, s (zıt EMK sistemi sertleştirir).
    private const double MaxMotorStepS = 0.0002;

    private const double MaxSamplePeriodS = 0.05;   // 50 ms; daha yavaş örneklemede hiçbir kontrolcü kolu tutamaz
    private const int MinEncoderCounts = 16;         // tur başına; daha azı açı ölçümü sayılmaz
    private const double RatioTolerance = 1e-6;      // Ts/h tam sayı mı denetiminde kayan nokta payı
    private const double StepTolerance = 1e-12;      // h ≤ 0,2 ms denetiminde kayan nokta payı, s

    private static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Bütün kapalı çevrim denetimlerini yapar ve hataları listeye ekler.</summary>
    public static void Check(LabSession s, List<string> errors)
    {
        ClosedLoopSettings c = s.Closed;
        if (c == null)
        {
            errors.Add("Kapalı çevrim ayarları tanımlı değil.");
            return;
        }
        CheckSampling(s, c, errors);
        CheckModelAndSensor(c, errors);
        CheckGains(c, errors);
        if (errors.Count == 0 && c.Task == TaskKind.Door)
            CheckDoor(s, c, errors);
        if (errors.Count == 0)
            CheckTask(s, c, errors);
    }

    // Ts > 0, Ts ≤ 50 ms, sabit adımlıda Ts = n·h; motor eyleyicisinde h ≤ 0,2 ms.
    private static void CheckSampling(LabSession s, ClosedLoopSettings c, List<string> errors)
    {
        double ts = c.SamplePeriodS;
        if (Bad(ts) || ts <= 0.0 || ts > MaxSamplePeriodS)
        {
            errors.Add("Örnekleme süresi Ts 0 ile 50 ms arasında olmalıdır (şu an " + Fmt(ts * 1000.0) + " ms).");
            return;
        }
        if (!SolverFactory.IsFixedStep(s.Solver) || !(s.StepSizeS > 0.0))
            return;
        double ratio = ts / s.StepSizeS;
        if (ratio < 1.0 - RatioTolerance || Math.Abs(ratio - Math.Round(ratio)) > RatioTolerance)
            errors.Add("Ts, çözücü adımı h'nin tam katı olmalıdır (Ts = " + Fmt(ts * 1000.0) + " ms, h = "
                + Fmt(s.StepSizeS * 1000.0) + " ms).");
        if (c.Actuator == ActuatorKind.Motor && s.StepSizeS > MaxMotorStepS + StepTolerance)
            errors.Add("Motor eyleyicisinde h en çok 0,2 ms olabilir: zıt EMK hafif bileği çok sertleştirir, "
                + "daha büyük adımda çözücü kararlılık sınırına takılır.");
    }

    // Tahmini yük, kodlayıcı ve gürültü.
    private static void CheckModelAndSensor(ClosedLoopSettings c, List<string> errors)
    {
        if (Bad(c.EstimatedPayloadKg) || c.EstimatedPayloadKg < 0.0 || c.EstimatedPayloadKg > Payload.MaxMassKg)
            errors.Add("Tahmini yük 0 ile 0,5 kg arasında olmalıdır.");
        if (c.EncoderCounts < MinEncoderCounts)
            errors.Add("Kodlayıcı sayımı en az 16 olmalıdır (XM430-W350: 4096).");
        if (Bad(c.NoiseStdDevRad) || c.NoiseStdDevRad < 0.0)
            errors.Add("Gürültü standart sapması negatif olamaz.");
    }

    // Yalnız seçilen kontrolcünün kazançları denetlenir: 4'er sonlu, negatif olmayan sayı.
    private static void CheckGains(ClosedLoopSettings c, List<string> errors)
    {
        bool ok;
        switch (c.Controller)
        {
            case ControllerKind.Pid:
                ok = c.Pid != null && Gains(c.Pid.Kp) && Gains(c.Pid.Ki) && Gains(c.Pid.Kd);
                break;
            case ControllerKind.ComputedTorque:
                ok = c.ComputedTorque != null && Gains(c.ComputedTorque.Kp) && Gains(c.ComputedTorque.Kd);
                break;
            case ControllerKind.SuperTwisting:
                ok = c.SuperTwisting != null && Gains(c.SuperTwisting.Lambda) && Gains(c.SuperTwisting.K1) && Gains(c.SuperTwisting.K2);
                break;
            case ControllerKind.PdGravity:
                ok = c.PdGravity != null && Gains(c.PdGravity.Kp) && Gains(c.PdGravity.Kd);
                break;
            case ControllerKind.PayloadSignature:
                ok = EstimatorOk(c.PayloadSignature);
                break;
            default:
                ok = c.FeedForward != null && Gains(c.FeedForward.Lambda) && Gains(c.FeedForward.K1) && Gains(c.FeedForward.K2);
                break;
        }
        if (!ok)
            errors.Add("Kontrolcü kazançlarının her biri tam 4 sonlu ve negatif olmayan sayı olmalıdır.");
    }

    // Kapı görevi: kapı ile kol her çözücü adımında eşlendiği için sabit adımlı çözücü gerekir.
    private static void CheckDoor(LabSession s, ClosedLoopSettings c, List<string> errors)
    {
        if (!SolverFactory.IsFixedStep(s.Solver))
            errors.Add("Kapı görevi sabit adımlı bir çözücü ister (Euler, Heun veya RK4): kapı her adımda kolla eşlenir.");
        if (c.DoorCustomers < 1 || c.DoorCustomers > CustomerGroup.MaxCount)
            errors.Add("Müşteri sayısı 1 ile " + CustomerGroup.MaxCount + " arasında olmalıdır.");
        if (Bad(c.DoorAutoPressS))
            errors.Add("Zil anı bir sayı olmalıdır (negatif: yalnız düğmeyle).");
        if (Bad(c.PlanApproachS) || c.PlanApproachS <= 0.0)
            errors.Add("Başlangıç noktasına yaklaşma süresi sıfırdan büyük olmalıdır.");
    }

    // PS-STSMC: süper-büküm kazançları, pozitif zaman sabitleri, 0 < m_max ≤ 0,5 kg, Y_min ≥ 0.
    private static bool EstimatorOk(PayloadSignatureGains g)
    {
        return g != null && Gains(g.Lambda) && Gains(g.K1) && Gains(g.K2) && g.RiseTimeS > 0.0 && g.FallTimeS > 0.0
            && g.FilterTimeS > 0.0 && g.MaxPayloadKg > 0.0 && g.MaxPayloadKg <= Payload.MaxMassKg && g.MinSignature >= 0.0
            && !Bad(g.RiseTimeS) && !Bad(g.FallTimeS) && !Bad(g.FilterTimeS) && !Bad(g.MinSignature);
    }

    // Görev sayıları, hedef açıların sınırları ve görevin kurulabilmesi (ters kinematik).
    private static void CheckTask(LabSession s, ClosedLoopSettings c, List<string> errors)
    {
        if (c.PickAndPlace && (Bad(c.PickTimeS) || c.PickTimeS < 0.0))
            errors.Add("Al-bırak anı negatif olmayan bir sayı olmalıdır.");
        if (Bad(c.StartTimeS) || c.StartTimeS < 0.0)
            errors.Add("Görevin başlama anı t0 negatif olamaz.");
        if (c.Task == TaskKind.JointQuintic || c.Task == TaskKind.Cartesian)
        {
            if (Bad(c.MotionDurationS) || c.MotionDurationS <= 0.0)
                errors.Add("Hareket süresi T sıfırdan büyük olmalıdır.");
        }
        if (c.Task == TaskKind.JointStep || c.Task == TaskKind.JointQuintic)
            CheckTarget(s, c.TargetQRad, errors);
        if (c.Task == TaskKind.Circle && (Bad(c.CircleRadiusM) || c.CircleRadiusM <= 0.0 || Bad(c.CirclePeriodS)
            || c.CirclePeriodS <= 0.0 || Bad(c.CircleApproachS) || c.CircleApproachS <= 0.0 || Bad(c.CircleRampS) || c.CircleRampS < 0.0))
            errors.Add("Çemberin yarıçapı, tur süresi ve yaklaşma süresi sıfırdan büyük, yumuşak başlama süresi negatif olmayan sayı olmalıdır.");
        if (c.Task == TaskKind.Basketball && (Bad(c.BallMassKg) || c.BallMassKg < 0.0 || c.BallMassKg + s.Payload.MassKg > Payload.MaxMassKg))
            errors.Add("Top kütlesi negatif olamaz; top ile yükün toplamı en çok 0,5 kg olabilir.");
        if (c.PushEnabled && (Bad(c.PushTimeS) || c.PushTimeS < 0.0))
            errors.Add("Otomatik dürtme anı negatif olmayan bir sayı olmalıdır.");
        if (c.Task == TaskKind.BoxDrop && (Bad(c.BoxPedestalM) || c.BoxPedestalM < 0.0 || c.BoxPedestalM > 0.3))
            errors.Add("Kaide yüksekliği 0 ile 300 mm arasında olmalıdır.");
        if (c.Task == TaskKind.JamPacking && (Bad(c.BeltSpeedMps) || c.BeltSpeedMps < 0.005 || c.BeltSpeedMps > 0.1))
            errors.Add("Bant hızı 5 ile 100 mm/s arasında olmalıdır.");
        if (c.Task == TaskKind.Obstacle && (Bad(c.ObstacleHeightM) || c.ObstacleHeightM < 0.0 || c.ObstacleHeightM > 0.3))
            errors.Add("Engel yüksekliği 0 ile 300 mm arasında olmalıdır.");
        if ((c.Task == TaskKind.PickPlace || c.Task == TaskKind.BoxDrop || c.Task == TaskKind.Obstacle || c.Task == TaskKind.JamPacking
            || c.Task == TaskKind.Stack) && (Bad(c.BlockMassKg) || c.BlockMassKg < 0.0
            || c.BlockMassKg + s.Payload.MassKg > Payload.MaxMassKg))
            errors.Add("Blok kütlesi negatif olamaz; blok ile yükün toplamı en çok 0,5 kg olabilir.");
        if ((c.Task == TaskKind.PickPlace || c.Task == TaskKind.Drawing || c.Task == TaskKind.Basketball || c.Task == TaskKind.BoxDrop
            || c.Task == TaskKind.Obstacle || c.Task == TaskKind.JamPacking || c.Task == TaskKind.Stack)
            && (Bad(c.PlanApproachS) || c.PlanApproachS <= 0.0))
            errors.Add("Başlangıç noktasına yaklaşma süresi sıfırdan büyük olmalıdır.");
        if (errors.Count == 0)
            CheckBuild(s, c, errors);
    }

    // Görev kolun yapabileceği bir görev mi (yapamıyorsa nedeni sayılarla) ve kurulabiliyor mu.
    private static void CheckBuild(LabSession s, ClosedLoopSettings c, List<string> errors)
    {
        string why = TaskFeasibility.Explain(c, s.Parameters, s.Environment.GravityMps2, s.Payload.MassKg);
        if (why.Length > 0)
        {
            errors.Add(why);
            return;
        }
        string error;
        if (ClosedLoopBuilder.CreateTask(c, s.Parameters, s.InitialQRad, out error, s.Environment.GravityMps2) == null)
            errors.Add(error);
    }

    private static void CheckTarget(LabSession s, double[] target, List<string> errors)
    {
        if (target == null || target.Length != 4)
        {
            errors.Add("Hedef eklem açıları 4 eleman olmalıdır.");
            return;
        }
        for (int i = 0; i < 4; i++)
        {
            if (Bad(target[i]) || target[i] < s.Parameters.LowerLimitRad[i] || target[i] > s.Parameters.UpperLimitRad[i])
                errors.Add("Eklem " + (i + 1) + " hedef açısı eklem sınırlarının dışında veya geçersiz.");
        }
    }

    private static bool Gains(double[] g)
    {
        if (g == null || g.Length != 4)
            return false;
        for (int i = 0; i < 4; i++)
        {
            if (Bad(g[i]) || g[i] < 0.0)
                return false;
        }
        return true;
    }

    private static bool Bad(double v) { return double.IsNaN(v) || double.IsInfinity(v); }

    private static string Fmt(double v) { return v.ToString("0.###", Turkish); }
}
