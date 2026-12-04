#nullable enable
namespace RobotArm.Simulation;

// Sözleşme enum'ları. JSON'da SAYI olarak gider; sıra değiştirilmez, yeni üye yalnız sona eklenir.
// Adlar eski çekirdeğin enum'larıyla (SolverKind, ControllerKind …) bilerek aynı değildir: kök ad alanındaki aynı adlı
// bir tip, taşınan çekirdekte eskisinin yerine geçerdi. Üye sıraları ise eski çekirdekle aynıdır. Eskisiyle aynı adı
// taşıyan tek enum TaskKind'dır; o yüzden Contract/TaskKind.cs içinde, ayrı ad alanındadır.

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

/// <summary>Çemberin düzlemi (eski CirclePlane ile aynı sıra).</summary>
public enum CirclePlaneType
{
    /// <summary>0: yatay (z sabit).</summary>
    Horizontal,

    /// <summary>1: düşey x–z (y sabit).</summary>
    Vertical,
}

/// <summary>Çizilecek şekil (eski DrawingShape ile aynı sıra).</summary>
public enum DrawingShapeType
{
    /// <summary>0: kare.</summary>
    Square,

    /// <summary>1: üçgen.</summary>
    Triangle,

    /// <summary>2: yıldız.</summary>
    Star,

    /// <summary>3: yazı.</summary>
    Text,

    /// <summary>4: serbest çizim.</summary>
    Freehand,
}

/// <summary>Sahnedeki nesnenin türü.</summary>
public enum SceneObjectType
{
    /// <summary>0: blok.</summary>
    Block,

    /// <summary>1: masadaki hedef alanı.</summary>
    Spot,

    /// <summary>2: kutu (ağzı açık). Altındaki kaide ayrı bir nesnedir (14).</summary>
    Box,

    /// <summary>3: engel.</summary>
    Obstacle,

    /// <summary>4: kavanoz.</summary>
    Jar,

    /// <summary>5: taşıma bandı.</summary>
    Belt,

    /// <summary>6: koli.</summary>
    Crate,

    /// <summary>7: kalem.</summary>
    Pen,

    /// <summary>8: basket topu.</summary>
    Ball,

    /// <summary>9: pota (pano ve çember).</summary>
    Hoop,

    /// <summary>10: file (pointsM: uç uca nokta çiftleri).</summary>
    Net,

    /// <summary>11: kapı.</summary>
    Door,

    /// <summary>12: müşteri.</summary>
    Customer,

    /// <summary>13: izlenecek yol ya da kılavuz çizgisi (pointsM).</summary>
    Path,

    /// <summary>14: kutunun altındaki kaide.</summary>
    Pedestal,

    /// <summary>15: kapının zil düğmesi.</summary>
    Bell,

    /// <summary>16: kalem izi, kâğıttaki mürekkep (pointsM; her kalem inişi ayrı nesne).</summary>
    Ink,

    /// <summary>17: laboratuvar masası (üst yüzü z = 0). Yalnız RunInfo.staticObjects'te gelir.</summary>
    Table,

    /// <summary>18: çizim kâğıdı (z = 0'da, kalınlıksız). Yalnız RunInfo.staticObjects'te gelir.</summary>
    Paper,

    /// <summary>19: referans hareketin o anki hedef noktası. Her karede gelir; canlı SetReference'tan sonraki karede yeni yerde.</summary>
    Target,

    /// <summary>20: süs; fiziğe ve çarpışmaya girmez (zemin, kaldırım, paspas, menteşe, takoz, tabela). Yalnız RunInfo.staticObjects'te.</summary>
    Decor,
}
