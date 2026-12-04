namespace RobotArm.Simulation.Controllers;

/// <summary>Koşu sırasında yükü kestiren kontrolcü (PS-STSMC): kestirim ve kazanç ölçeği dışarıdan okunur.</summary>
public interface IPayloadEstimator
{
    /// <summary>Kontrolcünün o anki yük kestirimi m̂, kg.</summary>
    double EstimatedPayloadKg { get; }

    /// <summary>Süper-büküm kazançlarının o anki ölçeği γ (bulanık denetleyici; kapalıysa 1).</summary>
    double GainScale { get; }
}
