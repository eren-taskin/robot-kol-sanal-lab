# Web sözleşmesi

Sunucu ile sayfa arasındaki anlaşma. Api, Web ve Simulation bu belgeye göre, birbirini beklemeden yazılır.
Kaynak: [web-port-guide.pdf](web-port-guide.pdf) (Bölüm 3–7, Tablo 2 ve 4) ve `legacy/updated-interface` çekirdeği.

**Değiştirme kuralı.** Bir alanı ya da mesajı değiştirmek isteyen: (1) gruba yazar, (2) aynı commit'te bu belgeyi, C# kaydını ve `src/RobotArm.Web/src/types/robotArm.ts` dosyasını değiştirir. `TypeScriptMirrorTests`, C# ile TypeScript adları ayrışırsa başarısız olur.

## 1. Genel kurallar

- Her mesaj JSON'dur; adlar camelCase, değerler SI. Birim, alan adının sonundadır (`stepS`, `qRad`, `payloadKg`). İstisnalar: `qDotRad` rad/s'dir; `k1` rad^½/s^(3/2)'dir; toleranslar ve çarpanlar birimsizdir.
- Enum'lar **sayı** olarak gider; sıra değiştirilmez, yeni üye sona eklenir.
- Tanımsız değer `null`'dur. NaN gönderilmez; sunucudaki `"NaN"` ayarı yalnız bağlantıyı koruyan emniyet ağıdır.
- 4'lü diziler eklem sırasındadır (taban, omuz, dirsek, bilek); 3'lü diziler x, y, z'dir.
- İstekte eksik bırakılan alan sunucudaki varsayılanını alır. Bilinmeyen alan yok sayılır.
- Her mesaj listesi `string[]`'dir ve her mesaj `alanAdı: Türkçe açıklama` biçimindedir (ör. `payloadSignature.riseTimeS: …`, `q0Rad[3]: …`).
- Sunucu her parametre kümesini ve her canlı girişi kendisi denetler; sayfanın denetimine güvenmez (WEB.S.8).

## 2. Kayıtlar

### 2.1 RobotArmParameters

Varsayılan koşu ekip kararıdır: kapalı çevrim, PS-STSMC (bulanık açık), Dünya, gerçek ve tahmini yük 0, 2 s'lik beşinci derece hareket, 5 s. Öteki varsayılanlar eski `LabSession` ve `ClosedLoopSettings` ile aynıdır (yeni olan: `outputIntervalS`). Sayfa kendi varsayılanını tutmaz; `GET defaults` ile başlar.

| Alan | Tür | Varsayılan | Kural / anlam |
|---|---|---|---|
| `loopMode` | LoopMode | 1 | 0 açık, 1 kapalı çevrim |
| `solver` | SolverType | 2 | 0 Euler, 1 Heun, 2 RK4, 3 Dormand–Prince |
| `stepS` | sayı | 0.0005 | (0; 0.05]; sabit adımlı çözücülerde denetlenir; motor eyleyicisinde ≤ 0.0002 |
| `relativeTolerance`, `absoluteTolerance` | sayı | 1e-6, 1e-9 | > 0; yalnız Dormand–Prince |
| `sampleTimeS` | sayı | 0.002 | (0; 0.05]; kapalı çevrimde `stepS`'nin tam katı |
| `outputIntervalS` | sayı | 0.01 | (0; 0.1]; iki kare arası. Kapalı çevrimde `sampleTimeS`'nin, açık çevrimde `stepS`'nin (Dormand–Prince'te 0.005'in) tam katı |
| `durationS` | sayı | 5 | (0; 600]; en çok 60 000 kare |
| `environment` | EnvironmentType | 0 | 0 Dünya, 1 Ay, 2 Mars, 3 yüksek g, 4 yörünge, 5 özel |
| `customGravityMps2` | sayı | 9.81 | [0; 100]; yalnız `environment` = 5 iken |
| `payloadKg` | sayı | 0 | [0; 0.5]; takım noktasındaki gerçek yük (görevin taşıdığı nesne hariç) |
| `q0Rad` | sayı[4] | 0 | eklem sınırları içinde (aşağıda) |
| `qDot0RadPerS` | sayı[4] | 0 | sonlu |
| `inputType` | InputType | 0 | 0 tork, 1 gerilim; açık çevrim |
| `inputs` | JointSignal[4] | sabit 0 | açık çevrim |
| `controller` | ControllerType | 5 | 0 PID, 1 CT, 2 STSMC, 3 FF-STSMC, 4 PD+G, 5 PS-STSMC |
| `pid`, `computedTorque`, `superTwisting`, `feedForwardSuperTwisting`, `pdGravity`, `payloadSignature` | kazanç kayıtları | eski `*Gains.Default()` | yalnız seçilen kontrolcününki denetlenir |
| `estimatedPayloadKg` | sayı | 0 | [0; 0.5]; kontrolcünün modelindeki yük |
| `actuator` | ActuatorType | 0 | 0 ideal tork, 1 motor; kapalı çevrim |
| `sensor` | SensorSettings | ideal | kapalı çevrim |
| `taskKind` | TaskKind | 1 | kapalı çevrim görevi (bölüm 2.2); açık çevrimde yok sayılır |
| `reference` | ReferenceSettings | aşağıda | yalnız `taskKind` 0–2 iken denetlenir |
| `taskSettings` | TaskSettings | aşağıda | yalnız `taskKind` ≥ 3 iken, yalnız seçilen görevinki denetlenir |

Eklem sınırları (rad): [−π; π], [−1.5; 1.5], [−1.5; 1.4], [−1.7; 1.97]. Kapalı çevrim alanları yalnız kapalı çevrimde, `inputs` yalnız açık çevrimde denetlenir.

