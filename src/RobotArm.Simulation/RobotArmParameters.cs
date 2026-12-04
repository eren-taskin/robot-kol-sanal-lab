#nullable enable
using System;
using System.Collections.Generic;
using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation;

/// <summary>
/// Bir koşunun ihtiyaç duyduğu her şey, SI birimleriyle. Sayfa bunu GET defaults ile alır, düzenler ve Start ile geri
/// gönderir. Varsayılan koşu ekip kararıdır: kapalı çevrim, PS-STSMC (bulanık açık), Dünya, yük ve tahmini yük 0,
/// 2 s'lik beşinci derece hareket, 5 s. Öteki varsayılanlar eski LabSession ve ClosedLoopSettings ile aynıdır.
/// Sözleşme: docs/web_sozlesme.md. Alan eklemek ya da ad değiştirmek sözleşme değişikliğidir.
/// </summary>
public sealed partial record RobotArmParameters
{
    /// <summary>Açık ya da kapalı çevrim.</summary>
    public LoopMode LoopMode { get; init; } = LoopMode.ClosedLoop;

    /// <summary>Çözücü.</summary>
    public SolverType Solver { get; init; } = SolverType.Rk4;

    /// <summary>Sabit adımlı çözücülerin adımı, s.</summary>
    public double StepS { get; init; } = 0.0005;

    /// <summary>Dormand–Prince bağıl toleransı.</summary>
    public double RelativeTolerance { get; init; } = 1e-6;

    /// <summary>Dormand–Prince mutlak toleransı.</summary>
    public double AbsoluteTolerance { get; init; } = 1e-9;

    /// <summary>Kontrolcünün örnekleme süresi Ts, s.</summary>
    public double SampleTimeS { get; init; } = 0.002;

    /// <summary>İki kare arasındaki simülasyon zamanı, s.</summary>
    public double OutputIntervalS { get; init; } = 0.01;

    /// <summary>Koşunun süresi, s.</summary>
    public double DurationS { get; init; } = 5.0;

    /// <summary>Oynatma hızı: 1 gerçek zaman. Motoru değil, hub'ın temposunu etkiler; toplu koşuda kullanılmaz.</summary>
    public double SpeedFactor { get; init; } = 1.0;

    /// <summary>Ortam.</summary>
    public EnvironmentType Environment { get; init; } = EnvironmentType.Earth;

    /// <summary>Ortam özel iken yerçekimi ivmesi, m/s².</summary>
    public double CustomGravityMps2 { get; init; } = 9.81;

    /// <summary>Takım noktasındaki gerçek yük, kg.</summary>
    public double PayloadKg { get; init; }

    /// <summary>Başlangıç eklem açıları, rad.</summary>
    public double[] Q0Rad { get; init; } = [0.0, 0.0, 0.0, 0.0];

    /// <summary>Başlangıç eklem hızları, rad/s.</summary>
    public double[] QDot0RadPerS { get; init; } = [0.0, 0.0, 0.0, 0.0];

    /// <summary>Açık çevrim girişlerinin türü.</summary>
    public InputType InputType { get; init; } = InputType.Torque;

    /// <summary>Açık çevrim giriş sinyalleri (4 eklem).</summary>
    public JointSignal[] Inputs { get; init; } = [new(), new(), new(), new()];

    /// <summary>Kontrolcü.</summary>
    public ControllerType Controller { get; init; } = ControllerType.PayloadSignature;

    /// <summary>PID kazançları.</summary>
    public PidSettings Pid { get; init; } = new();

    /// <summary>CT kazançları.</summary>
    public ComputedTorqueSettings ComputedTorque { get; init; } = new();

    /// <summary>STSMC kazançları.</summary>
    public SuperTwistingSettings SuperTwisting { get; init; } = new();

    /// <summary>FF-STSMC kazançları.</summary>
    public SuperTwistingSettings FeedForwardSuperTwisting { get; init; } = new();

    /// <summary>PD+G kazançları.</summary>
    public PdGravitySettings PdGravity { get; init; } = new();

