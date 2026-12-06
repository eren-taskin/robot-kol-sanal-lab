# Web sürümü: ilerleme

Son güncelleme: 6 Aralık 2026 (dosya kaydet/yükle, durum bandı, `validate`'in cevabı, otomatik zamanlama ölçümü, README ve
gösterim, teknoloji soruları; `web-extra`). Önceki: 4 Aralık (oynatma hızı kaldırıldı, 3B görünüm, görev ayarları, canlı hedef). Sözleşme: [web_sozlesme.md](web_sozlesme.md).

## Bitenler

| İş | Kılavuz | Durum |
|---|---|---|
| Çözüm, iki .NET projesi, sayfa, iki test projesi | Tablo 6 adım 1 | Bitti: `dotnet build RobotArm.slnx` 0 uyarı, `npm run dev` sayfayı açıyor |
| Sözleşme (kayıtlar, uçlar, mesajlar) ve TypeScript aynası | WEB.S.7 | Bitti; ayna testle korunuyor |
| `Problems()` | WEB.S.8 | Bitti: sözleşmenin kuralları ve çekirdeğin kuralları (başlangıç pozu zeminin üstünde, Kartezyen hedefe ve bloğa erişim, yükün taşınabilmesi, bir karede en çok 20 000 adım) |
| Çekirdeğin taşınması ve gerçek motor | Tablo 6 adım 2 | Bitti (4 Aralık, `web-core`): sahte motor silindi; WinForms ile eşitlik 5 sette, her karede tam 0 ([ölçümler](web_olcumler.md)) |
| Görevler | – | Bitti (4 Aralık, `web-gorevler`): 12 görevin hepsi gerçek motorla çalışır; kalan 8'i (çember, çizim, basket, kutu, engel, yığma, reçel, kapı) WinForms ile 15 sette, her karede tam 0 farkla eşit ([ölçümler](web_olcumler.md)) |
| HTTP uçları (`defaults`, `run`, föy) | adım 3 | Bitti (4 Aralık, `web-api`): motor DI ile tek yerden (`ISimulationEngineFactory`); föyün yolu ve indirme adı `appsettings.json`'da; föy yokken 404 + mesaj |
| Hub ve koşu döngüsü | adım 4 | Bitti (4 Aralık, `web-api`): tempo vadeden hesaplanır (`Pace`), duraklama ve hız tempoya doğru yansır; Pause/Stop döndükten sonra yığın gelmez; yeni koşu eskisinin karelerine karışmaz; motor istisnası, erken durma ve NaN bağlantıyı düşürmez |
| Adım 4 ölçümleri | WEB.D.4 | Bitti, gerçek motorla: 30 s'lik koşu 30,003 s, tempo farkı en çok 0,030 s, 2 s duraklama bitişi 2,002 s kaydırdı ([ölçümler](web_olcumler.md)) |
| Sayfa: bağlantı, tampon, parametre paneli, grafikler, kol çizimi, üst çubuk | 7.4–7.7 | Bitti (4 Aralık, `web-page`): gerçek sunucuya bağlı; varsayılan koşu, Duraklat/Devam/Durdur, canlı girişler, PNG indirme, A→B taşıma ve reddedilen görev tarayıcıda denendi; 10 dakikalık koşuda bellek büyümüyor ([ölçümler](web_olcumler.md)) |
| 3B çizimin verisi, koşu süresi, zil | WEB.S.5 | Bitti (4 Aralık, `web-gorevler`): uzuv çerçeveleri, nesnelerin yönü ve ek ölçüleri, koşu başında sabit sahne (`RunStarted`), plan görevinde süre ⌈tur⌉ + 1 s, `POST plan`, `PressBell`; aşağıda "3B sahne verisi" |
| Dosya kaydet/yükle | 7.7, Tablo 6 adım 6, WEB.S.8 | Bitti (6 Aralık, `web-extra`): `robotarm_parametreler_<tarih-saat>.json`, `fileVersion` 1; yüklenen dosya olduğu gibi `validate`'e gider, sayfa denetlemez; kaydedilen dosya aynı koşuyu verir (testle); aşağıda "Dosya, durum, validate" |
| `validate` ve okunamayan gövde | WEB.S.8, adım 7 | Bitti (6 Aralık, `web-extra`): 200 + sunucunun okuduğu ayarlar, 400 + alan adıyla mesajlar; bozuk JSON'da satır/sütun, yanlış türde alan adı + beklenen tür (Türkçe) |
| Durum ve hata iletileri | adım 7 | Bitti (6 Aralık, `web-extra`): sunucuya ulaşılamıyor / yeniden bağlanıyor, koşu hatası, alan adıyla geçersiz ayar, karede NaN; kapatılabilir. Sayfaya bağlı (`App.tsx`: `connection`, `frame`); her uçta 500 + `string[]` (`Program.cs`), sayfa 500'ün mesajlarını gösterir |
| Adım 4, otomatik ölçüm | WEB.D.4 | Bitti (6 Aralık, `web-extra`): `Timing/TimingMeasurements.cs` ölçer ve [ölçümler](web_olcumler.md)'e tarih ve makineyle yazar: 30 s'lik koşu 30,020 s, 14,29 paket/s, 2 s duraklama bitişi 2,020 s kaydırdı |
| README, gösterim, ölçüm özeti, teknoloji soruları | WEB.D.2–D.4 | Bitti (6 Aralık, `web-extra`): README'de gereksinimler, 5 komut, mimari şeması, 15 adımlık gösterim; [ölçümler](web_olcumler.md)'in başında özet (22 set eşitlik, adım 4, bellek, ölçen kod); [teknoloji_sorulari.md](teknoloji_sorulari.md) |
| Sayfa: 3B görünüm, bütün görevlerin ayarları | 7.5, 7.7, WEB.S.4, WEB.S.5 | Bitti (4 Aralık, `web-gorevler`): WinForms `ArmView3D`'nin SVG karşılığı (ROBOTIS parçaları, bütün sahne nesneleri), "3B \| 2B" düğmesi, 12 görevin ayar alanları, süre `POST plan`'dan; sunucuda canlı hedef karede; aşağıda "3B görünüm" |

Yapılan denetimler (6 Aralık, `web-extra`): `dotnet build RobotArm.slnx` 0 uyarı 0 hata; `dotnet test tests/RobotArm.Api.Tests` 119 test, 118 geçti, 1 atlandı (zamanlama ölçümü, yalnız `ROBOTARM_TIMING=1` ile koşar); `RobotArm.Simulation.Tests` 228 test, 223 geçti, 5 kaldı: test raporunun bilinen bulguları D-1…D-5 (OMX.IT.3, IT.6, IT.17, AT.7, AT.11), bu dal onlara dokunmaz. İki proje birlikte koşunca Api'nin iki `Category=Slow` testi makine yükünden tempo sınırını aşabiliyor (0,11 ve 0,14 s); tek başına geçiyorlar. `npm run build` ve `npm run lint` temiz.

