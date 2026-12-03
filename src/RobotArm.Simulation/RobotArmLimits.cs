#nullable enable
using System;

namespace RobotArm.Simulation;

/// <summary>
/// Problems() denetimlerinin sınırları. Değerler eski çekirdekten alındı (SettingsValidator, ClosedLoopValidator, Payload,
/// ArmParameters.Default). Eren: çekirdek taşınınca yük ve eklem sınırları doğrudan oradan okunsun, burada kopya kalmasın.
/// </summary>
public static class RobotArmLimits
{
    /// <summary>Üreticinin taşıma kapasitesi, kg.</summary>
    public const double MaxPayloadKg = 0.5;

    /// <summary>Özel yerçekiminin üst sınırı, m/s².</summary>
    public const double MaxGravityMps2 = 100.0;

    /// <summary>Sabit adımın üst sınırı, s.</summary>
    public const double MaxStepS = 0.05;

    /// <summary>Motor eyleyicisinde sabit adımın üst sınırı, s.</summary>
    public const double MaxMotorStepS = 0.0002;

    /// <summary>Örnekleme süresinin üst sınırı, s.</summary>
    public const double MaxSampleTimeS = 0.05;

    /// <summary>Koşu süresinin üst sınırı, s.</summary>
    public const double MaxDurationS = 600.0;

    /// <summary>Kare aralığının üst sınırı, s.</summary>
    public const double MaxOutputIntervalS = 0.1;

    /// <summary>Bir koşunun en çok kare sayısı (10 dakika, 10 ms).</summary>
    public const int MaxFrames = 60000;

    /// <summary>Oynatma hızının üst sınırı, kat.</summary>
    public const double MaxSpeedFactor = 100.0;

    /// <summary>Enkoderin tur başına en az sayımı.</summary>
    public const int MinEncoderCountsPerRev = 16;

    /// <summary>Açık çevrimde Dormand–Prince'in örnek aralığı, s (eski LabSession ile aynı).</summary>
    public const double DormandPrinceSampleS = 0.005;

    private static readonly double[] LowerRad = [-Math.PI, -1.5, -1.5, -1.7];
    private static readonly double[] UpperRad = [Math.PI, 1.5, 1.4, 1.97];

    /// <summary>Eklemin alt açı sınırı, rad (joint: 0–3).</summary>
    public static double LowerLimitRad(int joint) => LowerRad[joint];

    /// <summary>Eklemin üst açı sınırı, rad (joint: 0–3).</summary>
    public static double UpperLimitRad(int joint) => UpperRad[joint];
}
