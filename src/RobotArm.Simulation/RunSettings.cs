#nullable enable
using System.Collections.Generic;
using RobotArm.Simulation.Contract;

namespace RobotArm.Simulation;

/// <summary>
/// Referans hareketin ayarları (taskKind 0–2; tür TaskKind ile seçilir). Parametrelerin içinde ve canlı SetReference
/// mesajında aynı kayıt kullanılır.
/// </summary>
public sealed record ReferenceSettings
{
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

    /// <summary>Kurallar; boş liste geçerli demektir. Kartezyen hedefin erişilebilirliğini çekirdek denetler (ters kinematik).</summary>
    public List<string> Problems(TaskKind taskKind)
    {
        var problems = new List<string>();
        if (!TaskSettings.IsReference(taskKind))
        {
            problems.Add($"taskKind: referans hareket değil ({(int)taskKind}); 0, 1 ya da 2 olmalıdır.");
            return problems;
        }
        Checks.NotNegative(problems, "reference.startTimeS", StartTimeS);
        if (taskKind != TaskKind.JointStep)
            Checks.Positive(problems, "reference.motionDurationS", MotionDurationS, RobotArmLimits.MaxDurationS);
        if (taskKind == TaskKind.Cartesian)
        {
            bool pointOk = Checks.Finite(problems, "reference.targetPosM", TargetPosM, 3);
            if (!double.IsFinite(PitchRad)) problems.Add("reference.pitchRad: sonlu bir sayı olmalıdır.");
            else if (pointOk)
            {
                string unreachable = CoreRules.CartesianProblem(this);
                if (unreachable.Length > 0) problems.Add(unreachable);
            }
        }
        else
        {
            Checks.JointAngles(problems, "reference.targetQRad", TargetQRad);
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
