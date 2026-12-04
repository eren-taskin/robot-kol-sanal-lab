# Web sürümü: ölçümler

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
