# files

Parametre dosyası kaydet / yükle (kılavuz 7.7, Tablo 6 adım 6; RAL-TST WT.8).

- **Parametreleri kaydet:** o anki ayarlar `robotarm_parametreler_YYYY-AA-GG_ss-dd-sn.json` adıyla iner. Dosya, sözleşme
  2.1'deki `RobotArmParameters`'ın bütün alanlarıdır (SI, ondalık ayırıcı nokta) ve başta üç bilgi alanı taşır:
  `fileFormat` (`"robotarm-parametreler"`), `fileVersion` (`1`), `savedAt` (ISO 8601).
- **Parametreleri yükle:** seçilen dosyanın içeriği **olduğu gibi** `POST /api/simulation/validate`'e gider. Sayfa dosyayı
  ayrıştırmaz ve denetlemez (WEB.S.8). 200: panele sunucunun okuduğu ayarlar konur (eksik alanlar varsayılanla dolmuş,
  bilinmeyen alanlar atılmış). 400: sunucunun mesajları alan adıyla listelenir, panel değişmez. Sunucuya ulaşılamazsa
  dosya yüklenmez ve bu yazılır. Koşu sürerken yükleme kapalıdır.

Dosyalar: `FilePanel.tsx` (düğmeler ve sonuç), `parameterFile.ts` (dosya adı, içerik, sunucuya gönderme).
Testler: `tests/RobotArm.Api.Tests/Files/ParameterFileTests.cs` (kaydedilen dosya aynı koşuyu verir; elle bozulan dosya
alan adıyla reddedilir; okunamayan JSON'da hangi alanda ne beklendiği yazılır).

**Sorumlu:** Yavuz Selim
