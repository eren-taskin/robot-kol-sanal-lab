# Güncellenmiş arayüz (updated-interface)

`lab/` klasöründeki laboratuvarın, hocanın geri bildirimi ("Arayüzünüz çok sade") ve referans sayfası
(`docs/reference/kon445e-project-systems.html`, "4-Joint Robotic Arm") doğrultusunda geliştirilmiş kopyası.
`lab/` olduğu gibi duruyor; bu klasör kendi başına derlenir ve çalışır.

Açmak için: Visual Studio → `updated-interface\RobotArmLab.sln`. Komut satırından:

```
dotnet build updated-interface/RobotArmLab.sln
dotnet test updated-interface/RobotArmLab.sln
dotnet run --project updated-interface/RobotArmLab.Forms
```

## Neler eklendi

| Özellik | Core (hesap, testli) | Forms (çizim) |
|---|---|---|
| Gerçekçi 3B kol (ROBOTIS STL parçaları; yoksa kutu-silindir gövde) | `Kinematics/LinkFrames.cs` | `ArmModel3D.cs`, `ArmView3D.cs`, `Assets/OpenManipulatorX/` |
| Masa, A/B alanları, blok, kâğıt, uç izi, mürekkep | `Session/ToolTrail.cs`, `Session/TaskGeometry.cs` | `ArmScene3D.cs` |
| A→B taşıma görevi (uzanıyor, kavrıyor, taşıyor …) | `Tasks/SegmentPlan*.cs`, `Tasks/PickPlacePlan.cs` | `ScenarioPanel.cs` |
| Şekil ve yazı çizme (kare, üçgen, yıldız, yazı) | `Tasks/DrawingPlan.cs`, `Tasks/StrokeFont.cs` | `ScenarioPanel.cs` |
| PD + yerçekimi kontrolcüsü, koşu sırasında açılıp kapanan ileri besleme | `Controllers/PdGravity*.cs`, `Session/LabSession.Live.cs` | araç çubuğundaki onay kutusu |
| Durum etiketi ve canlı okumalar | `Session/LiveReadout.cs` | `StatusChip.cs`, `ReadoutPanel.cs` |
| Sekmesiz üç grafik, fareyle değer okuma | — | `ScopePanel.cs`, `PlotData.cs`, `PlotStyle.cs` |
| Sistem hakkında | — | `AboutPanel.cs` |
| Basket atışı: kafa üstünden atış, top fiziği (masa, pano, çember), sayı | `Tasks/BasketballTask.cs`, `Simulation/BasketBall.cs` | `TaskProps3D.cs` |
| Kolun tutucusunda kalem | `Session/LiveReadout.cs` (PenTip/PenTail) | `TaskProps3D.cs` |
| Hızlı görev çubuğu: Kalemle yaz, dört kategori menüsü (Temel, Yol ve çizim, Taşıma, Uygulama), Kola dürt, Zile bas | `ClosedLoopBuilder.PlanDurationS` | `MainForm.Quick.cs`, `MainForm.TaskMenus.cs`, `TaskMenuStyle.cs` |
| Kategorili görev seçimi: Görev sekmesinde dört kategori hapı ve görev kartları (kısa ad, bir satırlık açıklama, seçili kart vurgulu); hızlı çubuktaki menüler aynı kategorileri kullanır. `TaskKind` sırası değişmedi | — | `TaskCategories.cs`, `TaskPicker.cs`, `TaskCard.cs`, `ScenarioTexts.Cards.cs`, `LangText.Tasks.cs` |
| Yüksekteki kutuya bırakma (tutucu 45° eğilir, blok fizikle düşer) | `Tasks/BoxDropPlan.cs`, `Simulation/DroppedBlock.cs`, `Tasks/SegmentPlan.cs` (parça başına eğim) | `TaskProps3D.cs` (cam kutu, kaide) |
| Uygulama logosu (pencere ve exe simgesi) | — | `Assets/Logo/`, `GradientHeader.cs` |
| Açık / koyu tema, tercihlerin saklanması | — | `Theme.cs`, `Theme.Palettes.cs`, `UiSettings.cs`, `Program.cs`, `MainForm.Prefs.cs` |
| Türkçe / İngilizce dil | — | `Lang.cs`, `LangText.cs`, `LangText.Notes.cs`, `AboutPanel.English.cs` |
| Koyu, renk geçişli tasarım | — | `Theme.cs`, `DarkStyle.cs`, `GradientHeader.cs`, `PillButton.cs`, `ToggleSwitch.cs`, `Card.cs`, `PageSwitcher.cs`, `StatTile.cs`, `ComboBoxPainter.cs` |
| Kola dürtme: uca 0,1 s'lik itme (τ = Jᵀ F), elle ya da otomatik | `Simulation/Disturbance.cs`, `Simulation/ClosedLoopSimulator.cs` (PushTimeS) | `MainForm.Quick.cs` (Kola dürt), `EnvironmentPanel.cs`, `Markers3D.cs` (ok) |
| Çarpışma denetimi: kol bağları kapsül, engel kutu | `Simulation/ArmCollision.cs`, `Session/LabSession.Collision.cs` | `Markers3D.cs` (çarpışma noktası), durum etiketi |
| Engelden kaçınma görevi (tutucu 45° eğilip engelin üstünden aşırır) | `Tasks/ObstaclePlan.cs` | `ScenarioPanel.cs`, `Markers3D.cs` |
| Kule: üç bloğu üst üste dizme, kayarsa devrilme | `Tasks/StackPlan.cs`, `Session/StackState.cs` | `Markers3D.cs` (bloklar) |
| Fareyle serbest çizim, kola çizdirme | `Tasks/FreehandSketch.cs`, `Tasks/DrawingPlan.cs` (Freehand) | `SketchPad.cs`, `SketchDialog.cs` |
| Deney dosyası kaydet / aç (JSON) | `Session/ScenarioFile.cs` | `MainForm.Files.cs` |
| Gerçekçi basket: esnek baklava file, top–kol ve top–direk çarpışması, hava direnci | `Simulation/HoopNet.cs`, `Simulation/BasketBall*.cs`, `Simulation/Hoop.cs` | `TaskProps3D.cs` |
| Bloğun yeri ayarlanabilir; yapılamayan görevlerde sayılı neden | `Session/TaskFeasibility*.cs`, `Kinematics/Reach.cs` | `ProblemBanner.cs`, `MainForm.Problems.cs`, `Markers3D.cs` (erişim halkası) |
| Reçel paketleme: banttan 4 kavanoz, kapağından tutup 2×2 koliye dizme (tek bloklu bant görevinin yerini aldı) | `Tasks/JamPackingTask.cs`, `Session/JamLine.cs`, `Tasks/ConveyorTask*.cs` | `Jam3D.cs` |
| Çarpışma modeli: kol STL parçalarını saran 17 kutu, sahnenin bütün katıları (masa, bant, koli, kavanozlar, bloklar, kutu, engel, pota, kapı, müşteriler) ve taşınan nesne; GJK uzaklığı. Görev yolları güvenli yükseklikleri sahneden hesaplar. "Görevden yük bilgisi (yalnız test)" ayarı. Denetim ve sonuçlar: [docs/carpisma_denetimi.md](docs/carpisma_denetimi.md) | `Collision/*.cs`, `Tasks/SafeHeight.cs`, `Session/LabSession.Collision.cs`, `Controllers/IModelPayload.cs` | `Belt3D.cs`, `Jam3D.cs` (Core ölçüleriyle) |
| Sunum modu: hazır 10 adımlık gösteri, zamanlı olaylar | `Session/PresentationStep.cs`, `Session/PresentationScript.cs` | `PresentationBanner.cs`, `MainForm.Presentation.cs`, `LangText.Presentation.cs` |
| Restoran kapısı (Ata'nın kapi_gorevi paketi): zil, kapıyı açma, müşteriler geçene dek tutma, kapama. Kapı gerçek cisim: kapatıcı yay, menteşe sürtünmesi, kavrama yayı; kola tepki torku τ = Jᵀ F. Kapı yerleşimi kolun gerçek parça modelleriyle seçildi: kol kapıya ve duvara en az 9 mm uzak kalır. Gerçekçi müşteriler yürür, içeri girince masadaki sandalyelerine oturur; cam cepheli, tabelalı, tenteli restoran | `Tasks/DoorTask*.cs`, `Tasks/DoorPlan.cs`, `Simulation/SwingDoor.cs`, `Simulation/CustomerGroup.cs`, `Simulation/RestaurantLayout.cs`, `Simulation/DoorCoupling.cs`, `Kinematics/ToolJacobian.cs`, `Kinematics/GripperGeometry.cs` | `DoorProps3D*.cs`, `Human3D*.cs`, `Restaurant3D*.cs`, `MainForm.Door.cs`, `ScenarioPanel.Door.cs`, `LangText.Door.cs` |
| PS-STSMC (yük imzalı süper-büküm, RAL-NMP 2.–3. bölüm) ve bulanık kazanç denetleyicisi: kontrolcü yükü koşu sırasında öğrenir (m̂), kayma küçük ve kestirim dururken k1, k2'yi γ ile düşürür. m̂ / gerçek yük ve γ canlı okumada, Ayrıntılar → **Yük kestirimi** grafiğinde. Sonuçlar: [docs/ps_stsmc_sonuclari.md](docs/ps_stsmc_sonuclari.md) | `Controllers/PayloadSignatureController.cs`, `Controllers/PayloadSignatureGains.cs`, `Controllers/FuzzyGainSupervisor.cs`, `Controllers/IPayloadEstimator.cs`, `Session/LabSession.Estimate.cs` | `ReadoutPanel.cs`, `DetailPlots.cs`, `PlotData.cs`, `ControlPanel.cs`, `LangText.Estimate.cs` |

## Elle denetim listesi

### Eski listenin (docs/WINDOWS_KURULUM.md) yeni arayüzdeki karşılığı

Eski 16 maddenin bütün sayısal sonuçları aynıdır: aynı testler (`LabScenarioTests`, `ClosedLoopScenarioTests`)
bu klasörde de geçer. Yalnız yerleşim değiştiği için şu yerler farklıdır:

- **Madde 1:** Üstte renk geçişli başlık (Başlat, Duraklat, Sıfırla, Hız, yerçekimi anahtarı, CSV kaydet, zaman,
  dil, tema) ve hızlı görev çubuğu (Sunum modu, Kalemle yaz, Temel ▾, Yol ve çizim ▾, Taşıma ▾,
  Uygulama ▾, Kola dürt, Zile bas). Solda "Deney ayarları" kartında altı sayfa (Kol, Ortam ve yük, Çözücü, Giriş, Kontrol,
  Görev), altında Deneyi kaydet ve Deney aç. Ortada "3B sahne" kartı (durum etiketi, sahne, beş okuma kutusu), sağda "Canlı grafikler" (Eklem açıları,
  Takip hatası, Uç konumu). Altta "Ayrıntılar": Sistem hakkında, Yan görünüm (2B), Hızlar q̇, Torklar τ, Enerji,
  Karşılaştır. "Kol parametreleri" sekmesi artık "Kol" sayfasıdır.
- **Madde 3:** "2B görünümde" → alttaki **Yan görünüm (2B)** sekmesinde.
- **Madde 11:** "Açılar ve Hata sekmeleri" → üstteki **Eklem açıları** ve **Takip hatası** grafikleri.
- **Madde 11–16:** Karşılaştır tablosunda beşinci satır (PD + yerçekimi) da vardır; diğer satırların sayıları değişmez.

### Yeni özellikler

Her maddeye program yeni açılmış gibi başlayın. Ortak adım: **Kontrol → Kapalı çevrim**.

| # | Ne yapılır | Beklenen sonuç |
|---|---|---|
| Y1 | Görev → **Taşıma** → **A→B taşıma**. Çözücü → Süre **20** s. Başlat. | Durum etiketi yeşil: "CT · uzanıyor", "kavrıyor", "kaldırıyor", "taşıyor" … Turuncu blok A'dan kalkar, tutucunun parmakları arasında B'ye gider ve bırakılır (t ≈ 7,5 s), sonra A'ya geri gelir. Okuma şeridinde Blok: "masada, A alanında" → "tutucuda" → "masada, B alanında". Görev sekmesinde "Görevin süresi ≈ 16,8 s". |
| Y2 | Y1'deki gibi, ama Kontrol → **PD + yerçekimi (PD+G)**. Başlat; birkaç saniye sonra araç çubuğunda **Yerçekimi ileri beslemesi** kutusunun işaretini kaldırın; sonra yeniden işaretleyin. | Kutu kalkınca durum etiketi turuncu olur ("… ileri besleme kapalı …"), Omuz hatası birkaç dereceye çıkar (t ≈ 8,7 s'de ≈ −4,6°), Takip hatası grafiğinde e2 kayar. İşaretleyince hata sıfıra döner. Sıfırla gerekmez. |
| Y3 | Görev → **Yol ve çizim** → **Şekil ve yazı çizimi**, Şekil **Yıldız** (Görev sekmesi ≈ 13,4 s yazar). Süre **15** s. Başlat. Sonra Şekil **Yazı**, yazı **KON445E**, Süre **30** s, Hız **4×**. | Kâğıtta beş köşeli yıldız ve ardından "KON445E" mavi mürekkeple çizilir; soluk gri çizgiler kılavuzdur. Aşama: "kalemi indiriyor", "çiziyor", "kalemi kaldırıyor", "sonraki çizgiye gidiyor", sonunda kol kâğıdın yanına çekilir ("kalemi kenara çekiyor") ve "bitti". Kâğıtta yalnız mürekkep görünür, kolun havadaki yolu çizilmez. Yazı kutusuna **Q** yazılırsa Görev sekmesinde "Yazı geçersiz" ve Sıfırla'da Türkçe hata çıkar. |
| Y4 | Herhangi bir koşudan sonra fareyi üç grafikten birinin üstünde gezdirin. | Üç grafikte aynı anda dikey bir imleç çizilir; başlık şeritleri o andaki değerleri yazar ("imleç · t = …"). Fare çıkınca son değerler görünür. |
| Y5 | Y1'in ayarlarıyla Karşılaştır sekmesi → **Karşılaştır**. | Beş kontrolcü satırı; eğriler aynı renk düzeninde çizilir. |
| Y6 | Alttaki **Sistem hakkında** sekmesi. | Nedir, Durum, Giriş, Ölçüm, Kontrol hedefi, Zorluklar, Yazılım, Önerilen deney başlıkları. |
| Y8 | Hızlı görev çubuğunda kutuya **İTÜ** yazıp **Yaz**'a (veya Enter'a) basın. | Kapalı çevrim, "Şekil / yazı çizme" ve koşu süresi kendiliğinden kurulur, koşu başlar. Kolun tutucusunda mor bir kalem vardır; kalem kâğıda inip "ITU" yazar (Türkçe harfler noktasız). Kutuya **Q** yazılırsa koşu başlamaz, çubukta nedeni yazar. |
| Y9 | Hızlı çubukta **Uygulama ▾ → Basket atışı** (kontrolcü CT). | Kol topla kafasının arkasına kurulur ("nişan alıyor"), öne savrulur ve topu bırakır (t ≈ 2,7 s). Top çemberden geçer: durum etiketi "CT · Basket! …". Kontrol → **PID** veya **PD+G** seçip tekrar basın: top yavaş çıkar ve kaçar ("Kaçtı"). Görev sekmesinde pota uzaklığı 700 mm yapılırsa "erişilemiyor" (eklem hızı sınırı 4,8 rad/s). |
| Y10 | Hızlı çubukta **Taşıma ▾ → A→B taşıma** ve **Yol ve çizim ▾ → Yıldız çiz**. | İlgili görev kurulur ve başlar (Y1 ve Y3 ile aynı sonuçlar). |
| Y11 | Hızlı çubukta **Taşıma ▾ → Kutuya bırakma**. | Kol bloğu A'dan alır, dikey kaldırır, A'nın üstünde tutucuyu 45° eğip yükselir ("yükseliyor"), o yükseklikte bloğu B'deki 6 cm'lik kaidenin üstündeki cam kutunun tam üstüne getirir ("kutuya taşıyor"), dikey iner ("kutuya iniyor") ve bloğun altı ağzın 1 cm üstündeyken bırakır. Blok kutunun dibine düşer: durum etiketi ve Nesne kutusu "kutuda!". Görev sekmesinde kaide yüksekliği 115 mm'ye kadar çalışır; 120 mm'de kırmızı "Kutu çok yüksek … en çok 115 mm" yazar ve görev başlamaz. |
| Y12 | Başlıktaki **☀ Açık** / **☾ Koyu** düğmesi. | Pencere bir an kapanıp seçilen temayla yeniden açılır; ayarlar, grafikler ve uç izi korunur (koşu duraklatılır, Başlat ile sürer). Seçim bir sonraki açılışta da geçerlidir. |
| Y13 | Başlıktaki **🌐 EN** / **🌐 TR** düğmesi. | Bütün arayüz İngilizceye (veya Türkçeye) geçer: başlık, düğmeler, sayfalar, görev listesi, görev aşamaları, durum etiketi, okumalar, grafik açıklamaları, Sistem hakkında. İngilizcede ondalık ayırıcı noktadır. Kol parametreleri tablosu (Kol sayfası) ve ayar denetimi iletileri Türkçe kalır. |
| Y14 | Pencerenin sol üst köşesi, görev çubuğu ve exe dosyası. | Renk geçişli zeminde beyaz robot kol logosu. |
| Y7 | 3B sahnede sol tuşla sürükleyin, sağ tuşla kaydırın, tekerlekle yakınlaştırın. | Sahne döner, kayar, yakınlaşır. Kol ROBOTIS parça modelleriyle çizilir; `bin\…\Assets` klasörü silinirse kutu-silindir gövde ve araç çubuğunda bir not görünür. |
| Y15 | Kontrol → **CT**, Görev → **Temel** → **Beşinci derece yörünge**, Süre **7** s. Ortam ve yük → **Otomatik dürtme** işaretli, Dürtme anı **3** s. Başlat. Koşu sürerken hızlı çubukta **💥 Kola dürt**'e de basın. | t = 3 s'de uçta bir ok 0,1 s görünür ve durum etiketine "kola dürtüldü" eklenir. Takip hatasında e4 (bilek) ≈ 5,7°'ye sıçrar, t ≈ 3,9 s'de sıfıra döner. Kontrol **PID** ile sıçrama küçüktür (≈ 2,6–2,9°) ama dönüş daha yavaştır (t ≈ 4,1 s). Düğme her basışta aynı itmeyi o anda uygular. |
| Y16 | Hızlı çubukta **Taşıma ▾ → Engelden kaçınma** (CT). Sonra Görev sekmesinde **Engelden kaçın** işaretini kaldırıp yeniden **Taşıma ▾ → Engelden kaçınma**. | Kaçınma açık: tutucu 45° eğilir, blok engelin üstünden aşırılır ("engelin üstüne çıkıyor", "engelin üstünden geçiyor") ve t ≈ 9,75 s'de B'ye konur; çarpışma yok. Kaçınma kapalı: t ≈ 5,27 s'de durum etiketi kırmızı "ÇARPIŞMA: tutucu ↔ engel" olur, sahnede çarpışma noktası işaretlenir. Koşu bitince de etikette "çarpıştı: tutucu ↔ engel (t = 5,27 s)" kalır. |
| Y18 | Hızlı çubukta **Taşıma ▾ → Üst üste dizme** (CT, ≈ 27 s). Sonra Kontrol → **Süper-büküm kayan kip (STSMC)**, Ortam ve yük → Otomatik dürtme, Dürtme anı **15,88** s, yeniden **Üst üste dizme**. | CT: Nesne "kulede 1/3 blok" (t ≈ 7,5 s), "2/3" (≈ 16,25 s), "3/3" (≈ 24,75 s). STSMC ve dürtme: 2. blok alttakinden kayarak bırakılır, Nesne "kule devrildi (2. blok)" olur ve blok kulenin yanına düşer. Aynı dürtme CT, PID ve PD+G'de kuleyi devirmez. |
| Y19 | Hızlı çubukta **Yol ve çizim ▾ → Serbest çizim…**. Tahtada fareyle bir şey çizin ya da **♥ Kalp**'e basın, sonra **Kola çizdir**. | Görev "Şekil ve yazı çizimi", Şekil "Serbest çizim" kurulur ve koşu başlar; kol çizimi kalemle kâğıda aynen çizer. **Temizle** tahtayı siler, **Vazgeç** hiçbir şeyi değiştirmez. Boş tahtayla Kola çizdir denirse koşu başlamaz, çubukta "Serbest çizim boş" yazar. |
| Y20 | Ayarları değiştirin (ör. Görev Kule, Kontrol PID, Hız 2×). Sol alttaki **💾 Deneyi kaydet** ile .json olarak kaydedin. Programı kapatıp açın, **📂 Deney aç** ile dosyayı seçin. | Bütün sayfaların ayarları, hız ve serbest çizim geri gelir; çubukta "Deney yüklendi: …". Bozuk bir dosya seçilirse uyarı penceresi çıkar, ayarlar değişmez. |
| Y21 | Hızlı çubuğun başındaki **🎬 Sunum modu**. | 3B sahnenin üstünde renkli bir şerit çıkar: "Sunum 1/10 · A→B taşıma" ve açıklaması. Her adım kendiliğinden kurulup başlar, bitince 3 s sonra sıradakine geçer (10 adım, toplam ≈ 2 dk 20 s; bant adımı reçel paketlemedir). 2. adımda t = 5 s'de başlıktaki yerçekimi anahtarı kendiliğinden kapanır ve omuz ≈ 5° sarkar, t = 10 s'de açılır. 3. adımda t = 4 s'de kola dürtülür. **Önceki** ve **Sonraki** adımlar arasında gezer, **Bitir** şeridi kapatır. İngilizcede şerit de İngilizcedir. |
| Y22 | Koyu temada başlıktaki **Hız** kutusu ve sayfalardaki açılır listeler. | Kenarlık ve ok düğmesi koyu renktedir; beyaz çerçeve yoktur. |
| Y23 | Hızlı çubukta **Uygulama ▾ → Basket atışı**, Hız **0,25×**. | Parmaklar topu sarar. Top çemberden geçerken file gerilir, sallanır, topu yavaşlatır ve birkaç saniyede durulur. Çemberin altından ileri giden top direkten seker; kola düşen top kolun içinden geçmez, seker ("kola çarptı"). |
| Y24 | Görev → **Taşıma** → **A→B taşıma**, Blok yeri x / y **300 / 100** mm. Hızlı çubukta **Taşıma ▾ → A→B taşıma**. | Koşu başlamaz. Sahnenin üstünde kırmızı "Kol bunu yapamaz" şeridi: "blok tabandan 316 mm uzakta, kol dik tutucuyla en çok 186 mm'ye erişir (kavrama aralığı 70–186 mm)". Görev sayfası aynı nedeni kırmızı yazar, sahnede kırmızı erişim halkası çizilir. **100 / 120** mm girilince blok oradan alınır ve görev çalışır. |
| Y25 | Blok yeri **130 / −100** mm (B'nin dibi); Kutuya at görevinde kaide **150** mm; Engel görevinde engel **250** mm. | Sırasıyla "Blok B alanına çok yakın", "Kutu çok yüksek … en çok 105 mm", "Engel çok yüksek … en çok 160 mm" yazar, görev başlamaz. |
| Y26 | Görev → **Temel** → **Kartezyen hedef**, hedef x **500** mm. Sonra z **−50** mm. | "Kartezyen hedefe uzanılamıyor: hedef tabandan 500 mm uzakta; … kol 147–376 mm arasına uzanır". Sonra "Kartezyen hedef masanın altında". |
| Y27 | Hızlı çubukta **Uygulama ▾ → Reçel paketleme** (≈ 44 s; Hız 2× önerilir). | Bandın başındaki dolum makinesinden dört kavanoz sırayla çıkar. Kol her birine yetişir, birlikte iner, kavanozu kapağından kavrar ("kapağından kavrıyor"), bandın üstünde rayların üstüne kalkar ("raylardan yükseliyor") ve 124 mm'lik 2×2 kolinin bölmelerine sırayla koyar: önce banttan uzak yandaki iki bölme. Kavanoz koliye bant yanından girer ("bölmenin üstüne geçiyor"), bölmenin tam üstünde dikey iner; parmaklar bırakırken kapalı kalır, koliden çekilirken açılır. CT'de çarpışma uyarısı çıkmaz. Aşama "kavanoz 2/4 · kavanoza yetişiyor" gibi yazar; Nesne kutusu "kolide 4/4 kavanoz" ile biter. Bant hızı 200 mm/s girilirse görev başlamaz. |
| Y28 | Kontrol **CT**. Hızlı çubukta **Uygulama ▾ → Restoran kapısı** (Görev sekmesinde 2 müşteri, zil 1 s). | Kol kapının yanına geçer ("kapının yanına geçiyor"), zil lambası yanıp söner. Tutucu yatay ve az açık olarak tutamağa uzanır, kavrar ve kapıyı ≈ 89° açar; tutucu hiçbir anda kapının ya da camın içine girmez. Camın ardında kapıya dönük bekleyen müşteriler kapı ≈ 70°'yi geçince sırayla yürür (bacak ve kollar sallanır), içeri girince masadaki sandalyelerine gidip oturur (t ≈ 12,2 s). İkisi de kapı bölgesini geçince (t ≈ 9,8 s) kol kapıyı kapatır, bırakır ve bekleme yerine döner (t ≈ 14,7 s). Nesne kutusu "kapı 89° açık · müşteri 2/2 içeride", sonra "kapı kapalı · müşteri 2/2 içeride". En büyük uç hatası CT ile ≈ 2,4 mm, PID ile ≈ 5,1 mm, STSMC ile ≈ 0,02 mm: kapının kuvveti kontrolcülerin modelinde yok, kayan kip bunu bastırır. Restoran ve müşteriler diğer görevlerde görünmez. |
| Y29 | Görev sekmesinde **Zile ben basacağım** işaretli, **Uygulama ▾ → Restoran kapısı**. Sonra **◉ Zile bas**. | Koşu süresi 60 s olur. Kol bekleme yerinde "müşteri bekliyor" der, kapı kapalı kalır. Zile basınca döngü başlar; döngü sürerken ikinci basış sayılmaz, çubukta "Zil şimdi sayılmadı" yazar. Döngü bitince (basıştan ≈ 13 s sonra) yeniden basılabilir. Çözücü sekmesinde Dormand–Prince seçilirse koşu başlamaz, "Kapı görevi sabit adımlı bir çözücü ister" yazar. |
| Y30 | Ortam ve yük → **Yük kütlesi 0,3** kg. Kontrol → Kontrolcü **Yük imzalı süper-büküm (PS-STSMC)**, **Tahmini yük 0** kg. **Başlat** (varsayılan eklem hareketi, 10 s). Ayrıntılar → **Yük kestirimi**. | Koşu durmaz; durum etiketi "Süre doldu · PS-STSMC". Okuma şeridinde altıncı kutu "m̂ / gerçek yük; γ" açılır: ilk saniyede "0,300 / 0,300 kg" olur, γ sonda ≈ 0,43. Grafikte kesikli m̂ çizgisi 0'dan kalkar, bir an 0,5 kg sınırına değer ve ≈ 0,5 s içinde düz gerçek yük çizgisine (0,3) oturur. En büyük eklem hatası ≈ 0,24 rad (aynı deneyde STSMC ≈ 1,32 rad). Kontrolcü **STSMC** seçilince altıncı kutu kaybolur ve m̂ çizgisi gizlenir. Karşılaştır sayfasında altı kontrolcü listelenir. |
| Y31 | Kontrol **PS-STSMC**, Tahmini yük 0. Hızlı çubukta **Taşıma ▾ → A→B taşıma** (blok 0,1 kg, ≈ 18 s). | Blok kavranınca (t = 3,0 s ve 10,4 s) gerçek yük 0,100 kg'a çıkar; m̂ kısa bir aşımla (≈ 0,23 kg'a kadar) ≈ 0,4 s içinde 0,100'e oturur. Blok bırakılınca (7,5 s ve 14,9 s) ≈ 0,26 s içinde 0'a döner. Görev durmadan tamamlanır. Koşunun sonunda (17,8 s) blok yeniden kavrandığı için son okuma m̂ ≈ 0,16 kg, aşım sürerken kesilir. |
| Y32 | Pencereyi 1366×768 yapın. Görev sekmesini açın; dört kategori hapına (**Temel**, **Yol ve çizim**, **Taşıma**, **Uygulama**) sırayla basın, sonra **Taşıma** altında **Kutuya bırakma** kartına basın. Hızlı çubukta **Temel ▾** menüsünü açın. Dil **EN** ve tema **Açık** ile tekrarlayın. | Hapa basmak yalnız o kategorinin kartlarını gösterir (3, 2, 4, 3 kart); kartlarda kısa ad ve bir satırlık açıklama vardır, alttaki ayarlar kartların hemen altına kayar, arada boşluk kalmaz. Seçili kartta solda kategori renginde şerit, renkli kenar ve sağda ✓ görünür; başlığın sağında "Seçili: Kutuya bırakma" yazar ve başka kategoriye geçilse de kalır. Kutuya bırakma seçilince görev açıklaması ile blok kütlesi, kaide yüksekliği, blok yeri ve başlangıca yaklaşma satırları görünür; Temel → Eklem basamağı seçilince yalnız hedef açılar ve başlama anı. Görev sayfasında yatay kaydırma çubuğu çıkmaz; hızlı çubuk tek satırdır. Temel menüsünde kategori başlığı ve üç görev vardır; koşan görevin yanında ✓ görünür ve bir göreve basmak onu kurup başlatır. İngilizcede haplar "Basic, Paths, Handling, Scenarios" olur. |
| Y33 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). Eklem basamağı, beşinci derece yörünge, Kartezyen hedef ve çember: Görev sekmesinden sırayla seçip **Başlat**. | Kol masaya, tabanına ya da başka bir nesneye girmez; durum etiketinde çarpışma uyarısı çıkmaz. |
| Y34 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). **Taşıma ▾ → A→B taşıma**. | Kol bloğun üstüne gelir, dikey iner; parmak uçları masaya değmez (≈ 1 cm üstünde kalır), blok kavranıp dikey kaldırılır. Bloğu B'ye koyarken ve bırakınca dikey kalkarken parmaklar bloğun içinden geçmez. Çarpışma uyarısı çıkmaz. |
| Y35 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). **Taşıma ▾ → Engelden kaçınma** (Engelden kaçın işaretli). | Blok ve parmaklar engelin en az 2 cm üstünden geçer; engelin içinden hiçbir parça geçmez; çarpışma uyarısı çıkmaz. |
| Y36 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). Görev sekmesinde **Engelden kaçın** işaretini kaldırın, **Taşıma ▾ → Engelden kaçınma**. | Bilerek gösterilen çarpışma: blok ve parmaklar engelin içinden geçer, durum etiketi kırmızı "ÇARPIŞMA" ve "çarpıştı: … ↔ engel" yazar. Masaya ya da başka bir nesneye çarpma bildirilmez. |
| Y37 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). **Taşıma ▾ → Kutuya bırakma** (kaide 60 mm, sonra 115 mm). | Kol kutuya yandan girmez: blok önce kutunun ağzının üstüne çıkar, kutunun tam üstünde dikey iner; parmaklar ve blok cam duvarlara ve kaideye değmez. Blok kutuya düşer ("kutuda!"); çarpışma uyarısı çıkmaz. |
| Y38 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). **Taşıma ▾ → Üst üste dizme**. | Bloklar tabandan 13 cm'de, kule −40°'de. Kol her bloğa az açık parmaklarla dikey iner, komşu bloklara değmez; taşınan blok kulenin üstünden geçerken kuleye değmez, kulenin tam üstünde dikey iner. Üç blok kulede, devrilen yok; çarpışma uyarısı çıkmaz. |
| Y39 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). **Yol ve çizim ▾ → Şekil ve yazı çizimi** (yıldız, sonra yazı "0123456789"). | Kâğıda yalnız kalemin ucu değer; kalem ucu parmakların ≈ 2 cm önündedir, parmaklar masanın ≈ 2 cm üstünde kalır. Mürekkep kalemin ucunun altında çizilir; çarpışma uyarısı çıkmaz. |
| Y40 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). **Uygulama ▾ → Basket atışı**. | Kol kurulurken ve savrulurken masaya, potanın direğine, panoya ve çembere değmez. |
| Y41 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). **Uygulama ▾ → Reçel paketleme**. | Kavanoz bantta kalkarken raylara değmez; koliye bant yanındaki duvarın üstünden girer, dolu bölmelerin üstünden hiç geçmez, bölmesine dikey iner. Taşınan kavanoz ve parmaklar koli duvarlarına, ara duvarlara ve komşu kavanozlara değmez; çarpışma uyarısı çıkmaz. Kontrol **PD+G** seçilirse kavrarken "taşınan kavanoz ↔ bant" uyarısı çıkar: PD+G yükle sarkar (bilinen sınırı, bkz. docs/carpisma_denetimi.md). |
| Y42 | Kontrol **CT**. Kolu 3B sahnede yakından izleyin (Hız 0,5× yardımcı olur). **Uygulama ▾ → Restoran kapısı**. | Parmaklar tutamağı kavrar; kol kapı kanadına, duvara, menteşeye ve içeri giren müşterilere değmez; kapıya yakın parmak kanattan ≈ 1 cm'den fazla uzak kalır. Çarpışma uyarısı çıkmaz. |