Önceki denetimler (4 Aralık, `web-gorevler`, 3B sahne verisinden sonra): `dotnet build RobotArm.slnx` 0 uyarı 0 hata, `dotnet test RobotArm.slnx` 281 test geçti (Simulation 181, Api 100; Api'nin 2'si 30 s'lik `Category=Slow` ölçümü); `npm run build` (TypeScript dahil) ve `npm run lint` temiz. (3B sahne verisinden önce: 242 test, Simulation 159, Api 83.) (Önceki, `web-api` + `main`: 187 test.) (3 Aralık, sahte motorla: 127 test.) İlk iskelette tarayıcıda 2 s'lik sahte koşu: 201 kare, 29 yığın, 1.99 s duvar süresi (WebSocket, 5063'e doğrudan) ve 1.96 s (5173 proxy'si üzerinden); bu sayılar sahte motorladır, adım 4'ün sayıları [web_olcumler.md](web_olcumler.md)'dedir.

## Bu hafta

Bütün görevler gerçek motorda ve sayfada: 3B görünüm, 12 görevin ayarları ve sunucudan gelen koşu süresi bitti (aşağıda
"3B görünüm"). Açık kalanlar o bölümün sonunda.

## Ekip kararları (3 Aralık)

- Görevler, sahne nesneleri, aşama ve çarpışma uyarısı sözleşmeye şimdiden eklendi.
- Föy ucu `/api/simulation/experiment-sheet` (WEB.S.6); klasörler `components/animation` ve `components/charts`.
- Varsayılan koşu: kapalı çevrim, PS-STSMC (bulanık açık), Dünya, yük 0, tahmini yük 0, 2 s beşinci derece, 5 s. Eski gerçek çekirdekte denendi: hedefe varıyor, en büyük hata 0,00002 rad, çarpışma yok. A→B taşıma (20 s, PS-STSMC) da durmadan ve çarpışmasız koştu. Bunlar eşitlik testi değildir.
- Test projeleri `tests/` altında ve çözümde kalır.

## Alan katmanı (Eren, `web-core`, 4 Aralık)

**Taşınan.** `legacy/updated-interface/RobotArmLab.Core`'un 122 `.cs` dosyası klasör yapısıyla `src/RobotArm.Simulation`'a
kopyalandı: Model, Kinematics, Dynamics, Motor, Numerics, Solvers, Controllers (PID, CT, STSMC, FF-STSMC, PD+G, PS-STSMC,
FuzzyGainSupervisor), Simulation (açık ve kapalı çevrim simülatörleri, algılayıcı), Session (koşuyu ilerleten `LabSession`,
denetimler), Tasks, Collision. Değişen yalnız ad alanı öneki (`RobotArmLab.Core` → `RobotArm.Simulation`); ad alanı
tam yazılmış iki satırda da (StackPlan.cs, ClearanceProbe.cs) yalnız önek. Doğrulama: önek geri çevrilince 122 dosya
kaynakla bayt bayt aynı. Windows'a bağlı parça yoktu; proje net10.0, paketsiz (WEB.S.2; test de denetler).

**Çekirdekte değişen tek dosya.** `Simulation/ClosedLoopSimulator.cs`: sınıf `partial` oldu, `task` ve `initialPayloadKg`
alanlarının `readonly`'si kalktı. Hesap değişmedi. Canlı girişler yeni dosyalarda: `ClosedLoopSimulator.Live.cs`
(`ReplaceTask`, `ChangeBasePayload`) ve `Session/LabSession.Web.cs` (`ReplaceReferenceTask`, `ChangePayloadKg`,
`TrimHistory`).

**Motor.** `RobotArmEngine.Core.cs`: parametreler `SessionBuilder` ile eski `LabSession`'a yazılır, `Reset`, her karede
`Advance(outputIntervalS)` (oynatma hızı 1); kare son örnekten ve `Readout()`'tan okunur. `SetReference` o anki
referanstan başlayan yeni bir eklem basamağı, beşinci derece ya da Kartezyen hareket kurar; açık çevrimde ve plan
görevinde yok sayılır. `SetPayload` tesisin temel yükünü değiştirir (taşınan blok üstüne eklenir), tahmini yük
değişmez. Geçmiş 4096 örneği aşınca son ikiye kırpılır (çekirdek yalnız son örneği okur). A→B taşımada sahne
nesneleri `spotA`, `spotB`, `block1`; çarpışma `collision` alanında. `RobotArmLimits` yük ve eklem sınırlarını artık
çekirdekten okur. `CoreRules.cs`: çekirdeğin kuralları, mesaj alan adıyla.

**Testler** (`tests/RobotArm.Simulation.Tests`): `EqualityTests` (5 set: serbest düşüş, CT 0,3/0,3, STSMC 0,3/0,
PS-STSMC bulanık 0,3/0, A→B taşıma PS-STSMC; her karede t, q, q̇, τ bit bit aynı), `LiveInputTests` (9: basamak,
beşinci derece, Kartezyen, açık çevrimde ve planda yok sayma, yük açık/kapalı çevrimde ve taşınan blokla, kestirimin
yeni yükü izlemesi, geçersiz yük, bulanık kapalıyken γ = 1), `CoreRulesTests` (17). Eski çekirdek yalnız test
projesinden başvurulur, `RobotArm.slnx`'te yoktur.

**Sapmalar.**
- Talimattaki `ISimulationEngine`, `SimulationParameters`, `SimulationFrame` adları sözleşmede yok; sözleşmenin
  `RobotArmEngine`, `RobotArmParameters`, `Frame` ve `Run` iteratörü kullanıldı (sözleşme değişmedi).
- Görevlerin kodu ayıklanmadı: `LabSession`, çarpışma sahnesi ve `TaskFeasibility` öbür görevlerin sınıflarını doğrudan
  kullanır; ayıklamak eski kodu değiştirirdi. (4 Aralık'tan beri hepsi web'de de çalışır, aşağıda "Kalan görevler".)
- Sözleşme 2.1'deki "Henüz denetlenmeyen kurallar" notu artık geçersiz (kurallar eklendi); not sözleşme sahibince
  silinebilir.

### Sonraki iş (alan katmanı)

- ~~Kalan 8 görevi web motoruna bağlamak~~: bitti, aşağıda "Kalan görevler".
- WinForms'taki öbür canlı girişler (kola dürtme, PD+G ileri besleme anahtarı, kapı zili) sözleşmeye eklenirse
  çekirdekteki karşılıkları hazır: `LabSession.Push`, `GravityFeedForward`, `PressDoorButton`.

## Kalan görevler (`web-gorevler`, 4 Aralık)

**Taşınacak dosya kalmamıştı.** Görevlerin istediği bütün dosyalar (Tasks/, `LabSession.*.cs`, `JamLine`,
`ConveyorCatch`, `StackState`, `TaskGeometry`, `TaskFeasibility*`, kapı, pota, file, müşteri ve düşen blok sınıfları)
adım 2'de 122 dosyayla gelmişti. Yeniden doğrulandı: satır sonları dışında her dosya, `RobotArmLab.Core` öneki
`RobotArm.Simulation` yapılınca kaynakla aynı; tek istisna önceden bilinen `ClosedLoopSimulator.cs` (`partial`, iki
`readonly`). Çekirdekte bu işte hiçbir dosya değişmedi. Windows'a bağlı parça yok, proje paketsiz.

**Motor.**
- `TaskSettings.IsAvailable` bilinen her görev için doğru; `TaskSettings.Problems` her görevin kuralını yazar (eski
  `ClosedLoopValidator`'ın sınırları ve formdaki kutuların sınırları: pota 250–700 mm ve 100–400 mm, kaide ve engel
  0–300 mm, bant 5–100 mm/s, müşteri 1–5; taşınan nesne yükle birlikte ≤ 0,5 kg). `CoreRules` çekirdeğin mesajını
  görevin alanına bağlar (ör. "Kutu çok yüksek …" → `taskSettings.boxDrop.pedestalM`, kapıda Dormand–Prince → `solver`).
- `SessionBuilder` her görevin ayarını formun görev sayfalarının yazdığı eski alanlara yazar. Eski oturumda ortak olan
  alanlar: blok ve kavanoz kütlesi → `BlockMassKg`, yaklaşma → `PlanApproachS`, çemberin eğimi ve dirsek dalı →
  Kartezyen hedefinkiyle aynı alan. Varsayılanlar `ClosedLoopSettings` ile aynı (sözleşmede zaten öyleydi).
- `RobotArmEngine.Scene.cs` (yeni): görevlerin sahne nesneleri `LiveReadout`, `TaskGeometry`, `StackState`, `JamLine`,
  `DoorTask` ve `CollisionScene`'in ölçülerinden; sabit nesneler koşu başında bir kez kurulur. Taşınan nesnenin (blok,
  kavanoz, top) kütlesi tutucudayken karedeki `payloadKg`'ye eklenir. Kalem izi için motor, formun yaptığı gibi çekirdeğin
  `ToolTrail`'ini her ilerlemeden sonra doldurur; karede 2 mm'de bir nokta gider.
- Karede `gripperOpening` [0; 1]'e sıkıştırılır: kapı görevinde çekirdek −4,4e-17 veriyordu (yuvarlama). Fiziğe girmez.