    /// <summary>PS-STSMC kazançları ve bulanık denetleyici.</summary>
    public PayloadSignatureSettings PayloadSignature { get; init; } = new();

    /// <summary>Kontrolcünün modelindeki tahmini yük, kg.</summary>
    public double EstimatedPayloadKg { get; init; }

    /// <summary>Kapalı çevrimde eyleyici.</summary>
    public ActuatorType Actuator { get; init; } = ActuatorType.IdealTorque;

    /// <summary>Algılayıcı.</summary>
    public SensorSettings Sensor { get; init; } = new();

    /// <summary>Kapalı çevrim görevi. Açık çevrimde yok sayılır.</summary>
    public TaskKind TaskKind { get; init; } = TaskKind.JointQuintic;

    /// <summary>Referans hareketin ayarları (taskKind 0–2).</summary>
    public ReferenceSettings Reference { get; init; } = new();

    /// <summary>Plan görevlerinin ayarları (taskKind 3 ve sonrası).</summary>
    public TaskSettings TaskSettings { get; init; } = new();

    /// <summary>
    /// Sunucunun koşudan önce denetlediği kurallar; boş liste "başlat" demektir. Her mesaj JSON alan adıyla başlar.
    /// Bu kurallar geçince çekirdeğin kuralları da çalışır (CoreRules: başlangıç pozunun zeminin üstünde olması,
    /// Kartezyen hedefin ve bloğun erişilebilirliği, bloğun B alanına uzaklığı, yükün taşınabilmesi).
    /// </summary>
    public List<string> Problems()
    {
        var problems = new List<string>();
        CheckRun(problems);
        CheckPlant(problems);
        if (LoopMode == LoopMode.ClosedLoop) CheckClosedLoop(problems);
        else CheckInputs(problems);
        if (problems.Count == 0) problems.AddRange(CoreRules.Problems(this));
        return problems;
    }

    /// <summary>
    /// Canlı yük girişinin kuralı: yük sınırın içinde olmalı, görev nesne taşıyorsa nesneyle birlikte de aşmamalı.
    /// </summary>
    public List<string> PayloadProblems(double payloadKg)
    {
        var problems = new List<string>();
        CheckPayload(problems, payloadKg);
        if (problems.Count == 0 && LoopMode == LoopMode.ClosedLoop)
            problems.AddRange(TaskSettings.Problems(TaskKind, payloadKg));
        return problems;
    }

    /// <summary>Canlı hız girişinin kuralı; Problems() ve SetSpeed aynı kuralı kullanır.</summary>
    public static List<string> SpeedProblems(double speedFactor)
    {
        var problems = new List<string>();
        Checks.Positive(problems, "speedFactor", speedFactor, RobotArmLimits.MaxSpeedFactor);
        return problems;
    }

