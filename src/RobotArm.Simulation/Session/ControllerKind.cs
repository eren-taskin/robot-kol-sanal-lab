namespace RobotArm.Simulation.Session;

/// <summary>Formda seçilebilen kontrolcüler.</summary>
public enum ControllerKind
{
    /// <summary>Bağımsız eklem PID'i (taban çizgisi).</summary>
    Pid,

    /// <summary>Hesaplanmış tork (CT).</summary>
    ComputedTorque,

    /// <summary>Süper-büküm kayan kip (STSMC).</summary>
    SuperTwisting,

    /// <summary>İleri beslemeli süper-büküm kayan kip (FF-STSMC).</summary>
    FeedForwardSuperTwisting,

    /// <summary>PD + yerçekimi ileri beslemesi (PD+G); ileri besleme koşu sırasında açılıp kapatılabilir.</summary>
    PdGravity,

    /// <summary>Yük imzalı süper-büküm (PS-STSMC): STSMC, modeli koşu sırasında öğrenilen yük kestirimiyle.</summary>
    PayloadSignature,
}