**Sözleşmeye eklenenler** (C#, `robotArm.ts` ve [web_sozlesme.md](web_sozlesme.md) birlikte; mevcut ad ve anlam
değişmedi):
- `Frame.sceneText` (metin): WinForms okuma şeridindeki nesne kutusu, görevin sonucu ("kolide 4/4 kavanoz", "top
  Basket!", "kulede 3/3 blok", "blok kutuda!", "kapı kapalı · müşteri 2/2 içeride"). Yoksa sayfa sonucu nesnelerden
  çıkarmak zorunda kalırdı.
- `SceneObjectType` 14 kaide, 15 zil, 16 kalem izi. Kutu (2) yalnız kutudur; kaide ayrı nesnedir. Potanın panosu ve
  direği, kapının duvarları, restoranın masası ve sandalyeleri yeni tür değil, "engel" (3): çarpışma metninde adları geçer.
- Sözleşmede görev başına kurallar, nesne listesi (`id` ve tür) ve varsayılan ayarlarla bir turun süresi.

**Testler.** `TaskEqualityTests` (15 set: 8 görev, varsayılanlar ve ayar değiştiren 7 set; her karede fark 0, aşama,
sonuç ve çizimde mürekkep aynı), `TaskSceneTests` (38: her görevin nesneleri, sonlu sayılar, tek `id`, taşınan nesnenin
yükü, kule, kavanozlar, kalem izi, kapı ve zil, kaçınma kapalıyken "engel" çarpışması, 16 kural için alan adı, canlı yük,
kare boyu), `ParametersTests` (12 görevin varsayılanı geçerli, 13 reddedilir). `HttpTests`'teki "henüz yok" örneği
`taskKind: 12` oldu; `TypeScriptMirrorTests` artık `RunResult`'tan ulaşılan enum'ları da (`SceneObjectType`) denetler.

**Sayfada yapılan (en az).** Görev listesindeki "web'de henüz yok" etiketleri kalktı (`lib/labels.ts`); bu görevlerde
"ayar alanları sayfada henüz yok, sunucunun varsayılanları kullanılır, süreyi uzatın" notu çıkar; `ArmView` çizgi
nesnelerini (yol, file, kalem izi) çizgi olarak çizer, yeni üç türe renk verildi. Ayar alanları ve görevlere göre çizim
sunum katmanının işidir.

**Bilinenler.**
- Çarpışmayı çekirdek her `Advance` çağrısının sonunda ölçer: web'de 10 ms'de, WinForms'ta 20–50 ms'de bir. İlk
  çarpışmanın anı birkaç ms farklı görünebilir; fizik aynıdır.
- Reçelde kavanoz kaçırılırsa karar da `Advance` sonunda verilir; o çağrının içindeki örneklerde kütle tesiste kalır.
  Web'in dilimi daha kısa olduğu için böyle bir koşuda iki yol ayrışabilir. Ölçülen setlerde kaçırma olmadı.
- Denetim sırasında makinede `RobotArm.Api.exe` (açık geliştirme sunucusu) `src/RobotArm.Api/bin`'i kilitliyordu;
  build ve testler `--artifacts-path` ile ayrı klasörde koşuldu. Sunucu kapalıyken düz `dotnet build RobotArm.slnx`
  aynı sonucu verir.

## 3B sahne verisi, koşu süresi, zil (`web-gorevler`, 4 Aralık)

**Neden.** WinForms'un 3B görünümü (`ArmView3D`, `ArmModel3D`, `ArmScene3D`, `TaskProps3D`, `Markers3D`, `Belt3D`,
`Jam3D`, `DoorProps3D*`, `Restaurant3D*`, `Human3D*`) kinematik hesaplamaz: çekirdeğin uzuv çerçevelerini
(`LabSession.CurrentLinkFrames`), canlı okumayı (`LiveReadout`) ve görevin geometrisini (`TaskGeometry` ve görev
sabitleri) çizer. Web'de sayfa hiç hesap yapmayacağı için (WEB.S.5) bunların hepsi sunucudan gelmelidir. Sözleşmeye
yalnız ekleme yapıldı; mevcut hiçbir alanın ya da mesajın adı ve anlamı değişmedi.

**Sözleşmeye eklenenler** (C# kaydı, `robotArm.ts` ve [sözleşme](web_sozlesme.md) birlikte; ad ad aynı, ayna testi
`PlanInfo`'yu da denetler):
- `Frame.linkFrames` (LinkFrame[5]: `originM`, `rotation` 3×3 satır satır): çekirdeğin `LinkFrames.Compute`'u, aynı sıra
  ve eksen tanımı; son çerçevenin orijini `toolPosM`. Sayılar 12 ondalığa yuvarlanır (1 pm): yoksa varsayılan koşunun
  yığını 2,05 kat büyüyordu, yuvarlanınca 1,83.
- `gripperOpening` için yeni alan **eklenmedi**: karede 3 Aralık'tan beri var ve `ArmModel3D.SetPose`'a verilen değerin
  [0; 1]'e sıkıştırılmışıdır (`GripperGeometry.FingerShift` de sıkıştırır, çizim aynı). Parmakların yeri için
  `RunInfo.armGeometry`'de tutucunun ölçüleri var.
- `SceneObject.rotation` (3×3 ya da null = eksenlere hizalı) ve `SceneObject.dimsM` (nesneye özgü ölçüler: kutunun duvarı
  ve tabanı, potanın borusu, bandın rayları ve silindirleri, kolinin ara duvarları, kapı tutamağının kanattaki yeri,
  sandalyenin oturağı, müşterinin başı). Mevcut `yawRad` kapıda saat yönünde açıdır; bu yüzden yön, açıdan türetilecek
  bir kural yerine açık matris olarak gider.
- `SceneObjectType` 17 masa, 18 kâğıt, 19 hedef, 20 süs; yalnız koşu başında gelir.
- `RunInfo` (yeni kayıt) ve `ArmGeometry`; `RunResult.runInfo`; hub'da yeni sunucu mesajı `RunStarted(info)` (ilk
  yığından önce, bir kez): gerçek süre, plan süresi, sabit sahne (masa, kâğıt, hedef, restoranın zemini, kaldırım,
  paspas, yürüme şeridi, menteşe, takoz, tabela), kolun ölçüleri, uç izinin ayarı (WinForms `ToolTrail`: 30 ms, 160 nokta,
  çizimde kapalı). Mevcut nesneler (alanlar, bant, koli …) karelerde kalmaya devam eder: çıkarmak `sceneObjects`'in
  anlamını değiştirirdi.
- `POST /api/simulation/plan` → `PlanInfo { planDurationS, runDurationS }` (`SimulationController`).
- Hub'da yeni canlı giriş `PressBell()`: yalnız kapı görevinde; başka görevde `SimulationError` (koşu sürer) ve aynı mesaj
  listede. Motor basışı sonraki kareden önce `LabSession.PressDoorButton`'a iletir; çekirdek onu bir sonraki çözücü
  adımında işler (WinForms'taki "Zile bas" ile aynı yol).

**Koşunun süresi.** Kural `RobotArmParameters.LiveRunDurationS()`'tedir: plan görevinde en az ⌈tur⌉ + 1 s (WinForms'un
hızlı görev düğmesi; her zaman tur + 1 s'den uzun), kapıda zile yalnız elle basılacaksa en az 60 s (WinForms
`ManualDoorRunS`); daha uzun `durationS` kısaltılmaz. Hub (`StartSimulation`) ve `plan` ucu kuralı uygular; uzatılmış süre
600 s ya da 60 000 kareyi aşarsa reddedilir (`LiveRunProblems`). Reçel: tur 43,8 s, koşu 45 s; yığma 28 s; kapı 17 s.
**`POST run` süreyi uzatmaz** (sapma, bilerek): sayfa önizleme için `run`'ı tek kare süresiyle çağırıyor; kural orada da
uygulansaydı reçelde önizleme 45 s'lik koşuyu hesaplar ve megabaytlarca kare döndürürdü. `run`'ın `runInfo`'su turun
süresini yine söyler.