    private void CheckRun(List<string> problems)
    {
        Checks.Known(problems, "loopMode", LoopMode);
        bool fixedStep = Solver != SolverType.DormandPrince;
        if (Checks.Known(problems, "solver", Solver))
        {
            if (fixedStep)
            {
                Checks.Positive(problems, "stepS", StepS, RobotArmLimits.MaxStepS);
            }
            else
            {
                Checks.PositiveFinite(problems, "relativeTolerance", RelativeTolerance);
                Checks.PositiveFinite(problems, "absoluteTolerance", AbsoluteTolerance);
            }
        }
        Checks.Positive(problems, "durationS", DurationS, RobotArmLimits.MaxDurationS);
        Checks.Positive(problems, "outputIntervalS", OutputIntervalS, RobotArmLimits.MaxOutputIntervalS);
        if (LoopMode == LoopMode.ClosedLoop)
            Checks.Positive(problems, "sampleTimeS", SampleTimeS, RobotArmLimits.MaxSampleTimeS);
        problems.AddRange(SpeedProblems(SpeedFactor));
        if (problems.Count > 0) return; // aşağıdaki oranlar geçerli sayılar ister

        if (DurationS < OutputIntervalS)
            problems.Add("durationS: en az bir kare aralığı (outputIntervalS) kadar olmalıdır.");
        if (DurationS / OutputIntervalS > RobotArmLimits.MaxFrames * (1.0 + 1e-9))
            problems.Add($"outputIntervalS: bir koşu en çok {RobotArmLimits.MaxFrames} kare olabilir; aralığı büyütün ya da durationS değerini küçültün.");
        if (LoopMode == LoopMode.ClosedLoop)
        {
            if (fixedStep && !Checks.IsWholeMultiple(SampleTimeS, StepS))
                problems.Add("sampleTimeS: stepS değerinin tam katı olmalıdır.");
            if (!Checks.IsWholeMultiple(OutputIntervalS, SampleTimeS))
                problems.Add("outputIntervalS: sampleTimeS değerinin tam katı olmalıdır.");
        }
        else if (fixedStep && !Checks.IsWholeMultiple(OutputIntervalS, StepS))
        {
            problems.Add("outputIntervalS: stepS değerinin tam katı olmalıdır.");
        }
        else if (!fixedStep && !Checks.IsWholeMultiple(OutputIntervalS, RobotArmLimits.DormandPrinceSampleS))
        {
            problems.Add("outputIntervalS: açık çevrimde Dormand–Prince ile 0.005 s değerinin tam katı olmalıdır.");
        }
    }

    private void CheckPlant(List<string> problems)
    {
        if (Checks.Known(problems, "environment", Environment) && Environment == EnvironmentType.Custom)
            Checks.InRange(problems, "customGravityMps2", CustomGravityMps2, 0.0, RobotArmLimits.MaxGravityMps2);
        CheckPayload(problems, PayloadKg);
        Checks.JointAngles(problems, "q0Rad", Q0Rad);
        Checks.Finite(problems, "qDot0RadPerS", QDot0RadPerS, 4);
    }

    private void CheckInputs(List<string> problems)
    {
        Checks.Known(problems, "inputType", InputType);
        if (Inputs is null || Inputs.Length != 4)
        {
            problems.Add("inputs: her eklem için bir giriş olmalıdır (tam 4).");
            return;
        }
        for (int i = 0; i < 4; i++)
        {
            JointSignal? u = Inputs[i];
            if (u is null)
            {
                problems.Add($"inputs[{i}]: boş olamaz.");
                continue;
            }
            Checks.Known(problems, $"inputs[{i}].shape", u.Shape);
            if (!double.IsFinite(u.AmplitudeNmOrV)) problems.Add($"inputs[{i}].amplitudeNmOrV: sonlu bir sayı olmalıdır.");
            Checks.NotNegative(problems, $"inputs[{i}].stepTimeS", u.StepTimeS);
            Checks.NotNegative(problems, $"inputs[{i}].frequencyHz", u.FrequencyHz);
        }
    }

    private void CheckClosedLoop(List<string> problems)
    {
        if (Checks.Known(problems, "actuator", Actuator) && Actuator == ActuatorType.Motor
            && Solver != SolverType.DormandPrince && StepS > RobotArmLimits.MaxMotorStepS + 1e-12)
            problems.Add("stepS: motor eyleyicisinde en çok 0.0002 s olabilir.");
        Checks.InRange(problems, "estimatedPayloadKg", EstimatedPayloadKg, 0.0, RobotArmLimits.MaxPayloadKg);
        CheckSensor(problems);
        if (Checks.Known(problems, "controller", Controller)) CheckGains(problems);
        CheckTask(problems);
    }

    private void CheckTask(List<string> problems)
    {
        if (!Checks.Known(problems, "taskKind", TaskKind)) return;
        if (!TaskSettings.IsAvailable(TaskKind))
            problems.Add($"taskKind: bu görev web sürümünde henüz yok ({TaskKind}).");
        else if (TaskSettings.IsReference(TaskKind))
            problems.AddRange(Reference is null ? ["reference: boş olamaz."] : Reference.Problems(TaskKind));
        else
            problems.AddRange(TaskSettings is null ? ["taskSettings: boş olamaz."] : TaskSettings.Problems(TaskKind, PayloadKg));
    }

