# Genişletilmiş karşılaştırma: PS-STSMC ve diğer kontrolcüler

Bu belge PS-STSMC'yi Karşılaştır sayfasındaki bütün kontrolcülerle, çarpışmasız görev yollarıyla ve beş deney grubunda
karşılaştırır. `docs/ps_stsmc_sonuclari.md`'deki 12 deneyi genişletir. Bütün sayılar ürünün kendi koşularından
(`LabSession`) gelir. Ham veriler `docs/karsilastirma_genis.csv` dosyasındadır, satır başına bir koşu.

## Kurulum

- **Kontrolcüler:** PID, CT, STSMC, FF-STSMC, PD+G, PS-STSMC bulanık kapalı ve PS-STSMC bulanık açık. B grubunda
  ayrıca PS-STSMC'nin kestirimi en büyük yükten (m̂(0) = m_max = 0,5 kg) başlayan iki satırı vardır.
- **Yük bilgisi:** "Görevden yük bilgisi (yalnız test)" ayarı bütün koşularda kapalıdır. Kontrolcüler taşınan
  nesnenin kütlesini bilmez. Oracle satırı kullanılmadı.
- **Çözücü ve varsayılanlar:** RK4, 0,5 ms; Ts = 2 ms; kusursuz algılayıcı; Dünya. E ve D grupları bunları değiştirir.
- **Referans hareket:** q0 = [0, −0,6, 0,3, 0,6] rad, 2 s'lik beşinci derece eğriyle [0,5, −0,2, 0,2, 0,8] rad'a,
  koşu 3 s.
- **Görevler:** varsayılan ayarlar, q0 = 0, koşu süresi plan süresi + 1 s (hızlı çubuktaki gibi). A→B taşıma bir tam
  tur yapar (A→B→A) ve bloğu yeniden kavrarken biter.
- **B grubunda "kol / model":** referans harekette kolun ucundaki yük ve kontrolcünün tahmini yükü. A→B taşımada
  taşınan bloğun kütlesi ve kontrolcünün tahmini yükü; kol yüksüz başlar, yükü yalnız bloktur.
- **Model hatası (C grubu):** kontrolcünün modelinde uzuv kütleleri ve eylemsizlikleri %20 fazla ya da az, sürtünme
  katsayıları (Coulomb ve viskoz) yarısı ya da iki katı. Tesis değişmez. Referans harekette kol 0,3 / model 0,3, yani
  yük doğru. A→B'de 0,1 kg blok, model 0. Bunun için `ClosedLoopSettings`'e iki deney çarpanı eklendi (varsayılan 1,
  ürünün davranışı değişmez). Çarpanlar PS-STSMC dahil bütün modelli kontrolcülere uygulanır.
- **Algılayıcı (E grubu):** kodlayıcı 4096 sayım/tur ve 1 ya da 3 mrad Gauss gürültüsü (tohum 1), ya da kusursuz
  algılayıcıyla Ts = 4 ms. Referans harekette kol 0,3 / model 0, A→B'de 0,1 kg blok.
- **Reçel paketleme:** ≈ 44 s sürüyor (30 s'den uzun, onaylandı). A grubunda 0,1 ve 0,3 kg kavanozla, D grubunda
  0,1 kg kavanozla koşuldu. Bu satırlar `RAL_EXPERIMENT_LONG=1` ile eklenir.

## Ölçütler

| Ölçüt | Tanım |
|---|---|
| Durma | Koşuyu durduran olayın anı ve nedeni (eklem sınırı, takım noktasının zemine çarpması). ⛔ ile işaretli. |
| Çarpışma | Canlı çarpışma denetiminin (10 ms'de bir) çarpışma başlattığı ayrı anların sayısı ve ilki. ⚠ ile işaretli. Taşınan nesnenin oturduğu yüzeye 3 mm'ye kadar basması değme sayılır. |
| Görev | Görev tamamlandı mı (RAL.IT.29'daki ölçütler): A→B'de blok B'ye gidip A'ya döner, kutuda blok kutuda durur, kulede 3 blok devrilmeden dizilir, baskette sayı, kapıda bir döngü, çizim biter. Duran koşu bitmemiş sayılır. |
| En büyük eklem hatası | max_t max_i \|q_ref,i − q_i\|, rad |
| Son tutucu hatası | Son örnekte takım noktasının referanstan uzaklığı, mm |
| Görev ölçütü | Yaklaşmadan sonraki (görevlerde 2 s'den, çemberde 4 s'den sonraki) en büyük tutucu hatası, mm. Koşu bu andan önce durduysa "—". |
| Ort. \|Δτ\| | Σ_k Σ_i \|τ_i(k) − τ_i(k−1)\| / (4·N), N denetim örneği sayısı, N·m (titreşim göstergesi) |
| Σ τ²·dt | ∫ Σ τ_i² dt, uygulanan tork, N²·m²·s (kontrol eforu) |
| Sınırda | Herhangi bir eklemin tork komutunun ±4,1 N·m'de kaldığı süre, s |
| m̂ %5 | PS-STSMC: m̂'nin gerçek yükün %5 bandına kalıcı girme süresi, s. Bant, gerçek yükün en büyüğü ile m̂(0)'ın büyüğünün %5'i. m̂(0) baştan bandın dışındaysa t = 0'dan, değilse gerçek yükün ilk değiştiği andan (ilk kavrama) ölçülür. m̂'nin bandın içine girip gerçek yük yeniden değişene dek çıkmadığı ilk an alınır. "—": m̂ baştan doğruydu ve yük hiç değişmedi, ya da m̂ hiç girmedi. |
| Son m̂ | PS-STSMC: son örnekteki m̂, kg. A→B taşıma koşusu bloğu yeniden kavradıktan hemen sonra bittiği için oradaki son m̂ kavrama sonrası geçici değerdir. |

Tablolarda her sütunda, durmayan ve görevi bitiren koşular arasındaki en küçük değer kalındır.

<!-- TABLOLAR BAŞI (deney kodu yazar; elle değiştirmeyin) -->

### A · görevler

**A→B taşıma (0,1 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,060 | 6,04 | 6,39 | 0,00015 | 8,16 | 0 | — | — |
| CT | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,031 | **1,39** | 2,75 | 0,00014 | 8,16 | 0 | — | — |
| STSMC | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,038 | 5,99 | 7,56 | 0,00469 | 8,16 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | **0,012** | 1,80 | **2,40** | 0,00391 | **8,15** | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,032 | 7,16 | 8,83 | **0,00014** | 8,21 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,029 | 5,13 | 5,46 | 0,00815 | 8,16 | 0 | 0,418 | 0,160 |
| PS-STSMC, bulanık açık | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,029 | 5,06 | 5,41 | 0,00225 | 8,16 | 0 | 0,400 | 0,160 |

**Kutuya bırakma (0,1 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,08 s) | tamam (kutuda!) | 0,060 | 0,00174 | 11,7 | 0,00022 | 3,37 | 0 | — | — |
| CT | yok | yok | tamam (kutuda!) | 0,111 | 4,92E-10 | 14,1 | **0,00018** | **3,32** | 0 | — | — |
| STSMC | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,08 s) | tamam (kutuda!) | 0,161 | 0,020 | 20,7 | 0,00520 | 3,36 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (kutuda!) | 0,082 | 0,011 | 10,2 | 0,00383 | 3,36 | 0 | — | — |
| PD+G | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,08 s) | tamam (kutuda!) | 0,052 | **3,65E-12** | 15,5 | 0,00019 | 3,37 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (kutuda!) | 0,029 | 0,012 | 5,46 | 0,00761 | 3,37 | 0 | 0,418 | 4,67E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (kutuda!) | **0,028** | 0,00058 | **5,30** | 0,00202 | 3,36 | 0 | 0,400 | 3,93E-5 |

**Engelden kaçınma (0,1 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,08 s) | tamam (masada, B alanında) | 0,060 | 0,011 | 6,40 | 0,00019 | 5,30 | 0 | — | — |
| CT | yok | yok | tamam (masada, B alanında) | 0,105 | **1,21E-7** | 13,3 | 0,00017 | **5,22** | 0 | — | — |
| STSMC | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,08 s) | tamam (masada, B alanında) | 0,088 | 0,019 | 10,5 | 0,00364 | 5,29 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (masada, B alanında) | **0,012** | 0,017 | **2,40** | 0,00352 | 5,28 | 0 | — | — |
| PD+G | yok | ⚠ 2 · ilk taşınan blok ↔ masa (3,08 s) | tamam (masada, B alanında) | 0,049 | 5,97E-7 | 14,1 | **0,00017** | 5,30 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (masada, B alanında) | 0,029 | 0,00210 | 5,46 | 0,00851 | 5,28 | 0 | 0,418 | 1,19E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (masada, B alanında) | 0,028 | 0,00034 | 5,30 | 0,00198 | 5,28 | 0 | 0,400 | 3,62E-5 |

**Üst üste dizme (0,1 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,09 s) | tamam (kulede 3/3 blok) | 0,060 | 0,00937 | 4,79 | 0,00011 | 8,05 | 0 | — | — |
| CT | yok | yok | tamam (kulede 3/3 blok) | 0,031 | **6,34E-8** | **2,82** | 9,75E-5 | 8,06 | 0 | — | — |
| STSMC | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,08 s) | tamam (kulede 3/3 blok) | 0,035 | 0,019 | 7,00 | 0,00396 | 8,05 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (kulede 3/3 blok) | **0,020** | 0,014 | 3,29 | 0,00318 | 8,05 | 0 | — | — |
| PD+G | yok | ⚠ 6 · ilk taşınan blok ↔ masa (3,10 s) | tamam (kulede 3/3 blok) | 0,026 | 4,41E-7 | 6,90 | **9,39E-5** | **8,04** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (kulede 3/3 blok) | 0,026 | 0,00158 | 4,94 | 0,00744 | 8,06 | 0 | 0,388 | 2,44E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (kulede 3/3 blok) | 0,026 | 0,00040 | 4,88 | 0,00191 | 8,06 | 0 | 0,392 | 5,76E-5 |