**Testler.** `Scene3DTests` (22: son çerçevenin orijini `toolPosM` ve bütün orijinler `jointPosM` ile 1e-9 içinde, 5
koşuda her karede; uzuv ve nesne matrisleri ortonormal ve det = 1; çerçevelerin eksen tanımı; A→B'de blok tutucudayken
takım çerçevesinde hep (0,0185; 0; 0) m'de ve R_blok = R_takım·Ry(−π/2), 1e-9 içinde; kapının menteşesi yerinde; kutu,
koli, bant ölçüleri; sabit nesneler karelerde yok; hedef kolun vardığı yer; reçelde canlı koşu ⌈43,8⌉ + 1 = 45 s ve
"kolide 4/4 kavanoz"; öbür görevlerin süreleri; kare sınırı; zil kapıyı açıyor, zilsiz kapı kapalı kalıyor, başka görevde
zil hiçbir şeyi değiştirmiyor). `LiveRunTests` (7: `RunStarted` ilk yığından önce; reçel hub'da 45 s koşuyor; `plan` ucu;
`run` süresini koruyor; `PressBell` hub'da kapıyı açıyor, başka görevde `SimulationError` ile reddediliyor ve koşu
bitiyor; koşu yokken mesaj). `FrameSizeTests` (6: beş yığının boyu, `RunInfo`'nun boyu). `TypeScriptMirrorTests` yeni
dört kaydı (LinkFrame, RunInfo, ArmGeometry, PlanInfo) ve genişleyen enum'u denetler.

**Kare boyu** (7 karelik FrameBatch; önce = aynı yığından yeni üç alan çıkarılmış): varsayılan 7,2 → 13,2 kB (1,83 kat),
A→B 11,5 → 20,5 kB (1,79), reçel 14,5 → 23,3 kB (1,61), kapı 34,0 → 47,7 kB (1,40), çizim "KON445E" 116,8 → 127,9 kB
(1,09). `RunStarted` kapıda 1,9 kB, koşu başına bir kez. Ayrıntı: [ölçümler](web_olcumler.md).

**Sayfada yapılan (en az).** Kanca `RunStarted`'ı dinler (`runInfo`), `PressBell`'i çağırır ve çağrı sürerken gelen
`SimulationError`'u koşunun sonu saymaz; kapı görevinde canlı girişlerde "Zile bas" düğmesi; üst çubuk ve grafikler koşu
sırasında sunucunun bildirdiği süreyi kullanır; `api/robotArmApi.ts`'te `fetchPlan`. 3B çizim, sabit sahnenin ve
uç izinin çizimi sunum katmanının işidir. Tarayıcıda denenmedi (yalnız `npm run build` ve `npm run lint`).

**Bilinenler.**
- ~~Referans harekette hedef (`target`) koşu başındakidir; canlı `SetReference`'tan sonra güncellenmez~~: 4 Aralık'ta
  düzeltildi, hedef her karede gelir ve canlı hedeften sonraki karede yeni yerdedir (aşağıda "3B görünüm").
- `PressBell` "iletildi" döner; basışın sayılıp sayılmadığı (kol döngüdeyse sayılmaz) karede zilin "yanıyor" olmasından
  okunur. WinForms bunu düğmenin hemen altında yazıyordu.
- WinForms'un yalnız görev yapılamazken gösterdiği erişim halkası (`Markers3D.SetReach`) ve kola dürtme oku (dürtme
  sözleşmede yok) gönderilmez; görev yapılamıyorsa koşu zaten reddedilir ve nedeni mesajda yazar.
- ~~`App.tsx`'teki A→B'ye özel 17 s ayarı~~: 4 Aralık'ta kaldırıldı, süre `POST plan`'dan.

## Yığmada oturtma kaldırıldı (`web-gorevler`, 4 Aralık)

**Nerede yapılıyordu.** Çekirdekte, `Session/StackState.cs`'te (sayfada değil). Kavramada blok tutucunun ortasına
çekiliyordu (`tool.Apply(LowZM − HalfM, 0, 0)`) ve motor ona tutucunun yönünü veriyordu (`yaw = q₁`); bırakınca x, y
korunuyor ama blok masada yeniden eksenlere hizalanıyordu (yaw 0). Devrilme ölçütü alttakinin ortasına yatay uzaklık
≤ yarı kenardı (daire); devrilen blok kulenin 4 cm yanına konuyordu.

