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
| `speedFactor` | sayı | 1 | (0; 100]; oynatma hızı. Motoru değil hub temposunu etkiler, toplu koşuda kullanılmaz |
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
| 3 | çember | `taskSettings.circle` | henüz yok |
| 4 | A→B taşıma | `taskSettings.pickPlace` | var |
| 5 | şekil ve yazı çizme | `taskSettings.drawing` | henüz yok |
| 6 | basket | `taskSettings.basketball` | henüz yok |
| 7 | kutuya bırakma | `taskSettings.boxDrop` | henüz yok |
| 8 | engelden kaçınma | `taskSettings.obstacle` | henüz yok |
| 9 | yığma | `taskSettings.stack` | henüz yok |
| 10 | reçel paketleme | `taskSettings.jamPacking` | henüz yok |
| 11 | kapı | `taskSettings.door` | henüz yok |

"Var" yazan görevler bu hafta gerçek motora bağlanacaklardır; şu an sahte motorla çalışırlar. "Henüz yok" olanları `Problems()` reddeder: `taskKind: bu görev web sürümünde henüz yok (…)`. Kayıtları ve alanları şimdiden buradadır; görev eklenince ad değişmez, yalnız kuralları yazılır ve `TaskSettings.IsAvailable` güncellenir. Numaralar eski `TaskKind` sırasıdır.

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

A→B taşımanın bir turu yaklaşmayla birlikte 16.8 s'dir; varsayılan `durationS` (5) yetmez, sayfa kullanıcıya süreyi sordurmalıdır.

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

**SceneObject:** `id` (koşu boyunca değişmez, karede tektir), `type`, `posM` (geometrik merkez), `yawRad` (düşey eksen etrafında; kapıda kapı açısı), `pitchRad` (yatayın altına eğim), `sizeM` (dönmemiş boyutlar), `carried` (tutucuda mı), `stateText` (ör. "masada, B alanında"; yoksa ""), `pointsM` (yalnız yol ve file; diğerlerinde null).
Türler: 0 blok, 1 hedef alanı, 2 kutu, 3 engel, 4 kavanoz, 5 bant, 6 koli, 7 kalem, 8 top, 9 pota, 10 file, 11 kapı, 12 müşteri, 13 yol.
Taşınan nesne listede kalır, `carried` true olur ve `posM` tutucuyla gider. A→B taşımada nesneler: `spotA`, `spotB`, `block1`. Henüz yeri olmayan nesne (ör. dolum makinesindeki kavanoz) listede yer almaz.

**CollisionWarning:** `text` (ör. "tutucu ↔ engel"), `posM`.

`jointPosM`, `errorRad` ve `payloadKg` görev listesinde yoktu, eklendi: yoksa sayfa kolu çizmek için ileri kinematik, hata grafiği için çıkarma yapardı (WEB.S.5) ve canlı yük karede görünmezdi (Tablo 6, adım 6).

### 2.5 RunResult

`frames`: Frame[]; `stopReason`: metin | null. Süre dolduysa null; eklem sınırı, zemin ya da sayısal patlamada Türkçe neden.

## 3. HTTP uçları

| Yöntem ve yol | Gövde | 200 | Hata |
|---|---|---|---|
| `GET /api/simulation/defaults` | – | RobotArmParameters | – |
| `POST /api/simulation/run` | RobotArmParameters | RunResult (bütün kareler) | 400 + `string[]` |
| `POST /api/simulation/validate` | RobotArmParameters | boş gövde; koşu başlatmaz | 400 + `string[]` |
| `GET /api/simulation/experiment-sheet` | – | `application/pdf` | 404 + `string[]` (föy yokken) |

Okunamayan gövde (bozuk JSON, yanlış tür, `null`) de 400 + `string[]` döner. 500'ün gövdesi de `string[]` olacak; henüz yazılmadı (Yavuz Selim). Sayfa, sunucuya hiç ulaşamadığında bunu açıkça yazar.

## 4. Hub mesajları: `/hubs/simulation`

Bir bağlantının en çok bir koşusu vardır. Bağlantı kopunca koşu sunucuda durur; yeniden bağlanan sayfa koşuyu yeniden başlatır.

### 4.1 Sayfadan sunucuya

