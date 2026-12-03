#nullable enable
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace RobotArm.Simulation;

/// <summary>
/// Koşunun bir anı, sayfanın aldığı biçimde, SI birimleriyle. Sayfanın gösterdiği her değer buradadır; sayfa hiçbir
/// fiziksel değeri kendisi hesaplamaz (WEB.S.5). Tanımsız değer null'dur, NaN değil.
/// </summary>
/// <param name="TS">Zaman, s. camelCase kuralı "TS" adını "ts" yapardı; bu yüzden JSON adı açıkça verilir.</param>
/// <param name="QRad">Eklem açıları, rad (4).</param>
/// <param name="QDotRad">Eklem hızları, rad/s (4).</param>
/// <param name="QRefRad">Referans açıları, rad (4); açık çevrimde null.</param>
/// <param name="ErrorRad">Takip hatası qRef − q, rad (4); açık çevrimde null.</param>
/// <param name="MaxErrorRad">Bu andaki en büyük |hata|, rad; açık çevrimde null.</param>
/// <param name="TauNm">Eklemlere uygulanan tork, N·m (4).</param>
/// <param name="ToolPosM">Takım noktası (x, y, z), m.</param>
/// <param name="JointPosM">Taban, omuz, dirsek, bilek, takım noktaları (5 × [x, y, z]), m; kol bunlardan çizilir.</param>
/// <param name="PayloadKg">O anki gerçek yük, kg.</param>
/// <param name="EstimatedPayloadKg">Yük kestirimi, kg; PS-STSMC değilse null.</param>
/// <param name="GainScale">Bulanık kazanç ölçeği γ; PS-STSMC değilse null, bulanık kapalıysa 1.</param>
/// <param name="StatusText">Durum etiketi (Türkçe).</param>
public sealed record Frame(
    [property: JsonPropertyName("tS")] double TS,
    double[] QRad,
    double[] QDotRad,
    double[]? QRefRad,
    double[]? ErrorRad,
    double? MaxErrorRad,
    double[] TauNm,
    double[] ToolPosM,
    double[][] JointPosM,
    double PayloadKg,
    double? EstimatedPayloadKg,
    double? GainScale,
    string StatusText);

/// <summary>Toplu koşunun sonucu.</summary>
/// <param name="Frames">Bütün kareler; ilki t = 0.</param>
/// <param name="StopReason">Koşu erken durduysa nedeni (Türkçe); süre dolduysa null.</param>
public sealed record RunResult(List<Frame> Frames, string? StopReason);
