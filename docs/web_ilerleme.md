# Web sürümü: ilerleme

Son güncelleme: 4 Aralık 2026. Sözleşme: [web_sozlesme.md](web_sozlesme.md).

## Bitenler

| İş | Kılavuz | Durum |
|---|---|---|
| Çözüm, iki .NET projesi, sayfa, iki test projesi | Tablo 6 adım 1 | Bitti: `dotnet build RobotArm.slnx` 0 uyarı, `npm run dev` sayfayı açıyor |
| Sözleşme (kayıtlar, uçlar, mesajlar) ve TypeScript aynası | WEB.S.7 | Bitti; ayna testle korunuyor |
| `Problems()` | WEB.S.8 | Bitti: sözleşmenin kuralları ve çekirdeğin kuralları (başlangıç pozu zeminin üstünde, Kartezyen hedefe ve bloğa erişim, yükün taşınabilmesi, bir karede en çok 20 000 adım) |
| Çekirdeğin taşınması ve gerçek motor | Tablo 6 adım 2 | Bitti (4 Aralık, `web-core`): sahte motor silindi; WinForms ile eşitlik 5 sette, her karede tam 0 ([ölçümler](web_olcumler.md)) |
| Görevler | – | 12 görev sözleşmede; 0, 1, 2 (referans hareketler) ve 4 (A→B taşıma) gerçek motorla çalışır, diğer 8'ini `Problems()` reddeder |
| HTTP uçları (`defaults`, `run`, föy) | adım 3 | Bitti (4 Aralık, `web-api`): motor DI ile tek yerden (`ISimulationEngineFactory`); föyün yolu ve indirme adı `appsettings.json`'da; föy yokken 404 + mesaj |
| Hub ve koşu döngüsü | adım 4 | Bitti (4 Aralık, `web-api`): tempo vadeden hesaplanır (`Pace`), duraklama ve hız tempoya doğru yansır; Pause/Stop döndükten sonra yığın gelmez; yeni koşu eskisinin karelerine karışmaz; motor istisnası, erken durma ve NaN bağlantıyı düşürmez |
| Adım 4 ölçümleri | WEB.D.4 | Bitti, gerçek motorla: 30 s'lik koşu 30,003 s, tempo farkı en çok 0,030 s, 2 s duraklama bitişi 2,002 s kaydırdı ([ölçümler](web_olcumler.md)) |
| Sayfa: bağlantı, tampon, parametre paneli, grafikler, kol çizimi, üst çubuk | 7.4–7.7 | Bitti (4 Aralık, `web-page`): gerçek sunucuya bağlı; varsayılan koşu, Duraklat/Devam/Durdur, canlı girişler, PNG indirme, A→B taşıma ve reddedilen görev tarayıcıda denendi; 10 dakikalık koşuda bellek büyümüyor ([ölçümler](web_olcumler.md)) |

Yapılan denetimler (4 Aralık, gerçek motorla, `web-api` + `main`): `dotnet build RobotArm.slnx` 0 uyarı, `dotnet test RobotArm.slnx` 187 test geçti (Simulation 105, Api 82; Api'nin 2'si 30 s'lik `Category=Slow` ölçümü). (3 Aralık, sahte motorla: 127 test.) İlk iskelette tarayıcıda 2 s'lik sahte koşu: 201 kare, 29 yığın, 1.99 s duvar süresi (WebSocket, 5063'e doğrudan) ve 1.96 s (5173 proxy'si üzerinden); bu sayılar sahte motorladır, adım 4'ün sayıları [web_olcumler.md](web_olcumler.md)'dedir.

## Bu hafta

Yalnız referans hareketler (eklem basamağı, beşinci derece, Kartezyen) ve A→B taşıma gerçek motora bağlanacak. Çember, çizim, basket, kutuya bırakma, engel, yığma, reçel ve kapı sözleşmede durur ve "bu görev web sürümünde henüz yok" diye reddedilir.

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
  kullanır; ayıklamak eski kodu değiştirirdi. Kodları kütüphanede durur ama web'de çalışmazlar (`Problems()` reddeder).
- Sözleşme 2.1'deki "Henüz denetlenmeyen kurallar" notu artık geçersiz (kurallar eklendi); not sözleşme sahibince
  silinebilir.

### Sonraki iş (alan katmanı)

- Kalan 8 görevi web motoruna bağlamak: çember, şekil ve yazı çizme, basket, kutuya bırakma, engelden kaçınma, yığma,
  reçel paketleme, kapı. Her biri için `TaskSettings.IsAvailable` ve kuralı, `SessionBuilder`'da ayarları ve
  `RobotArmEngine.Core.cs`'te sahne nesneleri (top, file, kutu, engel, kavanozlar, bant, koli, kalem, kapı, müşteriler,
  yol). Hesap çekirdekte hazır.
- WinForms'taki öbür canlı girişler (kola dürtme, PD+G ileri besleme anahtarı, kapı zili) sözleşmeye eklenirse
  çekirdekteki karşılıkları hazır: `LabSession.Push`, `GravityFeedForward`, `PressDoorButton`.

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
- Kalan 8 görev web motoruna bağlandıkça sahne çizimini denetlemek (kutu, engel, kavanoz, bant, kapı, kalem izi).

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

1. **Kalan görevler.** Kılavuz, web sürümünün WinForms sürümü gibi davranmasını ister; 8 görev henüz yok. Hepsi teslimde gerekli mi (hocaya)?
2. **Canlı girişler.** WEB.D.3 "her canlı giriş" der. WinForms'ta koşu sırasında dürtme, PD+G ileri besleme anahtarı ve kapı zili de vardı; sözleşmede yok. Eklenirse yeni mesaj gerekir.
3. **Diğer WinForms özellikleri.** Enerji grafikleri, kontrolcü karşılaştırma ve CSV sözleşmede yok.
4. **Plotly paketi.** Kılavuz 7.1 `plotly.js-dist-min` kurar, biz `plotly.js` kurduk; ikisi de WEB.S.4'e uyar.
5. **`legacy/` ve WEB.S.1.** Kökte tek çözüm dosyası var ama `legacy/` içinde `RobotArmLab.sln` durur; teslimde kalacak mı?
