#nullable enable
using System.Collections.Generic;

namespace RobotArm.Simulation;

/// <summary>Kapalı çevrim referansı. Parametrelerin içinde ve canlı SetReference mesajında aynı kayıt kullanılır.</summary>
public sealed record ReferenceSettings
{
    /// <summary>Referans türü.</summary>
    public ReferenceType Type { get; init; } = ReferenceType.JointQuintic;

    /// <summary>Eklem basamağı ve beşinci derece için hedef açılar, rad.</summary>
    public double[] TargetQRad { get; init; } = [0.5, -0.2, 0.2, 0.8];

    /// <summary>Kartezyen hedef konumu (x, y, z), m.</summary>
    public double[] TargetPosM { get; init; } = [0.2, 0.05, 0.15];

    /// <summary>Kartezyen hedefte takım eğimi, rad.</summary>
    public double PitchRad { get; init; }

    /// <summary>Kartezyen hedefte ters kinematik dirsek dalı.</summary>
    public bool ElbowUp { get; init; } = true;

    /// <summary>Basamak anı ya da hareketin başlama anı, s. SetReference'ta kullanılmaz (hareket hemen başlar).</summary>
    public double StartTimeS { get; init; }

    /// <summary>Beşinci derece ve Kartezyen hareketin süresi, s.</summary>
    public double MotionDurationS { get; init; } = 2.0;

    /// <summary>Kurallar; boş liste geçerli demektir. Erişilebilirlik (ters kinematik) çekirdek taşınınca eklenecek (Eren).</summary>
    public List<string> Problems(string prefix = "reference")
    {
        var problems = new List<string>();
        if (!Checks.Known(problems, $"{prefix}.type", Type)) return problems;
        Checks.NotNegative(problems, $"{prefix}.startTimeS", StartTimeS);
        if (Type != ReferenceType.JointStep)
            Checks.Positive(problems, $"{prefix}.motionDurationS", MotionDurationS, RobotArmLimits.MaxDurationS);
        if (Type == ReferenceType.Cartesian)
        {
            Checks.Finite(problems, $"{prefix}.targetPosM", TargetPosM, 3);
            if (!double.IsFinite(PitchRad)) problems.Add($"{prefix}.pitchRad: sonlu bir sayı olmalıdır.");
        }
        else
        {
            Checks.JointAngles(problems, $"{prefix}.targetQRad", TargetQRad);
        }
        return problems;
    }
}

/// <summary>Bir eklemin açık çevrim giriş sinyali.</summary>
public sealed record JointSignal
{
    /// <summary>Sinyalin biçimi.</summary>
    public SignalShape Shape { get; init; } = SignalShape.Constant;

    /// <summary>Sabit değer, basamak yüksekliği ya da sinüs genliği; inputType'a göre N·m ya da V.</summary>
    public double AmplitudeNmOrV { get; init; }

    /// <summary>Basamak anı, s.</summary>
    public double StepTimeS { get; init; }

    /// <summary>Sinüsün frekansı, Hz.</summary>
    public double FrequencyHz { get; init; }
}

/// <summary>Algılayıcı.</summary>
public sealed record SensorSettings
{
    /// <summary>Algılayıcı türü.</summary>
    public SensorType Type { get; init; } = SensorType.Ideal;

    /// <summary>Enkoderin tur başına sayımı.</summary>
    public int EncoderCountsPerRev { get; init; } = 4096;

    /// <summary>Açı gürültüsünün standart sapması, rad.</summary>
    public double NoiseStdRad { get; init; }

    /// <summary>Gürültü tohumu.</summary>
    public int NoiseSeed { get; init; } = 1;
}
