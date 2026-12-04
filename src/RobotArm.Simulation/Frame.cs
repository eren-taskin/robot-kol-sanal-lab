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
/// <param name="PayloadKg">Takım noktasındaki o anki gerçek yük, kg; taşınan nesne dahil.</param>
/// <param name="EstimatedPayloadKg">Yük kestirimi, kg; PS-STSMC değilse null.</param>
/// <param name="GainScale">Bulanık kazanç ölçeği γ; PS-STSMC değilse null, bulanık kapalıysa 1.</param>
/// <param name="TaskPhase">Görev aşaması (Türkçe, ör. "taşıyor"); açık çevrimde "girişler uygulanıyor".</param>
/// <param name="GripperOpening">Tutucunun açıklığı: 0 kapalı, 1 tam açık.</param>
/// <param name="PenDown">Kalem kâğıtta mı (çizim görevi; diğerlerinde false).</param>
/// <param name="SceneObjects">Sahnedeki nesneler; görevde nesne yoksa boş dizi.</param>
/// <param name="Collision">Şu anki çarpışma uyarısı; çarpışma yoksa null. Çarpışma koşuyu durdurmaz.</param>
/// <param name="StatusText">Durum etiketi (Türkçe).</param>
/// <param name="SceneText">
/// Sahnedeki nesnelerin durumu sözle, WinForms okuma şeridindeki nesne kutusunun metni (ör. "masada, B alanında",
/// "kolide 3/4 kavanoz", "top Basket!", "kulede 3/3 blok", "kapı 89° açık · müşteri 1/2 içeride"); görevin sonucu
/// buradan okunur. Nesnesi olmayan görevde "blok yok".
/// </param>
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
    string TaskPhase,
    double GripperOpening,
    bool PenDown,
    SceneObject[] SceneObjects,
    CollisionWarning? Collision,
    string StatusText,
    string SceneText);

/// <summary>Sahnedeki bir nesne, o andaki yeriyle.</summary>
/// <param name="Id">Koşu boyunca değişmeyen ad ("block1", "spotA" …); sayfa nesneyi karelerde bununla izler.</param>
/// <param name="Type">Nesnenin türü.</param>
/// <param name="PosM">Nesnenin geometrik merkezi (x, y, z), m.</param>
/// <param name="YawRad">Düşey eksen etrafında dönüş, rad. Kapıda kapının açısıdır.</param>
/// <param name="PitchRad">Yatayın altına eğim, rad (takımın eğimiyle aynı yön).</param>
/// <param name="SizeM">Dönmemiş nesnenin x, y, z boyutları, m.</param>
/// <param name="Carried">Şu anda tutucuda mı.</param>
/// <param name="StateText">Nesnenin durumu sözle (Türkçe, ör. "tutucuda"); yoksa boş metin.</param>
/// <param name="PointsM">Çizgi türündeki nesnelerde (yol, file) noktalar, her biri [x, y, z], m; diğerlerinde null.</param>
public sealed record SceneObject(
    string Id,
    SceneObjectType Type,
    double[] PosM,
    double YawRad,
    double PitchRad,
    double[] SizeM,
    bool Carried,
    string StateText,
    double[][]? PointsM);

/// <summary>Çarpışma uyarısı.</summary>
/// <param name="Text">Çarpışan çift (Türkçe, ör. "tutucu ↔ engel").</param>
/// <param name="PosM">Çarpışmanın yeri (x, y, z), m.</param>
public sealed record CollisionWarning(string Text, double[] PosM);

/// <summary>Toplu koşunun sonucu.</summary>
/// <param name="Frames">Bütün kareler; ilki t = 0.</param>
/// <param name="StopReason">Koşu erken durduysa nedeni (Türkçe); süre dolduysa null.</param>
public sealed record RunResult(List<Frame> Frames, string? StopReason);
