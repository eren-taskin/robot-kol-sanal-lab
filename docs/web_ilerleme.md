# Web sürümü: ilerleme

Son güncelleme: 3 Aralık 2026. Sözleşme: [web_sozlesme.md](web_sozlesme.md).

## Bitenler

| İş | Kılavuz | Durum |
|---|---|---|
| Çözüm, iki .NET projesi, sayfa, iki test projesi | Tablo 6 adım 1 | Bitti: `dotnet build RobotArm.slnx` 0 uyarı, `npm run dev` sayfayı açıyor |
| Sözleşme (kayıtlar, uçlar, mesajlar) ve TypeScript aynası | WEB.S.7 | Bitti; ayna testle korunuyor |
| `Problems()` | WEB.S.8 | Çekirdek istemeyen kurallar bitti |
| Motor iskeleti | 5.2 | Kuyruk ve `Run` bitti; içi **sahte** |
| HTTP uçları ve hub | adım 3, 4 | En basit hali sahte motorla çalışıyor; adım 4 ölçümleri yapılmadı |

Yapılan denetimler (3 Aralık): 88 test geçti (Simulation 52, Api 36). Tarayıcıda 2 s'lik sahte koşu: 201 kare, 29 yığın, 1.99 s duvar süresi (WebSocket, 5063'e doğrudan) ve 1.96 s (5173 proxy'si üzerinden). Bu sayılar sahte motorladır, WEB.D.4 için kullanılamaz.

## Kim ne yapıyor

| Kişi | İş | Yer |
|---|---|---|
| Eren | Çekirdeği taşımak, motorun içini doldurmak, sahte modu silmek, kalan `Problems()` kuralları, WinForms ile eşitlik testi (adım 2) | `src/RobotArm.Simulation`, `tests/RobotArm.Simulation.Tests` |
| Alper | Hub ve koşu döngüsü, toplu koşu, adım 4 ölçümleri (30 s tempo, duraklatma, durdurma, sekme kapama) | `src/RobotArm.Api`, `tests/RobotArm.Api.Tests` |
| Hasan Ata | `useSimulation`, parametre paneli, osiloskop, kol çizimi | `src/RobotArm.Web` |
| Yavuz Selim | Dosya kaydet/yükle, durum ve hata iletileri, `ParametersController`, hata yolları (adım 7), 500 gövdesi | `components/files`, `components/status`, `src/RobotArm.Api` |
| Merve | Deney föyü (`deney_foyu.pdf`) | `docs/deney_foyu` |
| Yusuf Taha | Depo ve sözleşme | `docs` |

## Notlar

- **Test projeleri çözümde.** WEB.S.1 çözümün iki .NET projesini "içermesini" ister, başka proje olamayacağını söylemez; `src/` altında tam iki .NET projesi vardır, testler `tests/` klasöründedir. WEB.S.2 bozulmaz (testler kütüphaneye başvurur, tersi değil) ve adım 2 ile WEB.D.4 ölçüm kodu ister. Denetçi "yalnız iki" okursa `RobotArm.slnx` içindeki `/tests/` bölümünü silmek yeterlidir.
- **Taşıma provası.** Eski çekirdek, yalnız `RobotArmLab.Core` öneki `RobotArm.Simulation` yapılarak geçici bir kopyada sözleşme dosyalarıyla birlikte derlendi: 0 uyarı, 0 hata. Sözleşme tiplerinin adları (`SolverType`, `ControllerType` …) bu yüzden eskilerden farklıdır; aynı adı kök ad alanına koymayın.
- `Directory.Build.props` ve `global.json` köke eklenmedi; `legacy/` derlemesini de etkilerdi.
- `@microsoft/signalr` 10.x'te tutuldu (sunucu net10.0).

## Açık sorular

1. **Görevler.** Kılavuz, web sürümünün WinForms sürümü gibi davranmasını ister. Sözleşmede yalnız üç referans türü var; çember, taşıma, çizim, basket, kutu, engel, kule, reçel, kapı görevleri ile dürtme, çarpışma denetimi, enerji ve karşılaştırma yok. Hocaya sorulacak: hepsi gerekli mi? Gerekliyse sözleşme genişler.
2. **Canlı girişler.** WEB.D.3 "her canlı giriş" der. WinForms'ta koşu sırasında dürtme ve PD+G ileri besleme anahtarı da vardı; sözleşmede yok. WinForms'ta olmayan `SetReference` ve `SetPayload` ise var.
3. **Föy ucu.** WEB.S.6 tek cevaplı soruları `/api/simulation/` altında ister; `/api/docs/experiment-sheet` bunun dışında. En güvenlisi `/api/simulation/experiment-sheet`.
4. **Klasör adları.** Kılavuz 3. bölüm `components/animation` ve `components/charts` der; bizde `rig` ve `scope`. Numaralı gereksinim değil ama WEB.D.1 "Bölüm 3'ün yapısı" der.
5. **Plotly paketi.** Kılavuz 7.1 `plotly.js-dist-min` kurar, biz `plotly.js` kurduk; ikisi de WEB.S.4'e uyar.
6. **Varsayılan çevrim.** Eski varsayılan (açık çevrim, sıfır tork) korundu; Başlat'a basınca kol düşer. Kapalı çevrim istenirse tek satır değişir.
7. **`legacy/` ve WEB.S.1.** "Kökte tek çözüm dosyası" bozulmaz (kökte yalnız `RobotArm.slnx` var) ama `legacy/` içinde `RobotArmLab.sln` durur; teslimde kalacak mı?
