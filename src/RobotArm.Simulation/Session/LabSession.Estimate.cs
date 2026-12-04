using RobotArm.Simulation.Controllers;

namespace RobotArm.Simulation.Session;

/// <summary>Oturumun yük kestirimi kısmı: PS-STSMC'nin m̂ ve γ değerleri canlı okumaya yazılır.</summary>
public partial class LabSession
{
    /// <summary>Kapalı çevrimde yükü kestiren kontrolcü (PS-STSMC); yoksa null.</summary>
    public IPayloadEstimator PayloadEstimator
    {
        get { return loop == null ? null : loop.Controller as IPayloadEstimator; }
    }

    // Okumada: kestirim, kazanç ölçeği ve karşılaştırma için gerçek yük (tesisin o anki yükü).
    private void PlaceEstimate(LiveReadout r)
    {
        r.TruePayloadKg = History[History.Count - 1].PayloadKg;
        IPayloadEstimator e = PayloadEstimator;
        if (e == null)
            return;
        r.EstimatedPayloadKg = e.EstimatedPayloadKg;
        r.GainScale = e.GainScale;
    }
}
