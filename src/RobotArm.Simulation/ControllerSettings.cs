#nullable enable
namespace RobotArm.Simulation;

// Kontrolcü kazançları, eklem başına 4 sayı. Varsayılanlar eski çekirdeğin *Gains.Default() değerleridir.

/// <summary>PID kazançları.</summary>
public sealed record PidSettings
{
    /// <summary>Oransal kazanç, N·m/rad.</summary>
    public double[] KpNmPerRad { get; init; } = [6.0, 6.0, 6.0, 2.0];

    /// <summary>İntegral kazancı, N·m/(rad·s).</summary>
    public double[] KiNmPerRadS { get; init; } = [5.0, 20.0, 20.0, 8.0];

    /// <summary>Türev kazancı, N·m·s/rad.</summary>
    public double[] KdNmSPerRad { get; init; } = [0.3, 0.6, 0.3, 0.05];
}

/// <summary>Hesaplanmış tork (CT) kazançları.</summary>
public sealed record ComputedTorqueSettings
{
    /// <summary>Konum kazancı, 1/s².</summary>
    public double[] KpPerS2 { get; init; } = [1600.0, 1600.0, 1800.0, 1800.0];

    /// <summary>Hız kazancı, 1/s.</summary>
    public double[] KdPerS { get; init; } = [350.0, 350.0, 350.0, 350.0];

    /// <summary>Model, tutma aralığının ortasındaki tahmini durumda mı hesaplanır.</summary>
    public bool PredictHalfSample { get; init; } = true;
}

/// <summary>STSMC ve FF-STSMC kazançları.</summary>
public sealed record SuperTwistingSettings
{
    /// <summary>Kayma yüzeyi eğimi Λ, 1/s.</summary>
    public double[] LambdaPerS { get; init; } = [20.0, 20.0, 20.0, 20.0];

    /// <summary>Karekök terimi kazancı k1, rad^½/s^(3/2).</summary>
    public double[] K1 { get; init; } = [14.53, 14.53, 21.16, 47.74];

    /// <summary>İntegral terimi kazancı k2, rad/s³.</summary>
    public double[] K2RadPerS3 { get; init; } = [103.2, 103.2, 218.9, 1114.3];

    /// <summary>Yarım örnek öngörüsü (yalnız STSMC kullanır).</summary>
    public bool PredictHalfSample { get; init; } = true;
}

/// <summary>PD + yerçekimi (PD+G) kazançları.</summary>
public sealed record PdGravitySettings
{
    /// <summary>Oransal kazanç, N·m/rad.</summary>
    public double[] KpNmPerRad { get; init; } = [6.0, 6.0, 6.0, 2.0];

    /// <summary>Türev kazancı, N·m·s/rad.</summary>
    public double[] KdNmSPerRad { get; init; } = [0.3, 0.6, 0.3, 0.05];

    /// <summary>Yerçekimi ileri beslemesi açık mı.</summary>
    public bool GravityFeedForward { get; init; } = true;
}

/// <summary>PS-STSMC kazançları, yük kestirimi ve bulanık kazanç denetleyicisi.</summary>
public sealed record PayloadSignatureSettings
{
    /// <summary>Kayma yüzeyi eğimi Λ, 1/s.</summary>
    public double[] LambdaPerS { get; init; } = [20.0, 20.0, 20.0, 20.0];

    /// <summary>Karekök terimi kazancı k1, rad^½/s^(3/2).</summary>
    public double[] K1 { get; init; } = [14.53, 14.53, 21.16, 47.74];

    /// <summary>İntegral terimi kazancı k2, rad/s³.</summary>
    public double[] K2RadPerS3 { get; init; } = [103.2, 103.2, 218.9, 1114.3];

    /// <summary>Kestirim artarken zaman sabiti, s.</summary>
    public double RiseTimeS { get; init; } = 0.02;

    /// <summary>Kestirim azalırken zaman sabiti, s.</summary>
    public double FallTimeS { get; init; } = 0.1;

    /// <summary>Süper-büküm çıkışının süzgeç zaman sabiti, s.</summary>
    public double FilterTimeS { get; init; } = 0.02;

    /// <summary>Kestirimin üst sınırı, kg.</summary>
    public double MaxPayloadKg { get; init; } = RobotArmLimits.MaxPayloadKg;

    /// <summary>İmzanın en küçük büyüklüğü, N·m/kg; altında kestirim tutulur.</summary>
    public double MinSignatureNmPerKg { get; init; } = 0.2;

    /// <summary>Kestirim üst sınırdan mı başlar (kapalıysa estimatedPayloadKg'den).</summary>
    public bool StartAtMax { get; init; }

    /// <summary>Bulanık kazanç denetleyicisi açık mı.</summary>
    public bool FuzzyEnabled { get; init; } = true;

    /// <summary>Kestirim değişince sarsıntısız aktarım yapılsın mı.</summary>
    public bool BumplessTransfer { get; init; }
}