    private static void CheckPayload(List<string> problems, double payloadKg) =>
        Checks.InRange(problems, "payloadKg", payloadKg, 0.0, RobotArmLimits.MaxPayloadKg);

    private void CheckSensor(List<string> problems)
    {
        if (Sensor is null)
        {
            problems.Add("sensor: boş olamaz.");
            return;
        }
        Checks.Known(problems, "sensor.type", Sensor.Type);
        if (Sensor.EncoderCountsPerRev < RobotArmLimits.MinEncoderCountsPerRev)
            problems.Add($"sensor.encoderCountsPerRev: en az {RobotArmLimits.MinEncoderCountsPerRev} olmalıdır.");
        Checks.NotNegative(problems, "sensor.noiseStdRad", Sensor.NoiseStdRad);
    }

    // Yalnız seçilen kontrolcünün kazançları denetlenir (eski ClosedLoopValidator ile aynı).
    private void CheckGains(List<string> problems)
    {
        switch (Controller)
        {
            case ControllerType.Pid when Pid is not null:
                Checks.Gains(problems, "pid.kpNmPerRad", Pid.KpNmPerRad);
                Checks.Gains(problems, "pid.kiNmPerRadS", Pid.KiNmPerRadS);
                Checks.Gains(problems, "pid.kdNmSPerRad", Pid.KdNmSPerRad);
                break;
            case ControllerType.ComputedTorque when ComputedTorque is not null:
                Checks.Gains(problems, "computedTorque.kpPerS2", ComputedTorque.KpPerS2);
                Checks.Gains(problems, "computedTorque.kdPerS", ComputedTorque.KdPerS);
                break;
            case ControllerType.SuperTwisting when SuperTwisting is not null:
                CheckSuperTwisting(problems, "superTwisting", SuperTwisting);
                break;
            case ControllerType.FeedForwardSuperTwisting when FeedForwardSuperTwisting is not null:
                CheckSuperTwisting(problems, "feedForwardSuperTwisting", FeedForwardSuperTwisting);
                break;
            case ControllerType.PdGravity when PdGravity is not null:
                Checks.Gains(problems, "pdGravity.kpNmPerRad", PdGravity.KpNmPerRad);
                Checks.Gains(problems, "pdGravity.kdNmSPerRad", PdGravity.KdNmSPerRad);
                break;
            case ControllerType.PayloadSignature when PayloadSignature is not null:
                CheckPayloadSignature(problems, PayloadSignature);
                break;
            default:
                problems.Add("controller: seçilen kontrolcünün kazançları boş olamaz.");
                break;
        }
    }

    private static void CheckSuperTwisting(List<string> problems, string field, SuperTwistingSettings g)
    {
        Checks.Gains(problems, $"{field}.lambdaPerS", g.LambdaPerS);
        Checks.Gains(problems, $"{field}.k1", g.K1);
        Checks.Gains(problems, $"{field}.k2RadPerS3", g.K2RadPerS3);
    }

    private static void CheckPayloadSignature(List<string> problems, PayloadSignatureSettings g)
    {
        Checks.Gains(problems, "payloadSignature.lambdaPerS", g.LambdaPerS);
        Checks.Gains(problems, "payloadSignature.k1", g.K1);
        Checks.Gains(problems, "payloadSignature.k2RadPerS3", g.K2RadPerS3);
        Checks.PositiveFinite(problems, "payloadSignature.riseTimeS", g.RiseTimeS);
        Checks.PositiveFinite(problems, "payloadSignature.fallTimeS", g.FallTimeS);
        Checks.PositiveFinite(problems, "payloadSignature.filterTimeS", g.FilterTimeS);
        Checks.Positive(problems, "payloadSignature.maxPayloadKg", g.MaxPayloadKg, RobotArmLimits.MaxPayloadKg);
        Checks.NotNegative(problems, "payloadSignature.minSignatureNmPerKg", g.MinSignatureNmPerKg);
    }
}
