#nullable enable
namespace RobotArm.Simulation;

// Sözleşme enum'ları. JSON'da SAYI olarak gider; sıra değiştirilmez, yeni üye yalnız sona eklenir.
// Adlar eski çekirdeğin enum'larıyla (SolverKind, ControllerKind …) bilerek aynı değildir: kök ad alanındaki aynı adlı
// bir tip, taşınan çekirdekte eskisinin yerine geçerdi. Üye sıraları ise eski çekirdekle aynıdır.

/// <summary>Koşu türü.</summary>
public enum LoopMode
{
    /// <summary>0: açık çevrim (girişler doğrudan uygulanır).</summary>
    OpenLoop,

    /// <summary>1: kapalı çevrim (kontrolcü referansı izler).</summary>
    ClosedLoop,
}

/// <summary>Çözücü (eski SolverKind ile aynı sıra).</summary>
public enum SolverType
{
    /// <summary>0: açık Euler.</summary>
    Euler,

    /// <summary>1: Heun (RK2).</summary>
    Heun,

    /// <summary>2: klasik RK4.</summary>
    Rk4,

    /// <summary>3: Dormand–Prince RK45 (uyarlamalı adım).</summary>
    DormandPrince,
}

/// <summary>Ortam (eski GravityEnvironment.Presets sırası, sonda özel g).</summary>
public enum EnvironmentType
{
    /// <summary>0: Dünya.</summary>
    Earth,

    /// <summary>1: Ay.</summary>
    Moon,

    /// <summary>2: Mars.</summary>
    Mars,

    /// <summary>3: yüksek g (Jüpiter düzeyi).</summary>
    HighG,

    /// <summary>4: yörünge (g = 0).</summary>
    Orbit,

    /// <summary>5: özel g (customGravityMps2).</summary>
    Custom,
}

/// <summary>Kontrolcü (eski ControllerKind ile aynı sıra).</summary>
public enum ControllerType
{
    /// <summary>0: bağımsız eklem PID.</summary>
    Pid,

    /// <summary>1: hesaplanmış tork (CT).</summary>
    ComputedTorque,

    /// <summary>2: süper-büküm kayan kip (STSMC).</summary>
    SuperTwisting,

    /// <summary>3: ileri beslemeli süper-büküm (FF-STSMC).</summary>
    FeedForwardSuperTwisting,

    /// <summary>4: PD + yerçekimi (PD+G).</summary>
    PdGravity,

    /// <summary>5: yük imzalı süper-büküm (PS-STSMC).</summary>
    PayloadSignature,
}

/// <summary>Kapalı çevrimde eyleyici (eski ActuatorKind ile aynı sıra).</summary>
public enum ActuatorType
{
    /// <summary>0: ideal tork.</summary>
    IdealTorque,

    /// <summary>1: DC motor (zıt EMK ve gerilim sınırı).</summary>
    Motor,
}

/// <summary>Referans türü (eski TaskKind'ın ilk üç üyesi).</summary>
public enum ReferenceType
{
    /// <summary>0: eklem basamağı.</summary>
    JointStep,

    /// <summary>1: eklem uzayında beşinci derece yörünge.</summary>
    JointQuintic,

    /// <summary>2: Kartezyen hedef.</summary>
    Cartesian,
}

/// <summary>Açık çevrim girişinin türü (eski InputMode ile aynı sıra).</summary>
public enum InputType
{
    /// <summary>0: tork, N·m.</summary>
    Torque,

    /// <summary>1: gerilim, V.</summary>
    Voltage,
}

/// <summary>Açık çevrim giriş sinyalinin biçimi (eski InputShape ile aynı sıra).</summary>
public enum SignalShape
{
    /// <summary>0: sabit.</summary>
    Constant,

    /// <summary>1: stepTimeS anında basamak.</summary>
    Step,

    /// <summary>2: sinüs.</summary>
    Sine,
}

/// <summary>Algılayıcı (eski SensorKind ile aynı sıra).</summary>
public enum SensorType
{
    /// <summary>0: ideal ölçüm.</summary>
    Ideal,

    /// <summary>1: enkoder (nicemleme ve isteğe bağlı gürültü).</summary>
    Encoder,
}
