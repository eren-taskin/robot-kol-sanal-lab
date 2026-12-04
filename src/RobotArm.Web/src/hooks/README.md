# hooks

`useSimulationConnection`: hub ile konuşan tek yer. Bağlantı bir `useEffect` içinde kurulur, temizlemede kapanır; kopan
bağlantı kendiliğinden yeniden kurulur (sunucu sonradan açılırsa da). `FrameBatch`, `SimulationComplete`,
`SimulationError` dinlenir; işleyiciler değer döndürmez. `SetReference`, `SetPayload` ve `SetSpeed`'in döndürdüğü mesaj
listesi gösterilir, koşuyu hata durumuna geçirmez.

`useFrameBuffer`: kareler React state'te değil, `useRef` tamponundadır; tavanı 60 s'lik kare (10 ms'de 6001). Ekran en
çok her animasyon karesinde bir güncellenir; grafikler saniyede en çok 10 kez çizilir (kılavuz 7.4).

**Sorumlu:** Hasan Ata