**Reçel paketleme (0,1 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (kolide 4/4 kavanoz) | 0,060 | 0,057 | 5,81 | 0,00017 | 15,4 | 0 | — | — |
| CT | yok | yok | tamam (kolide 4/4 kavanoz) | 0,027 | 3,66E-7 | **2,56** | **0,00015** | 15,4 | 0 | — | — |
| STSMC | yok | yok | tamam (kolide 4/4 kavanoz) | 0,046 | 0,019 | 8,55 | 0,00397 | 15,3 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (kolide 4/4 kavanoz) | **0,020** | 0,017 | 3,46 | 0,00354 | **15,3** | 0 | — | — |
| PD+G | yok | ⚠ 4 · ilk taşınan kavanoz ↔ bant (4,92 s) | tamam (kolide 4/4 kavanoz) | 0,035 | **2,99E-8** | 8,34 | 0,00015 | 15,5 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (kolide 4/4 kavanoz) | 0,053 | 0,00181 | 8,93 | 0,00660 | 15,4 | 0 | 0,596 | 2,37E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (kolide 4/4 kavanoz) | 0,055 | 0,00059 | 9,27 | 0,00217 | 15,4 | 0 | 0,594 | 6,73E-5 |

**A→B taşıma (0,3 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,069 | 19,7 | 19,9 | 0,00029 | 15,4 | 0 | — | — |
| CT | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,11 s) | tamam (B'ye gitti, A'ya döndü) | 0,086 | **4,62** | **8,08** | **0,00024** | 15,6 | 0 | — | — |
| STSMC | ⛔ 3,18 s, Takım noktası zemine çarptı (t = 3,180 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,303 | 31,6 | 31,6 | 0,00462 | 1,15 | 0 | — | — |
| FF-STSMC | ⛔ 4,44 s, Eklem 4 sınırını aştı (t = 4,438 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,05 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,494 | 21,1 | 73,2 | 0,00361 | 2,26 | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,05 s) | tamam (B'ye gitti, A'ya döndü) | 0,086 | 21,9 | 22,7 | 0,00026 | **15,3** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | **0,060** | 5,21 | 9,17 | 0,017 | 15,6 | 0 | 0,568 | 0,495 |
| PS-STSMC, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,062 | 5,12 | 9,52 | 0,00558 | 15,6 | 0 | 0,560 | 0,495 |

**Kutuya bırakma (0,3 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | tamam (kutuda!) | 0,108 | 0,00119 | 37,9 | 0,00036 | 6,90 | 0 | — | — |
| CT | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,11 s) | tamam (kutuda!) | 0,251 | 1,05E-9 | 34,5 | **0,00026** | **6,45** | 0 | — | — |
| STSMC | ⛔ 3,18 s, Takım noktası zemine çarptı (t = 3,180 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | **bitmedi** (durdu; bırakılmadı) | 0,303 | 31,6 | 31,6 | 0,00462 | 1,15 | 0 | — | — |
| FF-STSMC | ⛔ 4,44 s, Eklem 4 sınırını aştı (t = 4,438 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,05 s) | **bitmedi** (durdu; bırakılmadı) | 0,494 | 21,1 | 73,2 | 0,00361 | 2,26 | 0 | — | — |
| PD+G | yok | ⚠ 2 · ilk taşınan blok ↔ masa (3,05 s) | tamam (kutuda!) | 0,108 | **3,64E-12** | 39,1 | 0,00030 | 6,66 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | tamam (kutuda!) | **0,060** | 0,012 | **9,17** | 0,015 | 7,01 | 0 | 0,568 | 4,67E-5 |
| PS-STSMC, bulanık açık | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | tamam (kutuda!) | 0,060 | 0,00041 | 9,19 | 0,00543 | 7,01 | 0 | 0,560 | 3,18E-5 |

**Engelden kaçınma (0,3 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | tamam (masada, B alanında) | 0,068 | 0,010 | 20,0 | 0,00030 | 10,9 | 0 | — | — |
| CT | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,11 s) | tamam (masada, B alanında) | 0,230 | **4,31E-7** | 32,2 | **0,00025** | **10,2** | 0 | — | — |
| STSMC | ⛔ 3,18 s, Takım noktası zemine çarptı (t = 3,180 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | **bitmedi** (durdu; tutucuda) | 0,303 | 31,6 | 31,6 | 0,00462 | 1,15 | 0 | — | — |
| FF-STSMC | ⛔ 4,44 s, Eklem 4 sınırını aştı (t = 4,438 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,05 s) | **bitmedi** (durdu; tutucuda) | 0,494 | 21,1 | 73,2 | 0,00361 | 2,26 | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,05 s) | tamam (masada, B alanında) | 0,101 | 5,97E-7 | 36,8 | 0,00026 | 10,5 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | tamam (masada, B alanında) | **0,060** | 0,00210 | **9,17** | 0,018 | 10,9 | 0 | 0,568 | 1,19E-5 |
| PS-STSMC, bulanık açık | yok | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | tamam (masada, B alanında) | 0,060 | 0,00028 | 9,19 | 0,00487 | 10,9 | 0 | 0,560 | 6,01E-5 |

**Üst üste dizme (0,3 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (kulede 3/3 blok) | **0,060** | 0,00804 | 15,1 | 0,00019 | 15,4 | 0 | — | — |
| CT | yok | ⚠ 6 · ilk taşınan blok ↔ masa (3,11 s) | tamam (kulede 3/3 blok) | 0,088 | **1,49E-7** | **8,26** | **0,00016** | 15,6 | 0 | — | — |
| STSMC | ⛔ 3,19 s, Takım noktası zemine çarptı (t = 3,190 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | **bitmedi** (durdu; kulede 0/3 blok · 1. blok tutucuda) | 0,325 | 31,7 | 31,7 | 0,00586 | 0,836 | 0 | — | — |
| FF-STSMC | ⛔ 4,42 s, Takım noktası zemine çarptı (t = 4,421 s). | ⚠ 2 · ilk taşınan blok ↔ masa (3,05 s) | **bitmedi** (durdu; kulede 0/3 blok · 1. blok tutucuda) | 0,749 | 91,3 | 91,3 | 0,00350 | 1,85 | 0 | — | — |
| PD+G | yok | ⚠ 6 · ilk taşınan blok ↔ masa (3,05 s) | tamam (kulede 3/3 blok) | 0,068 | 4,41E-7 | 17,4 | 0,00017 | **14,9** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,05 s) | tamam (kulede 3/3 blok) | 0,061 | 0,00158 | 9,71 | 0,016 | 15,6 | 0 | 0,578 | 2,44E-5 |
| PS-STSMC, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (kulede 3/3 blok) | 0,064 | 0,00046 | 10,2 | 0,00488 | 15,6 | 0 | 0,580 | 6,72E-5 |

**Reçel paketleme (0,3 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 4 · ilk taşınan kavanoz ↔ masa (4,39 s) | tamam (kolide 4/4 kavanoz) | **0,070** | 0,057 | 19,0 | 0,00028 | **27,3** | 0 | — | — |
| CT | yok | ⚠ 4 · ilk taşınan kavanoz ↔ bant (4,88 s) | tamam (kolide 4/4 kavanoz) | 0,107 | 3,66E-7 | **9,79** | **0,00023** | 27,6 | 0 | — | — |
| STSMC | ⛔ 5,37 s, Eklem 4 sınırını aştı (t = 5,374 s). | ⚠ 1 · ilk taşınan kavanoz ↔ masa (4,37 s) | **bitmedi** (durdu; kolide 0/4 kavanoz) | 0,511 | 26,1 | 75,2 | 0,00337 | 2,67 | 0 | — | — |
| FF-STSMC | ⛔ 5,71 s, Takım noktası zemine çarptı (t = 5,705 s). | ⚠ 1 · ilk taşınan kavanoz ↔ masa (4,39 s) | **bitmedi** (durdu; kolide 0/4 kavanoz) | 1,74 | 223 | 223 | 0,00413 | 2,38 | 0 | — | — |
| PD+G | yok | ⚠ 8 · ilk taşınan kavanoz ↔ masa (4,39 s) | tamam (kolide 4/4 kavanoz) | 0,090 | **2,99E-8** | 22,2 | 0,00025 | 27,5 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 4 · ilk taşınan kavanoz ↔ masa (4,39 s) | tamam (kolide 4/4 kavanoz) | 0,087 | 0,00181 | 13,0 | 0,013 | 27,5 | 0 | 0,638 | 2,37E-5 |
| PS-STSMC, bulanık açık | yok | ⚠ 4 · ilk taşınan kavanoz ↔ masa (4,38 s) | tamam (kolide 4/4 kavanoz) | 0,090 | 0,00077 | 13,4 | 0,00461 | 27,5 | 0 | 0,628 | 6,05E-5 |

**Basket (top 0,03 kg)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | **bitmedi** (Kaçtı) | 0,283 | 4,76E-7 | 117 | 0,00079 | 4,38 | 0 | — | — |
| CT | yok | yok | tamam (Basket! · çembere çarptı) | **0,083** | **3,00E-11** | 10,5 | **0,00062** | **3,91** | 0 | — | — |
| STSMC | yok | yok | tamam (Basket! · çembere çarptı · kola çarptı) | 0,235 | 0,024 | 26,9 | 0,010 | 3,92 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (Basket!) | 0,085 | 0,016 | 11,3 | 0,00519 | 3,91 | 0 | — | — |
| PD+G | yok | yok | **bitmedi** (Kaçtı · çembere çarptı · kola çarptı) | 0,135 | 1,78E-12 | 81,1 | 0,00069 | 4,13 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (Basket!) | 0,090 | 0,017 | **1,38** | 0,012 | 3,92 | 0 | 2,59 | 0,00015 |
| PS-STSMC, bulanık açık | yok | yok | tamam (Basket!) | 0,092 | 0,00305 | 1,63 | 0,00267 | 3,91 | 0 | 2,58 | 3,51E-5 |

**Restoran kapısı (2 müşteri)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (1 döngü) | 0,061 | 0,022 | 5,07 | 0,00015 | **2,56** | 0 | — | — |
| CT | yok | yok | tamam (1 döngü) | 0,014 | 5,35E-8 | 2,13 | 0,00014 | 2,57 | 0 | — | — |
| STSMC | yok | yok | tamam (1 döngü) | 0,00016 | 0,011 | 0,024 | 0,00521 | 2,56 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (1 döngü) | 0,00016 | 0,00895 | 0,023 | 0,00536 | 2,56 | 0 | — | — |
| PD+G | yok | yok | tamam (1 döngü) | 0,014 | **1,12E-8** | 2,61 | **0,00013** | 2,57 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (1 döngü) | 0,00014 | 0,017 | 0,017 | 0,00616 | 2,56 | 0 | — | 9,60E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (1 döngü) | **3,47E-5** | 0,00111 | **0,00468** | 0,00112 | 2,56 | 0 | — | 3,68E-5 |

**Çember (yüksüz)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,060 | 1,83 | 2,39 | 0,00014 | 1,79 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 2,78E-5 | **0,00048** | **0,00208** | 0,00012 | **1,78** | 0 | — | — |
| STSMC | yok | yok | tamam (hareket bitti) | 0,00014 | 0,013 | 0,014 | 0,00346 | 1,78 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (hareket bitti) | 0,00015 | 0,011 | 0,014 | 0,00209 | 1,78 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,013 | 1,62 | 1,71 | **0,00012** | 1,78 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,00015 | 0,00337 | 0,023 | 0,00369 | 1,78 | 0 | — | 3,67E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | **2,25E-5** | 0,00069 | 0,00292 | 0,00090 | 1,78 | 0 | — | 6,39E-5 |

**Çizim ("ITU")**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (bitti) | 0,060 | 0,185 | 2,88 | 0,00028 | 4,31 | 0 | — | — |
| CT | yok | yok | tamam (bitti) | **2,91E-5** | **3,25E-6** | **0,00475** | 0,00027 | **4,29** | 0 | — | — |
| STSMC | yok | yok | tamam (bitti) | 0,00014 | 0,021 | 0,024 | 0,00581 | 4,29 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (bitti) | 0,00015 | 0,019 | 0,023 | 0,00493 | 4,29 | 0 | — | — |
| PD+G | yok | yok | tamam (bitti) | 0,018 | 2,66E-5 | 1,99 | **0,00026** | 4,29 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (bitti) | 0,00015 | 0,015 | 0,021 | 0,00453 | 4,29 | 0 | — | 0,00014 |
| PS-STSMC, bulanık açık | yok | yok | tamam (bitti) | 6,26E-5 | 0,00150 | 0,011 | 0,00117 | 4,29 | 0 | — | 2,41E-5 |

### B · yük belirsizliği

**Referans hareket, kol 0,3 / model 0,0**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,198 | 0,190 | 0,00108 | 5,72 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,447 | 31,2 | **0,00052** | **4,62** | 0 | — | — |
| STSMC | ⛔ 1,44 s, Eklem 4 sınırını aştı (t = 1,441 s). | yok | **bitmedi** (durdu) | 2,48 | 286 | 0,00283 | 1,41 | 0 | — | — |
| FF-STSMC | ⛔ 1,74 s, Eklem 3 sınırını aştı (t = 1,738 s). | yok | **bitmedi** (durdu) | 1,70 | 145 | 0,00174 | 3,02 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,198 | 46,7 | 0,00070 | 4,97 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,107 | 0,022 | 0,067 | 5,75 | 0 | 0,301 | 0,301 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,111 | 0,00116 | 0,010 | 5,74 | 0 | 0,301 | 0,300 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | yok | tamam (hareket bitti) | **0,00185** | 0,022 | 0,069 | 5,61 | 0 | 0,195 | 0,301 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | yok | tamam (hareket bitti) | 0,00224 | **0,00022** | 0,012 | 5,59 | 0 | 0,195 | 0,300 |

**A→B taşıma, blok 0,3 / model 0,0**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,069 | 19,7 | 19,9 | 0,00029 | 15,4 | 0 | — | — |
| CT | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,11 s) | tamam (B'ye gitti, A'ya döndü) | 0,086 | **4,62** | **8,08** | **0,00024** | 15,6 | 0 | — | — |
| STSMC | ⛔ 3,18 s, Takım noktası zemine çarptı (t = 3,180 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,303 | 31,6 | 31,6 | 0,00462 | 1,15 | 0 | — | — |
| FF-STSMC | ⛔ 4,44 s, Eklem 4 sınırını aştı (t = 4,438 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,05 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,494 | 21,1 | 73,2 | 0,00361 | 2,26 | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,05 s) | tamam (B'ye gitti, A'ya döndü) | 0,086 | 21,9 | 22,7 | 0,00026 | **15,3** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | **0,060** | 5,21 | 9,17 | 0,017 | 15,6 | 0 | 0,568 | 0,495 |
| PS-STSMC, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,062 | 5,12 | 9,52 | 0,00558 | 15,6 | 0 | 0,560 | 0,495 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,060 | 5,21 | 9,17 | 0,018 | 15,6 | 0 | 0,307 | 0,495 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,062 | 5,23 | 9,53 | 0,00692 | 15,6 | 0 | 0,307 | 0,494 |

**Referans hareket, kol 0,0 / model 0,3**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,048 | 0,231 | **0,00019** | 0,598 | 0 | — | — |
| CT | ⛔ 0,481 s, Eklem 3 sınırını aştı (t = 0,481 s). | yok | **bitmedi** (durdu) | 1,11 | 136 | 7,82 | 30,9 | 0,479 | — | — |
| STSMC | yok | yok | tamam (hareket bitti) | 0,024 | 1,29 | 0,466 | 1,55 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (hareket bitti) | 0,054 | 1,55 | 0,651 | 2,43 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,196 | 68,2 | 0,00083 | **0,529** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | **0,023** | 0,00385 | 0,00813 | 0,591 | 0 | 0,297 | 4,60E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,025 | **0,00079** | 0,00463 | 0,591 | 0 | 0,297 | 2,81E-5 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,069 | 0,00391 | 0,040 | 0,862 | 0 | 0,295 | 4,38E-5 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | yok | tamam (hareket bitti) | 0,025 | 0,00288 | 0,010 | 0,602 | 0 | 0,301 | 2,99E-5 |

**A→B taşıma, blok 0,0 / model 0,3**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,060 | 0,656 | 1,32 | **0,00010** | 5,68 | 0 | — | — |
| CT | ⛔ 0,529 s, Takım noktası zemine çarptı (t = 0,529 s). | ⚠ 2 · ilk sol parmak ↔ masa (0,420 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,972 | 168 | — | 7,68 | 33,9 | 0,527 | — | — |
| STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,048 | 2,10 | 5,03 | 0,279 | 8,03 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,048 | 0,585 | 2,96 | 0,369 | 9,91 | 0 | — | — |
| PD+G | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,203 | 30,9 | 31,2 | 0,00023 | **5,10** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (B'ye gitti, A'ya döndü) | **0,044** | 0,00211 | 0,020 | 0,00398 | 5,67 | 0 | 0,303 | 1,37E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,048 | **0,00068** | 0,00354 | 0,00156 | 5,67 | 0 | 0,303 | 1,18E-5 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,045 | 0,00211 | 0,020 | 0,00511 | 5,69 | 0 | 0,307 | 1,37E-5 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,052 | 0,00103 | **0,00333** | 0,00234 | 5,68 | 0 | 0,307 | 4,49E-5 |

**Referans hareket, kol 0,5 / model 0,0**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,278 | 0,175 | 0,00206 | 12,1 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,664 | 44,1 | **0,00079** | **8,54** | 0 | — | — |
| STSMC | ⛔ 0,372 s, Takım noktası zemine çarptı (t = 0,372 s). | ⚠ 1 · ilk sol parmak ↔ masa (0,300 s) | **bitmedi** (durdu) | 0,763 | 205 | 0,00448 | 0,750 | 0 | — | — |
| FF-STSMC | ⛔ 0,792 s, Eklem 4 sınırını aştı (t = 0,792 s). | yok | **bitmedi** (durdu) | 1,31 | 91,9 | 0,00376 | 1,72 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,303 | 68,5 | 0,00117 | 9,19 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,123 | 0,00837 | 0,093 | 12,2 | 0,00200 | 0,257 | 0,500 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,127 | **0,00105** | 0,014 | 12,2 | 0,00200 | 0,261 | 0,500 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,00014 | 0,021 | 0,082 | 11,9 | 0 | — | 0,500 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | yok | tamam (hareket bitti) | **1,38E-5** | 0,00324 | 0,013 | 11,8 | 0 | — | 0,500 |

**A→B taşıma, blok 0,5 / model 0,0**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,118 | 31,8 | 33,7 | 0,00046 | **25,5** | 0 | — | — |
| CT | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,07 s) | tamam (B'ye gitti, A'ya döndü) | 0,135 | 8,11 | **13,3** | **0,00035** | 26,3 | 0 | — | — |
| STSMC | ⛔ 3,13 s, Takım noktası zemine çarptı (t = 3,127 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,338 | 31,2 | 31,2 | 0,00473 | 1,12 | 0 | — | — |
| FF-STSMC | ⛔ 3,15 s, Takım noktası zemine çarptı (t = 3,153 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,248 | 31,9 | 31,9 | 0,00435 | 1,21 | 0 | — | — |
| PD+G | ⛔ 3,21 s, Takım noktası zemine çarptı (t = 3,210 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,125 | 35,2 | 35,2 | 0,00048 | 1,40 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | **0,108** | 6,51 | 16,6 | 0,032 | 26,4 | 0 | 0,356 | 0,500 |
| PS-STSMC, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,111 | 7,38 | 17,1 | 0,014 | 26,4 | 0 | 0,356 | 0,500 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,108 | 6,51 | 16,6 | 0,034 | 26,4 | 0 | 0,307 | 0,500 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,111 | **5,24** | 17,0 | 0,015 | 26,4 | 0 | 0,307 | 0,500 |

**Referans hareket, kol 0,0 / model 0,5**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,048 | 0,231 | **0,00019** | 0,598 | 0 | — | — |
| CT | ⛔ 0,281 s, Eklem 3 sınırını aştı (t = 0,281 s). | yok | **bitmedi** (durdu) | 1,10 | 124 | 7,85 | 18,1 | 0,279 | — | — |
| STSMC | yok | yok | tamam (hareket bitti) | 0,230 | 19,3 | 2,24 | 24,0 | 0 | — | — |
| FF-STSMC | ⛔ 0,545 s, Eklem 3 sınırını aştı (t = 0,545 s). | ⚠ 1 · ilk sol parmak ↔ masa (0,530 s) | **bitmedi** (durdu) | 1,12 | 177 | 3,29 | 12,9 | 0,255 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,319 | 118 | 0,00133 | **0,492** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,069 | 0,00391 | 0,040 | 0,862 | 0 | 0,295 | 4,38E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | **0,025** | **0,00288** | 0,010 | 0,602 | 0 | 0,301 | 2,99E-5 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,069 | 0,00391 | 0,040 | 0,862 | 0 | 0,295 | 4,38E-5 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | yok | tamam (hareket bitti) | **0,025** | **0,00288** | 0,010 | 0,602 | 0 | 0,301 | 2,99E-5 |

**A→B taşıma, blok 0,0 / model 0,5**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,060 | 0,656 | 1,32 | **0,00010** | 5,68 | 0 | — | — |
| CT | ⛔ 0,501 s, Takım noktası zemine çarptı (t = 0,501 s). | ⚠ 2 · ilk sol parmak ↔ masa (0,340 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 1,28 | 171 | — | 7,80 | 32,6 | 0,499 | — | — |
| STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,191 | 22,0 | 22,9 | 1,48 | 74,8 | 0,104 | — | — |
| FF-STSMC | ⛔ 0,868 s, Takım noktası zemine çarptı (t = 0,868 s). | ⚠ 1 · ilk sol parmak ↔ masa (0,840 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,887 | 149 | — | 3,31 | 17,9 | 0,198 | — | — |
| PD+G | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,328 | 66,1 | 66,8 | 0,00034 | **4,68** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (B'ye gitti, A'ya döndü) | **0,045** | 0,00211 | 0,020 | 0,00511 | 5,69 | 0 | 0,307 | 1,37E-5 |
| PS-STSMC, bulanık açık | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,052 | **0,00103** | **0,00333** | 0,00234 | 5,68 | 0 | 0,307 | 4,49E-5 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | yok | tamam (B'ye gitti, A'ya döndü) | **0,045** | 0,00211 | 0,020 | 0,00511 | 5,69 | 0 | 0,307 | 1,37E-5 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,052 | **0,00103** | **0,00333** | 0,00234 | 5,68 | 0 | 0,307 | 4,49E-5 |

**Referans hareket, kol 0,3 / model 0,3**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,198 | 0,190 | 0,00108 | 5,72 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | **2,20E-6** | **3,57E-6** | **0,00045** | **5,59** | 0 | — | — |
| STSMC | yok | yok | tamam (hareket bitti) | 0,00014 | 0,013 | 0,033 | 5,59 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (hareket bitti) | 0,00014 | 0,013 | 0,033 | 5,59 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,012 | 0,00021 | 0,00046 | 5,59 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,00013 | 0,019 | 0,053 | 5,60 | 0 | — | 0,301 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 1,55E-5 | 0,00030 | 0,00840 | 5,59 | 0 | — | 0,300 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,00185 | 0,022 | 0,069 | 5,61 | 0 | 0,195 | 0,301 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | yok | tamam (hareket bitti) | 0,00224 | 0,00022 | 0,012 | 5,59 | 0 | 0,195 | 0,300 |

**A→B taşıma, blok 0,3 / model 0,3**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,069 | 19,7 | 19,9 | **0,00029** | 15,4 | 0 | — | — |
| CT | ⛔ 0,529 s, Takım noktası zemine çarptı (t = 0,529 s). | ⚠ 2 · ilk sol parmak ↔ masa (0,420 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,972 | 168 | — | 7,68 | 33,9 | 0,527 | — | — |
| STSMC | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,05 s) | tamam (B'ye gitti, A'ya döndü) | 0,063 | 9,04 | 12,1 | 0,160 | 16,8 | 0 | — | — |
| FF-STSMC | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,06 s) | tamam (B'ye gitti, A'ya döndü) | **0,048** | 6,10 | **7,57** | 0,199 | 17,7 | 0 | — | — |
| PD+G | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,203 | **2,12** | 30,8 | 0,00042 | **15,2** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,060 | 5,21 | 9,17 | 0,017 | 15,6 | 0 | 0,303 | 0,495 |
| PS-STSMC, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,062 | 4,75 | 9,52 | 0,00615 | 15,6 | 0 | 0,303 | 0,497 |
| PS-STSMC, m̂(0) = m_max, bulanık kapalı | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,060 | 5,21 | 9,17 | 0,018 | 15,6 | 0 | 0,307 | 0,495 |
| PS-STSMC, m̂(0) = m_max, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,062 | 5,23 | 9,53 | 0,00692 | 15,6 | 0 | 0,307 | 0,494 |

### C · model hatası

**Referans hareket (kol 0,3 / model 0,3), kütleler +%20**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,198 | 0,190 | 0,00108 | 5,72 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,012 | 0,326 | **0,00049** | **5,58** | 0 | — | — |
| STSMC | yok | yok | tamam (hareket bitti) | 0,00490 | 0,012 | 0,052 | 5,60 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (hareket bitti) | **0,00337** | 0,012 | 0,060 | 5,60 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,018 | 5,29 | 0,00050 | 5,63 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,00771 | 0,00377 | 0,046 | 5,60 | 0 | — | 0,270 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,00808 | **0,00011** | 0,011 | 5,59 | 0 | — | 0,269 |

**A→B taşıma (0,1 kg), kütleler +%20**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,060 | 6,04 | 6,39 | 0,00015 | 8,16 | 0 | — | — |
| CT | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,020 | **0,407** | **1,51** | 0,00015 | 8,16 | 0 | — | — |
| STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,021 | 0,536 | 4,05 | 0,00751 | 8,16 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | **0,00933** | 0,732 | 1,81 | 0,00697 | 8,15 | 0 | — | — |
| PD+G | yok | ⚠ 4 · ilk taşınan blok ↔ masa (3,35 s) | tamam (B'ye gitti, A'ya döndü) | 0,025 | 3,04 | 4,83 | **0,00015** | **8,13** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,09 s) | tamam (B'ye gitti, A'ya döndü) | 0,027 | 2,25 | 4,81 | 0,00813 | 8,16 | 0 | — | 0,152 |
| PS-STSMC, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,09 s) | tamam (B'ye gitti, A'ya döndü) | 0,028 | 2,48 | 5,01 | 0,00228 | 8,16 | 0 | — | 0,159 |

**Referans hareket (kol 0,3 / model 0,3), kütleler −%20**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,198 | 0,190 | 0,00108 | 5,72 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,018 | 0,376 | 0,00046 | 5,60 | 0 | — | — |
| STSMC | yok | yok | tamam (hareket bitti) | 0,011 | 0,017 | 0,033 | 5,60 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (hareket bitti) | **0,00691** | 0,012 | 0,035 | 5,59 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,015 | 5,28 | **0,00046** | **5,55** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,020 | 0,00470 | 0,057 | 5,61 | 0 | — | 0,332 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,021 | **0,00301** | 0,017 | 5,59 | 0 | — | 0,331 |

**A→B taşıma (0,1 kg), kütleler −%20**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,060 | 6,04 | 6,39 | 0,00015 | 8,16 | 0 | — | — |
| CT | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,19 s) | tamam (B'ye gitti, A'ya döndü) | 0,047 | 3,15 | 4,80 | 0,00014 | 8,17 | 0 | — | — |
| STSMC | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,07 s) | tamam (B'ye gitti, A'ya döndü) | 0,075 | 14,3 | 14,8 | 0,00325 | **8,14** | 0 | — | — |
| FF-STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | **0,020** | 3,72 | **3,90** | 0,00371 | 8,15 | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,00 s) | tamam (B'ye gitti, A'ya döndü) | 0,048 | 11,3 | 12,9 | **0,00014** | 8,28 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,021 | **3,07** | 4,12 | 0,015 | 8,16 | 0 | — | 0,192 |
| PS-STSMC, bulanık açık | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,022 | 3,45 | 4,35 | 0,00421 | 8,16 | 0 | — | 0,197 |

**Referans hareket (kol 0,3 / model 0,3), sürtünme ×0,5**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,198 | 0,190 | 0,00108 | 5,72 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,012 | 0,00395 | **0,00045** | 5,59 | 0 | — | — |
| STSMC | yok | yok | tamam (hareket bitti) | 0,00015 | 0,013 | 0,043 | 5,60 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (hareket bitti) | 0,00014 | 0,013 | 0,042 | 5,60 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,012 | **0,00021** | 0,00046 | 5,59 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,00013 | 0,022 | 0,059 | 5,60 | 0 | — | 0,301 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | **3,74E-5** | 0,00120 | 0,011 | **5,59** | 0 | — | 0,300 |

**A→B taşıma (0,1 kg), sürtünme ×0,5**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,060 | 6,04 | 6,39 | 0,00015 | 8,16 | 0 | — | — |
| CT | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,088 | 1,84 | 5,49 | **0,00013** | 8,17 | 0 | — | — |
| STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,016 | 1,04 | 3,05 | 0,00477 | 8,15 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,013 | 2,03 | 2,53 | 0,00473 | **8,15** | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,032 | 7,16 | 8,83 | 0,00014 | 8,21 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,00751 | **0,625** | 1,50 | 0,00943 | 8,16 | 0 | 4,33 | 0,119 |
| PS-STSMC, bulanık açık | yok | yok | tamam (B'ye gitti, A'ya döndü) | **0,00745** | 0,671 | **1,50** | 0,00297 | 8,15 | 0 | 4,34 | 0,122 |

**Referans hareket (kol 0,3 / model 0,3), sürtünme ×2**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,198 | 0,190 | 0,00108 | 5,72 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,021 | 0,00096 | 0,00046 | **5,58** | 0 | — | — |
| STSMC | yok | yok | tamam (hareket bitti) | **0,00014** | 0,013 | 0,039 | 5,59 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (hareket bitti) | 0,00014 | 0,013 | 0,042 | 5,60 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,012 | 0,00021 | **0,00046** | 5,59 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | 0,00014 | 0,00350 | 0,043 | 5,60 | 0 | — | 0,301 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,00023 | **0,00020** | 0,010 | 5,59 | 0 | — | 0,301 |

**A→B taşıma (0,1 kg), sürtünme ×2**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,060 | 6,04 | **6,39** | 0,00015 | 8,16 | 0 | — | — |
| CT | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,156 | 1,61 | 7,35 | 0,00040 | 8,17 | 0 | — | — |
| STSMC | ⛔ 0,169 s, Eklem 4 sınırını aştı (t = 0,169 s). | yok | **bitmedi** (durdu; B'ye ulaşmadı) | 2,00 | 142 | — | 0,023 | 0,274 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,061 | **0,231** | 6,97 | 0,00381 | **8,12** | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | **0,032** | 7,16 | 8,83 | **0,00014** | 8,21 | 0 | — | — |
| PS-STSMC, bulanık kapalı | ⛔ 0,119 s, Eklem 4 sınırını aştı (t = 0,119 s). | yok | **bitmedi** (durdu; B'ye ulaşmadı) | 1,98 | 132 | — | 0,026 | 0,242 | 0 | — | 0,017 |
| PS-STSMC, bulanık açık | ⛔ 0,124 s, Eklem 4 sınırını aştı (t = 0,124 s). | yok | **bitmedi** (durdu; B'ye ulaşmadı) | 1,99 | 134 | — | 0,025 | 0,258 | 0 | — | 0,016 |

### D · ortam

**A→B taşıma (0,1 kg), Ay**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,014 | 1,04 | 1,45 | 8,29E-5 | 0,244 | 0 | — | — |
| CT | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,00598 | 0,228 | 0,511 | 8,06E-5 | 0,244 | 0 | — | — |
| STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | **0,00020** | 0,00262 | 0,041 | 0,00527 | 0,245 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,00021 | **0,00186** | **0,038** | 0,00371 | 0,245 | 0 | — | — |
| PD+G | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,019 | 1,24 | 2,79 | **7,89E-5** | **0,244** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,00034 | 0,00591 | 0,060 | 0,00820 | 0,246 | 0 | 0,228 | 0,107 |
| PS-STSMC, bulanık açık | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,00048 | 0,00294 | 0,086 | 0,00261 | 0,244 | 0 | 0,256 | 0,109 |

**Reçel paketleme (0,1 kg), Ay**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (kolide 4/4 kavanoz) | 0,016 | 0,057 | 2,13 | 0,00011 | 0,492 | 0 | — | — |
| CT | yok | yok | tamam (kolide 4/4 kavanoz) | 0,019 | 3,66E-7 | 2,04 | 0,00011 | **0,490** | 0 | — | — |
| STSMC | yok | yok | tamam (kolide 4/4 kavanoz) | 0,00032 | 0,019 | 0,050 | 0,00398 | 0,491 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (kolide 4/4 kavanoz) | **0,00025** | 0,017 | **0,040** | 0,00384 | 0,491 | 0 | — | — |
| PD+G | yok | yok | tamam (kolide 4/4 kavanoz) | 0,018 | **3,00E-8** | 2,90 | **0,00011** | 0,491 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (kolide 4/4 kavanoz) | 0,00050 | 0,00181 | 0,080 | 0,00668 | 0,494 | 0 | 0,254 | 0,00014 |
| PS-STSMC, bulanık açık | yok | yok | tamam (kolide 4/4 kavanoz) | 0,00062 | 0,00097 | 0,106 | 0,00204 | 0,491 | 0 | 0,266 | 0,00039 |

**A→B taşıma (0,1 kg), Yüksek g (Jüpiter düzeyi)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,165 | 15,0 | 16,2 | 0,00031 | 52,0 | 0 | — | — |
| CT | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,15 s) | tamam (B'ye gitti, A'ya döndü) | 0,073 | **3,70** | **6,72** | **0,00026** | 52,1 | 0 | — | — |
| STSMC | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,272 | 32,9 | 47,9 | 0,00557 | **51,3** | 0 | — | — |
| FF-STSMC | ⛔ 4,23 s, Eklem 4 sınırını aştı (t = 4,231 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,05 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,385 | 19,2 | 47,0 | 0,00386 | 9,98 | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | **0,072** | 17,7 | 19,1 | 0,00027 | 53,0 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,147 | 14,2 | 26,8 | 0,00867 | 52,1 | 0 | 0,990 | 0,215 |
| PS-STSMC, bulanık açık | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,145 | 14,2 | 26,4 | 0,00299 | 52,1 | 0 | 0,980 | 0,215 |

**Reçel paketleme (0,1 kg), Yüksek g (Jüpiter düzeyi)**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 4 · ilk taşınan kavanoz ↔ masa (4,39 s) | tamam (kolide 4/4 kavanoz) | 0,165 | 0,057 | 15,2 | 0,00030 | 97,5 | 0 | — | — |
| CT | yok | ⚠ 4 · ilk taşınan kavanoz ↔ bant (4,88 s) | tamam (kolide 4/4 kavanoz) | **0,065** | 3,66E-7 | **6,17** | **0,00025** | 97,9 | 0 | — | — |
| STSMC | yok | ⚠ 8 · ilk taşınan kavanoz ↔ masa (4,37 s) | tamam (kolide 4/4 kavanoz) | 0,370 | 0,018 | 58,4 | 0,00543 | **96,0** | 0 | — | — |
| FF-STSMC | ⛔ 5,24 s, Takım noktası zemine çarptı (t = 5,244 s). | ⚠ 1 · ilk taşınan kavanoz ↔ masa (4,40 s) | **bitmedi** (durdu; kolide 0/4 kavanoz) | 1,62 | 199 | 199 | 0,00448 | 11,3 | 0 | — | — |
| PD+G | yok | ⚠ 8 · ilk taşınan kavanoz ↔ masa (4,39 s) | tamam (kolide 4/4 kavanoz) | 0,076 | **2,96E-8** | 18,7 | 0,00026 | 99,8 | 0 | — | — |
| PS-STSMC, bulanık kapalı | ⛔ 5,54 s, Eklem 4 sınırını aştı (t = 5,545 s). | ⚠ 3 · ilk taşınan kavanoz ↔ masa (4,38 s) | **bitmedi** (durdu; kolide 0/4 kavanoz) | 0,737 | 110 | 111 | 0,00653 | 13,5 | 0 | — | 0,457 |
| PS-STSMC, bulanık açık | ⛔ 5,56 s, Eklem 4 sınırını aştı (t = 5,555 s). | ⚠ 3 · ilk taşınan kavanoz ↔ masa (4,38 s) | **bitmedi** (durdu; kolide 0/4 kavanoz) | 0,721 | 108 | 109 | 0,00288 | 13,5 | 0 | — | 0,417 |

### E · algılayıcı

**Referans hareket (kol 0,3 / model 0), kodlayıcı 4096 + 1 mrad**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,198 | **0,185** | **0,338** | 6,80 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,459 | 33,5 | 1,98 | 38,4 | 0,616 | — | — |
| STSMC | ⛔ 1,40 s, Eklem 4 sınırını aştı (t = 1,403 s). | yok | **bitmedi** (durdu) | 2,48 | 340 | 0,192 | 1,61 | 0 | — | — |
| FF-STSMC | ⛔ 1,34 s, Eklem 3 sınırını aştı (t = 1,340 s). | yok | **bitmedi** (durdu) | 1,72 | 132 | 0,181 | 1,91 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,200 | 46,7 | 0,339 | **6,02** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | **0,093** | 0,241 | 1,02 | 13,4 | 0,00400 | 2,98 | 0,302 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,099 | 0,211 | 1,03 | 13,6 | 0,014 | 2,97 | 0,300 |

**A→B taşıma (0,1 kg), kodlayıcı 4096 + 1 mrad**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,07 s) | tamam (B'ye gitti, A'ya döndü) | 0,060 | 6,32 | 6,71 | 0,356 | 15,3 | 0 | — | — |
| CT | ⛔ 1,75 s, Eklem 4 sınırını aştı (t = 1,752 s). | yok | **bitmedi** (durdu; B'ye ulaşmadı) | 0,205 | 5,86 | — | 2,82 | 37,2 | 0,798 | — | — |
| STSMC | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,06 s) | tamam (B'ye gitti, A'ya döndü) | 0,075 | 10,5 | 13,7 | **0,259** | **11,8** | 0 | — | — |
| FF-STSMC | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,11 s) | tamam (B'ye gitti, A'ya döndü) | 0,035 | 4,59 | **6,09** | 0,278 | 12,2 | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | **0,032** | 7,45 | 8,71 | 0,352 | 15,3 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 2 · ilk taşınan blok ↔ masa (10,4 s) | tamam (B'ye gitti, A'ya döndü) | 0,053 | **3,00** | 10,7 | 0,354 | 14,5 | 0 | — | 0,174 |
| PS-STSMC, bulanık açık | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,07 s) | tamam (B'ye gitti, A'ya döndü) | 0,048 | 3,98 | 7,90 | 0,351 | 14,4 | 0 | — | 0,187 |

**Referans hareket (kol 0,3 / model 0), kodlayıcı 4096 + 3 mrad**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,199 | **0,614** | 0,952 | 13,7 | 0,020 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,302 | 38,3 | 3,55 | 95,4 | 2,34 | — | — |
| STSMC | ⛔ 1,65 s, Eklem 4 sınırını aştı (t = 1,650 s). | yok | **bitmedi** (durdu) | 2,49 | 270 | 0,501 | 3,26 | 0 | — | — |
| FF-STSMC | ⛔ 1,13 s, Eklem 4 sınırını aştı (t = 1,134 s). | yok | **bitmedi** (durdu) | 1,70 | 120 | 0,458 | 2,12 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,208 | 46,7 | **0,946** | **13,0** | 0,016 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | **0,197** | 20,7 | 2,33 | 42,2 | 0,488 | — | 0,256 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | **0,197** | 20,7 | 2,33 | 42,2 | 0,488 | — | 0,256 |

**A→B taşıma (0,1 kg), kodlayıcı 4096 + 3 mrad**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 4 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,064 | **6,73** | **7,41** | 0,998 | 62,6 | 0,148 | — | — |
| CT | ⛔ 1,50 s, Eklem 4 sınırını aştı (t = 1,503 s). | yok | **bitmedi** (durdu; B'ye ulaşmadı) | 0,675 | 14,9 | — | 4,06 | 59,8 | 1,36 | — | — |
| STSMC | yok | ⚠ 3 · ilk taşınan blok ↔ masa (3,11 s) | tamam (B'ye gitti, A'ya döndü) | 0,119 | 13,4 | 14,3 | **0,602** | **27,7** | 0,00200 | — | — |
| FF-STSMC | yok | ⚠ 4 · ilk taşınan blok ↔ masa (3,13 s) | tamam (B'ye gitti, A'ya döndü) | 0,059 | 12,3 | 12,3 | 0,642 | 29,6 | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,07 s) | tamam (B'ye gitti, A'ya döndü) | **0,039** | 7,91 | 9,19 | 0,999 | 62,7 | 0,134 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,136 | 7,65 | 18,7 | 0,806 | 41,6 | 0,026 | — | 0,299 |
| PS-STSMC, bulanık açık | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,136 | 7,65 | 18,7 | 0,806 | 41,6 | 0,026 | — | 0,299 |

**Referans hareket (kol 0,3 / model 0), Ts = 4 ms**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,199 | 0,190 | 0,00222 | 5,72 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,390 | 30,6 | **0,00107** | **4,67** | 0 | — | — |
| STSMC | ⛔ 1,51 s, Eklem 4 sınırını aştı (t = 1,506 s). | yok | **bitmedi** (durdu) | 2,48 | 150 | 0,00564 | 1,58 | 0 | — | — |
| FF-STSMC | ⛔ 1,77 s, Eklem 3 sınırını aştı (t = 1,769 s). | yok | **bitmedi** (durdu) | 1,70 | 149 | 0,00346 | 3,11 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,199 | 46,7 | 0,00141 | 4,97 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | **0,098** | 0,076 | 0,138 | 5,80 | 0 | 0,297 | 0,303 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,106 | **0,011** | 0,030 | 5,74 | 0 | 0,317 | 0,301 |

**A→B taşıma (0,1 kg), Ts = 4 ms**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 2 · ilk taşınan blok ↔ masa (10,5 s) | tamam (B'ye gitti, A'ya döndü) | 0,394 | 6,04 | 30,2 | 0,583 | 78,4 | 2,10 | — | — |
| CT | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,029 | 1,36 | 2,65 | **0,00032** | 8,16 | 0 | — | — |
| STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,024 | **0,744** | 4,91 | 0,010 | 8,16 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (B'ye gitti, A'ya döndü) | **0,013** | 1,60 | **2,46** | 0,00805 | **8,15** | 0 | — | — |
| PD+G | yok | ⚠ 5 · ilk taşınan blok ↔ masa (3,08 s) | tamam (B'ye gitti, A'ya döndü) | 0,370 | 7,18 | 23,6 | 0,448 | 61,3 | 1,62 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,025 | 4,34 | 4,67 | 0,018 | 8,17 | 0 | 0,352 | 0,154 |
| PS-STSMC, bulanık açık | yok | yok | tamam (B'ye gitti, A'ya döndü) | 0,029 | 3,91 | 5,43 | 0,00546 | 8,16 | 0 | 0,384 | 0,144 |

### Eski deneylerden yeniden koşulanlar (ps_stsmc_sonuclari.md)

**Tablo 4: Dünya, kol 0,3 / model 0**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,198 | 0,190 | 0,00108 | 5,72 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,447 | 31,2 | **0,00052** | **4,62** | 0 | — | — |
| STSMC | ⛔ 1,44 s, Eklem 4 sınırını aştı (t = 1,441 s). | yok | **bitmedi** (durdu) | 2,48 | 286 | 0,00283 | 1,41 | 0 | — | — |
| FF-STSMC | ⛔ 1,74 s, Eklem 3 sınırını aştı (t = 1,738 s). | yok | **bitmedi** (durdu) | 1,70 | 145 | 0,00174 | 3,02 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,198 | 46,7 | 0,00070 | 4,97 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | **0,107** | 0,022 | 0,067 | 5,75 | 0 | 0,301 | 0,301 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,111 | **0,00116** | 0,010 | 5,74 | 0 | 0,301 | 0,300 |

**Tablo 4: Ay, kol 0,3 / model 0**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,030 | 0,190 | 0,00018 | 0,153 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,080 | 5,25 | 0,00015 | **0,146** | 0 | — | — |
| STSMC | yok | yok | tamam (hareket bitti) | 1,32 | 43,6 | 0,00303 | 0,234 | 0 | — | — |
| FF-STSMC | yok | yok | tamam (hareket bitti) | 0,249 | 26,6 | 0,00203 | 0,182 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,029 | 9,17 | **0,00012** | 0,146 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | **0,00451** | 0,022 | 0,070 | 0,172 | 0 | 0,287 | 0,305 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,00501 | **0,00459** | 0,020 | 0,155 | 0 | 0,297 | 0,302 |

**Tablo 5: kodlayıcı 4096 + 1 mrad, kol 0,3 / model 0**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,198 | **0,185** | **0,338** | 6,80 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,459 | 33,5 | 1,98 | 38,4 | 0,616 | — | — |
| STSMC | ⛔ 1,40 s, Eklem 4 sınırını aştı (t = 1,403 s). | yok | **bitmedi** (durdu) | 2,48 | 340 | 0,192 | 1,61 | 0 | — | — |
| FF-STSMC | ⛔ 1,34 s, Eklem 3 sınırını aştı (t = 1,340 s). | yok | **bitmedi** (durdu) | 1,72 | 132 | 0,181 | 1,91 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,200 | 46,7 | 0,339 | **6,02** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | **0,093** | 0,241 | 1,02 | 13,4 | 0,00400 | 2,98 | 0,302 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,099 | 0,211 | 1,03 | 13,6 | 0,014 | 2,97 | 0,300 |

**Tablo 5: çember, kol 0,3 / model 0**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | yok | tamam (hareket bitti) | 0,200 | 2,60 | 4,11 | 0,00045 | 19,4 | 0 | — | — |
| CT | yok | yok | tamam (hareket bitti) | 0,699 | 67,7 | 67,7 | **0,00025** | **17,1** | 0 | — | — |
| STSMC | ⛔ 1,31 s, Eklem 4 sınırını aştı (t = 1,308 s). | yok | **bitmedi** (durdu) | 1,59 | 360 | — | 0,00299 | 1,47 | 0 | — | — |
| FF-STSMC | ⛔ 2,19 s, Eklem 4 sınırını aştı (t = 2,188 s). | yok | **bitmedi** (durdu) | 1,38 | 128 | — | 0,00221 | 3,51 | 0 | — | — |
| PD+G | yok | yok | tamam (hareket bitti) | 0,203 | 64,5 | 73,1 | 0,00032 | 17,9 | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | yok | tamam (hareket bitti) | **0,107** | 0,018 | 0,024 | 0,064 | 19,5 | 0 | 0,303 | 0,301 |
| PS-STSMC, bulanık açık | yok | yok | tamam (hareket bitti) | 0,111 | **0,00059** | **0,00298** | 0,00845 | 19,5 | 0 | 0,301 | 0,300 |

**Tablo 5: al-bırak, 0,3 kg blok, model 0**

| Kontrolcü | Durma | Çarpışma | Görev | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Görev ölçütü (mm) | Ort. \|Δτ\| (N·m) | Σ τ²·dt | Sınırda (s) | m̂ %5 (s) | Son m̂ (kg) |
|---|---|---|---|---|---|---|---|---|---|---|---|
| PID | yok | ⚠ 2 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,069 | 0,802 | 19,9 | 0,00027 | 14,9 | 0 | — | — |
| CT | yok | ⚠ 4 · ilk taşınan blok ↔ masa (3,11 s) | tamam (B'ye gitti, A'ya döndü) | 0,086 | **0,00017** | **8,08** | **0,00023** | 15,0 | 0 | — | — |
| STSMC | ⛔ 3,18 s, Takım noktası zemine çarptı (t = 3,180 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,04 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,303 | 31,6 | 31,6 | 0,00462 | 1,15 | 0 | — | — |
| FF-STSMC | ⛔ 4,44 s, Eklem 4 sınırını aştı (t = 4,438 s). | ⚠ 1 · ilk taşınan blok ↔ masa (3,05 s) | **bitmedi** (durdu; B'ye ulaşmadı) | 0,494 | 21,1 | 73,2 | 0,00361 | 2,26 | 0 | — | — |
| PD+G | yok | ⚠ 4 · ilk taşınan blok ↔ masa (3,05 s) | tamam (B'ye gitti, A'ya döndü) | 0,086 | 1,09 | 22,7 | 0,00024 | **14,8** | 0 | — | — |
| PS-STSMC, bulanık kapalı | yok | ⚠ 2 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | **0,060** | 0,010 | 9,17 | 0,017 | 15,0 | 0 | 0,568 | 2,55E-5 |
| PS-STSMC, bulanık açık | yok | ⚠ 2 · ilk taşınan blok ↔ masa (3,04 s) | tamam (B'ye gitti, A'ya döndü) | 0,062 | 0,00182 | 9,52 | 0,00563 | 15,0 | 0 | 0,560 | 3,20E-5 |

<!-- TABLOLAR SONU -->

## Bulgular

### A · görevler

1. **PS-STSMC A grubundaki bütün görevleri iki kipte de bitirdi, hiç durmadı.** STSMC ve FF-STSMC 0,3 kg'lık beş
   taşıma görevinin hepsinde duruyor: blokta STSMC 3,18 s'de takım noktasıyla masaya çarpıyor, FF-STSMC 4,4 s'de bilek
   sınırını aşıyor; 0,3 kg kavanozda ikisi 5,4–5,7 s'de duruyor ve koliye hiç kavanoz koyamıyor.
   PID ve PD+G basketi kaçırıyor, savurmada geri kalıyorlar.
2. **Taşımada PS-STSMC'nin tutucu hatası CT'den büyük, STSMC'den küçük.** 0,1 kg A→B'de görev ölçütü CT 2,75 mm,
   FF-STSMC 2,40 mm, PS-STSMC 5,4–5,5 mm, PID 6,4 mm, STSMC 7,6 mm. 0,3 kg'da CT 8,1 mm, PS-STSMC 9,2–9,5 mm. Kutu,
   engel ve kulede 0,3 kg ile en küçük görev ölçütü PS-STSMC'de (9,2–10,2 mm; CT 8,3–34 mm). Yükü öğrenmesi blok
   kavrandıktan 0,4–0,6 s sürüyor ve kol bu sürede çöküyor. Reçel paketlemede de aynı sıra: 0,1 kg kavanozda görev
   ölçütü CT 2,6 mm, FF-STSMC 3,5 mm, PS-STSMC 8,9–9,3 mm; 0,3 kg'da CT 9,8 mm, PS-STSMC 13,0–13,4 mm, PD+G 22 mm.
3. **Yükün olmadığı görevlerde (kapı, çember, çizim) bütün modelli kontrolcüler milimetrenin altında kalıyor.**
   Bulanık açık PS-STSMC bu görevlerde en küçük titreşimi (ort. |Δτ| 0,0009–0,0012 N·m) ve kapıda en küçük hatayı
   veriyor. Bulanık kapalı PS-STSMC STSMC ile aynı düzeyde.

### B · yük belirsizliği

1. **PS-STSMC 40 koşunun hiçbirinde durmadı.** CT, yük fazla bildirilince 0,28–0,53 s'de duruyor; STSMC ve FF-STSMC
   yük eksik bildirilince duruyor. A→B'nin "blok 0,3 / model 0,3" satırında CT'nin durmasının nedeni de bu: kol bloğu
   kavrayana dek yüksüzdür, model ise 0,3 kg sanır.
2. **m̂(0) = m_max referans harekette tepe hatayı çok küçültüyor.** Kol 0,3 / model 0'da 0,107 rad yerine 0,0019 rad,
   kol 0,5 / model 0'da 0,123 rad yerine 0,00014 rad. Ama yük yokken (0/0,3, 0/0,5) bulanık kapalıda tepe hata
   0,023'ten 0,069 rad'a büyüyor. A→B'de fark yok, çünkü kestirim blok kavranmadan 0'a iniyor.
3. **Ağır blokta PS-STSMC de bloğu masaya bastırıyor.** Kavrama anında kestirim henüz sıfır, kol çöküyor: 0,3 ve
   0,5 kg A→B'de 3 çarpışma, ilki 3,04 s'de "taşınan blok ↔ masa". PD+G 0,5 kg'da 3,21 s'de masaya çarpıp duruyor.

### C · model hatası

1. **Kütle hatasını PS-STSMC kestirimine katıyor.** Kütleler %20 fazlayken m̂ 0,30 yerine 0,27 kg'a, %20 azken 0,33
   kg'a oturuyor. Tepe eklem hatası 0,008 ve 0,020 rad (CT 0,012 ve 0,018 rad). A→B'de −%20 durumunda en küçük görev
   ölçütü PS-STSMC'de (4,1 mm; CT 4,8 mm).
2. **PS-STSMC'nin kötü durumu: sürtünme modelde iki katıyken A→B taşıma.** PS-STSMC iki kipte de 0,12 s'de bilek
   (eklem 4) sınırını aşıp duruyor, STSMC de 0,17 s'de; CT ve FF-STSMC bitiriyor. Aynı hata referans harekette (q0 ≠ 0)
   sorun çıkarmıyor. Durma, kol q0 = 0'dan yola çıkarken modeldeki fazla Coulomb sürtünmesinin ileri beslemesiyle oluyor.
3. **Sürtünme yarıya inince PS-STSMC A→B'de en iyisi:** görev ölçütü 1,5 mm (CT 5,5 mm, STSMC 3,1 mm).

### D · ortam

1. **Ay'da bütün kontrolcüler A→B'yi ve reçel paketlemeyi bitiriyor.** STSMC, FF-STSMC ve PS-STSMC 0,1 mm
   düzeyinde kalıyor.
2. **Yüksek g'de PS-STSMC reçel paketlemeyi bitiremiyor.** İki kipte de ilk kavanozu kavradıktan sonra 5,5 s'de bilek
   (eklem 4) sınırını aşıp duruyor; koliye kavanoz koyamıyor. FF-STSMC de 5,24 s'de duruyor. CT, PID, STSMC ve PD+G
   dört kavanozu da koyuyor (görev ölçütü CT 6,2 mm, PID 15 mm, PD+G 19 mm, STSMC 58 mm).
3. **Yüksek g'de A→B'yi PS-STSMC bitiriyor ama tutucu hatası büyük:** görev ölçütü 26–27 mm (CT 6,7 mm, PID 16 mm).
   FF-STSMC 4,23 s'de bilek sınırında duruyor. m̂ kavramadan sonra %5'e ancak 1 s'de giriyor ve kol bu sürede çöküyor.

### E · algılayıcı

1. **Gürültüde PS-STSMC'nin üstünlüğü azalıyor.** 1 mrad'da referans harekette en küçük tepe hata PS-STSMC'de
   (0,093 rad; CT 0,459 rad). A→B'de PS-STSMC bitiriyor, CT ise 1,75 s'de bilek sınırında duruyor. 3 mrad'da referans
   harekette PS-STSMC'nin tepe hatası PID ve PD+G ile aynı (0,197 rad), son tutucu hatası 20,7 mm ve m̂ 0,26 kg'da
   kalıyor, %5'e girmiyor. A→B 3 mrad'da görev ölçütü PS-STSMC 18,7 mm, PD+G 9,2 mm, FF-STSMC 12,3 mm.
2. **Gürültüde bulanık denetleyicinin etkisi yok.** İki kip 3 mrad'da birebir aynı sayıları veriyor; γ 1'de kalıyor.
3. **Ts = 4 ms'de PS-STSMC'nin titreşimi artıyor** (bulanık kapalı ort. |Δτ| 0,067'den 0,14 N·m'ye), sonuçlar ise
   2 ms'ye yakın. PID ve PD+G bu örneklemede A→B'de 1,6–2,1 s tork sınırında kalıyor.

### Kontrolcülerin sınırları

- **PD+G** taşınan kütleyi bilmez ve yalnız yerçekimini besler. Kavrayınca en çok o çöker: 0,1 kg blokta bloğu masaya
  5, kulede 6 kez bastırır. 0,1 kg kavanozla reçel paketlemede, kontrolcüler arasında yalnız o, kavanozu kavrarken banda
  3 mm'den derin bastırır (4 kez, ilki 4,92 s; en derin 5,1 mm). Bu PD+G'nin bilinen sınırıdır, nedeni
  `docs/carpisma_denetimi.md`'de. 0,5 kg blokta 3,21 s'de takım noktası masaya çarpar.
- **CT** yük fazla bildirilince kararsızdır: 0,28–0,53 s'de durur. Tahmini yük görev boyunca sabit olduğundan A→B'de
  "doğru" tahmin (0,3 kg) yüksüz kısımda yanlıştır.
- **STSMC ve FF-STSMC** yük eksik bildirilince ve 0,3 kg'lık blokta durur.
- **PID** sınırlı tork komutuyla hiç durmaz ama hatası büyüktür ve basketi kaçırır.
- **Bütün çarpışmalar iki türden:** kavrama anında taşınan nesnenin oturduğu yüzeye 3 mm'den derin basması (blok ↔
  masa 98, kavanoz ↔ masa 12, kavanoz ↔ bant 3 koşu) ve durmadan hemen önce düşen parmağın masaya değmesi (6 koşu).
  Koliye, kutuya, engele, kuleye, potaya ya da kapıya çarpan koşu yok.

## Eski deneylerle fark

Beş eski deney belgedeki kurulumla yeniden koşuldu (tabloların son grubu).

| Deney | Sonuç |
|---|---|
| Tablo 4, Dünya, kol 0,3 / model 0 | Bütün hücreler aynı: CT 0,447 rad / 31,2 mm, STSMC 1,44 s, FF-STSMC 1,74 s, PS-STSMC 0,107 / 0,111 rad. |
| Tablo 4, Ay, kol 0,3 / model 0 | Aynı: CT 0,080 rad / 5,25 mm, PS-STSMC 0,0045 / 0,0050 rad. |
| Tablo 5, kodlayıcı 4096 + 1 mrad | Aynı: CT 0,459 rad ve 0,62 s sınırda, STSMC 1,40 s, FF-STSMC 1,34 s, PS-STSMC 0,093 / 0,099 rad. |
| Tablo 5, çember, kol 0,3 / model 0 | Aynı: CT 67,7 mm, STSMC 1,31 s, FF-STSMC 2,19 s, PS-STSMC 4 s sonrası 0,024 / 0,0030 mm. |
| Tablo 5, al-bırak, 0,3 kg blok | CT aynı (8,08 mm). FF-STSMC 4,36 s yerine 4,44 s'de duruyor. PS-STSMC 9,07 / 9,40 mm yerine 9,17 / 9,52 mm. Neden: yol değişti, kavrama yüksekliği 30 mm'den 31 mm'ye çıktı (parmak uçları masadan 10 mm uzak kalsın diye; bkz. `docs/carpisma_denetimi.md`). Yeni denetim ayrıca kavrama anında taşınan bloğun masaya 3 mm'den derin bastığını sayıyor: CT 4, PS-STSMC 2 çarpışma. Eski belgede bu ölçülmüyordu. |

m̂'nin %5'e girme süresi (referans hareket, kol 0,3 / başlangıç 0) iki kipte 0,30 s, belgede 0,29–0,30 s.

## Karşılaştır sayfası için öneri

A–E grup seçimini Karşılaştır sayfasına eklemek kısa bir iş değil, bu yüzden eklenmedi. Gerekenler:

1. Senaryo tanımlarını (`WideScenarios`) test projesinden Core'a taşımak.
2. Bir grup 50–90 koşu ve 20–60 s sürüyor. Koşular arayüzü dondurmadan arka planda yürümeli, ilerleme ve iptal olmalı.
3. Sonuç senaryo başına tablo olarak gösterilmeli; bugün sayfa tek deney için tablo ve eğri gösteriyor.

Öneri: sayfaya bir "Grup" açılır listesi (Tek deney, A–E) ve "CSV kaydet" düğmesi. Grup seçilince yalnız tablolar
gösterilir, eğriler tek deneyde kalır.
