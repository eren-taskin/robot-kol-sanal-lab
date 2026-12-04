# Web sürümü: ölçümler (WEB.D.4)

Kılavuz Tablo 6'daki denetimlerin sayıları ve onları ölçen kod. Adım 2 (WinForms ile eşitlik) Eren'in bölümüdür.

## Adım 4: hub, 30 s'lik koşu

> **Sahte motorla ölçüldü (4 Aralık 2026).** Tempo, yığın ve duraklama hub'ın işidir, motordan bağımsızdır; yine de
> gerçek motor bağlanınca aynı test yeniden koşulup bu tablo güncellenecek (Alper).

**Ölçen kod:** `tests/RobotArm.Api.Tests/Step4Tests.cs`. Sayfanın yaptığını yapan bir SignalR istemcisi
(`TestPage.cs`) `/hubs/simulation`'a WebSocket ile bağlanır, her yığını geliş anıyla kaydeder. Saat, `StartSimulation`
gönderilmeden hemen önce sıfırlanır. Ölçümden önce 0,3 s'lik bir ısınma koşusu yapılır (yeni açılan sunucuda ilk çağrı
JIT yüzünden ~0,15 s geç ulaşır; demodaki sunucu ısınmıştır).

```
dotnet test tests/RobotArm.Api.Tests --filter Category=Slow --logger "console;verbosity=detailed"
```

**Koşu:** varsayılan parametreler (kapalı çevrim, PS-STSMC, RK4, `stepS` 0,5 ms), `durationS` 30 s,
`outputIntervalS` 10 ms, `speedFactor` 1. Windows 11, .NET 10.0, bellekteki test sunucusu.

| Denetim | Sonuç | Beklenen (kılavuz) |
|---|---|---|
| kareler | 3001 kare, 429 yığın (428 × 7, 1 × 5); atlanan kare 0 | her kare |
| mesaj hızı | 14,30 yığın/s | yaklaşık 15 |
| tempo (duvar saati − yığının son karesinin zamanı) | en küçük 0,000 s, en büyük 0,017 s, ortalama 0,008 s (429 yığın) | 0,1 s'nin altında |
| başlatma | ilk yığın 0,076 s'de geldi (son karesi 0,060 s) | – |
| bütün koşu | 30,007 s | 30 s ± 0,1 s |
| duraklama (10. s'de, ~2 s) | duraklarken gelen yığın 0; duraklama 1,990 s | yığın gelmez |
| tempo, duraklamadan sonra | 1,991 – 2,013 s, ortalama 1,999 s (duraklama kadar büyüdü) | duraklama kadar büyür |
| bütün koşu, duraklamalı | 32,002 s = 30 s + 2,002 s | 30 s + duraklama |
| canlı girişler | `SetPayload` (15. s) ve `SetReference` (20. s) gönderildikten sonraki ilk yığında göründü | sonraki yığın |
| durdurma | `StopSimulation` döndükten sonra 0,5 s içinde gelen yığın 0, `SimulationComplete` yok (`HubTests.NothingArrivesAfterStop`) | hiçbiri |
| sekme kapama | bağlantı kapanınca motor bırakıldı, sunucudaki koşu sayısı 0, kare hesabı durdu (`HubTests.ClosingTheTabEndsTheRunOnTheServer`) | koşu biter |

**Gerçek sunucu ve tarayıcı istemcisiyle çapraz denetim:** `dotnet run --project src/RobotArm.Api` ile açılan sunucuya
sayfanın kullandığı `@microsoft/signalr` paketiyle (Node.js, WebSocket) bağlanıldı. 3 s'lik koşu: 301 kare, 43 yığın,
bütün koşu 3,001 s, tempo farkı 0,001 – 0,017 s; geçersiz `SetPayload(0.9)` mesaj listesiyle reddedildi, geçerli
`SetPayload(0.25)` karelerde göründü.

**Neden böyle:** Döngü beklemeyi "her yığından sonra 66 ms bekle" diye değil, "n. kare başlangıçtan n · 10 ms sonra
gider" diye hesaplar (`Hubs/Pace.cs`). Windows'ta bir bekleme saatin bir sonraki tıkında (~15,6 ms) biter; tempo
farkının en büyüğü bu yüzden ~0,017 s'dir ama birikmez: geç biten bekleme bir sonrakinde emilir.
