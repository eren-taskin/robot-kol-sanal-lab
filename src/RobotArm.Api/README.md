# RobotArm.Api

Uygulama katmanı: ASP.NET Core sunucusu, port 5063. Sayfa (RobotArm.Web) ile simülasyon kütüphanesi
(RobotArm.Simulation) arasında durur; fizik hesaplamaz, motoru sürer ve kareleri sayfaya iletir. Sözleşme:
`docs/web_sozlesme.md`.

**Sorumlu:** Alper (`ParametersController` ve hata yolları: Yavuz Selim)

## Dosyalar

| Dosya | İş |
|---|---|
| `Program.cs` | JSON (camelCase, NaN emniyet ağı), CORS (yalnız `http://localhost:5173`), motorun DI kaydı, hub yolu |
| `Engine/ISimulationEngine.cs` | Sunucunun gördüğü motor ve fabrikası. Motor **tek yerde** seçilir: `Program.cs`'teki `AddSingleton<ISimulationEngineFactory, RobotArmEngineFactory>()` |
| `Controllers/SimulationController.cs` | `GET /api/simulation/defaults`, `POST /api/simulation/run` (geçersizse 400 + mesaj listesi) |
| `Controllers/DocsController.cs` | `GET /api/simulation/experiment-sheet`: föyü `RobotArm_Deney_Foyu.pdf` adıyla indirtir; yoksa 404 + mesaj. Yol ve ad `appsettings.json` → `ExperimentSheet` |
| `Hubs/SimulationHub.cs` | `/hubs/simulation`: sözleşme 4'teki mesajlar; her girişi kendisi denetler (WEB.S.8) |
| `Hubs/RunSession.cs` | Bir sekmenin canlı koşusu ve koşu döngüsü: duvar saatine göre yığınlar, duraklama, durdurma (hep gerçek zaman, 1×) |
| `Hubs/Pace.cs` | Tempo: n. karenin vadesi ve yığın boyu |
| `Hubs/RunRegistry.cs` | Çalışan koşular, bağlantı başına bir tane |
| `Hubs/FrameChecks.cs` | Karede NaN/∞ arar; sunucu günlüğüne uyarı yazar |

## Koşu döngüsü nasıl çalışır

1. `StartSimulation` parametreleri denetler, motoru fabrikadan kurar, varsa eski koşuyu durdurup **bitmesini bekler**
   (eski koşunun yoldaki bir yığını yenisininkilere karışmasın), yeni koşuyu kendi görevinde başlatır ve hemen döner.
2. Döngü bir yığını (10 ms için 7 kare), **son karesinin vadesi gelince** motordan çeker ve gönderir. Vade
   başlangıçtan hesaplanır: n. kare `n · outputIntervalS` saniyede (hep gerçek zaman; oynatma hızı hocanın isteğiyle kaldırıldı), duraklamalar
   sayılmadan. Geç biten
   bir bekleme sonrakinde emilir; hata birikmez. Sayfa hiçbir kareyi zamanından önce görmez, canlı girişler bir sonraki
   yığında görünür.
3. Duraklatınca etkin saat durur; `PauseSimulation` yoldaki yığının bitmesini bekler, döndükten sonra yığın gelmez.
   Sürdürünce bitiş, duraklama kadar kayar.
4. `StopSimulation`, sekme kapanması ve yeni koşu, döngüyü iptal eder ve bitmesini bekler; ardından hiçbir mesaj gelmez.
5. Döngünün gövdesi `try` içindedir: motor istisnası `SimulationError` olarak sayfaya gider, bağlantı düşmez. Erken
   duran koşu son yığından sonra `SimulationError(stopReason)` gönderir.

## Denetim

```
dotnet build RobotArm.slnx                                  # 0 uyarı
dotnet test RobotArm.slnx                                   # bütün testler (~35 s)
dotnet test tests/RobotArm.Api.Tests --filter "Category!=Slow"   # hızlı testler (~11 s)
dotnet test tests/RobotArm.Api.Tests --filter Category=Slow --logger "console;verbosity=detailed"   # adım 4 ölçümleri
```

Ölçümlerin sonuçları: `docs/web_olcumler.md`. Testler motoru `TestHost.WithEngines` ile değiştirebilir
(`ProbeEngine`: istisna, NaN, erken durma); bu yüzden hata yolları gerçek motoru beklemeden sınanır.
