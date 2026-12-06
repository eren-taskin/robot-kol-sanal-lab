# Robot Arm Virtual Lab (Robot Kol Sanal Laboratuvarı)

KON 445E dersi projesi: dört eklemli robot kol (OpenMANIPULATOR-X tipi) için sanal laboratuvar. Öğrenci bir kontrolcü
seçer, bir görev koşturur ve sonucu canlı grafiklerde ve 3B görünümde inceler. Web sürümü WinForms sürümüyle aynı
hesaplama çekirdeğini kullanır (22 ayar setinde her karede fark 0).

**Ekip:** Hasan Ata Yılmaz, Yusuf Taha Okutan, Eren Taşkın, Yavuz Selim Al, Muhammed Alper Demetçiçek, Merve Yılmaz

## Gereksinimler

- [.NET 10 SDK](https://dotnet.microsoft.com/download) (`dotnet --list-sdks` 10.0.x göstermeli)
- [Node.js LTS](https://nodejs.org/) (npm ile birlikte gelir; `node --version`)
- Git ve güncel bir tarayıcı (Chrome, Edge ya da Firefox)

## Web sürümünü çalıştırma (temiz bir klondan 5 komut)

```
git clone https://github.com/josephjoseph44/robot-kol-web.git
cd robot-kol-web
dotnet run --project src/RobotArm.Api
```

Sunucu `Now listening on: http://localhost:5063` yazınca açık kalsın. **İkinci bir terminalde**, deponun kökünde:

```
npm ci --prefix src/RobotArm.Web
npm run dev --prefix src/RobotArm.Web
```

Sonra tarayıcıda **http://localhost:5173** açılır. Sağ üstte "● sunucuya bağlı" görünmelidir.

| Adres | Ne |
|---|---|
| http://localhost:5173 | Sayfa (Vite geliştirme sunucusu). Port sabittir: sunucu yalnız bu kökene izin verir (CORS). |
| http://localhost:5063 | API: `GET /api/simulation/defaults`, `POST /api/simulation/run`, `validate`, `plan`, `GET /api/simulation/experiment-sheet`, hub `/hubs/simulation`. |

Notlar:
- Windows PowerShell'de `npm` "betiklerin çalıştırılması devre dışı" hatası verirse bir kez
  `Set-ExecutionPolicy -Scope CurrentUser RemoteSigned` çalıştırın ya da `npm` yerine `npm.cmd` yazın.
- `npm ci` `package-lock.json`'daki sürümleri kurar ve yalnız ilk seferde gerekir.
- Sayfa sunucu kapalıyken açılırsa "Sunucuya ulaşılamıyor" yazar; sunucu açılınca "Yeniden dene"ye basın.

## Mimari: üç katman

```
 Tarayıcı · http://localhost:5173
┌───────────────────────────────────────────────────────────────┐
│ Sunum katmanı · src/RobotArm.Web                              │  React 19 · TypeScript · Vite · Tailwind 4
│ parametre paneli · canlı girişler · 3B/2B kol · 4 grafik      │  · Plotly · SignalR istemcisi
│ hiçbir fizik/kontrol hesabı yok; her sayı sunucudan gelir     │
└───────────────┬───────────────────────────────┬───────────────┘
   HTTP (JSON): tek cevaplı sorular   SignalR /hubs/simulation (WebSocket): canlı koşu
   GET defaults · POST validate,      StartSimulation, Pause/Resume/Stop, SetReference, SetPayload,
   run, plan · GET experiment-sheet   PressBell  →   ←  RunStarted, FrameBatch (7 kare), SimulationComplete/Error
┌───────────────▼───────────────────────────────▼───────────────┐
│ Uygulama katmanı · src/RobotArm.Api · localhost:5063          │  ASP.NET Core · controller'lar · hub ·
│ her girişi kendisi denetler; koşu döngüsü gerçek zamanda      │  koşu döngüsü (RunSession, Pace)
└───────────────────────────────┬───────────────────────────────┘
                                │ proje referansı
┌───────────────────────────────▼───────────────────────────────┐
│ Alan katmanı · src/RobotArm.Simulation (net10.0, paketsiz)    │  model, çözücüler, kontrolcüler, görevler:
│ RobotArmEngine.Run() kareleri tek tek verir                   │  WinForms çekirdeğinin aynısı
└───────────────────────────────────────────────────────────────┘
```

Ayrıntı: [sözleşme](docs/web_sozlesme.md) (kayıtlar, uçlar, mesajlar), [teknoloji soruları](docs/teknoloji_sorulari.md).

## Gösterim (WEB.D.3)

Varsayılan ayarlar: kapalı çevrim, PS-STSMC (bulanık açık), Dünya, 2 s'lik beşinci derece hareket, 5 s. Canlı girişleri
rahat denemek için önce panelde süreyi 20–30 s yapın.

| # | Ne yapılır | Ekranda ne görülür |
|---|---|---|
| 1 | Sayfayı açın | Sağ üstte "● sunucuya bağlı", durum "Hazır"; kol 3B görünümde başlangıç pozunda, ayarlar solda. |
| 2 | **▶ Başlat** | Durum "Koşuyor", `t = … / süre` gerçek zamanda ilerler; kol hareket eder, dört grafik (açılar, takip hatası, torklar, PS-STSMC'de yük kestirimi) büyür. Süre dolunca "Bitti: süre doldu". |
| 3 | **⏸ Duraklat** | Durum "Duraklatıldı"; `t` ve grafikler durur, sunucudan paket gelmez. |
| 4 | **⏵ Devam** | Durum yeniden "Koşuyor"; `t` kaldığı yerden sürer, koşunun bitişi duraklama kadar kayar. |
| 5 | **⏹ Durdur** | "Bitti: kullanıcı durdurdu"; sonrasında hiçbir paket gelmez. |
| 6 | Canlı giriş, **Hedef**: türü seçin (Basamak, 5. derece, Kartezyen), değeri girip **Gönder** | Bir sonraki pakette açılar grafiğindeki kesikli referans yeni hedefe döner, 3B'de hedef işareti yer değiştirir, kol oraya gider. Erişilemeyen hedefte sunucunun mesajı girişlerin altında yazar, koşu sürer. |
| 7 | Canlı giriş, **Yük**: 0,3 kg → **Uygula** | "✓ Yük gönderildi"; yük grafiğinde gerçek yük 0,3 kg'a çıkar, PS-STSMC'nin kestirdiği yük onu izler. 0,9 kg girilirse girişlerin altında "payloadKg: 0 ile 0.5 arasında olmalıdır (şu an 0.9)." yazar, koşu sürer. |
| 8 | Kapı görevinde **Zile bas** | "✓ Zil isteği iletildi; basış sayıldıysa zil yanar"; kol beklerken basıldıysa yanında "● zil yanıyor" görünür ve kol kapıya gider. Düğme yalnız kapı görevinde (kapalı çevrim) çıkar. |
| 9 | Bir grafiğin **⤓ PNG indir** düğmesi | `eklem_acilari_2026-12-07_10-15.png` gibi bir dosya iner: 1600×900, beyaz zemin. |
| 10 | Üst çubukta **⤓ Deney föyünü indir** | Föy `docs/deney_foyu/deney_foyu.pdf` olarak konunca `RobotArm_Deney_Foyu.pdf` iner. Dosya henüz depoda yok; şimdilik düğmenin altında "Föy henüz yüklenmedi." yazar. |
| 11 | Sol altta **Parametreleri kaydet** | `robotarm_parametreler_2026-12-07_10-15-30.json` iner ("… indirildi."). Dosya o anki bütün ayarlardır (+ `fileFormat`, `fileVersion`, `savedAt`). |
| 12 | Sayfayı yenileyin, **Parametreleri yükle** → kaydedilen dosya, sonra **▶ Başlat** | Yeşil "… yüklendi: sunucu dosyayı denetledi ve kabul etti."; panel dosyadaki ayarları gösterir; koşu kaydedilenle aynıdır (aynı kareler). |
| 13 | Dosyada `"payloadKg"` değerini elle `3` yapıp yükleyin | Kırmızı "… yüklenmedi; sunucu reddetti:" ve altında "`payloadKg`: 0 ile 0.5 arasında olmalıdır (şu an 3)."; panel değişmez, koşu başlamaz. Bozuk JSON'da hangi satırda, hangi alanda ne beklendiği yazar. |
| 14 | Geçersiz ayar: panelde ör. çözücü adımını 0 yapın, **▶ Başlat** | Üstteki bantta "Uyarı" etiketiyle "`stepS`: 0'dan büyük ve en çok 0.05 olmalıdır (şu an 0)."; Başlat'a basılırsa sunucu reddeder: durum "Reddedildi", bantta "Sunucu koşuyu reddetti: …". Her ileti × ile kapatılabilir. |
| 15 | Sunucu kapalıyken: API terminalinde **Ctrl+C** | Sağ üstte "yeniden bağlanıyor…" / "sunucu bağlantısı yok", Başlat kapalı. Üstteki bantta "Sunucu bağlantısı koptu, yeniden bağlanılıyor…", bağlantı kurulamayınca "Sunucuya ulaşılamıyor: canlı bağlantı (SignalR, /hubs/simulation) kurulamadı. …"; koşu sürüyorsa ayrıca "Sunucu bağlantısı koptu; koşu sunucuda durdu." Sayfa yenilenirse "Sunucuya ulaşılamıyor (http://localhost:5063) …" ve "Yeniden dene". Sunucu yeniden açılınca sayfa kendiliğinden bağlanır. |

Görevler (12): referans hareketler (eklem basamağı, beşinci derece, Kartezyen), çember, A→B taşıma, çizim ve yazı,
basket, kutuya bırakma, engel, üst üste dizme, reçel paketleme, kapı. Kontrolcüler: PID, PD+G, CT, STSMC, FF-STSMC,
PS-STSMC (ekibin yeniliği, yükü koşu sırasında kendisi kestirir).

## Testler ve ölçümler

Deponun kökünde:

| Ne | Komut | Beklenen |
|---|---|---|
| Derleme | `dotnet build RobotArm.slnx` | 0 uyarı, 0 hata |
| Bütün .NET testleri | `dotnet test RobotArm.slnx` | Bkz. aşağıdaki not |
| Hızlı testler (zaman ölçmeyenler) | `dotnet test RobotArm.slnx --filter "Category!=Slow"` | – |
| Sayfa | `npm run build --prefix src/RobotArm.Web` ve `npm run lint --prefix src/RobotArm.Web` | TypeScript hatası yok, 0 uyarı |
| Adım 2: WinForms ile eşitlik | `dotnet test RobotArm.slnx --filter "FullyQualifiedName~EqualityTests"` | 22 sette her karede fark 0 |
| Adım 4: 30 s'lik koşu (Alper) | `dotnet test tests/RobotArm.Api.Tests --filter Category=Slow --logger "console;verbosity=detailed"` | 30 s ± 0,1 s, ~15 paket/s |
| Adım 4: otomatik ölçüm, belgeye yazar | PowerShell: `$env:ROBOTARM_TIMING="1"; dotnet test tests/RobotArm.Api.Tests --filter Category=Timing --logger "console;verbosity=detailed"` (bash: `ROBOTARM_TIMING=1 dotnet test …`) | Sonuçlar `docs/web_olcumler.md`'ye tarih ve makine bilgisiyle yazılır |
| Dosya ve hata yolları (400, 500) | `dotnet test tests/RobotArm.Api.Tests --filter "FullyQualifiedName~ParameterFile\|FullyQualifiedName~HubTests\|FullyQualifiedName~HttpTests"` | – |

Not: `Category=Slow` ve `Timing` testleri duvar saatini ölçer. Makine meşgulken (ör. Simulation testleri aynı anda
koşarken) sınırlarını aşabilirler; o zaman ayrı çalıştırın. Ölçümlerin sayıları ve onları ölçen kod:
[web_olcumler.md](docs/web_olcumler.md). Test belgesindeki web testleri: RAL-TST WT.1–WT.9.

## Klasörler

| Klasör | İçerik |
|---|---|
| `src/` | Web sürümü: `RobotArm.Simulation` (kütüphane), `RobotArm.Api` (sunucu), `RobotArm.Web` (sayfa). Bkz. [ilerleme](docs/web_ilerleme.md). |
| `tests/` | xUnit testleri: `RobotArm.Simulation.Tests` (eşitlik, kabul ve entegrasyon testleri), `RobotArm.Api.Tests` (HTTP, hub, dosya, zamanlama). |
| `legacy/updated-interface/` | Son WinForms sürümü. Web çekirdeğinin kaynağı ve eşitlik testinin referansı; **değiştirilmez**. |
| `legacy/reference/` | WinForms testlerinin okuduğu `test_vectors.json` kopyası (proje dosyası bu yolu bekler). |
| `reference/` | Bağımsız Python referans modeli ve test vektörleri. |
| `docs/` | [Sözleşme](docs/web_sozlesme.md), [ilerleme](docs/web_ilerleme.md), [ölçümler](docs/web_olcumler.md), [teknoloji soruları](docs/teknoloji_sorulari.md), test raporu, ders kılavuzu ([web-port-guide.pdf](docs/web-port-guide.pdf)). |

## Son WinForms sürümünü çalıştırma

Windows ve .NET 10 SDK gerekir. Deponun kökünde:

```
dotnet build legacy/updated-interface/RobotArmLab.sln
dotnet test legacy/updated-interface/RobotArmLab.sln
dotnet run --project legacy/updated-interface/RobotArmLab.Forms
```

Visual Studio ile: `legacy/updated-interface/RobotArmLab.sln`. Ayrıntılar: [legacy/updated-interface/README.md](legacy/updated-interface/README.md).