**Henüz denetlenmeyen kurallar** (çekirdek ister, taşıma sırasında `Problems()`'a eklenecek, Eren): başlangıç pozunda takım noktasının zeminin üstünde olması; Kartezyen hedefin ve bloğun erişilebilirliği, bloğun B alanına uzaklığı (eski `TaskFeasibility`).

### 2.2 Görevler

| `taskKind` | Görev | Ayarı | Web sürümünde |
|---|---|---|---|
| 0 | eklem basamağı | `reference` | var |
| 1 | beşinci derece | `reference` | var |
| 2 | Kartezyen hedef | `reference` | var |
| 3 | çember | `taskSettings.circle` | var |
| 4 | A→B taşıma | `taskSettings.pickPlace` | var |
| 5 | şekil ve yazı çizme | `taskSettings.drawing` | var |
| 6 | basket | `taskSettings.basketball` | var |
| 7 | kutuya bırakma | `taskSettings.boxDrop` | var |
| 8 | engelden kaçınma | `taskSettings.obstacle` | var |
| 9 | yığma | `taskSettings.stack` | var |
| 10 | reçel paketleme | `taskSettings.jamPacking` | var |
| 11 | kapı | `taskSettings.door` | var |

On iki görevin hepsi gerçek motorla çalışır (4 Aralık'tan beri; `TaskSettings.IsAvailable` bilinen her görev için doğrudur). Bilinmeyen numara `taskKind: bilinmeyen değer (…)` ile reddedilir. Numaralar eski `TaskKind` sırasıdır. Her görev WinForms çekirdeğinin aynı sınıflarıyla koşar; WinForms ile eşitliği [web_olcumler.md](web_olcumler.md)'dedir.

| Kayıt | Alanlar (varsayılan) |
|---|---|
| CircleSettings | `centerM` [0.2,0,0.15], `radiusM` 0.03, `plane` 1 (0 yatay, 1 düşey), `periodS` 4, `approachS` 2, `rampS` 2, `pitchRad` 0, `elbowUp` true |
| PickPlaceSettings | `blockMassKg` 0.1 (≥ 0; `payloadKg` ile toplamı ≤ 0.5), `blockStartXyM` A alanı (17 cm, +40°), `approachS` 2 (> 0) |
| DrawingSettings | `shape` 2 (0 kare, 1 üçgen, 2 yıldız, 3 yazı, 4 serbest), `text` "KON445E", `sketchXyM` [] (her çizgi ardışık x, y), `approachS` 2 |
| BasketballSettings | `hoopDistanceM` 0.4, `hoopHeightM` 0.25, `ballMassKg` 0.03, `approachS` 2 |
| BoxDropSettings | `blockMassKg` 0.1, `blockStartXyM` A alanı, `pedestalM` 0.06, `approachS` 2 |
| ObstacleSettings | `blockMassKg` 0.1, `heightM` 0.1, `avoid` true, `approachS` 2 |
| StackSettings | `blockMassKg` 0.1, `approachS` 2 |
| JamPackingSettings | `jarMassKg` 0.1, `beltSpeedMps` 0.04, `approachS` 2 |
| DoorSettings | `autoPressS` 1 (negatif: yalnız düğmeyle), `customerCount` 2, `approachS` 2 |

Eski oturumda bazı ayarlar görevler arasında ortak tek alandır; sözleşmede her görevin kendi kaydı vardır ve yalnız seçilen görevinki eski alana yazılır: blok ve kavanoz kütlesi (`blockMassKg`, `jarMassKg`) → `BlockMassKg`, `approachS` → `PlanApproachS` (çemberde `CircleApproachS`), çemberin `pitchRad` ve `elbowUp`'ı → Kartezyen hedefinkiyle aynı alan.

**Kurallar** (`Problems()`, mesaj alan adıyla başlar; sayı sınırları eski `ClosedLoopValidator` ve formdaki kutularla aynı):

| Görev | Sözleşmenin kuralı | Çekirdeğin kuralı (CoreRules; mesaj çekirdekten, alan adı önde) |
|---|---|---|
| çember | `centerM` 3 sonlu sayı, `radiusM` > 0, `plane` bilinen, `periodS` > 0, `approachS` > 0, `rampS` ≥ 0, `pitchRad` sonlu | çemberin her noktasına erişim (`…circle.centerM`) |
| A→B taşıma | `blockStartXyM` 2 sonlu sayı, `approachS` > 0, `blockMassKg` ≥ 0 ve `payloadKg` ile ≤ 0.5 | bloğun kavrama halkasında ve B'den uzakta olması, yükün taşınabilmesi |
| çizim | `shape` bilinen, `text` null değil, `sketchXyM` null değil ve her çizgi çift sayıda sonlu sayı, `approachS` > 0 | yazı 1–10 karakter ve çizilebilir harfler (`…drawing.text`), serbest çizim boş değil (`…drawing.sketchXyM`), çizginin erişilebilirliği |
| basket | `hoopDistanceM` [0.25; 0.7], `hoopHeightM` [0.1; 0.4], `approachS` > 0, `ballMassKg` ≥ 0 ve `payloadKg` ile ≤ 0.5 | potaya atışla erişim (`…basketball.hoopDistanceM`), yükün taşınabilmesi |
| kutuya bırakma | `blockStartXyM` 2 sonlu sayı, `pedestalM` [0; 0.3], `approachS` > 0, `blockMassKg` ≥ 0 ve `payloadKg` ile ≤ 0.5 | bloğun yeri (`…boxDrop.blockStartXyM`), kutunun yüksekliği (`…boxDrop.pedestalM`), yük |
| engel | `heightM` [0; 0.3], `approachS` > 0, `blockMassKg` ≥ 0 ve `payloadKg` ile ≤ 0.5 | kaçınma açıkken engelin aşılabilmesi (`…obstacle.heightM`), yük |
| yığma | `approachS` > 0, `blockMassKg` ≥ 0 ve `payloadKg` ile ≤ 0.5 | yük |
| reçel | `beltSpeedMps` [0.005; 0.1], `approachS` > 0, `jarMassKg` ≥ 0 ve `payloadKg` ile ≤ 0.5 | bandın yakalanabilmesi (`…jamPacking.beltSpeedMps`), yük |
| kapı | `autoPressS` sonlu (negatif: yalnız düğmeyle), `customerCount` 1–5, `approachS` > 0 | sabit adımlı çözücü (`solver`: kapı her adımda kolla eşlenir), tutamağın yayına erişim |

`SetPayload` aynı kütle kuralını kullanır: görev bir nesne taşıyorsa canlı yük nesneyle birlikte 0.5 kg'ı aşamaz.

**Bir turun süresi.** Varsayılan `durationS` (5 s) plan görevlerine yetmez; sayfa süreyi kullanıcıya sordurmalıdır. Varsayılan ayarlarla bir tur (yaklaşma dahil, eski `ClosedLoopBuilder.PlanDurationS`; WinForms'un hızlı görev düğmesi süreyi ⌈tur⌉ + 1 s yapar):

| Görev | Bir tur (s) | WinForms'un seçtiği süre (s) |
|---|---|---|
| A→B taşıma | 16.8 | 18 |
| çizim: yıldız / kare / üçgen / yazı "KON445E" | 13.36 / 11.2 / 10.2 / 24.6 | 15 / 13 / 12 / 26 |
| basket | 6.14 | 8 |
| kutuya bırakma | 10.1 | 12 |
| engel (kaçınma açık / kapalı) | 11.7 / 9.5 | 13 / 11 |
| yığma | 26.7 | 28 |
| reçel | 43.8 | 45 |
| kapı (zil 1 s, 2 müşteri) | 15.75 | 17 |
| çember | süresiz (döner) | formdaki süre |

Tur süresi ayarlara göre değişir (yazının uzunluğu, bant hızı, müşteri sayısı, zil anı). **4 Aralık'tan beri sunucu bu süreyi gönderir ve canlı koşuyu ona göre uzatır** (bölüm 2.7, 3, 4):

- **Kural (canlı koşu, `StartSimulation`):** plan görevi seçiliyse (`taskKind` 4–11, kapalı çevrim) koşunun süresi en az ⌈tur⌉ + 1 s olur: `runDurationS = max(durationS, ⌈planDurationS⌉ + 1)`. Bu, WinForms'un hızlı görev düğmesinin kuralıdır (`MainForm.RunQuickTask`) ve her zaman tur + 1 s'den uzundur. Kapıda zile yalnız elle basılacaksa (`autoPressS` < 0) en az 60 s (WinForms `ManualDoorRunS`). `durationS` daha uzunsa kısaltılmaz. Çemberin turu yoktur (süresiz döner), süresi değişmez.
- Sunucu gerçek süreyi koşunun başında `RunStarted` ile bildirir (`runDurationS`, `planDurationS`); koşudan önce `POST /api/simulation/plan` aynı iki sayıyı verir.
- Uzatılmış süre de sınırların içinde olmalıdır (en çok 600 s ve 60 000 kare); aşarsa `StartSimulation` ve `plan` reddeder (`outputIntervalS: görevin bir turu için koşu 45 s sürmeli; …`).
- `POST /api/simulation/run` süreyi **uzatmaz**, verilen `durationS` ile koşar (sayfanın tek karelik önizlemesi ve WinForms karşılaştırması bunu kullanır); `runInfo.planDurationS` turun süresini yine söyler.

### 2.3 Alt kayıtlar

| Kayıt | Alanlar (varsayılan) |
|---|---|
| PidSettings | `kpNmPerRad` [6,6,6,2], `kiNmPerRadS` [5,20,20,8], `kdNmSPerRad` [0.3,0.6,0.3,0.05] |
| ComputedTorqueSettings | `kpPerS2` [1600,1600,1800,1800], `kdPerS` [350×4], `predictHalfSample` true |
| SuperTwistingSettings (STSMC ve FF-STSMC) | `lambdaPerS` [20×4], `k1` [14.53,14.53,21.16,47.74], `k2RadPerS3` [103.2,103.2,218.9,1114.3], `predictHalfSample` true |
| PdGravitySettings | `kpNmPerRad` [6,6,6,2], `kdNmSPerRad` [0.3,0.6,0.3,0.05], `gravityFeedForward` true |
| PayloadSignatureSettings (PS-STSMC) | `lambdaPerS`, `k1`, `k2RadPerS3` (STSMC ile aynı), `riseTimeS` 0.02, `fallTimeS` 0.1, `filterTimeS` 0.02, `maxPayloadKg` 0.5, `minSignatureNmPerKg` 0.2, `startAtMax` false, `fuzzyEnabled` true (bulanık açık/kapalı), `bumplessTransfer` false |
| ReferenceSettings (tür `taskKind` ile seçilir) | `targetQRad` [0.5,−0.2,0.2,0.8], `targetPosM` [0.2,0.05,0.15], `pitchRad` 0, `elbowUp` true, `startTimeS` 0, `motionDurationS` 2 |
| JointSignal | `shape` 0 (0 sabit, 1 basamak, 2 sinüs), `amplitudeNmOrV` 0 (birim `inputType`'a göre), `stepTimeS` 0, `frequencyHz` 0 |
| SensorSettings | `type` 0 (0 ideal, 1 enkoder), `encoderCountsPerRev` 4096 (≥ 16), `noiseStdRad` 0, `noiseSeed` 1 |

Kazançlar: tam 4 sonlu ve negatif olmayan sayı. PS-STSMC zaman sabitleri > 0.

### 2.4 Frame

| Alan | Tür | Anlam |
|---|---|---|
| `tS` | sayı | zaman, s; ilk kare 0 |
| `qRad`, `qDotRad` | sayı[4] | açı (rad), hız (rad/s) |
| `qRefRad` | sayı[4] \| null | referans; açık çevrimde null |
| `errorRad` | sayı[4] \| null | `qRef − q`; açık çevrimde null |
| `maxErrorRad` | sayı \| null | bu karedeki en büyük \|hata\|; açık çevrimde null |
| `tauNm` | sayı[4] | uygulanan (doyumdan sonraki) tork |
| `toolPosM` | sayı[3] | takım noktası |
| `jointPosM` | sayı[5][3] | taban, omuz, dirsek, bilek, takım; kol bu noktalardan çizilir |
| `payloadKg` | sayı | o anki gerçek yük, taşınan nesne dahil |
| `estimatedPayloadKg` | sayı \| null | PS-STSMC değilse null |
| `gainScale` | sayı \| null | γ; PS-STSMC değilse null, bulanık kapalıysa 1 |
| `taskPhase` | metin | görev aşaması (ör. "taşıyor"); açık çevrimde "girişler uygulanıyor" |
| `gripperOpening` | sayı | 0 kapalı, 1 tam açık |
| `penDown` | doğru/yanlış | kalem kâğıtta mı; çizimden başka görevde false |
| `sceneObjects` | SceneObject[] | sahnedeki nesneler; nesne yoksa boş dizi |
| `collision` | CollisionWarning \| null | şu anki çarpışma; koşuyu **durdurmaz** |
| `statusText` | metin | durum etiketi |
| `sceneText` | metin | sahnenin durumu sözle, WinForms okuma şeridindeki nesne kutusu (ör. "masada, B alanında", "kolide 3/4 kavanoz", "top Basket!", "blok kutuda!", "kulede 3/3 blok", "kapı 89° açık · müşteri 1/2 içeride"); görevin sonucu buradan okunur. Nesnesi olmayan görevde "blok yok". **4 Aralık'ta eklendi** |
| `linkFrames` | LinkFrame[5] | uzuv çerçeveleri, çekirdeğin `LinkFrames.Compute` sırasıyla: [0] taban dönüşü (uzuv 1), [1] omuz (uzuv 2), [2] dirsek (uzuv 3), [3] bilek (uzuv 4; tutucu ve parmaklar buna bağlıdır), [4] takım noktası (bilekle aynı yön). WinForms'un 3B gövdesi (`ArmModel3D.SetPose`) parçaları bunlara oturtur. `linkFrames[k].originM` = `jointPosM[k]`; `linkFrames[4].originM` = `toolPosM` (1e-9 m içinde). **4 Aralık'ta eklendi** |
| `stackInfo` | StackInfo \| null | yığma görevinde (9) kulenin bilgisi, başka görevde null. **4 Aralık'ta eklendi** (aşağıda) |

**StackInfo** (4 Aralık): `stacked` (kuleye sağlam oturan blok sayısı), `toppledBlock` (ilk devrilen bloğun sırası, 1'den; yoksa null), `offsetsM` (sayı[], m: kuledeki her bloğun, ikinciden başlayarak alttan üste, alttakine göre yatay kayıklığı), `yawDiffsRad` (sayı[], rad: aynı blokların alttakine göre yaw farkı, küpün 90° bakışımıyla [−π/4; π/4]), `maxOffsetM` (en büyük kayıklık, m; kulede iki blok yoksa null). Yığmada oturtma yoktur (WinForms'tan bilinçli fark): blok kavrandığı andaki göreli konumunu ve yönünü korur, bırakıldığı yerde x, y ve yaw'ı aynı kalarak dikey iner; kütle merkezi alttaki bloğun üst yüzünün dışındaysa devrilip masaya düşer. `sceneText` en büyük kayıklığı da yazar: "kulede 3/3 blok, en büyük kayıklık 2,4 mm", "kule devrildi (2. blok)".

**SceneObject:** `id` (koşu boyunca değişmez, karede tektir), `type`, `posM` (geometrik merkez), `yawRad` (düşey eksen etrafında; kapıda kapı açısı), `pitchRad` (yatayın altına eğim), `sizeM` (dönmemiş boyutlar), `carried` (tutucuda mı), `stateText` (ör. "masada, B alanında"; yoksa ""), `pointsM` (yalnız yol, file ve kalem izi; diğerlerinde null), **`rotation`, `dimsM`** (4 Aralık'ta eklendi, aşağıda).
Türler: 0 blok, 1 hedef alanı, 2 kutu, 3 engel, 4 kavanoz, 5 bant, 6 koli, 7 kalem, 8 top, 9 pota, 10 file, 11 kapı, 12 müşteri, 13 yol, **14 kaide, 15 zil, 16 kalem izi** (14–16, 4 Aralık'ta eklendi), **17 masa, 18 kâğıt, 19 hedef, 20 süs** (17–20, 4 Aralık'ta eklendi; 17, 18 ve 20 yalnız `RunInfo.staticObjects`'te gelir, karelerde hiç gelmez; 19 hedef referans hareketlerde her karede gelir, aşağıda).
Taşınan nesne listede kalır, `carried` true olur ve `posM` tutucuyla gider. Henüz yeri olmayan nesne (ör. dolum makinesindeki kavanoz, kapıya gelmemiş müşteri) listede yer almaz. Çarpışma metnindeki her parça bir sahne nesnesidir; bu yüzden potanın panosu ve direği, kapının duvarı, restoranın masası ve sandalyeleri de "engel" (3) türüyle gelir.

Görevlerin nesneleri (`id`: tür; sabit olanlar koşu boyunca aynı sayılarla gelir):

| Görev | Nesneler |
|---|---|
| referans hareket (0–2) | `target`: 19 (o anki hedef noktası, ⌀ 14 mm: Kartezyen hedefte gönderilen nokta, eklem hedefinde hedef açılarda takımın yeri; canlı `SetReference` kabul edilince sonraki karede yeni yerde. 4 Aralık'a dek `staticObjects`'teydi) |
| A→B taşıma | `spotA`, `spotB`: 1; `block1`: 0 |
| çember | `circlePath`: 13 (73 nokta, kapalı) |
| çizim | `pen`: 7 (hep `carried`; `sizeM` [boy, çap, çap], uzun ekseni takım ekseni: `yawRad` taban açısı, `pitchRad` takım eğimi; `stateText` "kâğıtta"/"havada"); `guide1`…: 13 (çizilecek çizgiler, kâğıtta); `ink1`…: 16 (kâğıttaki mürekkep, her kalem inişi bir çizgi, 2 mm'de bir nokta; yalnız kalem indikten sonra) |
| basket | `ball`: 8 (atışa dek `carried`; `stateText` "tutucuda", "havada", "Basket!", "Kaçtı", ardından " · çembere çarptı" gibi notlar); `hoop`: 9 (çemberin halkası, merkezi çemberin ortası); `net`: 10 (`pointsM` uç uca nokta çiftleri); `hoopBoard`, `hoopPole`: 3 |
| kutuya bırakma | `spotA`: 1; `box`: 2 (ağzı açık kutu, kaidenin üstünde); `pedestal`: 14 (kaide 0 ise yok); `block1`: 0 (bırakılınca düşer, kutuda eksenlere hizalı) |
| engel | `spotA`, `spotB`: 1; `obstacle`: 3 (`stateText` "kaçınma açık"/"kaçınma kapalı"); `block1`: 0 |
| yığma | `spot1`, `spot2`, `spot3`, `spotK` (kule): 1; `block1`…`block3`: 0 (`stateText` "masada", "tutucuda", "kulede", "devrildi"; `rotation` bloğun gerçek yönü: tutucudayken R_takım·R_göreli, kavrama anındaki göreli yön korunur; `yawRad` = atan2(R₁₀, R₀₀), `pitchRad` = asin(−R₂₀)) |
| reçel | `belt`: 5 (bant −y yönünde akar); `filler`: 3 (dolum makinesi); `crate`: 6 (`yawRad` kolinin açısı, `stateText` "kolide 2/4 kavanoz"); `jar1`…`jar4`: 4 (makineden çıkınca; tutucudaysa kapağından asılı, takımla eğilir; `stateText` "bantta", "tutucuda", "kolide", "bantta (kaçtı)", "banttan düştü") |
| kapı | `door`: 11 (`yawRad` kapının açısı θ, 0 kapalı; `posM` kanadın ortası; `sizeM` [genişlik, kalınlık, yükseklik]); `bell`: 15 (`stateText` "yanıyor"/"sönük"); `customer1`…: 12 (`yawRad` yüzünün baktığı yön, `stateText` "kapıda bekliyor", "kapıdan geçiyor", "içeride", "oturdu"); `doorPath`: 13 (tutamağın 0–90° yayı); `wallLeft`, `wallRight`, `wallTop`, `diningTable`, `chair1`…`chair5`: 3 |

Ölçüler eski çekirdeğin çarpışma sahnesiyle (`CollisionScene`) aynıdır; sayfa kendi ölçüsünü uydurmaz. Çizimde kare en büyüktür: "KON445E" yazısında en büyük kare 17 kB JSON'dur (7 karelik yığın ≈ 120 kB).

**4 Aralık eklemelerinin boyu** (`FrameSizeTests`; 7 karelik bir FrameBatch, 10 ms; "önce" aynı yığının `linkFrames`, `rotation` ve `dimsM` çıkarılmış hali): varsayılan koşu 7,2 → 13,2 kB (1,83 kat), A→B taşıma 11,5 → 20,5 kB (1,79), reçel 14,5 → 23,3 kB (1,61), kapı 34,0 → 47,7 kB (1,40), çizim "KON445E" son yığın 116,8 → 127,9 kB (1,09). Sınır 2 kattır. Sabit sahne karelere eklenmez, `RunStarted`'da bir kez gider (kapıda 1,9 kB).

**CollisionWarning:** `text` (ör. "tutucu ↔ engel"), `posM`.

**LinkFrame** (4 Aralık): `originM` (sayı[3], m; uzvun eklemi), `rotation` (sayı[3][3], birimsiz, satır satır: `rotation[satır][sütun]`). Sütunlar uzvun x, y, z eksenlerinin taban çerçevesindeki yönleridir; uzvun kendi çerçevesindeki (x, y, z) noktası tabanda `originM + R·(x, y, z)`'dir. Uzvun x ekseni uzuv boyunca, y ekseni eklem 2–4'ün dönme ekseni (pozitif açı kolu öne ve aşağı yatırır), z yukarıdır (q = 0'da). R = Rz(q₁)·Ry(θ), θ omuzdan o uzva açıların toplamı (tabanda 0). Sayılar 12 ondalığa (1e-12) yuvarlanır: çizime etkisi yoktur, JSON kısalır (bölüm 2.4 sonundaki ölçü). Tutucunun parmakları bilek çerçevesinde (`[3]`) `(fingerXM, ±(fingerYM + kayma), 0)`'dadır; kayma `gripperOpening` ile `fingerClosedM`'den `fingerOpenM`'ye doğrusaldır (`RunInfo.armGeometry`; WinForms `GripperGeometry.FingerShift`). `gripperOpening` zaten karede vardı (3 Aralık): WinForms'un `ArmModel3D.SetPose`'a verdiği değerin [0; 1]'e sıkıştırılmışıdır; `FingerShift` de aynı sıkıştırmayı yaptığı için çizim aynıdır.

**`rotation`** (SceneObject, 4 Aralık): nesnenin yönü, sayı[3][3] satır satır, birimsiz; sütunlar nesnenin yerel x, y, z eksenleri, `sizeM` bu eksenler boyuncadır. Nesnenin yerel (x, y, z) noktası sahnede `posM + R·(x, y, z)`'dir. **null: eksenlere hizalı** (birim matris; JSON küçük kalsın diye). Kapı dışındaki nesnelerde R = Rz(`yawRad`)·Ry(`pitchRad`) (uzuv çerçeveleriyle aynı tanım); kapıda R = Rz(−`yawRad`), çünkü kapı yukarıdan bakınca saat yönünde açılır. Taşınan blok ve kavanozda R = R_takım·Ry(−π/2) (dik tutucuda dik durur); kalemde R = R_takım (yerel x kalemin ekseni, uç +x yönünde).

| Nesne | `rotation` | Yerel eksenler |
|---|---|---|
| hedef alanı (`spot…`) | Rz(atan2(y, x)) | x kolun tabanından dışarı |
| blok, kavanoz | Rz(yaw)·Ry(pitch); masada, kolide, kutuda null olabilir | z bloğun/kavanozun ekseni |
| kalem | takımın çerçevesi | x kalemin ekseni (uç +x) |
| koli | Rz(70°) | x, y kolinin kenarları |
| kapı | Rz(−θ) | x kanat boyunca (menteşeden serbest kenara), −y kola bakan iç yüz, z yukarı |
| müşteri | Rz(yön) | +x yüzün baktığı yön |
| sandalye (`chair…`) | Rz(`SeatFacingRad`) | +x masaya bakar, arkalık −x yanında |
| diğerleri | null | eksenlere hizalı |

**`dimsM`** (SceneObject, 4 Aralık): nesneye özgü ek ölçüler, `{ ad: sayı }`, hepsi m; yoksa null. WinForms 3B sınıflarının çekirdekten okuduğu ölçülerdir; sayfa ölçü uydurmaz.

| Nesne | Anahtarlar |
|---|---|
| `box` (2) | `wallM` (duvar kalınlığı; iç kenar = `sizeM[0]` − 2·`wallM`), `floorM` (taban kalınlığı; kutunun tabanı `posM[2]` − `sizeM[2]`/2'de) |
| `hoop` (9) | `rimRadiusM` (çemberin borusunun ortasına yarıçap), `tubeRadiusM` (borunun yarıçapı) |
| `belt` (5) | `railWidthM`, `railHeightM`, `railGapM` (rayın bant kenarından uzaklığı), `rollerRadiusM`, `rollerZM` (silindirlerin ekseni; bandın iki ucunda) |
| `crate` (6) | `boardM` (duvar ve ara duvar kalınlığı), `floorM`, `dividerHeightM` (2×2 bölmeyi ayıran ara duvarların yüksekliği) |
| `door` (11) | kanadın yerel çerçevesinde, orijin menteşenin dibi (kanadın yerel köşesi (−w/2, −t/2, −h/2)): tutamak çubuğunun ortası `handleXM`, `handleYM` (eksi: içeride), `handleZM`; `handleHalfLengthM`, `handleDiameterM` (çubuk düşeydir, iki ucundan kanada birer ayakla bağlanır) |
| `chair…` (3) | `seatHeightM` (oturağın yüksekliği; üstündeki arkalık `sizeM[2]`'ye dek) |
| `customer…` (12) | `headRadiusM`; boy (baş dahil) `sizeM[2]`, ayakların ortası `posM[2]` − `sizeM[2]`/2 |

**Nesnelerin durumu** (kullanıcının "durum" dediği; hepsi zaten karededir): kapının açıklığı `door.yawRad` (θ, rad; 0 kapalı, ≈ π/2 açık; durdurucu 100°); zil `bell.stateText` "yanıyor"/"sönük" (WinForms basılınca yarım saniyede bir yakıp söndürür: `tS`'ye göre çizim süsü); top uçuşta: `ball.carried` false ve `stateText` "havada"; bloklar tutucuda: `carried` true; kavanoz `stateText` ("bantta", "tutucuda", "kolide", …; kavanozlar makineden dolu çıkar, çekirdekte boş kavanoz yoktur); kolide kaç kavanoz `crate.stateText`; müşteri oturuyor mu `stateText` "oturdu" (yürüyüşü sayfa `posM`'nin karelerdeki değişiminden canlandırır; adım süsüdür); kalem kâğıtta `frame.penDown`. Kutu ve kalem çizimindeki koni ucu, renkler, yazılar ("KUTU", "REÇEL") ve insan figürünün uzuv oranları çizim süsüdür, sözleşmede yoktur.

`jointPosM`, `errorRad` ve `payloadKg` görev listesinde yoktu, eklendi: yoksa sayfa kolu çizmek için ileri kinematik, hata grafiği için çıkarma yapardı (WEB.S.5) ve canlı yük karede görünmezdi (Tablo 6, adım 6).

### 2.5 RunResult

`frames`: Frame[]; `stopReason`: metin | null. Süre dolduysa null; eklem sınırı, zemin ya da sayısal patlamada Türkçe neden. `runInfo`: RunInfo (bölüm 2.6; **4 Aralık'ta eklendi**).

### 2.6 RunInfo (4 Aralık)

Koşunun başında bir kez bilinenler; canlı koşuda `RunStarted` mesajı, toplu koşuda `RunResult.runInfo`. Koşu boyunca değişmeyen her şey buradadır, karelerde tekrar gitmez.

| Alan | Tür | Anlam |
|---|---|---|
| `runDurationS` | sayı | koşunun gerçek süresi, s (canlı koşuda plan görevi için uzatılmış olabilir, bölüm 2.2) |
| `planDurationS` | sayı \| null | görevin bir turu (yaklaşma dahil), s; açık çevrimde, referans harekette, çemberde ya da plan kurulamıyorsa null |
| `staticObjects` | SceneObject[] | karelerde gelmeyen sabit nesneler; **sahne = `staticObjects` ∪ `frame.sceneObjects`**, kimlikler ikisi arasında da tektir |
| `armGeometry` | ArmGeometry | kolun ve tutucunun ölçüleri, m: `d1M` (taban–omuz), `a2xM`, `a2zM` (uzuv 2 L biçimlidir: omuzdan dirseğe uzvun x ve z'sinde), `l3M` (dirsek–bilek), `l4M` (bilek–takım), `fingerXM`, `fingerYM` (parmakların bilek çerçevesindeki yeri), `fingerClosedM`, `fingerOpenM` (açıklık 0 ve 1'de parmağın yana kayması), `fingertipReachM` (parmak uçlarının takım noktasının ötesine uzanması) |
| `trailSpacingS` | sayı | uç izinde iki nokta arasındaki en kısa süre, s (0,03; WinForms `ToolTrail`) |
| `trailMaxPoints` | tam sayı | uç izinde en çok nokta (160 ≈ 4,8 s) |
| `trailShown` | doğru/yanlış | uç izi çizilsin mi; çizimde false (kâğıtta yalnız mürekkep, `ink…` nesneleri) |

**Uç izi** her karede gönderilmez (160 nokta × 7 kare yığını katlardı): sayfa, karelerin `toolPosM`'lerinden en az `trailSpacingS` arayla en çok `trailMaxPoints` tanesini tutar ve WinForms gibi eskisi daha soluk çizer. Değerler sunucunundur; sayfa yalnız seçer.

`staticObjects` (`id`: tür):

| Ne zaman | Nesneler |
|---|---|
| her koşu | `table`: 17 (laboratuvar masası; ortası (0,2; 0; −0,01) m, 1,1 × 1,0 × 0,02 m, üst yüzü z = 0) |
| çizim (5) | `paper`: 18 (ortası (0,17; 0; 0), x boyunca 14 cm, y boyunca 26 cm) |
| kapı (11) | `restaurantFloor`, `sidewalk`, `doorMat`, `runner` (yürüme şeridi), `doorHinge` (menteşe), `doorStop` (kapının 100°'de değdiği takoz), `sign` (`stateText` "RESTORAN"; tabelanın yazısı, `sizeM` 0): hepsi 20 |

Tente, lambalar, saksılar, menü tahtası, insan figürünün uzuvları gibi WinForms süsleri ölçüsü çekirdekte olmayan çizim süsleridir; gönderilmez, sayfa isterse kendi süsünü çizer (fiziğe ve çarpışmaya girmezler).

### 2.7 PlanInfo (4 Aralık)

`POST /api/simulation/plan` yanıtı: `planDurationS` (sayı \| null, s; RunInfo'daki gibi), `runDurationS` (sayı, s; bu parametrelerle `StartSimulation`'ın koşacağı süre).

## 3. HTTP uçları

| Yöntem ve yol | Gövde | 200 | Hata |
|---|---|---|---|
| `GET /api/simulation/defaults` | – | RobotArmParameters | 500 |
| `POST /api/simulation/run` | RobotArmParameters | RunResult (bütün kareler) | 400 + `string[]`; 500 |
| `POST /api/simulation/validate` | RobotArmParameters ya da parametre dosyası (aşağıda) | **normalize edilmiş RobotArmParameters** (aşağıda); koşu başlatmaz | 400 + `string[]`; 500 |
| `POST /api/simulation/plan` (**4 Aralık**) | RobotArmParameters | PlanInfo `{ planDurationS, runDurationS }`; koşu başlatmaz | 400 + `string[]` (canlı koşunun kuralları, uzatılmış süre dahil); 500 |
| `GET /api/simulation/experiment-sheet` | – | `application/pdf` | 404 + `string[]` (föy yokken); 500 |

**Hatalar.** Her hata gövdesi `string[]`'dir (bölüm 1'deki `alanAdı: Türkçe açıklama` biçimi).

- **400**: kurala uymayan ya da okunamayan gövde (bozuk JSON, yanlış tür, `null`). Okunamayan gövdenin mesajı uca göre değişir. `validate` gövdeyi kendisi okur ve yeri, alanı, beklenen türü söyler: `gövde: geçerli bir JSON değil (satır 3, sütun 3); eksik ya da fazla virgül, tırnak veya parantez olabilir.`, `stepS: bir sayı (ondalık ayırıcı nokta, ör. 0.5) bekleniyordu, metin "abc" bulundu (satır 1, sütun 15).`, `q0Rad[2]: …`, `taskSettings.circle.radiusM: …`, `gövde: bir JSON nesnesi ({ … }) bekleniyordu, null bulundu.`, `gövde: boş; …`. `run` ve `plan` daha kısa yazar: `$.stepS: okunamadı; JSON biçimini denetleyin.` (`$` gövdenin kendisidir; `null` gövdede `gövde: okunamadı; …`).
- **500** (**6 Aralık**): beklenmeyen her hata, bütün uçlarda tek bir hata ara katmanıyla (`Program.cs`, `UseExceptionHandler`) `["sunucu: beklenmeyen bir hata oluştu (InvalidOperationException: …)."]` döner (hata türü ve iletisiyle). `validate` kuralları denetlerken çıkan hatayı kendisi yazar: `["sunucu: ayarlar denetlenirken beklenmeyen bir hata oluştu (…)."]`. CORS başlığı 500'de de gelir, sayfa gövdeyi okuyabilir. Hub yöntemleri bu yoldan geçmez; onların hatası `SimulationError`'dur (bölüm 4).
- Sayfa 400'ün mesajlarını uyarı, 500'ünkileri hata olarak gösterir (`api/robotArmApi.ts`: `RefusedError`, `ServerError`). Sunucuya hiç ulaşamadığında bunu açıkça yazar.

**`validate`'in 200 cevabı** (**6 Aralık**; önceden boş gövdeydi). Gövde sunucunun okuyup denetlediği `RobotArmParameters`'tır, normalize edilmiş haliyle: eksik alanlar varsayılanını almış (bölüm 2.1), bilinmeyen alanlar her düzeyde atılmış (parametre dosyasının bilgi alanları, eski dosyalardaki `speedFactor`, iç içe kayıtlardaki eski alanlar), bütün alanlar `GET defaults`'taki adlar ve sırayla yazılmış. Örnek: `{ "payloadKg": 0.25, "eskiAlan": 1 }` gövdesine cevap, `payloadKg` 0.25 olan ve öbür alanları varsayılan bir `RobotArmParameters`'tır; `eskiAlan` yoktur. Sayfa dosya yüklerken panele dosyayı değil bu cevabı koyar; böylece panelde görünen, sunucunun anladığıyla aynıdır. Ayar değişikliklerinin denetiminde sayfa cevabın yalnız durum kodunu kullanır. `validate` gövdeyi ham metin olarak okur (`ParameterReader`).

**Parametre dosyası** (**6 Aralık**; "Parametreleri kaydet" / "Parametreleri yükle", `components/files/parameterFile.ts`). Bir JSON nesnesidir: önce üç bilgi alanı, ardından o anki `RobotArmParameters`'ın **bütün** alanları (bölüm 2.1; görev ve görev ayarları dahil: `taskKind`, `reference`, `taskSettings`'in dokuz kaydı). Ayrı bir C# kaydı yoktur: dosya = bilgi alanları + RobotArmParameters.

| Alan | Tür | Anlam |
|---|---|---|
| `fileFormat` | metin | hep `"robotarm-parametreler"` (TS `FILE_FORMAT`) |
| `fileVersion` | tam sayı | dosya biçiminin sürümü, şu an **1** (TS `FILE_VERSION`); sözleşmenin sürümü değildir. Biçim uyumsuz değişirse artar |
| `savedAt` | metin | kaydedildiği an, ISO 8601, UTC (ör. `"2026-12-06T20:30:05.123Z"`) |
| (geri kalan) | RobotArmParameters | o anki ayarların hepsi, adlar ve birimler bölüm 2'deki gibi |

Dosyanın adı `robotarm_parametreler_YYYY-AA-GG_ss-dd-sn.json` (yerel saat), UTF-8, iki boşluk girintili; sayılarda ondalık ayırıcı noktadır. Kısaltılmış örnek:

```json
{
  "fileFormat": "robotarm-parametreler",
  "fileVersion": 1,
  "savedAt": "2026-12-06T20:30:05.123Z",
  "loopMode": 1,
  "solver": 2,
  "stepS": 0.0005,
  "…": "…",
  "taskKind": 4,
  "reference": { "targetQRad": [0.5, -0.2, 0.2, 0.8], "…": "…" },
  "taskSettings": { "circle": { "…": "…" }, "pickPlace": { "blockMassKg": 0.1, "…": "…" }, "…": "…" }
}
```

Yüklemede sayfa dosyayı ayrıştırmaz, denetlemez, tamamlamaz: içeriği olduğu gibi `validate`'e gönderir (WEB.S.8). Sunucu üç bilgi alanını bilinmeyen alan olarak yok sayar; **`fileVersion` bugün denetlenmez** (tek sürüm 1). Bu yüzden bilgi alanı olmayan bir dosya (`GET defaults`'un çıktısı gibi), eksik alanlı ya da eski `speedFactor`'lü bir dosya da yüklenir. Biçim değişip sürüm 2 olursa sürümü okuyan kural sunucuya eklenir, sayfaya değil. Kaydedilen dosya yüklenince aynı koşuyu verir (`ParameterFileTests`: `POST run`'ın cevabı bayt bayt aynı; görev ayarları ve iç içe eski alanlar ayrıca sınanır).

## 4. Hub mesajları: `/hubs/simulation`

**Oynatma hızı yoktur** (hocanın isteğiyle kaldırıldı, 4 Aralık): canlı koşu her zaman gerçek zamanda (1×) yürür; n. kare koşunun başından `n · outputIntervalS` saniye sonra gider (duraklamalar sayılmaz). Eskiden olan `speedFactor` alanı ve `SetSpeed` mesajı silindi; eski bir parametre dosyasında `speedFactor` varsa bilinmeyen alan olarak yok sayılır (bölüm 1), hata verilmez. Eski bir sayfanın `SetSpeed` çağrısı SignalR hatasıdır (yöntem yok).

Bir bağlantının en çok bir koşusu vardır. Bağlantı kopunca koşu sunucuda durur; yeniden bağlanan sayfa koşuyu yeniden başlatır.

### 4.1 Sayfadan sunucuya

| Mesaj | Ne zaman | Etki | Dönüş | Geçersiz girişte |
|---|---|---|---|---|
| `StartSimulation(parameters)` | Başlat | Denetler, varsa eski koşuyu durdurur, yenisini başlatır; hemen döner | – | `SimulationError(message)`; mesajlar boşlukla birleşir. Eski koşu **sürer** |
| `PauseSimulation()` | Duraklat | Koşu bekler, kare gelmez; bekleme süresi tempoya sayılmaz | – | Koşu yoksa ya da zaten bekliyorsa etkisiz |
| `ResumeSimulation()` | Sürdür | Koşu devam eder | – | Beklemiyorsa etkisiz |
| `StopSimulation()` | Durdur | Koşu biter; ardından hiçbir mesaj (SimulationComplete dahil) gelmez | – | Koşu yoksa etkisiz |
| `SetReference(taskKind: TaskKind, reference: ReferenceSettings)` | Koşu sırasında | `taskKind` 0, 1 ya da 2. Sonraki kareden önce uygulanır; hareket o andaki referanstan hemen başlar, `startTimeS` kullanılmaz. Sonraki karede `target` nesnesi (19) yeni hedeftedir | `string[]` | Liste dolu döner, koşu aynen sürer. Açık çevrimde ve plan görevinde (`taskKind` ≥ 3 ile başlayan koşu) reddedilir |
| `SetPayload(payloadKg: sayı)` | Koşu sırasında | Gerçek yük (taşınan nesne hariç) sonraki kareden önce değişir; tahmini yük değişmez. Taşımada blokla toplamı 0.5 kg'ı aşamaz | `string[]` | Liste dolu döner, koşu aynen sürer |
| `PressBell()` (**4 Aralık**) | Kapı görevinde, koşu sırasında | Müşteri kapının ziline basar (WinForms'taki "Zile bas", `LabSession.PressDoorButton`): basış sonraki kareden önce oturuma iletilir, motor onu bir sonraki adımında işler. Kol beklerken sayılır ve yeni bir aç-tut-kapat döngüsü başlatır; kol bir döngüdeyken ya da süre dolmuşken sayılmaz (WinForms'taki gibi). Kabul edilen basış karede `bell.stateText`'i "yanıyor" yapar. `autoPressS` < 0 iken kapıyı açmanın tek yolu budur | `string[]`: boş liste "iletildi" | Kapı görevi değilse (ya da açık çevrimse) `SimulationError("taskKind: zile yalnız kapı görevinde (11) basılır; koşu sürüyor.")` gönderilir, aynı mesaj listede de döner; **koşu sürer**. Koşu yoksa `["Çalışan bir koşu yok."]` |

`StartSimulation` plan görevinde koşunun süresini en az ⌈tur⌉ + 1 s yapar (bölüm 2.2); denetimi bu uzatılmış süreyi de kapsar.

Canlı girişlerde boş liste "kabul edildi" demektir; koşu yoksa `["Çalışan bir koşu yok."]` döner. Sayfa bu listeyi gösterir ama koşuyu hata durumuna **geçirmez**. Türü yanlış argüman (ör. sayı yerine metin) SignalR hatasıdır: `invoke` reddedilir.

### 4.2 Sunucudan sayfaya

| Mesaj | Ne zaman |
|---|---|
| `FrameBatch(frames: Frame[])` | Duvar saatiyle yaklaşık her 66 ms'de bir, saniyede yaklaşık 15 mesaj. Yığın boyu = max(1, yuvarla(66 ms / outputIntervalS)); 10 ms için 7 kare. Hiçbir kare atlanmaz; son yığın kısa olabilir |
| `SimulationComplete()` | Süre doldu ve son yığın gönderildi |
| `SimulationError(message: metin)` | (a) `StartSimulation` reddedildi; (b) koşu erken durdu (eklem sınırı, zemin, sayısal patlama): son yığından sonra, `message` = `stopReason`; (c) motorda istisna. (b) ve (c)'de koşu bitmiştir, `SimulationComplete` gelmez. (d) (**4 Aralık**) `PressBell` kapı görevi dışında çağrıldı: koşu **sürer**; mesaj `PressBell` çağrısının dönüşünden önce gelir, sayfa bunu çağrı sürerken gelen mesajdan ayırır |
| `RunStarted(info: RunInfo)` (**4 Aralık**) | `StartSimulation` kabul edilince, ilk `FrameBatch`'ten önce, koşu başına bir kez: gerçek süre, plan süresi, sabit sahne, kolun ölçüleri (bölüm 2.6). Durdurulan koşu göndermeyebilir |

## 5. Motor

`RobotArmEngine(parameters)`, `Run(cancel)`, `SetReference`, `SetPayload`, `StopReason`.

- `Run` bir iteratördür; kare istenmeden hesap yapmaz. Motorda saat, `Task.Delay`, `Thread.Sleep`, sayfa ve ağ yoktur.
- Canlı girişler kuyruğa girer, `Run` onları iki kare arasında uygular; modele tek iş parçacığı dokunur.
- Tempo hub'ın işidir; koşu hep gerçek zamanda (1×) yürür.
- `PressBell()` (4 Aralık) zili kuyruğa koyar; `Info` (RunInfo) motor kurulunca hazırdır. Canlı koşunun süre kuralı motorda değil, parametrelerdedir: `RobotArmParameters.PlanDurationS()`, `LiveRunDurationS()`, `ForLiveRun()`, `LiveRunProblems()`; hub ve `plan` ucu bunları kullanır, motor kendisine verilen `durationS` ile koşar.
- Bir motor bir kez koşulur. Geçersiz parametreyle kurulursa `ArgumentException` atar.
- İlk kare t = 0, sonrakiler `outputIntervalS` aralıkla; son kare sürenin dolduğu ya da koşunun durduğu andır.
- Kareleri gerçek çekirdek hesaplar (sahte motor 4 Aralık'ta silindi): eski `LabSession`, her karede `Advance(outputIntervalS)`. Kalem izi için motor, WinForms formunun yaptığı gibi çekirdeğin `ToolTrail`'ini her ilerlemeden sonra yeni örneklerle doldurur.

## 6. Örnekler (4 Aralık eklemeleri)

Gerçek motorun çıktısından, kısaltılarak (`…` atlanan alan ya da öğe). Sayılar SI'dır.

**`RunStarted(info)`**: varsayılan koşu (beşinci derece, 5 s). Plan görevi olmadığı için `planDurationS` null; masa karelerde değil burada gelir (hedef ise karelerde, `sceneObjects`'te):

```json
{
  "runDurationS": 5,
  "planDurationS": null,
  "staticObjects": [
    { "id": "table", "type": 17, "posM": [0.2, 0, -0.01], "yawRad": 0, "pitchRad": 0, "sizeM": [1.1, 1, 0.02],
      "carried": false, "stateText": "masa", "pointsM": null, "rotation": null, "dimsM": null }
  ],
  "armGeometry": { "d1M": 0.0595, "a2xM": 0.024, "a2zM": 0.128, "l3M": 0.124, "l4M": 0.126, "fingerXM": 0.0817,
                   "fingerYM": 0.021, "fingerClosedM": 0.0035, "fingerOpenM": 0.019, "fingertipReachM": 0.021 },
  "trailSpacingS": 0.03,
  "trailMaxPoints": 160,
  "trailShown": true
}
```

**Bir kare**, A→B taşıma, t = 7 s (blok tutucuda, B'ye iniyor). Yeni olan `linkFrames` ve nesnelerdeki `rotation`, `dimsM`; son çerçevenin orijini `toolPosM`'dir, bloğun merkezi takım çerçevesinde hep (0,0185; 0; 0) m'dedir (`LowZM` − blok yarı boyu):

```json
{
  "tS": 7,
  "qRad": [-0.6981311786815496, 0.17655983498134034, -0.2185518223668828, 1.6127826987651837],
  "toolPosM": [0.13022815735899382, -0.1092742829407177, 0.060500103250863496],
  "gripperOpening": 0,
  "taskPhase": "indiriyor",
  "sceneObjects": [
    { "id": "spotA", "type": 1, "posM": [0.13022755533022626, 0.10927389364671168, 0], "yawRad": 0.6981317007977318, "…": "…",
      "rotation": [[0.766044443118978, -0.6427876096865393, 0], [0.6427876096865393, 0.766044443118978, 0], [0, 0, 1]],
      "dimsM": null },
    { "id": "block1", "type": 0, "posM": [0.13022823693969526, -0.1092743497167841, 0.042000103251155205],
      "yawRad": -0.6981311786815496, "pitchRad": -5.6154152554555026e-06, "sizeM": [0.025, 0.025, 0.025], "carried": true,
      "stateText": "tutucuda", "pointsM": null,
      "rotation": [[0.7660447787166085, 0.6427872097222517, -4.301659536812493e-06],
                   [-0.6427872097121172, 0.7660447787286864, 3.609517103467038e-06],
                   [5.615415255425991e-06, 0, 0.9999999999842335]],
      "dimsM": null }
  ],
  "linkFrames": [
    { "originM": [0, 0, 0],
      "rotation": [[0.766044778729, 0.642787209722, 0], [-0.642787209722, 0.766044778729, 0], [0, 0, 1]] },
    { "originM": [0, 0, 0.0595],
      "rotation": [[0.754135663583, 0.642787209722, 0.134551120137], [-0.632794286192, 0.766044778729, -0.112901675567],
                   [-0.175643936063, 0, 0.98445376109]] },
    { "originM": [0.035321799303, -0.029638477341, 0.181294626954], "rotation": "…" },
    { "originM": [0.13022761535, -0.109273828142, 0.186500103249],
      "rotation": [[4.30166e-06, 0.642787209722, 0.766044778717], [-3.609517e-06, 0.766044778729, -0.642787209712],
                   [-0.999999999984, 0, 5.615415e-06]] },
    { "originM": [0.130228157359, -0.109274282941, 0.060500103251], "rotation": "… (bilekle aynı)" }
  ],
  "…": "…"
}
```

**Kapı görevinin nesneleri** (t = 7 s, kapı ≈ 90° açık): kapının `rotation`'ı Rz(−θ), tutamağın yeri `dimsM`'de:

```json
{ "id": "door", "type": 11, "posM": [0.12259967387672942, 0.170005083301053, 0.105], "yawRad": 1.568802748580958,
  "pitchRad": 0, "sizeM": [0.1, 0.005, 0.21], "carried": false, "stateText": "kapı 90° açık · müşteri 0/2 içeride",
  "pointsM": null,
  "rotation": [[0.0019935768934080077, 0.9999980128236106, 0], [-0.9999980128236106, 0.0019935768934080077, 0], [0, 0, 1]],
  "dimsM": { "handleXM": 0.08, "handleYM": -0.056, "handleZM": 0.1, "handleHalfLengthM": 0.035, "handleDiameterM": 0.008 } }
```

**`POST /api/simulation/plan`**, gövde `{ "taskKind": 10 }` (reçel, varsayılanlar; eksik alanlar varsayılanını alır):

```json
{ "planDurationS": 43.8, "runDurationS": 45 }
```

**`PressBell()`**: kapı görevinde `[]` döner (iletildi; kabul edilirse sonraki karelerde `bell.stateText` "yanıyor", ardından kapı açılır). Başka görevde önce `SimulationError("taskKind: zile yalnız kapı görevinde (11) basılır; koşu sürüyor.")` gelir, çağrı da `["taskKind: zile yalnız kapı görevinde (11) basılır; koşu sürüyor."]` döner; koşu sürer. Koşu yoksa `["Çalışan bir koşu yok."]`.