## Deneyler

Genişletilmiş kontrolcü karşılaştırması (A–E grupları, bütün kontrolcüler, PS-STSMC bulanık kapalı ve açık ayrı) test
projesindeki `Experiments` klasöründedir. Normal `dotnet test` koşusunda hiçbir şey yapmaz. Çalıştırmak için
(PowerShell, `updated-interface` klasöründe):

```powershell
$env:RAL_EXPERIMENT = "1"
dotnet test RobotArmLab.Tests --filter Category=Experiment
```

Sonuçlar `docs/karsilastirma_genis.csv` dosyasına (satır başına bir koşu) ve `docs/karsilastirma_genis.md`
belgesinin tablo bölgesine yazılır; belgedeki "Bulgular" metni korunur. 30 s'den uzun reçel paketleme koşularını da
eklemek için ayrıca `$env:RAL_EXPERIMENT_LONG = "1"`. Deney sınıfı olmadan bütün testler:
`dotnet test --filter Category!=Experiment`.

## Parça modellerinin lisansı

`RobotArmLab.Forms/Assets/OpenManipulatorX/` altındaki STL dosyaları ROBOTIS'in `open_manipulator` deposundan alınmıştır;
Apache License 2.0 (bkz. oradaki `LICENSE.txt` ve `README.md`).
