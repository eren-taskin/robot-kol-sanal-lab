# Web sürümü: ölçümler (WEB.D.4)

Kılavuz Tablo 6'daki denetimlerin sayıları ve onları ölçen kod. Adım 2: Eren, adım 4: Alper (otomatik zamanlama
ölçümü ve bu özet: Yavuz Selim), sayfa: Hasan Ata.

## Özet

Ayrıntılı tablolar ve ölçüm koşulları aşağıdaki bölümlerdedir; bu özet yalnız sonuçları ve onları üreten kodu toplar.

### Adım 2: WinForms ile eşitlik, 22 ayar seti

İki yol aynı C# çekirdeğini koşar: WinForms yolu `legacy/updated-interface/RobotArmLab.Core` (`LabSession`, 20–50 ms'lik
değişen dilimlerle `Advance`), web yolu `RobotArmEngine.Run()` (10 ms'lik kareler). Her karede t, q, q̇ ve τ bit bit
karşılaştırılır (`Assert.Equal`, tolerans yok). Aşağıda son q 6 haneye yuvarlanmıştır; tam değerler (`"R"` biçimi) alttaki
tablolardadır. Kare ile Advance sayısının farklı olması beklenir (yukarıdaki notlar).

| # | Ayar seti; süre | WinForms: son q (rad) | Web: son q (rad) | Fark (her karede t, q, q̇, τ) | Test |
|---|---|---|---|---|---|
| 1 | Açık çevrim serbest düşüş (Dünya, giriş 0, 2 s) | [0,000000; 0,317166; 0,450809; 0,000281] (6 Advance) | [0,000000; 0,317166; 0,450809; 0,000281] (18 kare) | **0** | `EqualityTests` |
| 2 | CT (kol 0,3 kg / model 0,3 kg; 4 s) | [0,500000; −0,200000; 0,200000; 0,800000] (117 Advance) | [0,500000; −0,200000; 0,200000; 0,800000] (401 kare) | **0** | `EqualityTests` |
| 3 | STSMC (kol 0,3 kg / model 0; 4 s) | [0,500000; −0,175420; 0,202125; 0,982710] (117 Advance) | [0,500000; −0,175420; 0,202125; 0,982710] (401 kare) | **0** | `EqualityTests` |
| 4 | PS-STSMC bulanık açık (kol 0,3 kg / model 0; 4 s) | [0,500000; −0,199999; 0,200000; 0,800004] (117 Advance) | [0,500000; −0,199999; 0,200000; 0,800004] (401 kare) | **0** | `EqualityTests` |
| 5 | A→B taşıma, PS-STSMC (blok 0,1 kg; 20 s) | [0,369772; 0,222299; −0,524810; 1,873303] (572 Advance) | [0,369772; 0,222299; −0,524810; 1,873303] (2001 kare) | **0** | `EqualityTests` |
| 6 | Çember (r = 30 mm, düşey, tur 4 s); 12 s | [0,000000; −0,579400; 0,577383; 0,002023] (345 Advance) | [0,000000; −0,579400; 0,577383; 0,002023] (1201 kare) | **0** | `TaskEqualityTests` |
| 7 | Çizim: yıldız; 15 s | [−1,308996; −0,528807; 0,140308; 1,173902] (431 Advance) | [−1,308996; −0,528807; 0,140308; 1,173902] (1501 kare) | **0** | `TaskEqualityTests` |
| 8 | Çizim: yazı "KON445E"; 26 s | [−1,308998; −0,528808; 0,140319; 1,173892] (741 Advance) | [−1,308998; −0,528808; 0,140319; 1,173892] (2601 kare) | **0** | `TaskEqualityTests` |
| 9 | Çizim: serbest (iki çizgi); 13 s | [−1,308997; −0,528807; 0,140319; 1,173892] (375 Advance) | [−1,308997; −0,528807; 0,140319; 1,173892] (1301 kare) | **0** | `TaskEqualityTests` |
| 10 | Basket (pota 400 mm, çember 250 mm, top 30 g); 8 s | [0,000000; 0,000000; −0,000012; 0,599998] (232 Advance) | [0,000000; 0,000000; −0,000012; 0,599998] (801 kare) | **0** | `TaskEqualityTests` |
| 11 | Basket (pota 450 mm, top 50 g); 8 s | [0,000000; −0,000001; 0,000000; 0,599998] (232 Advance) | [0,000000; −0,000001; 0,000000; 0,599998] (801 kare) | **0** | `TaskEqualityTests` |
| 12 | Kutuya bırakma (kaide 60 mm, blok 0,1 kg); 12 s | [−0,698131; −0,821704; 0,126398; 1,480701] (345 Advance) | [−0,698131; −0,821704; 0,126398; 1,480701] (1201 kare) | **0** | `TaskEqualityTests` |
| 13 | Kutuya bırakma (kaide 100 mm, blok 0,15 kg); 12 s | [−0,698132; −0,578468; −0,414674; 1,778544] (345 Advance) | [−0,698132; −0,578468; −0,414674; 1,778544] (1201 kare) | **0** | `TaskEqualityTests` |
| 14 | Engel 100 mm, kaçınma açık; 13 s | [−0,698131; 0,222303; −0,524809; 1,873304] (375 Advance) | [−0,698131; 0,222303; −0,524809; 1,873304] (1301 kare) | **0** | `TaskEqualityTests` |
| 15 | Engel 100 mm, kaçınma kapalı; 11 s | [−0,698133; 0,222306; −0,524809; 1,873301] (315 Advance) | [−0,698133; 0,222306; −0,524809; 1,873301] (1101 kare) | **0** | `TaskEqualityTests` |
| 16 | Yığma (3 blok, 0,1 kg); 28 s | [−0,698132; −0,073902; −0,298148; 1,942850] (799 Advance) | [−0,698132; −0,073902; −0,298148; 1,942850] (2801 kare) | **0** | `TaskEqualityTests` |
| 17 | Reçel paketleme (bant 40 mm/s, kavanoz 0,1 kg); 45 s | [0,511861; 0,065141; −0,448086; 1,953747] (1290 Advance) | [0,511861; 0,065141; −0,448086; 1,953747] (4501 kare) | **0** | `TaskEqualityTests` |
| 18 | Reçel paketleme (bant 25 mm/s, kavanoz 0,05 kg); 45 s | [0,511860; 0,065138; −0,448086; 1,953745] (1290 Advance) | [0,511860; 0,065138; −0,448086; 1,953745] (4501 kare) | **0** | `TaskEqualityTests` |
| 19 | Kapı (zil 1 s, 2 müşteri); 17 s | [0,686818; −0,755590; 1,346906; −0,591309] (487 Advance) | [0,686818; −0,755590; 1,346906; −0,591309] (1701 kare) | **0** | `TaskEqualityTests` |
| 20 | Kapı (zil 2 s, 3 müşteri); 19 s | [0,686818; −0,755592; 1,346901; −0,591313] (544 Advance) | [0,686818; −0,755592; 1,346901; −0,591313] (1901 kare) | **0** | `TaskEqualityTests` |
| 21 | Eklem basamağı, PS-STSMC bulanık açık; 4 s | [0,500001; −0,200001; 0,199999; 0,799998] (117 Advance) | [0,500001; −0,200001; 0,199999; 0,799998] (401 kare) | **0** | `Web/WebEqualityTests` |
| 22 | Kartezyen hedef, PS-STSMC bulanık açık; 4 s | [0,244979; −0,490919; 0,766133; −0,275214] (117 Advance) | [0,244979; −0,490919; 0,766133; −0,275214] (401 kare) | **0** | `Web/WebEqualityTests` |

Komut: `dotnet test RobotArm.slnx --filter "FullyQualifiedName~EqualityTests"` (22 set). 21 ve 22. setler
6 Aralık 2026'da Windows 11'de yeniden koşuldu (`bin/.../omx/WEB.1_*.txt`); öbürleri 4 Aralık ölçümleridir.

### Adım 4: hub ile 30 s'lik koşu

| Ölçüm | Sonuç (Timing, 6 Ara, i5-12450H) | Sonuç (Step4, 4 Ara) | Beklenen |
|---|---|---|---|
| 30 s'lik koşunun duvar saati süresi | 30,020 s | 30,003 s | 30 s ± 0,1 s |
| kareler | 3001, atlanan 0 | 3001, atlanan 0 | her kare |
| paket hızı | 429 paket, 14,29 paket/s | 14,30 yığın/s | yaklaşık 15/s |
| paket başına kare | ortalama 7,00, en az 5, en çok 7 | 428 × 7, 1 × 5 | 10 ms'de 7 |
| tempo (paketin gelişi − son karesinin zamanı) | en çok 0,052 s | en çok 0,030 s | 0,1 s'nin altında |
| 2 s duraklama | bitiş 2,020 s kaydı (duraklama 2,007 s), duraklarken paket 0 | 32,002 s = 30 + 2,002 s | duraklama kadar kayar |
| Stop'tan sonra gelen mesaj | 0 (2 s izlendi) | 0 (0,5 s izlendi) | hiçbiri |
| bağlantı kapanınca | koşu 3 ms'de bitti, sunucudaki koşu 1 → 0 | motor bırakıldı, koşu 0 | koşu sunucuda biter |

### Sayfa: 10 dakikalık koşuda bellek

| Görünüm | JS yığını, tampon dolduktan sonra | Eğilim | DOM düğümü |
|---|---|---|---|
| 2B, varsayılan koşu (Chromium, 4 Ara) | 48,3 – 51,7 MB (ortalama 50,2) | artış yok | 1591 – 1607 |
| 3B, A→B taşıma (Chrome, 4 Ara) | 73,0 – 80,3 MB | artış yok | 2182 – 2431 (duruşa göre) |

Tampon 60 s'lik kareyi (6001) tutar, sonra en eskiler atılır; bu yüzden bellek ilk dakikadan sonra sabit kalır.

### Ölçen kod

| Ne | Kod |
|---|---|
| Adım 2, eşitlik | `tests/RobotArm.Simulation.Tests/EqualityTests.cs`, `TaskEqualityTests.cs`, `Web/WebEqualityTests.cs` |
| Adım 4, 30 s'lik koşu (Alper) | `tests/RobotArm.Api.Tests/Step4Tests.cs` (`Category=Slow`) |
| Adım 4, otomatik ölçüm, bu belgeye yazar | `tests/RobotArm.Api.Tests/Timing/TimingMeasurements.cs` (`Category=Timing`, `ROBOTARM_TIMING=1`; komut dosyanın başında) |
| Stop ve sekme kapama | `tests/RobotArm.Api.Tests/HubTests.cs` (`NothingArrivesAfterStop`, `ClosingTheTabEndsTheRunOnTheServer`) |
| Sayfayı taklit eden istemci | `tests/RobotArm.Api.Tests/TestPage.cs` |
| Kare boyu | `tests/RobotArm.Api.Tests/FrameSizeTests.cs`, `tests/RobotArm.Simulation.Tests/TaskSceneTests.cs` (`DrawingFramesStaySmall`) |
| Ölçülen döngü | `src/RobotArm.Api/Hubs/RunSession.cs`, `src/RobotArm.Api/Hubs/Pace.cs` |
| Tarayıcı ve bellek | Playwright / DevTools betikleri; depoda değil (yöntem aşağıdaki bölümlerde) |

## Adım 2: WinForms ile web motorunun eşitliği (kılavuz Tablo 6, adım 2)

Ölçüm: 4 Aralık 2026, macOS (Apple Silicon), .NET 10.0.13. Test: `tests/RobotArm.Simulation.Tests/EqualityTests.cs`
(`dotnet test RobotArm.slnx --filter EqualityTests`). Test her setin satırlarını `bin/.../esitlik_<set>.md` dosyasına
yazar; aşağıdaki tablo oradan alındı.

- **WinForms yolu:** `legacy/updated-interface/RobotArmLab.Core` (yalnız test projesinden derlenir), `LabSession`,
  `Reset`, sonra formun zamanlayıcısı gibi 20–50 ms arası değişen gerçek süre dilimleriyle `Advance` (sabit tohumlu
  `Random`), `CanContinue` false olana dek.
- **Web yolu:** `RobotArmEngine(parameters).Run()` baştan sona; her karede bir kare aralığı (10 ms).
- Ortak: RK4, h = 0,5 ms; kapalı çevrimde Ts = 2 ms, eklem uzayında beşinci derece hareket, hedef
  q = [0,5; −0,2; 0,2; 0,8] rad, 2 s. "Kol" ayarlardaki gerçek yük (`payloadKg`), "model" kontrolcünün yükü
  (`estimatedPayloadKg`). Yazılmayan her ayar iki tarafta da varsayılandır.
- Karşılaştırma yalnız son durumda değil, **her karede** yapılır: web karesi, WinForms geçmişinin aynı andaki örneğiyle
  t, q, q̇ ve τ'da bit bit aynı olmalıdır (`Assert.Equal`, tolerans yok). Değerler `"R"` biçimindedir.
- Beklenen fark **tam 0** (iki yol aynı C# kodunu koşar). Beş sette de fark **0**.

| Ayar seti | Büyüklük | WinForms | Web | Fark |
|---|---|---|---|---|
| Açık çevrim serbest düşüş (Dünya, giriş 0, 2 s) | t (s) | 0.169 | 0.169 | 0 |
| | q (rad) | [0, 0.317165942196881, 0.4508091910265612, 0.0002807118536614811] | [0, 0.317165942196881, 0.4508091910265612, 0.0002807118536614811] | [0, 0, 0, 0] |
| | q̇ (rad/s) | [0, 6.158678196497527, 2.1740200401069534, 0.04216904743262787] | [0, 6.158678196497527, 2.1740200401069534, 0.04216904743262787] | [0, 0, 0, 0] |
| | bitiş | 6 Advance çağrısı; Takım noktası zemine çarptı (t = 0,169 s). | 18 kare; Takım noktası zemine çarptı (t = 0,169 s). | |
| CT (kol 0,3 kg / model 0,3 kg; 4 s) | t (s) | 4 | 4 | 0 |
| | q (rad) | [0.49999999988804006, -0.19999999988907424, 0.19999999996592432, 0.7999999999723345] | [0.49999999988804006, -0.19999999988907424, 0.19999999996592432, 0.7999999999723345] | [0, 0, 0, 0] |
| | q̇ (rad/s) | [5.186501717796076E-10, -5.138749082803882E-10, 1.779239536498137E-10, 1.4436658352607827E-10] | [5.186501717796076E-10, -5.138749082803882E-10, 1.779239536498137E-10, 1.4436658352607827E-10] | [0, 0, 0, 0] |
| | bitiş | 117 Advance çağrısı; Süre doldu. | 401 kare; süre doldu | |
| STSMC (kol 0,3 kg / model 0; 4 s) | t (s) | 4 | 4 | 0 |
| | q (rad) | [0.49999996383127143, -0.17542006358876103, 0.2021250197727169, 0.9827098111133735] | [0.49999996383127143, -0.17542006358876103, 0.2021250197727169, 0.9827098111133735] | [0, 0, 0, 0] |
| | q̇ (rad/s) | [0.00015534312463401796, 0.5266523889047333, 0.3773423653507748, 0.07181627477421572] | [0.00015534312463401796, 0.5266523889047333, 0.3773423653507748, 0.07181627477421572] | [0, 0, 0, 0] |
| | bitiş | 117 Advance çağrısı; Süre doldu. | 401 kare; süre doldu | |
| PS-STSMC bulanık açık (kol 0,3 kg / model 0; 4 s) | t (s) | 4 | 4 | 0 |
| | q (rad) | [0.5000002363901548, -0.19999856248529851, 0.19999951199865762, 0.8000036778199486] | [0.5000002363901548, -0.19999856248529851, 0.19999951199865762, 0.8000036778199486] | [0, 0, 0, 0] |
| | q̇ (rad/s) | [3.4368363571848795E-05, -4.5347467235681234E-05, 0.00020613014973265169, -0.0001476234286703921] | [3.4368363571848795E-05, -4.5347467235681234E-05, 0.00020613014973265169, -0.0001476234286703921] | [0, 0, 0, 0] |
| | bitiş | 117 Advance çağrısı; Süre doldu. | 401 kare; süre doldu | |
| A→B taşıma, PS-STSMC (blok 0,1 kg; 20 s) | t (s) | 20 | 20 | 0 |
| | q (rad) | [0.36977247875431685, 0.2222992175443842, -0.5248103215380687, 1.8733027977422394] | [0.36977247875431685, 0.2222992175443842, -0.5248103215380687, 1.8733027977422394] | [0, 0, 0, 0] |
| | q̇ (rad/s) | [-1.0837668279690043, 0.00020386249856273783, -0.00039517343144018845, -0.001708799865691354] | [-1.0837668279690043, 0.00020386249856273783, -0.00039517343144018845, -0.001708799865691354] | [0, 0, 0, 0] |
| | bitiş | 572 Advance çağrısı; Süre doldu. | 2001 kare; süre doldu | |

Notlar:
- WinForms yolundaki Advance çağrısı sayısı ile web'deki kare sayısının farklı olması beklenir: form gerçek süre
  dilimleriyle, motor 10 ms'lik karelerle ilerler. `LabSession` yalnız bütün örnekler attığı için (örnek bölünmez)
  ikisi aynı örnekleri aynı sırayla hesaplar.
- STSMC'de q₄ hedefte değil (0,98 / 0,8 rad) ve kol hâlâ hareketli: kontrolcü 0,3 kg'lık yükü bilmiyor (model 0). Bu,
  iki yolda da aynı çıkan fiziktir; aynı ayarla PS-STSMC yükü kestirip hedefe oturur.
- A→B taşımada 20 s anında kol hâlâ hareket ediyor (q̇₁ = −1,08 rad/s). Son anın duran bir an olması gerekmez:
  eşitlik her karede denetlenir.

## Adım 2: kalan sekiz görevin eşitliği

Ölçüm: 4 Aralık 2026, Windows 11, .NET 10.0.13. Test: `tests/RobotArm.Simulation.Tests/TaskEqualityTests.cs`
(`dotnet test RobotArm.slnx --filter TaskEqualityTests`, 15 set, ≈ 45 s). Test her setin satırlarını
`bin/.../esitlik_gorev_<set>.md` dosyasına yazar; aşağıdaki tablo oradan alındı.

- İki yol yukarıdaki gibidir: WinForms yolu legacy `LabSession`, 20–50 ms'lik değişen dilimlerle `Advance` (sabit
  tohumlu `Random`); web yolu `RobotArmEngine.Run()`, 10 ms'lik kareler. WinForms yolunda formun zamanlayıcısının
  yaptığı gibi her dilimden sonra `ToolTrail.Append(yeni örnekler, TaskStatus)` de çağrılır (kâğıttaki mürekkep).
- Ortak: kapalı çevrim, PS-STSMC (bulanık açık), RK4, h = 0,5 ms, Ts = 2 ms, Dünya, yük 0. Görevin ayarları web'de
  `taskSettings`'ten, WinForms'ta formun görev sayfalarının yazdığı `ClosedLoopSettings` alanlarından; yazılmayan her
  ayar iki tarafta da varsayılandır. Süre, formun hızlı görev düğmesindeki gibi ⌈bir tur⌉ + 1 s (çemberde 12 s: yaklaşma
  2 s, yumuşak başlama 2 s, iki tur).
- Denetlenen (her sette): son eklem durumu farkı < 1e-9 (q ve q̇), her karenin zamanı, durma nedeni, son karedeki görev
  aşaması (`taskPhase` = WinForms `Readout().Phase`) ve görevin sonucu (`sceneText` = WinForms okuma şeridindeki nesne
  kutusu, `Readout().BlockText`). Çizimde ayrıca web karesindeki kalem izi (`ink1` …) WinForms'un mürekkebiyle aynı
  çizgilerdir: çizgi sayısı, her çizginin ilk ve son noktası aynı, aradaki noktalar WinForms noktalarından seçilmiş.
- Beklenen fark **tam 0** (iki yol aynı C# kodunu koşar). 15 sette de son durumda ve **her karede** fark **0**.

| Ayar seti; süre | Büyüklük | WinForms | Web | Fark |
|---|---|---|---|---|
| Çember (r = 30 mm, düşey, tur 4 s); 12 s | q (rad) | [0, -0.5793997913754749, 0.5773834127761525, 0.0020226092741153635] | [0, -0.5793997913754749, 0.5773834127761525, 0.0020226092741153635] | 0 |
| | q̇ (rad/s) | [0, -0.3916125930207031, 0.23373978773036258, 0.15859716933246537] | [0, -0.3916125930207031, 0.23373978773036258, 0.15859716933246537] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 345 Advance; süre doldu | 1201 kare; süre doldu | |
| | aşama · sonuç | çember çiziyor · blok yok | çember çiziyor · blok yok | aynı |
| | ilk çarpışma | yok | yok | |
| Çizim: yıldız; 15 s | q (rad) | [-1.3089961911957746, -0.5288069771751508, 0.14030751124388952, 1.1739021058265737] | [-1.3089961911957746, -0.5288069771751508, 0.14030751124388952, 1.1739021058265737] | 0 |
| | q̇ (rad/s) | [-0.00019725830931310306, 0.0003246432933610583, -0.00034869731690319214, -0.0007614565196082713] | [-0.00019725830931310306, 0.0003246432933610583, -0.00034869731690319214, -0.0007614565196082713] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 431 Advance; süre doldu | 1501 kare; süre doldu | |
| | aşama · sonuç | bitti · blok yok | bitti · blok yok | aynı |
| | ilk çarpışma | yok | yok | |
| Çizim: yazı "KON445E"; 26 s | q (rad) | [-1.3089975624281187, -0.5288077493347111, 0.14031912160949722, 1.1738915546307673] | [-1.3089975624281187, -0.5288077493347111, 0.14031912160949722, 1.1738915546307673] | 0 |
| | q̇ (rad/s) | [9.425461083970442E-06, -2.4220591895615872E-05, -0.0002489705994727477, 7.516037735580985E-05] | [9.425461083970442E-06, -2.4220591895615872E-05, -0.0002489705994727477, 7.516037735580985E-05] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 741 Advance; süre doldu | 2601 kare; süre doldu | |
| | aşama · sonuç | bitti · blok yok | bitti · blok yok | aynı |
| | ilk çarpışma | yok | yok | |
| Çizim: serbest (iki çizgi); 13 s | q (rad) | [-1.3089970172527385, -0.5288074267163162, 0.14031891749835101, 1.1738920670892263] | [-1.3089970172527385, -0.5288074267163162, 0.14031891749835101, 1.1738920670892263] | 0 |
| | q̇ (rad/s) | [-4.3885169953138474E-05, 1.574370176596454E-05, 0.0005185907449791134, 0.0002613689208681244] | [-4.3885169953138474E-05, 1.574370176596454E-05, 0.0005185907449791134, 0.0002613689208681244] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 375 Advance; süre doldu | 1301 kare; süre doldu | |
| | aşama · sonuç | bitti · blok yok | bitti · blok yok | aynı |
| | ilk çarpışma | yok | yok | |
| Basket (pota 400 mm, çember 250 mm, top 30 g); 8 s | q (rad) | [0, -6.002242985194066E-08, -1.1834594408531524E-05, 0.599998256835613] | [0, -6.002242985194066E-08, -1.1834594408531524E-05, 0.599998256835613] | 0 |
| | q̇ (rad/s) | [0, -7.333628342137623E-05, 0.00045254355992693204, -0.00012880301253707807] | [0, -7.333628342137623E-05, 0.00045254355992693204, -0.00012880301253707807] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 232 Advance; süre doldu | 801 kare; süre doldu | |
| | aşama · sonuç | Basket! · top Basket! | Basket! · top Basket! | aynı |
| | ilk çarpışma | yok | yok | |
| Basket (pota 450 mm, top 50 g); 8 s | q (rad) | [0, -1.1440000785789142E-06, -3.0931870945458E-08, 0.5999984766354217] | [0, -1.1440000785789142E-06, -3.0931870945458E-08, 0.5999984766354217] | 0 |
| | q̇ (rad/s) | [0, -0.0002603434549827508, 0.00042308262526759104, 0.0005561790062620437] | [0, -0.0002603434549827508, 0.00042308262526759104, 0.0005561790062620437] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 232 Advance; süre doldu | 801 kare; süre doldu | |
| | aşama · sonuç | Basket! · top Basket! | Basket! · top Basket! | aynı |
| | ilk çarpışma | yok | yok | |
| Kutuya bırakma (kaide 60 mm, blok 0,1 kg); 12 s | q (rad) | [-0.6981306743079901, -0.8217042349682455, 0.12639796719151522, 1.4807013316448263] | [-0.6981306743079901, -0.8217042349682455, 0.12639796719151522, 1.4807013316448263] | 0 |
| | q̇ (rad/s) | [-0.00017877503957106894, 8.989482807200618E-05, -0.0007090985124100935, -0.000869915005357746] | [-0.00017877503957106894, 8.989482807200618E-05, -0.0007090985124100935, -0.000869915005357746] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 345 Advance; süre doldu | 1201 kare; süre doldu | |
| | aşama · sonuç | kutuda! · blok kutuda! | kutuda! · blok kutuda! | aynı |
| | ilk çarpışma | yok | yok | |
| Kutuya bırakma (kaide 100 mm, blok 0,15 kg); 12 s | q (rad) | [-0.6981320617672081, -0.5784683939831461, -0.4146738334566236, 1.7785438953915471] | [-0.6981320617672081, -0.5784683939831461, -0.4146738334566236, 1.7785438953915471] | 0 |
| | q̇ (rad/s) | [-0.00016401677018262298, -0.00020053522980334107, 0.0004041024364411955, 0.000857039759435878] | [-0.00016401677018262298, -0.00020053522980334107, 0.0004041024364411955, 0.000857039759435878] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 345 Advance; süre doldu | 1201 kare; süre doldu | |
| | aşama · sonuç | kutuda! · blok kutuda! | kutuda! · blok kutuda! | aynı |
| | ilk çarpışma | yok | yok | |
| Engel 100 mm, kaçınma açık; 13 s | q (rad) | [-0.6981306312392365, 0.22230284504182238, -0.5248091436777714, 1.873304090340844] | [-0.6981306312392365, 0.22230284504182238, -0.5248091436777714, 1.873304090340844] | 0 |
| | q̇ (rad/s) | [-0.00020241956665299895, -0.0002176344435845347, 0.0003991499447356873, 0.0008967053899568777] | [-0.00020241956665299895, -0.0002176344435845347, 0.0003991499447356873, 0.0008967053899568777] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 375 Advance; süre doldu | 1301 kare; süre doldu | |
| | aşama · sonuç | bitti · masada, B alanında | bitti · masada, B alanında | aynı |
| | ilk çarpışma | yok | yok | |
| Engel 100 mm, kaçınma kapalı; 11 s | q (rad) | [-0.69813269818915, 0.22230642466849254, -0.524809048165834, 1.87330141165901] | [-0.69813269818915, 0.22230642466849254, -0.524809048165834, 1.87330141165901] | 0 |
| | q̇ (rad/s) | [-0.00019111486828002482, 0.0003661887883715237, -0.0003913007355512301, -0.0009059615731279606] | [-0.00019111486828002482, 0.0003661887883715237, -0.0003913007355512301, -0.0009059615731279606] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 315 Advance; süre doldu | 1101 kare; süre doldu | |
| | aşama · sonuç | bitti · masada, B alanında | bitti · masada, B alanında | aynı |
| | ilk çarpışma | sağ parmak ↔ engel (t = 5.17 s) | sağ parmak ↔ engel (t = 5.16 s) | |
| Yığma (3 blok, 0,1 kg); 28 s | q (rad) | [-0.6981315392419909, -0.07390173666119199, -0.2981484440049385, 1.9428503111973194] | [-0.6981315392419909, -0.07390173666119199, -0.2981484440049385, 1.9428503111973194] | 0 |
| | q̇ (rad/s) | [0.0001947829959373581, -0.00028964080116492696, 0.0003579012183910061, 0.0008745201995529801] | [0.0001947829959373581, -0.00028964080116492696, 0.0003579012183910061, 0.0008745201995529801] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 799 Advance; süre doldu | 2801 kare; süre doldu | |
| | aşama · sonuç | bitti · kulede 3/3 blok | bitti · kulede 3/3 blok | aynı |
| | ilk çarpışma | yok | yok | |
| Reçel paketleme (bant 40 mm/s, kavanoz 0,1 kg); 45 s | q (rad) | [0.5118608967639665, 0.06514063259153154, -0.44808648885639807, 1.953746774409576] | [0.5118608967639665, 0.06514063259153154, -0.44808648885639807, 1.953746774409576] | 0 |
| | q̇ (rad/s) | [-2.3502508789665516E-05, -9.29409259362721E-05, -0.00037178565217478067, 0.00023983751302819644] | [-2.3502508789665516E-05, -9.29409259362721E-05, -0.00037178565217478067, 0.00023983751302819644] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 1290 Advance; süre doldu | 4501 kare; süre doldu | |
| | aşama · sonuç | bitti · kolide 4/4 kavanoz | bitti · kolide 4/4 kavanoz | aynı |
| | ilk çarpışma | yok | yok | |
| Reçel paketleme (bant 25 mm/s, kavanoz 0,05 kg); 45 s | q (rad) | [0.5118599649152622, 0.06513836672643618, -0.44808616670357354, 1.953745466468906] | [0.5118599649152622, 0.06513836672643618, -0.44808616670357354, 1.953745466468906] | 0 |
| | q̇ (rad/s) | [-0.00020140923146455558, -0.000377666711972812, 0.0003641938559760945, 0.0009236406135255128] | [-0.00020140923146455558, -0.000377666711972812, 0.0003641938559760945, 0.0009236406135255128] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 1290 Advance; süre doldu | 4501 kare; süre doldu | |
| | aşama · sonuç | bitti · kolide 4/4 kavanoz | bitti · kolide 4/4 kavanoz | aynı |
| | ilk çarpışma | yok | yok | |
| Kapı (zil 1 s, 2 müşteri); 17 s | q (rad) | [0.6868175131464674, -0.755589808548003, 1.3469063183143704, -0.5913086578098923] | [0.6868175131464674, -0.755589808548003, 1.3469063183143704, -0.5913086578098923] | 0 |
| | q̇ (rad/s) | [0.00015818932213973024, -0.00018125948597005515, -0.0006097546538250558, -0.000552086742690962] | [0.00015818932213973024, -0.00018125948597005515, -0.0006097546538250558, -0.000552086742690962] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 487 Advance; süre doldu | 1701 kare; süre doldu | |
| | aşama · sonuç | müşteri bekliyor · kapı kapalı · müşteri 2/2 içeride | müşteri bekliyor · kapı kapalı · müşteri 2/2 içeride | aynı |
| | ilk çarpışma | yok | yok | |
| Kapı (zil 2 s, 3 müşteri); 19 s | q (rad) | [0.6868178313816921, -0.7555916488731708, 1.3469011287865063, -0.5913133239638807] | [0.6868178313816921, -0.7555916488731708, 1.3469011287865063, -0.5913133239638807] | 0 |
| | q̇ (rad/s) | [5.366125417377404E-05, 0.00016006659638474394, 0.00010153311945288365, -0.00010115143189610981] | [5.366125417377404E-05, 0.00016006659638474394, 0.00010153311945288365, -0.00010115143189610981] | 0 |
| | her karede en büyük fark | | | q 0, q̇ 0 |
| | bitiş | 544 Advance; süre doldu | 1901 kare; süre doldu | |
| | aşama · sonuç | müşteri bekliyor · kapı kapalı · müşteri 3/3 içeride | müşteri bekliyor · kapı kapalı · müşteri 3/3 içeride | aynı |
| | ilk çarpışma | yok | yok | |

Notlar:
- "İlk çarpışma" satırı denetlenmez, yalnız yazılır. Çekirdek çarpışmayı her `Advance` çağrısının sonunda ölçer; WinForms
  20–50 ms'de, web 10 ms'de bir ölçtüğü için ilk çarpışmanın anı birkaç ms farklı görünebilir (kaçınma kapalı engelde
  5,17 s / 5,16 s). Çarpışma koşuyu durdurmaz ve fiziği etkilemez; eklem durumları bu sette de her karede aynıdır.
- Reçelde aynı nedenle bir fark doğabilir, ölçülen setlerde doğmadı: kavanoz kaçırılırsa çekirdek bunu da `Advance`
  sonunda anlar (`JamLine.Update`), o çağrının içindeki örneklerde kavanozun kütlesi tesiste kalır. Bu setlerde dört
  kavanoz da yakalandı ("kolide 4/4 kavanoz"), kaçırma olmadı.
- Çemberin plan süresi yoktur (çekirdek `PlanDurationS` NaN verir; form kendi süre kutusunu kullanır), süre elle 12 s.
- Kare boyu: "KON445E" yazısında en büyük kare 17 145 bayt JSON (`TaskSceneTests.DrawingFramesStaySmall`;
  kılavuz çizgileri ve 2 mm'de bir noktalı kalem izi her karede gider). 10 ms'de 7 karelik yığın ≈ 120 kB.

## 3B sahne verisinin kare boyuna etkisi (4 Aralık)

Ölçüm: 4 Aralık 2026, Windows 11, .NET 10. Test: `tests/RobotArm.Api.Tests/FrameSizeTests.cs`
(`dotnet test RobotArm.slnx --filter FrameSizeTests`); satırlar `bin/.../kare_boyu_3b_<set>.md` dosyalarından.

- Yığın: 7 kare, 10 ms (1× hızda bir `FrameBatch`), hub'ın JSON ayarıyla (camelCase). "Önce": aynı yığının JSON'undan
  yeni alanlar (`linkFrames`, `sceneObjects[].rotation`, `sceneObjects[].dimsM`) çıkarılmış hali, yani eklemeden
  önceki sözleşmenin göndereceği bayt. "Sonra": bugünkü yığın. Sınır: 2 kat.
- Uzuv çerçevelerinin sayıları yuvarlanmadan varsayılan koşunun yığını 7 407 B'tan 15 203 B'a çıkıyordu (**2,05 kat**,
  sınırın üstünde). Sayılar 12 ondalığa (1e-12 m; matriste 1e-12) yuvarlanınca aşağıdaki tablo; sonuncu çerçevenin
  orijini `toolPosM` ile 1e-9 içinde kalır, matrisler 1e-11 içinde ortonormaldir (`Scene3DTests`).

| Yığın | Önce | Sonra | Kat |
|---|---|---|---|
| varsayılan koşu (beşinci derece, hareket ortası, t = 1 s) | 7.2 kB | 13.2 kB | 1.83 |
| A→B taşıma (blok tutucuda, t = 7 s) | 11.5 kB | 20.5 kB | 1.79 |
| reçel (kavanoz tutucuda, t = 11 s) | 14.5 kB | 23.3 kB | 1.61 |
| kapı (kapı açılıyor, müşteriler, t = 7 s) | 34.0 kB | 47.7 kB | 1.40 |
| çizim "KON445E" (son yığın, en büyük, t = 25,9 s) | 116.8 kB | 127.9 kB | 1.09 |

Sabit sahne (masa, kâğıt, hedef, restoranın süsleri) karelere eklenmez; koşu başında bir kez `RunStarted` ile gider:
kapı görevinde 1 935 B. Büyümenin hemen hepsi `linkFrames`'tendir (karede 5 çerçeve × 12 sayı ≈ 0,85 kB); en küçük
karede (nesnesiz referans hareket) oran en yüksektir.

## Adım 4: hub, 30 s'lik koşu (kılavuz Tablo 6, adım 4)

Ölçüm: 4 Aralık 2026, Windows 11, .NET 10.0, **gerçek motor** (Eren'in çekirdeği, `main` 98a0e88). Test:
`tests/RobotArm.Api.Tests/Step4Tests.cs`:

```
dotnet test tests/RobotArm.Api.Tests --filter Category=Slow --logger "console;verbosity=detailed"
```

- Sayfanın yaptığını yapan bir SignalR istemcisi (`TestPage.cs`) `/hubs/simulation`'a WebSocket ile bağlanır ve her
  yığını geliş anıyla kaydeder. Saat, `StartSimulation` gönderilmeden hemen önce sıfırlanır.
- Ölçümden önce 0,3 s'lik bir ısınma koşusu yapılır: yeni açılan sunucuda ilk çağrı JIT yüzünden ~0,15 s geç ulaşır,
  demodaki sunucu ise ısınmıştır.
- Koşu: varsayılan parametreler (kapalı çevrim, PS-STSMC bulanık açık, RK4, h = 0,5 ms, Ts = 2 ms), `durationS` 30 s,
  `outputIntervalS` 10 ms, `speedFactor` 1.
- "Tempo" her yığın için *duvar saati − yığının son karesinin zamanı*dır: sayfanın, koşunun ne kadar gerisinde olduğu.

| Denetim | Sonuç | Beklenen (kılavuz) |
|---|---|---|
| kareler | 3001 kare, 429 yığın (428 × 7, 1 × 5); atlanan kare 0 | her kare |
| mesaj hızı | 14,30 yığın/s | yaklaşık 15 |
| tempo | en küçük 0,003 s, en büyük 0,030 s, ortalama 0,013 s (429 yığın) | 0,1 s'nin altında |
| başlatma | ilk yığın 0,081 s'de geldi (son karesi 0,060 s) | – |
| bütün koşu | 30,003 s | 30 s ± 0,1 s |
| duraklama (10. s'de, ~2 s) | duraklarken gelen yığın 0; duraklama 1,997 s | yığın gelmez |
| tempo, duraklamadan sonra | 2,001 – 2,029 s, ortalama 2,009 s (duraklama kadar büyüdü) | duraklama kadar büyür |
| bütün koşu, duraklamalı | 32,002 s = 30 s + 2,002 s | 30 s + duraklama |
| canlı girişler | `SetPayload(0.2)` (15. s) ve `SetReference` (20. s, tabanı 0,1 rad döndüren basamak) gönderildikten sonraki ilk yığında göründü | sonraki yığın |
| durdurma | `StopSimulation` döndükten sonra 0,5 s içinde gelen yığın 0, `SimulationComplete` yok (`HubTests.NothingArrivesAfterStop`) | hiçbiri |
| sekme kapama | bağlantı kapanınca motor bırakıldı, sunucudaki koşu sayısı 0, kare hesabı durdu (`HubTests.ClosingTheTabEndsTheRunOnTheServer`) | koşu biter |

Notlar:
- Sahte motorla (3 Aralık iskeleti) aynı ölçümde tempo 0,000 – 0,017 s, bütün koşu 30,007 s idi. Gerçek motor her
  yığının 7 karesini (140 RK4 adımı) yığın gönderilmeden hemen önce hesapladığı için tempo birkaç ms büyüdü; birikmedi.
- Rastgele bir hedefe ani basamak referansı (ör. [0,11; 0,22; 0,33; 0,44] rad) gerçek kolu zemine savurur. Hub bunu
  sözleşmedeki gibi bildirir (son yığından sonra `SimulationError`: "Takım noktası zemine çarptı (t = 18,205 s)."). Bu
  yüzden testteki canlı referans, yüksekliği değiştirmeyen güvenli bir basamaktır.
- Döngü beklemeyi "her yığından sonra 66 ms bekle" diye değil, "n. kare başlangıçtan n · 10 ms sonra gider" diye
  hesaplar (`src/RobotArm.Api/Hubs/Pace.cs`). Windows'ta bir bekleme saatin bir sonraki tıkında (~15,6 ms) biter; geç
  biten bekleme bir sonrakinde emilir, hata birikmez.
- Gerçek sunucuyla çapraz denetim (sahte motorla, 4 Aralık): `dotnet run --project src/RobotArm.Api` ile açılan
  sunucuya sayfanın kullandığı `@microsoft/signalr` paketiyle (Node.js, WebSocket) bağlanıldı. 3 s'lik koşu 301 kare,
  43 yığın, 3,001 s; geçersiz `SetPayload(0.9)` mesaj listesiyle reddedildi.

<!-- TIMING:BEGIN (tests/RobotArm.Api.Tests/Timing/TimingMeasurements.cs yazar; elle değiştirmeyin) -->
### Adım 4: otomatik zamanlama ölçümü (`Timing/`)

Ölçüm: 6 Aralık 2026 19:37 (UTC+03:00). Makine: Microsoft Windows 10.0.26300 (X64), 12th Gen Intel(R) Core(TM) i5-12450H, 12 mantıksal çekirdek, .NET 10.0.15.
Kod: `tests/RobotArm.Api.Tests/Timing/TimingMeasurements.cs` (nasıl çalıştırılacağı dosyanın başında). Bellek-içi
sunucu, sayfanın yaptığını yapan WebSocket istemcisi (`TestPage.cs`), gerçek motor, varsayılan parametreler (kapalı
çevrim, PS-STSMC bulanık açık, RK4, h = 0,5 ms, Ts = 2 ms, kare aralığı 10 ms), 30 s; ölçümden önce 0,3 s'lik ısınma
koşusu. Paket = bir `FrameBatch` mesajı. Tempo = paketin geldiği an − paketteki son karenin zamanı.

| Ölçüm | Sonuç | Beklenen (kılavuz) | |
|---|---|---|---|
| 30 s'lik koşunun duvar saati süresi | 30,020 s (`StartSimulation` → `SimulationComplete`) | 30 s ± 0,1 s | geçti |
| kareler | 3001 kare, atlanan 0 | 3001, atlanan yok | geçti |
| paket sayısı ve hızı | 429 paket, 14,29 paket/s | yaklaşık 15/s | |
| paket başına kare | ortalama 7,00, en az 5, en çok 7 | 10 ms'de 7 | |
| tempo | en küçük 0,004 s, en büyük 0,052 s, ortalama 0,022 s | 0,1 s'nin altında | geçti |
| ilk paket | 0,077 s'de geldi | – | |
| 2 s duraklama (10. s'de) | duraklama 2,007 s; bu sürede gelen paket 0 | paket gelmez | geçti |
| duraklamalı koşunun bitişi | 32,020 s: bitiş 2,020 s kaydı (duraklamadan 0,013 s fazla) | duraklama kadar kayar (± 0,1 s) | geçti |
| tempo, duraklamadan sonra | 2,017 – 2,060 s | duraklama kadar büyür | |
| Stop'tan sonra gelen mesaj | 0 (3,02 s'de durduruldu, 2,0 s izlendi); sunucuda kalan koşu 0 | hiçbiri, `SimulationComplete` bile | geçti |
| bağlantı kapanınca (sekme kapandı) | koşu bitti, 3 ms içinde; motor 140 karede durdu, 0,5 s sonra 140; sunucudaki koşu 1 → 0 | koşu sunucuda biter | geçti |

Paket hızı burada *paket sayısı / koşunun süresi*dir; Alper'in `Step4Tests`'i aynı koşuda *(paket − 1) / ilk ile son
paket arası* kullanır, iki sayı yüzde birkaç farklı çıkabilir.
<!-- TIMING:END -->

## Sayfa: tarayıcıda canlı koşu, PNG, bellek (kılavuz 7.4–7.7)

Ölçüm: 4 Aralık 2026, Linux, Chromium 153 (Playwright, başsız, GPU'suz), .NET 10.0, Node 22. Gerçek motor ve gerçek
Api (`dotnet run --project src/RobotArm.Api`, 5063), sayfa `npm run dev` (5173), pencere 1366×768. Tarayıcıyı bir
Playwright betiği sürer: düğmelere basar, `data-testid` ile işaretli alanları okur (durum, `t = …`, tampondaki kare
sayısı), indirilen dosyaları kaydeder.

| Denetim | Sonuç | Beklenen |
|---|---|---|
| `npm run build` | TypeScript hatası ve uyarısı yok (`tsc -b` temiz) | uyarısız |
| `npm run lint` (oxlint) | 0 uyarı, 0 hata | – |
| açılış | "sunucuya bağlı", durum "Hazır", kol başlangıç pozunda çizili | – |
| varsayılan koşu (5 s) | 2,5 s'de durum "Koşuyor", t = 2,58 s, 4 grafik; sonunda "Bitti: süre doldu", t = 5 | canlı ilerler |
| Duraklat / Devam | duraklatınca t 1,2 s boyunca 3,07'de sabit; Devam'dan 0,6 s sonra 3,63 | durur, sürer |
| Durdur | "Bitti: kullanıcı durdurdu" | – |
| PNG indir (4 grafik) | `eklem_acilari_…png`, `takip_hatasi_…`, `eklem_torklari_…`, `yuk_kestirimi_…`; dördü de 1600×900, köşe pikseli beyaz (255, 255, 255) | dosya iner |
| canlı yük | 0,3 kg kabul edildi; 0,9 kg için sunucunun mesajı ("payloadKg: 0 ile 0.5 arasında olmalıdır") gösterildi, koşu sürdü | koşu hataya geçmez |
| canlı hedef | beşinci derece ve Kartezyen hedef kabul edildi (mesaj listesi boş) | – |
| canlı hız 2× | 1 s duvar saatinde t 1,97 s ilerledi | ~2 s |
| koşu sürerken panel | kilitli (`fieldset disabled`), canlı girişler etkin | kilitli |
| web'de olmayan görev (Çember) | seçilince bantta "taskKind: bu görev web sürümünde henüz yok (Circle).", Başlat'ta durum "Reddedildi" ve aynı mesaj | mesaj görünür |
| A→B taşıma | süre 5 s'den 17 s'ye çıktı ve bantta yazdı; koşu "başlangıç noktasına gidiyor"dan "bekliyor"a kadar aşamalardan geçti, "Bitti: süre doldu" | en az 17 s |
| föy düğmesi | sunucu 404 → "Föy henüz yüklenmedi." | uyarı |
| yatay kaydırma | 1366×768'de `scrollWidth` = `clientWidth` = 1366 | yok |
| konsol | SignalR uyarısı yok, sayfa hatası yok (yalnız beklenen 400 `validate` ve 404 föy istekleri) | – |

### 10 dakikalık koşuda bellek

Koşu: varsayılan ayarlar, `durationS` 600 s, kare aralığı 10 ms, hız 1×. Her 30 s'de bir çöp toplatılır
(`HeapProfiler.collectGarbage`) ve `Performance.getMetrics` okunur. Tampon 60 s'de dolar (6001 kare), sonra en eski
kareler atılır.

| Duvar (s) | Sim. t (s) | Tampon (kare) | JS yığını (MB) | DOM düğümü | Dinleyici |
|---|---|---|---|---|---|
| 31 | 30,16 | 3045 | 46,2 | 1592 | 497 |
| 61 | 60,47 | 6001 | 48,5 | 1591 | 497 |
| 122 | 121,37 | 6001 | 51,7 | 1595 | 497 |
| 243 | 242,82 | 6001 | 48,3 | 1595 | 497 |
| 365 | 364,20 | 6001 | 48,9 | 1599 | 497 |
| 486 | 485,79 | 6001 | 50,1 | 1595 | 497 |
| 577 | 576,93 | 6001 | 50,2 | 1599 | 497 |
| 608 | 600,00 (bitti) | 6001 | 50,9 | 1607 | 497 |

Tampon dolduktan sonraki 17 ölçümde JS yığını 48,3 – 51,7 MB (ortalama 50,2 MB) arasında gidip geliyor; artan bir
eğilim yok. DOM düğümü 1591 – 1607, dinleyici sayısı hep 497. Koşu 600 s'yi 608 s duvar saatinde bitirdi (ölçüm
duraklamaları dahil), konsolda hata yok. Sonuç: tampon dolduktan sonra bellek büyümüyor.

### Grafiklerin çizim hızı

20 s'lik varsayılan koşuda, ilk grafiğin başlığındaki "N çizim/s" sayacı 12 saniye okundu: 10 10 10 9 9 10 9 10 10 8 10 9
(sınır 10). Tarayıcının animasyon karesi koşu sürerken 42 – 45/s (boştayken 60/s).

Notlar:
- İlk sürümde izler WebGL'di (`scattergl`). GPU'suz bu tarayıcıda dört grafik saniyede 3 – 5 kez çizilebiliyordu,
  animasyon karesi 11 – 15/s'ye düşüyordu (iş parçacığının zamanının çoğu betikte değil çizimde). İzler SVG
  (`scatter`) yapılınca 8 – 10 çizim/s ve 42 – 45 kare/s. Bir izde en çok 1200 nokta çizildiği için SVG yeter.
  WebGL'li sürümle de 10 dakikalık bellek ölçümü yapılmıştı: tampon dolduktan sonra 53,0 – 56,8 MB, artış yok.
- Ölçümler GPU'suz bir Linux kapsayıcısında yapıldı; GPU'lu bir bilgisayarda çizimin daha hızlı olması beklenir.


## Sayfa: 3B görünüm (4 Aralık, `web-gorevler`)

Ölçüm: 4 Aralık 2026, Windows 11, Chrome 158 (`--headless=new`, GPU'suz yazılımla boyama), .NET 10.0.402, Node 26.
Gerçek motor ve Api (5063), sayfa `npm run dev` (5173), 1366×768. Tarayıcıyı bağımlılıksız bir Node betiği DevTools
protokolüyle sürer (depoda değil). Sayılar `ArmView3D`'nin SVG'sindeki ölçüm özniteliklerinden okunur: `data-fps`
(son 1 s'deki 3B çizim sayısı), `data-draw-ms` (son 30 çizimin JS süresi), `data-triangles`, `data-elements`; ayrıca
sayfanın `requestAnimationFrame` sayısı (rAF/s; ana iş parçacığı doyunca düşer). 3B çizim en çok 30 Hz'dir.

**Kare hızı, A→B taşıma** (18 s'lik koşu; ilk 6 s yalnız koşu, sonra koşu + sol tuşla sürükleyerek döndürme ve tekerlek):

| Kolun üçgen bütçesi | Koşu (3B kare/s) | Koşu + döndürme (3B kare/s) | Not |
|---|---|---|---|
| 4000 (3884 üçgen) | 26 – 31 | 21 – 26 | rAF koşu boyunca ≈ 28 – 30: ana iş parçacığı doymuş |
| **3000 (2874 üçgen, seçilen)** | **28 – 31** | **24 – 30** | koşuda rAF 50 – 57 (boş zaman var) |

Koşu bitince yalnız döndürmede rAF 67 – 70 (doymuyor); 3B kare hızı orada fare olaylarının hızıyla sınırlı.
Görevlere göre bir çizimin JS süresi: A→B 5,9 ms (1700 üçgen, 1230 SVG öğesi), reçel 7,5 ms (2430 / 1590), kapı
11,8 – 16,4 ms (4000 – 4300 / 2800 – 2900; restoran, iki müşteri), öbürleri 5,5 – 7,4 ms.

İzleme (DevTools timeline, A→B koşusu, 4 s; ms/s): RunTask 870, FunctionCall 298 (Plotly, React, SignalR ve 3B çizim),
FireAnimationFrame 183, UpdateLayoutTree 167, ParseHTML 87, Paint 66. 3B görünümün payı çizim başına ≈ 17 ms (JS ≈ 6,
dizgenin ayrıştırılması ≈ 3, ~1200 öğenin stil hesabı ≈ 6, boyama). Gölgenin `feGaussianBlur` süzgeci yazılımla
boyamada pahalıydı (rAF 42 → 55 grafiksiz); yerine süzgeçsiz üç katmanlı gölge kondu.

Bulunan ve düzeltilen: sunucu kareleri saniyede ~15 yığında gönderdiği için görünüm yalnız son kareyi gösterince en
çok 15 kare/s çiziyordu; görünüm artık tampondaki kareleri sırayla oynatır (en çok bir yığın geriden).

### 3B ile 10 dakikalık koşuda bellek

Koşu: A→B taşıma, `durationS` 600 s (sunucu turu 16,8 s, koşu 600 s), 10 ms, 1×, 3B görünüm açık. Her 30 s'de çöp
toplatılır (`HeapProfiler.collectGarbage`), JS yığını (`performance.memory`) ve DOM düğümü okunur.

| Duvar (s) | Sim. t (s) | Tampon | JS yığını (MB) | DOM düğümü | 3B kare/s |
|---|---|---|---|---|---|
| 30 | 30,02 | 3003 | 64,1 | 2210 | 17 |
| 61 | 60,26 | 6001 | 74,1 | 2182 | 18 |
| 121 | 120,88 | 6001 | 77,3 | 2245 | 17 |
| 242 | 241,98 | 6001 | 73,0 | 2313 | 15 |
| 363 | 363,08 | 6001 | 74,0 | 2328 | 17 |
| 484 | 484,11 | 6001 | 75,4 | 2431 | 16 |
| 575 | 574,76 | 6001 | 76,4 | 2366 | 15 |
| 605 | 600,00 (bitti) | 6001 | 75,2 | 2335 | 20 |

Tampon dolduktan sonraki 19 ölçümde JS yığını 73,0 – 80,3 MB, artan eğilim yok. DOM düğümü 2182 – 2431 arasında gidip
geliyor: 3B sahnenin öğe sayısı kolun duruşuna göre değişir (birleşen üçgenler), sürekli artış yok. Konsolda hata
yok. **Açık:** bu uzun koşuda 3B kare hızı 13 – 20/s'ydi (ilk 18 s'lik ölçümde 28 – 31). Tampon dolunca grafiklerin
çizdiği veri (60 s) büyüdüğü için Plotly'nin payının arttığı düşünülüyor; grafikler gizlenerek ayrıca ölçülmedi.
