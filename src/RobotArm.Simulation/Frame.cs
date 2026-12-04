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
/// <param name="LinkFrames">
/// Uzuv çerçeveleri, çekirdeğin LinkFrames.Compute sırasıyla (5): [0] taban dönüşü (uzuv 1), [1] omuz (uzuv 2), [2] dirsek
/// (uzuv 3), [3] bilek (uzuv 4, tutucu da buna bağlıdır), [4] takım noktası (bilekle aynı yön). WinForms'un 3B gövdesi
/// (ArmModel3D) parçaları bunlara oturtur; sayfa da kinematik hesaplamadan aynısını yapar. Son çerçevenin orijini
/// <paramref name="ToolPosM"/>'dir. <b>4 Aralık'ta eklendi.</b>
/// </param>
/// <param name="StackInfo">Yığma görevinde kulenin kayıklıkları ve açı farkları; başka görevde null. <b>4 Aralık'ta eklendi.</b></param>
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
    string SceneText,
    LinkFrame[] LinkFrames,
    StackInfo? StackInfo = null);

/// <summary>
/// Yığma görevinin (taskKind 9) karedeki bilgisi (sözleşme 2.4, <b>4 Aralık'ta eklendi</b>): blok kolun bıraktığı yerde
/// kalır (oturtma yok), kulenin düzgünlüğü kontrolcünün başarısına bağlıdır.
/// </summary>
/// <param name="Stacked">Kuleye sağlam oturan blok sayısı.</param>
/// <param name="ToppledBlock">İlk devrilen bloğun sırası (1'den); devrilen yoksa null.</param>
/// <param name="OffsetsM">Kuledeki her bloğun (ikinciden başlayarak, alttan üste) alttakine göre yatay kayıklığı, m.</param>
/// <param name="YawDiffsRad">Aynı blokların alttakine göre yaw farkı, rad, [−π/4; π/4] (küp 90°'de aynıdır).</param>
/// <param name="MaxOffsetM">En büyük kayıklık, m; kulede iki blok yoksa null.</param>
public sealed record StackInfo(int Stacked, int? ToppledBlock, double[] OffsetsM, double[] YawDiffsRad, double? MaxOffsetM);

/// <summary>Bir uzvun taban çerçevesindeki yeri ve yönü (çekirdeğin Frame3'ü).</summary>
/// <param name="OriginM">Çerçevenin başlangıç noktası (x, y, z), m; eklemin yeri (jointPosM ile aynı nokta).</param>
/// <param name="Rotation">
/// 3×3 dönme matrisi, satır satır (rotation[satır][sütun]); birimsiz. Sütunları uzvun x, y, z eksenlerinin taban
/// çerçevesindeki yönleridir: uzvun (x, y, z) noktası tabanda originM + R·(x, y, z)'dir. Uzvun x ekseni uzuv boyuncadır,
/// y ekseni eklem 2–4'ün dönme eksenidir, z yukarı (q = 0'da). R = Rz(q1)·Ry(θ), θ omuzdan o uzva açıların toplamı.
/// </param>
public sealed record LinkFrame(double[] OriginM, double[][] Rotation);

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
/// <param name="Rotation">
/// Nesnenin yönü: 3×3 dönme matrisi, satır satır, birimsiz; sütunları nesnenin yerel x, y, z eksenleri (sizeM bu eksenler
/// boyuncadır). Nesnenin yerel (x, y, z) noktası sahnede posM + R·(x, y, z)'dir. null: eksenlere hizalı (birim matris).
/// Çoğu nesnede R = Rz(yawRad)·Ry(pitchRad); kapıda R = Rz(−yawRad) (kapı yukarıdan bakınca saat yönünde açılır).
/// <b>4 Aralık'ta eklendi.</b>
/// </param>
/// <param name="DimsM">
/// Nesneye özgü ek ölçüler, m (ör. kutunun duvar ve taban kalınlığı, kolinin ara duvarı, kapı tutamağının kanattaki yeri);
/// yoksa null. Anahtarlar sözleşmenin 2.4 bölümündedir. <b>4 Aralık'ta eklendi.</b>
/// </param>
public sealed record SceneObject(
    string Id,
    SceneObjectType Type,
    double[] PosM,
    double YawRad,
    double PitchRad,
    double[] SizeM,
    bool Carried,
    string StateText,
    double[][]? PointsM,
    double[][]? Rotation = null,
    IReadOnlyDictionary<string, double>? DimsM = null);