**Şimdi (WinForms'tan bilinçli fark, hocanın isteği).** Kulenin düzgünlüğü kontrolcünün başarısına bağlı:
- Kavrama: blok, tutucuya alındığı andaki gerçek göreli konumunu ve yönünü (takım çerçevesinde) korur.
- Bırakma: blok x, y ve yaw'ını korur, yalnız dikey olarak altındaki yüzeye (masa ya da kulenin en üstteki bloğu) iner.
- Kütle merkezi alttaki bloğun üst yüzünün (kendi yaw'ıyla dönmüş kare) dışındaysa blok devrilir: `DroppedBlock` ile,
  kaydığı yöne 0,15 m/s itilerek masaya düşer (yerçekimi ortamdan); sonuç "kule devrildi (n. blok)". Sonraki bloklar
  kalan kuleye dizilir.
- Bloklar başta alanlarının karesiyle hizalıdır (yaw = alanın açısı; tutucu da o açıyla iner). Eskiden eksenlere
  hizalıydı; öyle kalsaydı göreli açı korununca kuledeki bloklar ideal izlemede bile birbirine 35° dönük dururdu.
- Sözleşmeye yalnız ekleme (C#, `robotArm.ts`, [sözleşme](web_sozlesme.md) birlikte): `Frame.stackInfo` (StackInfo:
  `stacked`, `toppledBlock`, `offsetsM`, `yawDiffsRad`, `maxOffsetM`; yığma dışında null). `sceneText` en büyük
  kayıklığı yazar: "kulede 3/3 blok, en büyük kayıklık 2,4 mm". Blokların `rotation`'ı artık gerçek yönleridir.
- Çekirdekte değişen dosyalar: `Session/StackState.cs` (yeniden yazıldı) ve `Session/LabSession.Live.cs` (StackState'e
  yerçekimi geçer). Bu ikisi artık WinForms kaynağıyla aynı değil.

**Öbür görevlerde aynı oturtma** (değiştirilmedi, yalnız liste):
- A→B taşıma ve engel (`LiveReadout.PlaceBlock`): kavramada blok tutucunun ortasına ve yönüne çekilir; bırakınca
  planın hedef alanının (B) tam ortasına ve alanın açısına konur (`SegmentPlanTask.BlockPositionAt`, kolun gerçek
  bıraktığı yer kullanılmaz).
- Kutuya bırakma: kavramada aynı tutucu ortası çekmesi; bırakma gerçek uç noktasından ve uç hızıyla (`DroppedBlock`),
  oturtma yok; kutuda eksenlere hizalı durur.
- Reçel: kavramada kavanoz tutucuya kapağından takılır (`JamLine.JarBottoms`, `GraspZM`); koliye bırakılan kavanoz
  hücresinin tam ortasına konur (`JamPackingTask.Cell`).

**Testler.** `TaskEqualityTests` "yigma": kolun hareketi (q, q̇, aşama) WinForms ile yine aynı; sonuç metni bilinçli
fark (yorumda gerekçe): aynı sonuç + ", en büyük kayıklık …" ve kayıklık < 1 mm. Yeni `StackTests` (4): ideal izlemede
(gerçek motor, PS-STSMC) kule 3/3, kayıklıklar < 1 mm (ölçülen 0,0 mm), açı farkları < 1°, taşınan blok takım
çerçevesinde sabit, bırakılan blok bir daha kımıldamaz; kavramada 4 mm ve 1,76°'lik göreli sapma kuleye taşınır;
referansa bilerek 6 mm kayma eklenince blok 6,0 mm kayık durur ("kulede 3/3 blok, en büyük kayıklık 6,0 mm"); 16 mm'de
kütle merkezi dışarıda kalır, blok devrilip masaya düşer ve sonuç "kule devrildi (2. blok)". Kaymalı senaryolarda
StackState, planın referansından ve ters kinematikle üretilen örneklerle sürülür. `TaskSceneTests` sonuç metnine göre
güncellendi. Denetim: `dotnet build RobotArm.slnx` 0 uyarı 0 hata; `dotnet test` 285 test geçti (Api 98, Simulation
187); `npm run build` ve `npm run lint` temiz. (Makinede açık bir `RobotArm.Api` süreci `bin`'i kilitlediği için .NET
denetimleri `--artifacts-path` ile ayrı klasörde koşuldu.)

## Oynatma hızı kaldırıldı (`web-gorevler`, 4 Aralık)

**Oynatma hızı hocanın isteğiyle kaldırıldı, yalnızca 1×.** Canlı koşu her zaman gerçek zamanda yürür; n. kare
başlangıçtan `n · outputIntervalS` saniye sonra gider (duraklamalar sayılmaz), 10 ms'de yığın 7 kare.

- Sayfa: canlı girişler çubuğundaki hız düğmeleri (0.25×, 0.5×, 1×, 2×, 5×, 10×) ve Çözücü sekmesindeki "Oynatma hızı"
  alanı kalktı (yerine "Koşu gerçek zamanda yürür (1×)." notu); kancadaki `setSpeed`, `units.ts`'teki `SPEED`.
- Sunucu ve sözleşme (C#, `robotArm.ts`, [sözleşme](web_sozlesme.md) birlikte; başka hiçbir ad değişmedi):
  `RobotArmParameters.speedFactor`, `SpeedProblems`, `RobotArmLimits.MaxSpeedFactor`, hub'daki `SetSpeed`,
  `RunSession.SetSpeed` ve `Pace`'in hız ölçeği (`ChangeSpeed`). Eski bir parametre dosyasındaki `speedFactor` bilinmeyen
  alan olarak yok sayılır (hata yok); eski bir sayfanın `SetSpeed` çağrısı SignalR hatasıdır.
- Çekirdekteki (WinForms'tan taşınan `LabSession`, `ScenarioFile`, `SettingsValidator`, `PresentationStep`)
  `SpeedFactor` alanları sözleşmede değildir, dokunulmadı: taşınan dosyalar kaynakla aynı kalmalı (eşitlik testleri) ve
  motor onu zaten 1'e sabitler (`SessionBuilder`).
- Kaydet/Yükle henüz yer tutucu (Yavuz Selim); dosya parametre kaydının kendisi olacağı için hız alanı içermez, eski
  dosyadaki alan sunucuda yok sayılır.
- Testler: hıza dayanan `SpeedFactorScalesThePaceAndTheBatch`, `LiveSpeedChangeTakesEffectAtOnce`, `Pace`'in hız
  değişikliği testi ve `SetSpeed` satırları kalktı; `Pace` testleri 1×'e göre. Yeni: `ThereIsNoSpeedInputTheRunIsAlwaysRealTime`
  (`SetSpeed` yok, 1 s'lik koşu gerçek zamanda, yığın 7 kare), `OldFileWithSpeedFactorIsAcceptedAndTheFieldIgnored`
  (`validate` ve `plan` eski alanla 200). 10× ve 100× hızla kısaltılmış iki canlı koşu testi gerçek zamana göre kuruldu:
  reçelde süre `RunStarted`'tan sınanır ve koşu 5 s geçince durdurulur (uzatılmış koşunun sonu "kolide 4/4 kavanoz"
  `Scene3DTests`'te motorda sınanır); kapıda zil testi gerçek zamanda bekler. 30 s'lik koşunun 30 s ± 0,1 s'de bittiği
  ölçüm testi (`Step4Tests`, `Category=Slow`) aynen duruyor.
- Denetim: `dotnet build RobotArm.slnx` 0 uyarı 0 hata; `dotnet test RobotArm.slnx` 280 test geçti (Api 97, Simulation 183;
  30 s'lik ölçüm dahil); `npm run build` (TypeScript) ve `npm run lint` temiz; `package.json` değişmedi. Makinede açık bir
  `RobotArm.Api` süreci `bin`'i kilitlediği için .NET denetimleri `--artifacts-path` ile ayrı klasörde koşuldu.

## 3B görünüm, görev ayarları, canlı hedef (`web-gorevler`, 4 Aralık)

**Kurallar.** Yeni kütüphane yok (WEB.S.4): `package.json` ve `package-lock.json` değişmedi; çizim SVG. Sayfa kinematik
hesaplamaz (WEB.S.5): kolun parçaları karedeki `linkFrames`'e, nesneler `RunInfo.staticObjects` ∪ `Frame.sceneObjects`'e
yerleşir; sayfa yalnız parçaları bu çerçevelere koyar ve kamera izdüşümü yapar.

**Modeller** (`tools/mesh/simplify-omx.mjs`, bağımlılıksız Node, bir kez çalışır). WinForms'un ROBOTIS OpenMANIPULATOR-X
STL'lerini (ikili, 81 000 üçgen) okur, köşe kümelemeyle sadeleştirir: hücrenin köşesi ikinci dereceden hata matrisiyle
seçilir (keskin kenarlar korunur), sekiz ızgara kayması denenir ve özgün yüzeye en yakını alınır; aynı yönde tekrarlanan
üçgenler atılır, ters yöndeki eş kalır (yoksa ince duvarlarda delik görünüyordu). Çıktı `public/models/omx/<parça>.json`
(köşeler m, üçgen indisleri), `parts.json` (URDF kaymaları, hangi parça hangi çerçeveye bağlı, parmak yönü, renk;
README ve `ArmModel3D` ile aynı), `LICENSE.txt` (Apache-2.0) ve değişiklik notlu `README.md`. Toplam **2874 üçgen**
(bütçe 3000; görevin sınırı 4000, aşağıda neden), ortalama sapma ≈ 1,1 mm. STL yoksa `parts.json` "meshes": false
yazılır ve sayfa `ArmModel3D.BuildFallback` gibi `armGeometry`'nin ölçüleriyle kutu-silindir gövde kurar (model dosyaları
inmezse de).

**Çizim** (`components/animation/ArmView3D.tsx`, `scene3d/`). Her karede parça köşeleri `linkFrames × yerel dönüşüm` ile
dünyaya, perspektif kamerayla ekrana; arka yüz ayıklama, düz gölgelendirme (WinForms'un ortam ışığı ve üç yönlü ışığı,
`Theme.Material` parlaması, `Theme.Glow`), ressam algoritması (zemin katmanı önce, kalanı uzaktan yakına), masada kolun
yumuşak gölgesi (parçaların masaya düşen dış bükey zarfları, süzgeçsiz üç katman). Üçgenler React ile çizilmez: bir
`<g>`'ye `useRef` ile erişilip en çok 30 Hz'de tek SVG dizgesi yazılır; geometri ve dönüşümler `Float32Array`. Aynı
renkte ve ekranda araya başka öbek girmeyen üçgenler tek `<path>`'te birleşir. Görünüm tampondaki kareleri sırayla oynatır
(sunucu saniyede ~15 yığın gönderdiği için yalnız son kare gösterilince 15 kare/s'de kalıyordu); kare seçmektir, hesap
değildir. Sahne: `ArmScene3D`, `TaskProps3D`, `Markers3D`, `Belt3D`, `Jam3D`, `DoorProps3D`, `Restaurant3D` ve `Human3D`'deki
her nesne aynı biçim, ölçü ve renkle (kutu, silindir, kesik koni, küre, simit ve düzlem ağları sayfada üretilir); yalnız
süs olan ölçüler (pencere, tente, saksı, tabak, insanın oranları) WinForms sabitleri, yerleri sunucunun nesnelerine göre.
Masa ızgarası, A/B alanları ve harfleri, uç izi (dört soluklukta, `trailSpacingS`/`trailMaxPoints`), kalem izi, kılavuz,
file çizgi olarak. Çarpışmada metindeki adlar ("sağ parmak ↔ engel") nesnelere ve kol parçalarına eşlenir, ikisi de
kırmızı; noktada WinForms'taki yarı saydam kırmızı küre. Kamera varsayılanı `ArmView3D.SetUpCamera` ile aynı; sol sürükle
döndür, tekerlek yakınlaştır, sağ sürükle kaydır, çift tık sıfırla; İzometrik, Ön, Yan, Üst düğmeleri. Köşede `sceneText`
("kolide 4/4 kavanoz", "top Basket!") ve kapıda zilin durumu.

**Düzen.** Ortadaki iki panelin yerine tek büyük 3B panel (`ArmPanel.tsx`); köşedeki "3B | 2B" düğmesiyle eski iki
görünüş aynen geri gelir. Varsayılan 3B. Başlat'tan önce önizlemenin `runInfo`'su kullanılır (sahne ve kol görünür).

**Görev kartları.** On iki görev de seçilebilir; her görevin WinForms görev panelindeki alanları (`TaskSettingsFields.tsx`):
çember (merkez, yarıçap, düzlem, tur süresi, yaklaşma, yumuşak başlama, eğim, dirsek), A→B ve kutu (blok kütlesi ve yeri,
kaide), çizim (şekil, yazı, serbest çizim tahtası `SketchPad.tsx`: WinForms `SketchPad` gibi y −9…+9 cm, x 12…20 cm),
basket (pota uzaklığı ve yüksekliği, top kütlesi), engel (yükseklik, kaçınma), yığma, reçel (kavanoz kütlesi, bant hızı),
kapı (müşteri sayısı, zil anı, "zile ben basacağım"), hepsinde yaklaşma. Tur ve koşu süresi `POST /api/simulation/plan`'dan
(sayfa hesaplamaz); A→B'ye özel 17 s kuralı ve `PICK_PLACE_*` sabitleri kalktı; üst çubuk ve grafikler koşudan önce de
sunucunun süresini gösterir. "Zile bas"ın yanında zilin durumu karedeki `bell.stateText`'ten; `PressBell`'in boş listesi
yalnız "iletildi" diye yazılır.

**Sunucuda tek düzeltme.** Canlı `SetReference`'tan sonra hedef (`target`, tür 19) güncellenmiyordu. Hedef artık
`staticObjects`'te değil, referans görevlerinde her karede gelir; motor onu koşu başında ve kabul edilen her canlı hedeften
sonra `TaskGeometry.Path` ile yeniden kurar (`RobotArmEngine.Decor.cs` `BuildTarget`), sonraki kare yeni yeri taşır.
Erişilemeyen Kartezyen hedef reddedildiği için hedef yerinde kalır. Sözleşme 2.4, 2.6, 4.1 ve örnek, C# yorumları ve
`robotArm.ts`'in yorumu buna göre değişti (alan adı değişmedi; ayna testi geçer). Testler: `LiveInputTests` +3
(Kartezyen hedef sonraki karede gönderilen noktada ve o anki kare değişmiyor; eklem hedefinde kol hedef nesnesinin yerine
varıyor; erişilemeyen hedefte nesne yerinde), `Scene3DTests`, `EngineTests`, `TaskSceneTests` ve `LiveRunTests` hedefin
karelerde geldiğini sınar.

**Denetimler** (4 Aralık): `npm run build` TypeScript hatası ve uyarısı yok (yalnız Vite'ın önceden var olan paket boyu
notu); `npm run lint` 0 uyarı; `package.json`/`package-lock.json` değişmedi; `dotnet build RobotArm.slnx` 0 uyarı 0 hata;
`dotnet test RobotArm.slnx` 284 test geçti (Simulation 184, Api 100). Tarayıcıda (Chrome 158, başsız, 1366×768, gerçek
motor): on görevin 3B sahnesi gözle denetlendi, konsolda hata yok; plan süreleri sözleşmenin tablosuyla aynı (16,8 /
10,1 / 11,7 / 26,7 / 43,8 / 15,75 / 6,14 / 13,36 s). A→B'de blok 1,8 s'de A'da ("masada, A alanında"), 4,8 s'de
tutucuda ve parmakların arasında tutucuyla gidiyor, 9,6 s'de B'de ("masada, B alanında"). Kaçınma kapalı engelde
"sağ parmak ↔ engel": engel ve sağ parmak kırmızı. Canlı Kartezyen hedef sonrası küre yeni yerde, kol oraya varıyor.
Ölçümler [web_olcumler.md](web_olcumler.md)'de, "Sayfa: 3B görünüm".

**Kare hızı ve bütçe.** A→B koşusunda 4000 üçgenle 3B görünüm koşuda 26 – 31, döndürürken 21 – 26 kare/s'ydi (ana iş
parçacığı doymuş); 3000'lik bütçeyle (2874 üçgen) koşuda 28 – 31, döndürürken 24 – 30 kare/s ve tarayıcıda boş zaman
kaldı. Bu yüzden bütçe 3000 (`OMX_BUDGET` ile değiştirilebilir). 10 dakikalık koşuda bellek büyümüyor: tampon dolduktan
sonra JS yığını 73 – 80 MB.

**Açık kalanlar.**
- 10 dakikalık koşuda, tampon dolduktan sonra 3B görünüm 13 – 20 kare/s'ye düştü (ilk 18 s'de 28 – 31). Grafiklerin
  60 s'lik veriyi yeniden çizmesinin (Plotly) payı arttığı düşünülüyor; grafikler gizlenerek ayrıca ölçülmedi. Ölçümler
  GPU'suz, başsız Chrome'da; GPU'lu tarayıcıda yeniden ölçülmeli. Gerekirse grafiklerin uzun koşuda seyreltilmesi ya da
  bütçenin düşürülmesi.
- Kapı sahnesi en ağırı (4000 – 4300 üçgen, çizim 12 – 16 ms); kare hızı ayrıca ölçülmedi.
- Sadeleştirilmiş parçalarda küçük kıymıklar ve birkaç delik kalıyor (hücre 8 – 13 mm).
- Ressam algoritması üçgen merkezine göre sıralar; iç içe geçen nesnelerde (tutucudaki blok, kavanoz) yer yer sıralama
  hatası görülebilir.
- Hata ayıklama için `ArmView3D`'deki `data-fps`, `data-draw-ms`, `data-triangles`, `data-elements` öznitelikleri duruyor
  (ekranda görünmez).

## Sunum katmanı (Hasan Ata, `web-page`, 4 Aralık)

**Yapılan** (hepsi `src/RobotArm.Web/src` altında; sayfada fizik, kontrol ya da integrasyon hesabı yok, yalnız birim
çevirisi):

- `hooks/useSimulationConnection.ts`: hub ile konuşan tek yer. Bağlantı `useEffect`'te kurulur, temizlemede kapanır;
  kopunca kendiliğinden yeniden bağlanır, sunucu sonradan açılırsa da 3 s'de bir dener. `FrameBatch`,
  `SimulationComplete`, `SimulationError` işleyicileri süslü parantezle yazıldı (değer döndürmez). `SimulationError`
  hiç kare gelmeden gelirse "reddedildi", karelerden sonra gelirse "bitti + neden". Canlı girişlerin listesi
  gösterilir, koşu hata durumuna geçmez.
- `hooks/useFrameBuffer.ts`: kareler `useRef` tamponunda, tavan 60 s (10 ms'de 6001 kare); state'e her animasyon
  karesinde en çok bir kez yalnız son kare ve sayaçlar yazılır.
- `components/params`: sekmeli panel (Görev: mod, görev, hedef; Kontrolcü: seçim, kazançlar, PS-STSMC bulanık
  açık/kapalı; Çözücü: yöntem, h, süre, kare aralığı, oynatma hızı; Ortam ve yük: ortam, gerçek yük, tahmini yük;
  Algılayıcı; Giriş: başlangıç durumu ve açık çevrim girişleri). Değerler GET `defaults`'tan gelir, değişiklikler
  300 ms sonra POST `validate` ile denetlenir. Koşu sürerken panel kilitli; canlı girişler (hedef, yük, hız) ayrı
  çubukta (`LiveInputs.tsx`) ve yalnız koşu sürerken etkin.
- Görevler hocanın isteğiyle üç grupta: Referans hareketler, Çizim ve yazı, Otomasyon. Web'de henüz olmayan görevler
  de seçilebilir ("web'de henüz yok" etiketiyle); seçilince sunucunun mesajı ("taskKind: bu görev web sürümünde henüz
  yok (…)") bantta görünür, Başlat'a basılırsa sunucu reddeder ve reddetme mesajı gösterilir.
- A→B taşıma seçilince süre 17 s'den kısaysa 17 s'ye çıkarılır ve bantta yazılır (bir tur 16,8 s); süre sonradan
  16,8 s'nin altına indirilirse panel uyarır.
- `components/charts`: Plotly, ortak zaman ekseni (birinde yakınlaştırma hepsine geçer), saniyede en çok 10 çizim.
  (a) eklem açıları ve referanslar, (b) takip hatası, (c) torklar, (d) PS-STSMC seçiliyse kestirilen ve gerçek yük
  (γ ikinci eksende). Her grafiğin üstünde "PNG indir": beyaz zeminli 1600×900, ad `eklem_acilari_2026-12-04_16-49.png`
  gibi; Plotly'nin kendi PNG düğmesi de duruyor.
- `components/animation/ArmView.tsx`: SVG, yandan (x–z) ve üstten (x–y); masa çizgisi, son 5 s'lik uç izi, kıskaç,
  sahne nesneleri (A/B alanları, blok; taşınan nesne kolun önünde), çarpışma uyarısı. Pencereye göre ölçeklenir.
- `components/TopBar.tsx`: Başlat/Duraklat/Devam/Durdur, durum (hazır, koşuyor, duraklatıldı, bitti + neden,
  reddedildi, hata), `t = … / süre`, bağlantı durumu, "Deney föyünü indir" (404 → "Föy henüz yüklenmedi.").
- Düzen: solda panel (altında Dosya alanı), ortada canlı girişler, kol ve okumalar, sağda grafikler; koyu tema;
  1366×768'de yatay kaydırma yok (grafik sütunu dikey kayar), 1920×1080'de dört grafik birden görünür.
- Yavuz Selim için yer tutucular: `components/files/FilePanel.tsx` (Kaydet/Yükle düğmeleri kapalı) ve
  `components/status/StatusBand.tsx` (iletileri gösteren bant). Sayfa yalnız arayüzlerini kullanır
  (`FilePanel({ parameters, onLoad, locked })`, `StatusBand({ messages })`); kendi sürümü gelince onunki alınır.

**Denetimler** (4 Aralık, gerçek motor ve gerçek API, `main` 58dedcf + bu dal): `npm run build` TypeScript hatası ve
uyarısı yok, `npm run lint` (oxlint) 0 uyarı. Tarayıcıda (Chromium, 1366×768): varsayılan koşu canlı ilerledi ve
"Bitti: süre doldu" ile bitti; Duraklat'ta zaman 1,2 s boyunca sabit kaldı, Devam'da sürdü, Durdur "kullanıcı durdurdu"
yazdı; dört PNG düğmesi de 1600×900 beyaz zeminli dosya indirdi; canlı yük 0,3 kg ve canlı hedef kabul edildi, 0,9 kg
sunucunun mesajıyla reddedildi ve koşu sürdü; 2× hızda sayfa 1 s'de 1,97 s ilerledi; Çember reddedildi ve mesajı
göründü; A→B taşıma 17 s'ye çıktı, koşu uzanma, kavrama, kaldırma, taşıma, indirme ve bırakma aşamalarından geçip bitti; föy düğmesi "Föy henüz yüklenmedi." yazdı;
konsolda SignalR uyarısı yok. Ayrıntılar ve bellek ölçümü: [web_olcumler.md](web_olcumler.md).

**Notlar.**
- Başlat'tan önce kol ve sahne de görünür: sayfa ayarlar geçerliyse süresi bir kare aralığı olan bir POST `run`
  ister ve ilk kareyi çizer. Hesap yine sunucudadır.
- Grafikler SVG (`scatter`), WebGL (`scattergl`) değil: GPU'suz tarayıcıda WebGL'li dört grafik saniyede 4 çizime
  düşüyordu, SVG 8–10 çiziyor ([ölçümler](web_olcumler.md)).
- `npm run build`'in "Some chunks are larger than 500 kB" satırı TypeScript uyarısı değil, Vite'ın paket boyu notudur
  (Plotly ~5 MB). İstenirse `vite.config.ts`'te `build.chunkSizeWarningLimit` ile susturulur ya da Plotly ayrı yüklenir.
- Föyün indirme adı: CORS `Content-Disposition` başlığını tarayıcıya açmadığı için sayfa varsayılan adı
  (`RobotArm_Deney_Foyu.pdf`) kullanır. Sunucunun adı kullanılsın istenirse Api'nin CORS ayarına
  `WithExposedHeaders("Content-Disposition")` eklenebilir.
- A→B'de süre 16,8 s'den kısa olsa da `validate` kabul ediyor; kural istenirse `Problems()`'a eklenebilir.

### Sonraki iş (sunum katmanı)

- ~~Yavuz Selim'in Dosya ve durum bileşenleri~~: 6 Aralık'ta geldi ve `App.tsx`'e bağlandı (`web-extra`).
- ~~Kalan 8 görevin ayar alanları, tur süresi ve sahne çizimi~~: 4 Aralık'ta bitti (aşağıda "3B görünüm").

## Dosya, durum, validate, zamanlama ölçümü (Yavuz Selim, `web-extra`, 6 Aralık)

**Yapılan:**

- `src/RobotArm.Api/Controllers/ParametersController.cs`: `POST validate` gövdeyi ham metin olarak okur
  (`ParameterReader.Read`). Geçerliyse **200 + sunucunun okuduğu `RobotArmParameters`** (eksik alanlar varsayılanla
  dolmuş, bilinmeyen alanlar atılmış); geçersizse 400 + `Problems()`. Okunamayan gövde de 400 + `string[]` alır ve
  mesaj alanı, beklenen türü ve bulunanı söyler: `gövde: geçerli bir JSON değil (satır 3, sütun 3); eksik ya da fazla
  virgül, tırnak veya parantez olabilir.`, `stepS: bir sayı (ondalık ayırıcı nokta, ör. 0.5) bekleniyordu, metin "abc"
  bulundu (satır 1, sütun 17).`, `q0Rad[2]: …`, `taskSettings.circle.radiusM: …`. `Problems()` istisna atarsa 500 +
  `string[]`. Koşu başlatmaz.
- `components/files`: "Parametreleri kaydet" o anki ayarları `robotarm_parametreler_YYYY-AA-GG_ss-dd-sn.json` olarak
  indirir (`fileFormat`, `fileVersion` 1, `savedAt` + bütün alanlar). "Parametreleri yükle" dosyayı **olduğu gibi**
  `validate`'e yollar (WEB.S.8); kabulde panele sunucunun cevabı konur, retta mesajlar alan adıyla listelenir ve panel
  değişmez, sunucuya ulaşılamazsa yüklenmez. Koşu sürerken yükleme kapalı. Arayüz aynı:
  `FilePanel({ parameters, onLoad, locked })`.
- `components/status`: `StatusBand({ messages, connection?, frame? })`. Bağlantı yoksa ya da yeniden kuruluyorsa
  bunu kendisi yazar; `frame` verilirse karede NaN/∞ gelen alanı adıyla uyarır (koşu geri sarılınca sıfırlanır).
  İletiler hata → uyarı → bilgi sıralı; `alan: açıklama` iletilerinde alan adı ayrı yazılır (bir iletide birden çok
  alan varsa bölünür). Her ileti × ile kapatılır, "Tümünü kapat", "Kapatılanları göster (n)". Eski çağrı
  (`StatusBand({ messages })`) da çalışır.
- `tests/RobotArm.Api.Tests/Files/ParameterFileTests.cs` (20 test): geçerli/eksik/bilinmeyen alanlı dosya, elle 3 kg
  yazılmış dosya, 13 bozuk gövde, `validate` koşu başlatmaz, kaydedilen dosya yüklenince aynı koşuyu verir (3 ayar
  seti; dosya sayfanın yazdığı biçimde, `POST run`'ın JSON'u bayt bayt aynı).
- `tests/RobotArm.Api.Tests/Timing/TimingMeasurements.cs`: adım 4'ü ölçer (30 s koşunun duvar saati süresi, paket/s,
  paket başına kare, 2 s duraklamanın kaydırması, Stop'tan sonra gelen mesaj, bağlantı kapanınca koşunun bitmesi) ve
  sonucu [web_olcumler.md](web_olcumler.md)'de `TIMING:BEGIN … END` arasına tarih ve makine bilgisiyle yazar. Normal
  `dotnet test`'te atlanır; komut dosyanın başında.
- README (gereksinimler, 5 komut, 3 katman şeması, gösterim, testler), [ölçüm özeti](web_olcumler.md),
  [teknoloji_sorulari.md](teknoloji_sorulari.md).

**Sahiplerine düşen değişiklikler** (6 Aralık'ta `web-extra`'da yapıldı; aşağıdaki "Yapıldı"):

- `src/RobotArm.Web/src/App.tsx` (Hasan Ata): `<StatusBand messages={messages} connection={sim.connectionState}
  frame={frame} />`; bağlantı iletisi o zaman bantta görünür, NaN uyarısı çalışır. İsteğe bağlı: dosya yüklenince
  `setEditedSinceRun(true)` (eski "reddedildi" iletisi yeni ayarlar için değildir).
- `src/RobotArm.Web/src/api/robotArmApi.ts` (Hasan Ata): `post()` 500'de gövdedeki `string[]`'i okuyup göstersin
  (şimdi yalnız `HTTP 500` yazar).
- `src/RobotArm.Api/Program.cs` (Alper): bütün uçlar için 500 + `string[]` (ör. `UseExceptionHandler` içinde
  `["sunucu: beklenmeyen bir hata oluştu (…)"]`). Şimdi yalnız `validate` böyle cevaplar.
- `docs/web_sozlesme.md` bölüm 3 (Yusuf Taha): `validate`'in 200 cevabı artık "boş gövde" değil, sunucunun okuduğu
  `RobotArmParameters`; parametre dosyasının biçimi (`fileFormat`, `fileVersion`, `savedAt` + kayıt) ve okunamayan
  gövdenin mesaj biçimi eklensin.

**Yapıldı** (6 Aralık, `web-extra`, yukarıdaki dört madde):

- `App.tsx`: `<StatusBand messages={messages} connection={sim.connectionState} frame={frame} />`; bağlantı iletisi ve NaN
  uyarısı bantta. 400'ün mesajları "Uyarı", 500'ünkiler "Hata" olarak çıkar. (İsteğe bağlı `setEditedSinceRun(true)`
  yapılmadı.)
- `api/robotArmApi.ts`: `post()` (ve `fetchDefaults`, föy) başarısız cevabın gövdesindeki `string[]`'i `ServerError`
  ile taşır; gövde liste değilse yine `yol: HTTP durum`.
- `Program.cs`: tek hata ara katmanı (`UseExceptionHandler`), bütün HTTP uçlarında beklenmeyen hata
  `["sunucu: beklenmeyen bir hata oluştu (Tür: ileti)."]`; CORS başlığı 500'de de var. `validate`'in kendi 500'ü ve
  200/400 cevapları değişmedi. Testler: `HttpTests` +3 (motor kurulamazken ve kare hesaplanırken istisna → 500 + mesaj +
  CORS; `validate` hâlâ 200/400), `ParameterFileTests` +1 (görev ayarları dosyada kalır, iç içe eski alanlar atılır).
- [Sözleşme](web_sozlesme.md) bölüm 3: hatalar (400'ün uçlara göre mesajı, 500), `validate`'in normalize cevabı,
  parametre dosyasının biçimi (`fileFormat`, `fileVersion` 1, `savedAt` + RobotArmParameters).
- Hız kalıntısı denetlendi: sayfada, sözleşme kayıtlarında ve hub'da yok; `RunSession.cs`'in iki yorumundaki "hız"
  silindi. README'de gösterim 6. ve 15. satırları sayfanın metinlerine göre düzeltildi.
- Denetim: `dotnet build RobotArm.slnx` 0 uyarı 0 hata; `RobotArm.Api.Tests` 123 test, 122 geçti, 1 atlandı (zamanlama
  ölçümü); `RobotArm.Simulation.Tests` 228 test, 223 geçti, 5 kaldı (bilinen D-1…D-5, bu iş dokunmadı); `npm run build`
  ve `npm run lint` temiz.

## Deney föyü v1.0 eklendi (Merve, `deney-foyu`, 6 Aralık)

- `docs/deney_foyu/`: `deney_foyu.pdf`, `deney_foyu.tex` ve beş ekran görüntüsü `figures/` altında; `.tex` şekilleri
  `figures/...` yoluyla alır. LaTeX derleme artıkları (`.aux`, `.log`, `.out`, `.synctex.gz`) `.gitignore`'da.
- [Föy README](deney_foyu/README.md): sunucu PDF'i doğrudan bu klasörden okur (kopyalama yok); derleme Overleaf ya da
  yerelde pdfLaTeX; dosya adı `deney_foyu.pdf` kalmalı.
- Ürün kodu değişmedi; `appsettings.json`'daki `ExperimentSheet:Path` zaten bu dosyayı gösteriyor.
- Denetim: `GET /api/simulation/experiment-sheet` 200, `application/pdf`, `RobotArm_Deney_Foyu.pdf` adıyla iniyor ve
  inen dosya depodakiyle bayt bayt aynı. `dotnet build RobotArm.slnx` 0 uyarı 0 hata; `RobotArm.Api.Tests` 122 geçti,
  1 atlandı; `RobotArm.Simulation.Tests` 223 geçti, 5 kaldı (bilinen D-1…D-5).

## Kim ne yapıyor

| Kişi | İş | Yer |
|---|---|---|
| Eren | Çekirdeği taşımak, motorun içini doldurmak (referans hareketler, A→B taşıma, sahne nesneleri, çarpışma), sahte modu silmek, kalan `Problems()` kuralları, WinForms ile eşitlik testi (adım 2) | `src/RobotArm.Simulation`, `tests/RobotArm.Simulation.Tests` |
| Alper | Hub ve koşu döngüsü, toplu koşu, adım 4 ölçümleri (30 s tempo, duraklatma, durdurma, sekme kapama). **Bitti, `web-api` dalında**; ölçümler gerçek motorla yapıldı | `src/RobotArm.Api`, `tests/RobotArm.Api.Tests` |
| Hasan Ata | Bağlantı ve tampon kancaları, parametre ve görev paneli, canlı girişler, grafikler, kol ve sahne çizimi, üst çubuk. **Bitti, `web-page` dalında** | `src/RobotArm.Web` |
| Yavuz Selim | Dosya kaydet/yükle, durum ve hata iletileri, `ParametersController`, hata yolları (adım 7), adım 4'ün otomatik ölçümü, README ve gösterim, ölçüm özeti, teknoloji soruları. **Bitti, `web-extra` dalında**; genel 500 gövdesi `Program.cs`'te (Alper) | `components/files`, `components/status`, `Controllers/ParametersController.cs`, `tests/RobotArm.Api.Tests/Files`, `Timing` |
| Merve | Deney föyü (`deney_foyu.pdf`) | `docs/deney_foyu` |
| Yusuf Taha | Depo ve sözleşme | `docs` |

## Notlar

- **Test projeleri çözümde.** WEB.S.1 çözümün iki .NET projesini "içermesini" ister, başka proje olamayacağını söylemez; `src/` altında tam iki .NET projesi vardır, testler `tests/` klasöründedir. WEB.S.2 bozulmaz (testler kütüphaneye başvurur, tersi değil) ve adım 2 ile WEB.D.4 ölçüm kodu ister. Denetçi "yalnız iki" okursa `RobotArm.slnx` içindeki `/tests/` bölümünü silmek yeterlidir.
- **Taşıma provası.** Eski çekirdek, yalnız `RobotArmLab.Core` öneki `RobotArm.Simulation` yapılarak geçici bir kopyada sözleşme dosyalarıyla birlikte derlendi: 0 uyarı, 0 hata. Sözleşme tiplerinin adları (`SolverType`, `ControllerType` …) bu yüzden eskilerden farklıdır. `TaskKind` eskisiyle aynı addadır; kök ad alanındayken taşıma 15 hata verdi, `RobotArm.Simulation.Contract` içindeyken 0. Yerini değiştirmeyin.
- `Directory.Build.props` ve `global.json` köke eklenmedi; `legacy/` derlemesini de etkilerdi.
- `@microsoft/signalr` 10.x'te tutuldu (sunucu net10.0).

## Açık sorular

1. **Kalan görevler.** ~~8 görev henüz yok~~: 4 Aralık'ta hepsi motorda. ~~Tur süresi~~: 4 Aralık'ta çözüldü; sunucu
   gönderiyor (`POST plan`, `RunStarted`) ve canlı koşuyu ⌈tur⌉ + 1 s'ye uzatıyor. Açık kalan: `POST run` süreyi
   uzatmıyor (önizleme yüzünden, yukarıda "3B sahne verisi"); grup başka türlü isterse önizleme için ayrı bir yol gerekir.
2. **Canlı girişler.** WEB.D.3 "her canlı giriş" der. WinForms'ta koşu sırasında dürtme ve PD+G ileri besleme anahtarı da vardı; sözleşmede yok. Eklenirse yeni mesaj gerekir. ~~Kapı zili~~: 4 Aralık'ta `PressBell()` eklendi.
3. **Diğer WinForms özellikleri.** Enerji grafikleri, kontrolcü karşılaştırma ve CSV sözleşmede yok.
4. **Plotly paketi.** Kılavuz 7.1 `plotly.js-dist-min` kurar, biz `plotly.js` kurduk; ikisi de WEB.S.4'e uyar.
5. **`legacy/` ve WEB.S.1.** Kökte tek çözüm dosyası var ama `legacy/` içinde `RobotArmLab.sln` durur; teslimde kalacak mı?
