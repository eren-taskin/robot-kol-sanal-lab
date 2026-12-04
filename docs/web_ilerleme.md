# Web sürümü: ilerleme

Son güncelleme: 4 Aralık 2026 (3B sahne verisi, koşu süresi, zil). Sözleşme: [web_sozlesme.md](web_sozlesme.md).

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

Yapılan denetimler (4 Aralık, `web-gorevler`, 3B sahne verisinden sonra): `dotnet build RobotArm.slnx` 0 uyarı 0 hata, `dotnet test RobotArm.slnx` 281 test geçti (Simulation 181, Api 100; Api'nin 2'si 30 s'lik `Category=Slow` ölçümü); `npm run build` (TypeScript dahil) ve `npm run lint` temiz. (3B sahne verisinden önce: 242 test, Simulation 159, Api 83.) (Önceki, `web-api` + `main`: 187 test.) (3 Aralık, sahte motorla: 127 test.) İlk iskelette tarayıcıda 2 s'lik sahte koşu: 201 kare, 29 yığın, 1.99 s duvar süresi (WebSocket, 5063'e doğrudan) ve 1.96 s (5173 proxy'si üzerinden); bu sayılar sahte motorladır, adım 4'ün sayıları [web_olcumler.md](web_olcumler.md)'dedir.

## Bu hafta

Bütün görevler gerçek motorda; 3B çizimin bütün verisi sunucudan geliyor (aşağıda "3B sahne verisi"). Sırada sayfa var:
kalan 8 görevin ayar alanları ve 3B sahne çizimi (aşağıda, "Sonraki iş (sunum katmanı)").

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
- Referans harekette hedef (`target`) koşu başındakidir; canlı `SetReference`'tan sonra güncellenmez (eklem hedefinin
  yeri sayfada hesaplanamaz). Sayfa kabul edilen canlı hedeften sonra küreyi gizlemeli ya da Kartezyen hedefte gönderdiği
  noktaya taşımalıdır. Gerekirse sonra `SetReference`'ın dönüşüne ya da bir mesaja hedefin yeri eklenebilir.
- `PressBell` "iletildi" döner; basışın sayılıp sayılmadığı (kol döngüdeyse sayılmaz) karede zilin "yanıyor" olmasından
  okunur. WinForms bunu düğmenin hemen altında yazıyordu.
- WinForms'un yalnız görev yapılamazken gösterdiği erişim halkası (`Markers3D.SetReach`) ve kola dürtme oku (dürtme
  sözleşmede yok) gönderilmez; görev yapılamıyorsa koşu zaten reddedilir ve nedeni mesajda yazar.
- `App.tsx`'teki A→B'ye özel 17 s ayarı ve "16,8 s" yazısı artık gereksiz (sunucu süreyi uzatıyor, `plan` ucu turu
  veriyor); sunum katmanında kaldırılabilir.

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

- Yavuz Selim'in Dosya ve durum bileşenleri gelince yer tutucuları kaldırmak.
- Kalan 8 görev web motorunda (4 Aralık): görevlerin ayar alanları (`taskSettings.*`), tur süresi (artık sunucudan:
  `POST plan` koşudan önce, `RunStarted` koşu başında; A→B'ye özel 17 s ayarı kaldırılabilir) ve sahne çizimi (kutu,
  kaide, engel, kavanoz, bant, koli, kapı, zil, müşteri, top, pota, kalem ve izi). 3B çizim için gereken her şey gelir:
  `linkFrames`, nesnelerin `rotation`/`dimsM`'i, `RunInfo.staticObjects` ve `armGeometry` (sözleşme 2.4, 2.6).
  `sceneText` okuma şeridinde "Nesne" kutusu olarak gösterilebilir.

## Kim ne yapıyor

| Kişi | İş | Yer |
|---|---|---|
| Eren | Çekirdeği taşımak, motorun içini doldurmak (referans hareketler, A→B taşıma, sahne nesneleri, çarpışma), sahte modu silmek, kalan `Problems()` kuralları, WinForms ile eşitlik testi (adım 2) | `src/RobotArm.Simulation`, `tests/RobotArm.Simulation.Tests` |
| Alper | Hub ve koşu döngüsü, toplu koşu, adım 4 ölçümleri (30 s tempo, duraklatma, durdurma, sekme kapama). **Bitti, `web-api` dalında**; ölçümler gerçek motorla yapıldı | `src/RobotArm.Api`, `tests/RobotArm.Api.Tests` |
| Hasan Ata | Bağlantı ve tampon kancaları, parametre ve görev paneli, canlı girişler, grafikler, kol ve sahne çizimi, üst çubuk. **Bitti, `web-page` dalında** | `src/RobotArm.Web` |
| Yavuz Selim | Dosya kaydet/yükle, durum ve hata iletileri, `ParametersController`, hata yolları (adım 7), 500 gövdesi | `components/files`, `components/status`, `src/RobotArm.Api` |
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
