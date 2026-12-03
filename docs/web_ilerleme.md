# Web sürümü: ilerleme

Son güncelleme: 3 Aralık 2026. Sözleşme: [web_sozlesme.md](web_sozlesme.md).

## Bitenler

| İş | Kılavuz | Durum |
|---|---|---|
| Çözüm, iki .NET projesi, sayfa, iki test projesi | Tablo 6 adım 1 | Bitti: `dotnet build RobotArm.slnx` 0 uyarı, `npm run dev` sayfayı açıyor |
| Sözleşme (kayıtlar, uçlar, mesajlar) ve TypeScript aynası | WEB.S.7 | Bitti; ayna testle korunuyor |
| `Problems()` | WEB.S.8 | Çekirdek istemeyen kurallar bitti |
| Motor iskeleti | 5.2 | Kuyruk ve `Run` bitti; içi **sahte** |
| Görevler | – | 12 görev sözleşmede; 0, 1, 2 (referans hareketler) ve 4 (A→B taşıma) kabul edilir, diğer 8'ini `Problems()` reddeder |
| HTTP uçları ve hub | adım 3, 4 | En basit hali sahte motorla çalışıyor; adım 4 ölçümleri yapılmadı |

Yapılan denetimler (3 Aralık): 127 test geçti (Simulation 74, Api 53). İlk iskelette tarayıcıda 2 s'lik sahte koşu: 201 kare, 29 yığın, 1.99 s duvar süresi (WebSocket, 5063'e doğrudan) ve 1.96 s (5173 proxy'si üzerinden). Bu sayılar sahte motorladır, WEB.D.4 için kullanılamaz.

## Bu hafta

Yalnız referans hareketler (eklem basamağı, beşinci derece, Kartezyen) ve A→B taşıma gerçek motora bağlanacak. Çember, çizim, basket, kutuya bırakma, engel, yığma, reçel ve kapı sözleşmede durur ve "bu görev web sürümünde henüz yok" diye reddedilir.

## Ekip kararları (3 Aralık)

- Görevler, sahne nesneleri, aşama ve çarpışma uyarısı sözleşmeye şimdiden eklendi.
- Föy ucu `/api/simulation/experiment-sheet` (WEB.S.6); klasörler `components/animation` ve `components/charts`.
- Varsayılan koşu: kapalı çevrim, PS-STSMC (bulanık açık), Dünya, yük 0, tahmini yük 0, 2 s beşinci derece, 5 s. Eski gerçek çekirdekte denendi: hedefe varıyor, en büyük hata 0,00002 rad, çarpışma yok. A→B taşıma (20 s, PS-STSMC) da durmadan ve çarpışmasız koştu. Bunlar eşitlik testi değildir.
- Test projeleri `tests/` altında ve çözümde kalır.

## Kim ne yapıyor

| Kişi | İş | Yer |
|---|---|---|
| Eren | Çekirdeği taşımak, motorun içini doldurmak (referans hareketler, A→B taşıma, sahne nesneleri, çarpışma), sahte modu silmek, kalan `Problems()` kuralları, WinForms ile eşitlik testi (adım 2) | `src/RobotArm.Simulation`, `tests/RobotArm.Simulation.Tests` |
| Alper | Hub ve koşu döngüsü, toplu koşu, adım 4 ölçümleri (30 s tempo, duraklatma, durdurma, sekme kapama) | `src/RobotArm.Api`, `tests/RobotArm.Api.Tests` |
| Hasan Ata | `useSimulation`, parametre ve görev paneli, osiloskop, kol ve sahne çizimi | `src/RobotArm.Web` |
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
