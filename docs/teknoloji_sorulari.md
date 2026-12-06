# Teknoloji soruları: çalışma belgesi

Hocanın soracağı teknolojiler için soru–cevap. Her cevap kısa tutuldu ve mümkün olduğunca bizim koddan bir yere
(dosya yolu) bağlandı. Sayılar [web_olcumler.md](web_olcumler.md)'den, kontrolcü sonuçları
[karşılaştırma belgesinden](../legacy/updated-interface/docs/karsilastirma_genis.md) alındı. Sözleşme:
[web_sozlesme.md](web_sozlesme.md); kılavuz: [web-port-guide.pdf](web-port-guide.pdf).

İçindekiler: [a) Mimari](#a-mimari) · [b) Web](#b-web) · [c) Gerçek zamanlı yürütme](#c-gerçek-zamanlı-yürütme) ·
[d) Simülasyon](#d-simülasyon) · [e) Kontrolcüler](#e-kontrolcüler) · [f) Kılavuzun Bölüm 9.5 soruları](#f-kılavuzun-bölüm-95-soruları)

---

## a) Mimari

**Üç katman nedir?**
Sunum katmanı `src/RobotArm.Web` (React sayfası, tarayıcıda, port 5173), uygulama katmanı `src/RobotArm.Api` (ASP.NET Core
sunucusu, port 5063) ve alan katmanı `src/RobotArm.Simulation` (fizik, çözücüler, kontrolcüler, görevler; sınıf
kütüphanesi). Bağımlılık içe doğrudur: sayfa sunucuyu yalnız sözleşmedeki HTTP uçları ve hub mesajlarıyla tanır, sunucu
kütüphaneye proje referansıyla bağlıdır, kütüphane hiçbir şeye bağlı değildir (`RobotArm.Simulation.csproj`'ta paket yok).

**Neden sayfa hesap yapmıyor?**
Aynı formülün ikinci bir kopyası (TypeScript'te) ilk değişiklikte C#'takinden ayrışır ve iki sürüm farklı sonuç verir;
hangisinin doğru olduğunu kimse bilemez (kılavuz WEB.S.5). Bu yüzden kolun eklem konumları (`jointPosM`), uzuv
çerçeveleri (`linkFrames`), takip hatası (`errorRad`) ve plan süresi bile sunucudan gelir (`src/RobotArm.Simulation/Frame.cs`).
Sayfa yalnız birim çevirir (rad → °) ve çizer; varsayılanları bile `GET /api/simulation/defaults`'tan alır.

**Bir istek uçtan uca nasıl akıyor?**
Başlat'a basılınca sayfa `useSimulationConnection.ts`'te `StartSimulation(parametreler)` çağırır; JSON WebSocket'ten
sunucuya gider. `SimulationHub.StartSimulation` parametreleri `LiveRunProblems()` ile denetler, motoru fabrikadan kurar ve
koşuyu `RunSession`'da kendi görevinde başlatır; hub metodu hemen döner. Koşu döngüsü `RobotArmEngine.Run()`'dan kareleri
vadesi gelince çeker, 7'şerli paketler hâlinde `FrameBatch` olarak gönderir; sayfa onları tampona (`useFrameBuffer.ts`)
koyar, grafik ve 3B görünüm tampondan çizilir. Süre dolunca `SimulationComplete`, hata olursa `SimulationError` gelir.

**Tek cevaplı sorular nasıl akıyor?**
Ayar değişince sayfa 300 ms bekler ve `POST /api/simulation/validate` gönderir (`App.tsx`, `api/robotArmApi.ts`).
`ParametersController.Validate` gövdeyi `RobotArmParameters`'a çevirir, `Problems()` ile denetler; geçerliyse 200, değilse
400 + mesaj listesi döner. Akan veri (kareler) hub'dan, tek cevaplı sorular HTTP'den gider (kılavuz Tablo 4).

---

## b) Web

**HTTP, GET ve POST nedir?**
HTTP, tarayıcının sunucuya istek gönderip tek bir cevap aldığı protokoldür; her istek kendi içinde tamamdır. GET bir şeyi
okur ve gövdesi yoktur (`GET /api/simulation/defaults`), POST gövdeyle veri gönderir (`POST /api/simulation/run`,
gövde `RobotArmParameters`). Uçlarımızın listesi sözleşmenin 3. bölümünde; kodu `src/RobotArm.Api/Controllers/`.

**Durum kodları bizde nerede?**
200 başarılı (`defaults`, geçerli `validate`), 400 isteğin kendisi hatalı: geçersiz ayar ya da okunamayan JSON, gövde
`string[]` (`SimulationController.Run`, `ParametersController`), 404 yok (föy henüz konmadıysa `DocsController`, gövde yine
mesaj listesi), 500 sunucunun kendi hatası. Sayfa 400'ü "sunucu reddetti" diye, fetch'in hiç cevap alamamasını
"sunucuya ulaşılamıyor" diye gösterir (`isUnreachable`, `components/status/StatusBand.tsx`).

**JSON ve camelCase?**
JSON, sayfa ile sunucunun konuştuğu metin biçimidir: nesneler `{ }`, diziler `[ ]`, sayılar her zaman noktalı. C#'ta alan
`PayloadKg`, JSON'da `payloadKg`'dir: `Program.cs`'teki `JsonNamingPolicy.CamelCase` bunu hem HTTP'de hem hub'da yapar.
Ad tutmazsa TypeScript'te alan sessizce `undefined` olur; bu yüzden `TypeScriptMirrorTests` C# kayıtlarıyla
`src/types/robotArm.ts`'i ad ad karşılaştırır.

**REST nedir?**
Kaynakları adreslerle (`/api/simulation/defaults`) ve HTTP fiilleriyle (GET okur, POST gönderir) tanımlayan,
durumsuz istek–cevap tarzıdır. Bizim HTTP uçlarımız bu tarzdadır; canlı koşu ise REST değildir, çünkü sunucu
istemeden veri iter: o iş SignalR'ındır.

**ASP.NET Core ve Kestrel?**
ASP.NET Core, .NET'in web çatısıdır: yönlendirme, controller'lar, JSON, DI, SignalR. Kestrel onun içindeki HTTP
sunucusudur ve 5063'ü dinler (`appsettings.json` → `Urls`, `Properties/launchSettings.json`). `Program.cs` sunucuyu kurar:
servisleri kaydeder, CORS'u açar, `MapControllers()` ve `MapHub<SimulationHub>("/hubs/simulation")` ile uçları bağlar.

**Controller nedir?**
HTTP uçlarını toplayan sınıftır; `[Route("api/simulation")]` ve `[HttpGet("defaults")]` gibi özniteliklerle adres
alır. `[ApiController]` gövdeyi parametreye çevirir, çeviremezse kendisi 400 döner. Örnek: `SimulationController.Defaults()`
yalnız `new RobotArmParameters()` döndürür; ASP.NET onu camelCase JSON'a çevirir.

**Dependency injection (DI) nedir?**
Bir sınıf ihtiyaç duyduğu nesneyi kendisi kurmaz, kurucusunda ister; sunucu onu kayıttan verir. `Program.cs`'te motor tek
yerde seçilir: `AddSingleton<ISimulationEngineFactory, RobotArmEngineFactory>()`; hub ve `SimulationController` fabrikayı
kurucularında alır. Testler bu kaydı deneme motoruyla değiştirir (`TestHost.WithEngines`, `ProbeEngine.cs`): hata yolları
gerçek motora dokunmadan sınanır.

**WebSocket nedir?**
HTTP ile açılıp sonra açık kalan, iki yönlü bir bağlantıdır; sunucu, istek beklemeden istemciye veri gönderebilir. Canlı
koşuda saniyede ~15 paket geldiği için her paket için yeni HTTP isteği açmak yerine tek WebSocket kullanılır.

**SignalR, hub ve FrameBatch?**
SignalR, WebSocket'in üstünde "uzaktan metot çağırma" katmanıdır: sayfa `invoke('StartSimulation', p)` der, sunucu
`Clients.Caller.SendAsync("FrameBatch", kareler)` der. Hub bu metotların toplandığı sınıftır (`Hubs/SimulationHub.cs`,
yol `/hubs/simulation`). `FrameBatch` 7 karelik bir pakettir (10 ms'lik karelerle 70 ms); ayrıca `RunStarted`,
`SimulationComplete`, `SimulationError` gelir (sözleşme 4.2). Bağlantı kopunca sayfa kendiliğinden yeniden bağlanır
(`withAutomaticReconnect`, `useSimulationConnection.ts`).

**CORS ve origin?**
Origin = şema + adres + port (`http://localhost:5173`). Tarayıcı, sayfanın kendi origin'i dışındaki bir sunucunun
cevabını, sunucu izin vermedikçe sayfaya okutmaz. Sayfa 5173'te, API 5063'te olduğu için `Program.cs` yalnız
`http://localhost:5173`'e izin verir (`WithOrigins`); `HttpTests.OnlyTheDevelopmentPageMayCall` başka origin'in
reddedildiğini sınar.

**Node.js ve npm?**
Node.js, JavaScript'i tarayıcı dışında çalıştırır; geliştirme araçlarımız (Vite, TypeScript derleyicisi, oxlint) onunla
koşar. npm paket yöneticisidir: `package.json` hangi paketlerin gerektiğini, `package-lock.json` tam sürümlerini söyler,
`npm install` onları `node_modules`'a indirir. Kılavuz yeni kütüphane eklemeyi yasaklar (WEB.S.4); listede yalnız React,
SignalR istemcisi ve Plotly var.

**TypeScript ve tipler neden çalışma anında denetlenmez?**
TypeScript, JavaScript'e tip ekler ve derleme sırasında hata yakalar (`npm run build` → `tsc -b`). Derlenince tipler
silinir; tarayıcıda koşan düz JavaScript'tir. Sunucudan gelen JSON'un gerçekten `Frame` olup olmadığına kimse bakmaz:
örneğin sunucu NaN'ı `"NaN"` metni olarak yazarsa tip "number" dese de değer metindir (durum bandı bunu yakalar,
`components/status/messageText.ts`). Adların tutması bu yüzden testle korunur (`TypeScriptMirrorTests`).

**Vite nedir?**
Geliştirme sunucusu ve paketleyicidir: `npm run dev` kaynak dosyaları tarayıcıya çevirerek sunar, dosya kaydedilince yalnız
değişen parçayı yeniler; `npm run build` yayına hazır `dist/` klasörünü üretir. `vite.config.ts` portu 5173'e sabitler
(`strictPort`, çünkü CORS yalnız ona izin verir) ve `/api`, `/hubs` isteklerini 5063'e yönlendirebilir (proxy).

**React: bileşen, props, state?**
Bileşen, ekranın bir parçasını döndüren fonksiyondur (`TopBar`, `FilePanel`, `StatusBand`). Props, bileşene dışarıdan
verilen değerlerdir (`<FilePanel parameters={…} onLoad={…} locked={…} />`); state, bileşenin kendi hatırladığı ve değişince
yeniden çizime yol açan değerdir. Örnek: `FilePanel` dosyanın sonucunu `useState` ile tutar, `App.tsx` ayarları tutar ve
panele props ile verir.

**useState, useEffect, useRef?**
`useState` değişince ekranı yeniler (`App.tsx`'te `parameters`). `useEffect` çizimden sonra yan etki çalıştırır ve
temizleme fonksiyonu döndürür: hub bağlantısı orada kurulur, bileşen kalkınca kapanır (`useSimulationConnection.ts`).
`useRef` değişince çizim **yaptırmayan** kutudur: kare tamponu oradadır, çünkü saniyede 100 kare state'e yazılsaydı sayfa
saniyede 100 kez yeniden çizilirdi (`useFrameBuffer.ts`).

**Tailwind?**
Stili CSS dosyası yazmadan, sınıf adlarıyla veren CSS çatısıdır: `rounded-lg border px-3 text-xs` gibi. Vite eklentisiyle
derlenir (`vite.config.ts`, `src/index.css`'te `@import "tailwindcss"`); koyu tema ve bütün düğmeler böyle yazıldı.

**Plotly?**
Grafik kütüphanesidir (`react-plotly.js`); dört canlı grafik onunla çizilir (`components/charts/Scope.tsx`). Grafikler her
pakette değil en çok 100 ms'de bir yeniden çizilir (`REDRAW_MS`), bir izde en çok 1200 nokta vardır; her grafiğin "PNG
indir" düğmesi 1600×900 beyaz zeminli dosya üretir (`exportPng.ts`). İzler WebGL değil SVG'dir: GPU'suz tarayıcıda daha
hızlı çıktı (ölçüm `web_olcumler.md`'de).

**SVG?**
Tarayıcının vektör çizim dilidir: çizgi, çokgen, metin, HTML gibi öğelerdir. Kolun 2B görünüşleri (`ArmView.tsx`) ve 3B
görünümü (`ArmView3D.tsx`) SVG'dir; 3B'de sayfa yalnız sunucunun gönderdiği uzuv çerçevelerine parçaları yerleştirip
kamerayla ekrana izdüşürür, kinematik hesaplamaz. Yeni bir 3B kütüphanesi eklenmedi (WEB.S.4).

**Tarayıcı geliştirici araçları?**
F12 ile açılır. Console hataları ve `console.log`'u, Network sekmesi her HTTP isteğini durum koduyla (ör. `validate` →
400 ve gövdesi) ve WebSocket mesajlarını gösterir; Performance ve Memory sekmeleriyle 10 dakikalık koşuda belleğin
büyümediği ölçüldü (`web_olcumler.md`, "10 dakikalık koşuda bellek").

---

## c) Gerçek zamanlı yürütme

**n. karenin zamanı nasıl belirlenir?**
n. kare, koşunun başından *n · kare aralığı* (10 ms) sonra gönderilir: vade her seferinde başlangıçtan hesaplanır
(`Hubs/Pace.cs`, `DueMs`). Döngü bir `Stopwatch` ile geçen etkin süreyi ölçer, vadeye kalan kadar bekler
(`RunSession.WaitUntilDueAsync`). Geç biten bir bekleme sonrakinde kendiliğinden telafi edilir; hata birikmez. Ölçüm: 30 s'lik
koşu 30,003 s (4 Aralık) ve 30,020 s (6 Aralık) sürdü, sınır ±0,1 s.

**Paketleme neden ve nasıl?**
Saniyede 100 kare tek tek gönderilseydi saniyede 100 mesaj olurdu; bunun yerine 66 ms'lik dilimlerde kareler bir pakette
gider: 10 ms'lik karelerle `max(1, yuvarla(66/10)) = 7` kare (`Pace.BatchSize`). Saniyede ~15 paket hem göze akıcı hem
ucuzdur; ölçülen 14,3 paket/s. Paket, son karesinin vadesi gelince hesaplanır ve gönderilir: sayfa hiçbir kareyi
zamanından önce görmez.

**Duraklatma nasıl çalışır?**
`PauseSimulation` saati (`_active` Stopwatch) durdurur ve yoldaki paketin bitmesini bekler; döndükten sonra paket gelmez.
Döngü motordan yeni kare istemediği için motorda duraklatma kodu yoktur. Sürdürünce saat devam eder; duraklama süresi
vadeye sayılmadığı için bitiş tam duraklama kadar kayar. Ölçüm: 2 s duraklama bitişi 2,002 s ve 2,020 s kaydırdı,
duraklarken 0 paket geldi.

**NaN neden JSON'a yazılamaz?**
JSON standardında NaN ve ±∞ yoktur; .NET'in JSON yazıcısı onlarda istisna atar ve SignalR'da bu bağlantıyı koparır.
`Program.cs`'teki `AllowNamedFloatingPointLiterals` bir emniyet ağıdır: NaN `"NaN"` metni olarak yazılır, bağlantı kopmaz;
`Hubs/FrameChecks.cs` sunucu günlüğüne uyarı yazar. Sayfada durum bandı karede sayı olmayan değeri görünce alan adıyla
uyarır (`components/status/StatusBand.tsx`); `HubTests` NaN'lı karenin bağlantıyı düşürmediğini sınar.

---

## d) Simülasyon

**Model nedir? (Euler–Lagrange)**
Kolun hareket denklemi Euler–Lagrange yöntemiyle kinetik ve potansiyel enerjiden çıkarıldı:
M(q) q̈ + c(q, q̇) + g(q) = τ − τf(q̇). M kütle matrisi, c Coriolis ve merkezkaç torkları (Christoffel sembolleriyle), g
yerçekimi torku, τf sürtünme (viskoz + tanh ile yumuşatılmış Coulomb). Kod: `src/RobotArm.Simulation/Dynamics/ArmDynamics.cs`,
`MassMatrixFormulas.cs`; ileri dinamik q̈ = M⁻¹(τ − c − g − τf), M'nin tersi alınmadan Cholesky ile çözülür.

**Çözücüler: Euler, Heun, RK4, Dormand–Prince?**
Hepsi durumu x = [q; q̇] bir adım ilerletir (`Solvers/IOdeSolver.cs`). Euler eğimi adımın başında ölçer (1. mertebe, hata
∝ h); Heun başı ve Euler tahminiyle sonu ortalar (2. mertebe, ∝ h²); RK4 dört eğimin 1-2-2-1 ağırlıklı ortalamasını alır
(4. mertebe, ∝ h⁴) ve varsayılandır; Dormand–Prince 5. ve 4. mertebe çözümün farkından hatayı tahmin edip adımı kendisi
seçer (MATLAB'ın ode45'i). Kod: `Solvers/EulerSolver.cs`, `HeunSolver.cs`, `Rk4Solver.cs`, `DormandPrinceSolver.cs`.

**Adım h ve örnekleme Ts farkı?**
h çözücünün adımıdır (varsayılan 0,5 ms): fiziği ne kadar ince ilerlettiğimiz. Ts kontrolcünün örnekleme süresidir
(varsayılan 2 ms): kontrolcü 2 ms'de bir ölçer ve tork hesaplar, arada çözücü 4 adım atar. Ts'nin h'nin tam katı olması
kuralı sunucuda denetlenir (`RobotArmParameters.Problems()`: "sampleTimeS: stepS değerinin tam katı olmalıdır"). DC motor
eyleyicisinde sistem çok sertleştiği için h ≤ 0,2 ms istenir (RK4'ün kararlılık sınırı).

**Sıfırıncı derece tutucu (ZOH)?**
Gerçek bir dijital kontrolcü gibi, kontrolcünün hesapladığı tork bir sonraki örneğe kadar (Ts boyunca) sabit tutulur. Kodda
tesisin her eklem girişi "sabit" bir sinyaldir ve kontrolcü her örnekte yalnız bu sabitin değerini değiştirir
(`Simulation/ClosedLoopSimulator.cs`). Bir `Step()`: (1) algılayıcı ölçer, (2) görev referansı verir, (3) kontrolcü torku
hesaplar ve ±4,1 N·m'de kırpar, (4) tesis Ts boyunca h adımlarıyla ilerler.

---

## e) Kontrolcüler

Hepsi `src/RobotArm.Simulation/Controllers/` altında; hata e = q_ref − q. Sonuçlar
[karsilastirma_genis.md](../legacy/updated-interface/docs/karsilastirma_genis.md) (42 senaryo, 349 koşu) ve
[ps_stsmc_sonuclari.md](../legacy/updated-interface/docs/ps_stsmc_sonuclari.md)'den.

| Kontrolcü | Fikir (tek cümle) | Güçlü yanı | Zayıf yanı | Bizim karşılaştırmada |
|---|---|---|---|---|
| **PID** (`PidController.cs`) | Her eklemde bağımsız Kp·e + Ki·∫e + Kd·ė; yerçekimini integral karşılar. | Modele ihtiyaç yok, basit; sınırlı torkla hiç durmadı. | Hatası büyük, eklemler arası etkileşimi bilmez. | 0,1 kg A→B'de görev ölçütü 6,4 mm; basketi kaçırıyor. |
| **PD+G** (`PdGravityController.cs`) | PD + modelden yerçekimi ileri beslemesi ĝ(q). | Duruşta yerçekimini doğrudan telafi eder, titreşimi çok az. | Taşınan kütleyi bilmez; kavrayınca en çok o çöker. | 0,1 kg blokta bloğu masaya 5 kez bastırdı; 0,5 kg'da 3,21 s'de masaya çarpıp durdu. |
| **CT** (`ComputedTorqueController.cs`) | Modeli tersine çevirir: τ = M̂(q̈_ref + Kd·ė + Kp·e) + ĉ + ĝ + f̂. | Model doğruysa hata neredeyse sıfır (< 0,0001 mm). | Model hatasına duyarlı; yük fazla bildirilince kararsız. | Kol 0,3 / model 0'da 31,2 mm; yük fazla sanılınca 0,28–0,53 s'de duruyor; 0,1 kg A→B'de 2,75 mm. |
| **STSMC** (`SuperTwistingController.cs`) | CT'nin üstüne kayma yüzeyi s = ė + Λe ve süper-büküm terimi u = k1·\|s\|^½·sign(s) + ∫k2·sign(s). | Belirsizliğe dayanıklı, sürekli kayan kip (klasik SMC'den az titreşim). | Kazanç sabit; büyük yük eksikliğini taşıyamaz. | Yük eksik bildirilince duruyor (kol 0,3 / model 0: 1,44 s); 0,3 kg blokta görevler duruyor. |
| **FF-STSMC** (`FeedForwardStsmcController.cs`) | STSMC, ama model terimi ölçülen değil **istenen** yörüngede (Saied vd., IEEE T-RO 2023). | Gürültüye daha az duyarlı model terimi; 0,1 kg A→B'de en iyi. | STSMC'nin yük sınırı aynen geçerli. | 0,1 kg A→B'de 2,40 mm (en küçük); yük eksikken ve 0,3 kg blokta duruyor. |
| **PS-STSMC** (`PayloadSignatureController.cs`, ekibin yeniliği) | STSMC + yük imzası Y = ID₁ − ID₀ ile koşu sırasında yük kestirimi m̂; tork m̂'li ters dinamikten. | Bilinmeyen yükü kendisi öğrenir: yük belirsizliği koşularında 40'ta 0 durma; yükü ≈ 0,3 s'de %5 içinde buluyor. | Kavramadan sonra öğrenmesi 0,4–0,6 s sürüyor, kol bu arada sarkıyor. | 0,1 kg al-bırakta 5,4 mm (CT 2,75 mm); sürtünme modelde 2 kat iken bilek sınırını aşıyor; 3 mrad gürültüde üstünlüğü kayboluyor. |
| **Bulanık kazanç denetleyicisi** (`FuzzyGainSupervisor.cs`) | PS-STSMC'nin k1, k2 kazançlarını γ ∈ [0,4; 1] ile ölçekler: kayma küçük ve kestirim sabitse γ = 0,4, kayma büyük ya da kestirim değişiyorsa γ = 1. | Oturunca titreşimi azaltır, değişimde sertleşir. | Gürültüde etkisiz (γ 1'de kalıyor); bir kural tabanı daha ayarlanmalı. | Yüksüz görevlerde en küçük titreşim (ort. \|Δτ\| 0,0009–0,0012 N·m); model doğruyken son hata 0,0003 mm. |

**Kısa özet (sunumda söylenebilecek).** Model doğruysa en iyisi CT, ama yük fazla bildirilince kararsız. STSMC ve
FF-STSMC belirsizliğe dayanıklı, ama yükü fazla eksik bilinince duruyorlar. PS-STSMC yükü kendisi kestirdiği için yük
belirsizliğinde hiç durmadı. Bedeli, kavramadan hemen sonraki kısa sarkma: 0,1 kg'da milimetre düzeyinde.

---

## f) Kılavuzun Bölüm 9.5 soruları

**1. Sayfa neden hiçbir şey hesaplamaz, bir formülün ilk kopyası nerede ayrışırdı?**
Sayfada bir formülün ikinci kopyası olsaydı, çekirdekte bir sayı (ör. uzuv boyu ya da tutucunun ölçüsü) değişince C# ve
TypeScript farklı sonuç verirdi; ilk ayrışma kolun çiziminde (ileri kinematik) ve takip hatası grafiğinde olurdu. Bu
yüzden eklem konumları (`jointPosM`), uzuv çerçeveleri (`linkFrames`), hata (`errorRad`), plan süresi (`POST plan`) ve
varsayılanlar sunucudan gelir; sayfa yalnız rad → ° çevirir ve çizer (`components/animation/ArmView3D.tsx`,
`lib/units.ts`).

**2. `Run`'daki `yield return` ne yapar, duraklatma neden motorda kod gerektirmez?**
`RobotArmEngine.Run()` bir yineleyicidir (`src/RobotArm.Simulation/RobotArmEngine.cs`): her `yield return` bir kare
verir ve kod, döngü bir sonraki kareyi isteyene (`MoveNext`) kadar orada bekler. Kareyi ne zaman isteyeceğine koşu döngüsü
karar verir (`RunSession`). Duraklarken döngü kare istemez, motor da ilerlemez; bu yüzden motorda duraklatma kodu yoktur.

**3. Canlı girişler neden geldikleri yerde uygulanmaz da kuyruğa alınır?**
Hub metodu (`SetPayload`, `SetReference`, `PressBell`) koşu döngüsünden başka bir iş parçacığında çalışır; doğrudan
uygulansa bir çözücü adımının ortasında durumu değiştirebilirdi (yarış). Motor girişleri `ConcurrentQueue<Action>`'a koyar ve
her kareden önce kuyruğu boşaltır (`RobotArmEngine.cs`, `_commands`): giriş hep "sonraki kareden önce", belirli bir anda
uygulanır. Ölçüm: canlı giriş gönderildikten sonraki ilk pakette görünüyor (`Step4Tests`).

**4. Koşu neden hub'ın bir alanında tutulamaz?**
ASP.NET Core her hub çağrısı için yeni bir `SimulationHub` nesnesi kurar ve metot dönünce atar; alandaki koşu bir sonraki
çağrıda (Pause, Stop) kaybolurdu. Koşular bu yüzden sunucu boyunca yaşayan tekil `RunRegistry`'de, bağlantı kimliğine göre
tutulur (`Hubs/RunRegistry.cs`); hub her çağrıda koşuyu oradan bulur.

**5. Koşu döngüsü ne kadar bekleyeceğine nasıl karar verir, bir bekleme geç biterse ne olur?**
Paketin son karesinin vadesi *n · 10 ms*'dir ve başlangıçtan hesaplanır; döngü vade ile `Stopwatch`'un gösterdiği etkin
süre arasındaki farkı bekler (`Pace.DueMs`, `RunSession.WaitUntilDueAsync`). Windows'ta bir bekleme saatin bir sonraki
tıkında (~15,6 ms) bitebilir; geç biten beklemeden sonra bir sonraki vade daha yakın olduğu için daha kısa beklenir, hata
birikmez. Ölçüm: tempo (duvar − son karenin zamanı) en çok 0,030–0,052 s, 30 s'lik koşu 30,003–30,020 s.

**6. Bir mesaj kaç kare taşır, neden o kadar?**
10 ms'lik karelerle 7 kare (70 ms): paketin duvar saatindeki hedefi 66 ms, `max(1, yuvarla(66 / 10)) = 7` (`Pace.BatchSize`).
Böylece saniyede ~15 mesaj gider (ölçülen 14,3/s): göz için yeterince akıcı, ağ ve tarayıcı için saniyede 100 mesajdan çok
daha ucuz. Kare aralığı değişirse paket boyu kendiliğinden değişir.

**7. Kullanıcı koşunun ortasında sekmeyi kapatırsa sunucuda ne olur?**
WebSocket kapanır, SignalR `OnDisconnectedAsync`'i çağırır; hub o bağlantının koşusunu `RunRegistry`'den çıkarıp durdurur
(`StopAsync`: iptal belirteci tetiklenir, döngünün bitmesi beklenir). Koşunun iptal belirteci bağlantının
`ConnectionAborted`'ına da bağlıdır. Ölçüm (`tests/RobotArm.Api.Tests/Timing/`): bağlantı kapandıktan 3 ms sonra koşu bitti,
motor yeni kare hesaplamadı, sunucudaki koşu sayısı 1 → 0.

**8. Parametreler nerede denetlenir, neden yalnız sayfada değil?**
Sunucuda, tek yerde: `RobotArmParameters.Problems()`; `validate`, `run`, `plan`, `StartSimulation` ve canlı girişler
(`PayloadProblems`, `ReferenceSettings.Problems`) hep onu çağırır (WEB.S.8). Sunucuya sayfadan başka şeyler de istek
gönderebilir (test istemcisi, curl, elle düzenlenmiş bir parametre dosyası); sayfanın denetimine güvenilseydi bunlar
denetimsiz geçerdi. Örnek: kaydedilen dosyada yük elle 3 kg yapılıp yüklenince sayfa dosyaya bakmadan içeriği
`validate`'e gönderir, sunucu "payloadKg: 0 ile 0.5 arasında olmalıdır" diye reddeder ve panel değişmez
(`components/files/FilePanel.tsx`, `ParameterFileTests`).

**9. Kareler neden React state'inde değil, sayfa ne sıklıkla yeniden çizilir?**
Saniyede 100 kare gelir; her paket state'e yazılsaydı bütün sayfa saniyede 15 kez yeniden çizilir, dizi her seferinde
kopyalanırsa uzun koşuda sayfa yavaşlardı. Kareler `useRef`'teki tavanlı (60 s, 6001 kare) tampondadır
(`hooks/useFrameBuffer.ts`); her animasyon karesinde (`requestAnimationFrame`) en çok bir kez yalnız son kare ve sayaçlar
state'e yazılır. Grafikler en çok saniyede 10, 3B görünüm en çok 30 kez çizilir; 10 dakikalık koşuda bellek büyümedi
(73–80 MB).

**10. Web sürümünün WinForms sürümüyle aynı hesapladığını nasıl gösterdiniz?**
Aynı ayarlarla iki yolu koşturduk: WinForms yolu eski `LabSession` (formun zamanlayıcısı gibi 20–50 ms'lik değişen
dilimlerle), web yolu `RobotArmEngine.Run()` (10 ms'lik kareler). Her karede t, q, q̇ (ve τ) toleranssız, bit bit
karşılaştırıldı: 22 ayar setinde, 12 görevin hepsinde fark 0 (`tests/RobotArm.Simulation.Tests/EqualityTests.cs`,
`TaskEqualityTests.cs`, `Web/WebEqualityTests.cs`; tablolar `web_olcumler.md`, Adım 2). Çekirdek dosyaları yalnız ad alanı
satırı değiştirilerek taşındığı için bu beklenen sonuçtur; fark çıksaydı taşımada bir hata olurdu.