| Mesaj | Ne zaman | Etki | Dönüş | Geçersiz girişte |
|---|---|---|---|---|
| `StartSimulation(parameters)` | Başlat | Denetler, varsa eski koşuyu durdurur, yenisini başlatır; hemen döner | – | `SimulationError(message)`; mesajlar boşlukla birleşir. Eski koşu **sürer** |
| `PauseSimulation()` | Duraklat | Koşu bekler, kare gelmez; bekleme süresi tempoya sayılmaz | – | Koşu yoksa ya da zaten bekliyorsa etkisiz |
| `ResumeSimulation()` | Sürdür | Koşu devam eder | – | Beklemiyorsa etkisiz |
| `StopSimulation()` | Durdur | Koşu biter; ardından hiçbir mesaj (SimulationComplete dahil) gelmez | – | Koşu yoksa etkisiz |
| `SetReference(taskKind: TaskKind, reference: ReferenceSettings)` | Koşu sırasında | `taskKind` 0, 1 ya da 2. Sonraki kareden önce uygulanır; hareket o andaki referanstan hemen başlar, `startTimeS` kullanılmaz | `string[]` | Liste dolu döner, koşu aynen sürer. Açık çevrimde ve plan görevinde (`taskKind` ≥ 3 ile başlayan koşu) reddedilir |
| `SetPayload(payloadKg: sayı)` | Koşu sırasında | Gerçek yük (taşınan nesne hariç) sonraki kareden önce değişir; tahmini yük değişmez. Taşımada blokla toplamı 0.5 kg'ı aşamaz | `string[]` | Liste dolu döner, koşu aynen sürer |
| `SetSpeed(speedFactor: sayı)` | Koşu sırasında | Oynatma hızı sonraki yığından itibaren değişir; motorun hesabı değişmez | `string[]` | Liste dolu döner, koşu aynen sürer |

Canlı girişlerde boş liste "kabul edildi" demektir; koşu yoksa `["Çalışan bir koşu yok."]` döner. Sayfa bu listeyi gösterir ama koşuyu hata durumuna **geçirmez**. Türü yanlış argüman (ör. sayı yerine metin) SignalR hatasıdır: `invoke` reddedilir.

### 4.2 Sunucudan sayfaya

| Mesaj | Ne zaman |
|---|---|
| `FrameBatch(frames: Frame[])` | Duvar saatiyle yaklaşık her 66 ms'de bir, saniyede yaklaşık 15 mesaj. Yığın boyu = max(1, yuvarla(66 ms · speedFactor / outputIntervalS)); 10 ms ve 1× için 7 kare. Hiçbir kare atlanmaz; son yığın kısa olabilir |
| `SimulationComplete()` | Süre doldu ve son yığın gönderildi |
| `SimulationError(message: metin)` | (a) `StartSimulation` reddedildi; (b) koşu erken durdu (eklem sınırı, zemin, sayısal patlama): son yığından sonra, `message` = `stopReason`; (c) motorda istisna. (b) ve (c)'de koşu bitmiştir, `SimulationComplete` gelmez |

## 5. Motor

`RobotArmEngine(parameters)`, `Run(cancel)`, `SetReference`, `SetPayload`, `StopReason`.

- `Run` bir iteratördür; kare istenmeden hesap yapmaz. Motorda saat, `Task.Delay`, `Thread.Sleep`, sayfa ve ağ yoktur.
- Canlı girişler kuyruğa girer, `Run` onları iki kare arasında uygular; modele tek iş parçacığı dokunur.
- `SetSpeed` motora gitmez; tempo hub'ın işidir.
- Bir motor bir kez koşulur. Geçersiz parametreyle kurulursa `ArgumentException` atar.
- İlk kare t = 0, sonrakiler `outputIntervalS` aralıkla; son kare sürenin dolduğu ya da koşunun durduğu andır.
- **SAHTE MOD:** şu an kareler `RobotArmEngine.Fake.cs` içindeki sinüslerden gelir; `statusText` "SAHTE MOTOR" ile başlar. Yalnız geliştirme içindir, hiçbir sayısı sonuç değildir. Kartezyen hedef sahte modda yok sayılır, koşu erken durmaz, çarpışma bildirilmez; A→B taşımada aşamalar ve blok uydurmadır.