/// <summary>Çarpışma uyarısı.</summary>
/// <param name="Text">Çarpışan çift (Türkçe, ör. "tutucu ↔ engel").</param>
/// <param name="PosM">Çarpışmanın yeri (x, y, z), m.</param>
public sealed record CollisionWarning(string Text, double[] PosM);

/// <summary>Toplu koşunun sonucu.</summary>
/// <param name="Frames">Bütün kareler; ilki t = 0.</param>
/// <param name="StopReason">Koşu erken durduysa nedeni (Türkçe); süre dolduysa null.</param>
/// <param name="RunInfo">Koşunun başında bir kez bilinenler (süre, sabit sahne, kolun ölçüleri). <b>4 Aralık'ta eklendi.</b></param>
public sealed record RunResult(List<Frame> Frames, string? StopReason, RunInfo RunInfo);

/// <summary>
/// Koşunun başında bir kez gönderilen bilgiler: canlı koşuda hub'ın RunStarted mesajı, toplu koşuda RunResult.runInfo.
/// Koşu boyunca değişmeyen her şey buradadır, karelerde tekrar gitmez. <b>4 Aralık'ta eklendi.</b>
/// </summary>
/// <param name="RunDurationS">Koşunun gerçek süresi, s (canlı koşuda plan görevi için uzatılmış olabilir).</param>
/// <param name="PlanDurationS">Görevin bir turu (yaklaşma dahil), s; plan görevi değilse ya da plan kurulamıyorsa null.</param>
/// <param name="StaticObjects">
/// Koşu boyunca hiç değişmeyen, karelerde gelmeyen nesneler: masa, kâğıt, restoranın zemini ve süsleri. Kimlikleri
/// karelerdeki nesnelerinkiyle çakışmaz; sahne = staticObjects ∪ frame.sceneObjects.
/// </param>
/// <param name="ArmGeometry">Kolun ve tutucunun ölçüleri (parçaları uzuv çerçevelerine oturtmak için).</param>
/// <param name="TrailSpacingS">Uç izinde iki nokta arasındaki en kısa süre, s (WinForms ToolTrail).</param>
/// <param name="TrailMaxPoints">Uç izinde tutulan en çok nokta.</param>
/// <param name="TrailShown">Uç izi çizilsin mi (çizim görevinde hayır: kâğıtta yalnız mürekkep).</param>
public sealed record RunInfo(
    double RunDurationS,
    double? PlanDurationS,
    SceneObject[] StaticObjects,
    ArmGeometry ArmGeometry,
    double TrailSpacingS,
    int TrailMaxPoints,
    bool TrailShown);

/// <summary>Kolun ve tutucunun ölçüleri, m (çekirdeğin ArmParameters ve GripperGeometry değerleri).</summary>
/// <param name="D1M">Tabandan omuz eksenine yükseklik.</param>
/// <param name="A2xM">Uzuv 2'nin omuzdan dirseğe x kayması (uzuv 2 L biçimlidir).</param>
/// <param name="A2zM">Uzuv 2'nin omuzdan dirseğe z kayması.</param>
/// <param name="L3M">Dirsekten bileğe.</param>
/// <param name="L4M">Bilekten takım noktasına.</param>
/// <param name="FingerXM">Parmakların bilek çerçevesinde x yeri.</param>
/// <param name="FingerYM">Parmakların bilek çerçevesinde yana (±y) yeri.</param>
/// <param name="FingerClosedM">gripperOpening = 0'da bir parmağın yana kayması.</param>
/// <param name="FingerOpenM">gripperOpening = 1'de bir parmağın yana kayması (arası doğrusal).</param>
/// <param name="FingertipReachM">Parmak uçlarının takım noktasının ötesine uzanması.</param>
public sealed record ArmGeometry(
    double D1M,
    double A2xM,
    double A2zM,
    double L3M,
    double L4M,
    double FingerXM,
    double FingerYM,
    double FingerClosedM,
    double FingerOpenM,
    double FingertipReachM);

/// <summary>POST /api/simulation/plan yanıtı: koşudan önce sayfanın göstereceği süreler. <b>4 Aralık'ta eklendi.</b></summary>
/// <param name="PlanDurationS">Görevin bir turu (yaklaşma dahil), s; plan görevi değilse ya da plan kurulamıyorsa null.</param>
/// <param name="RunDurationS">Bu parametrelerle canlı koşunun (StartSimulation) gerçek süresi, s.</param>
public sealed record PlanInfo(double? PlanDurationS, double RunDurationS);
