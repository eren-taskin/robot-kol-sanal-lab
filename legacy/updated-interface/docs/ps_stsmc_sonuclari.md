# PS-STSMC sonuçları: RAL-NMP Tablo 4 ve Tablo 5

Bu belge, RAL-NMP'deki (sürüm 1.0) Tablo 4 ve Tablo 5 deneylerini `updated-interface` içindeki PS-STSMC
uygulamasıyla yeniden koşar. Beş kontrolcü karşılaştırılır: CT, STSMC, FF-STSMC, PS-STSMC (bulanık kapalı) ve
PS-STSMC (bulanık açık). Bütün sayılar `LabSession` koşularından gelir; ürünün kendi yaptığı koşuların aynısıdır.

## Kurulum

- Çözücü RK4, adım 0,5 ms; örnekleme süresi Ts = 2 ms; algılayıcı aksi yazılmadıkça kusursuz.
- **Referans hareket:** q0 = [0, −0,6, 0,3, 0,6] rad, 2 s'lik beşinci derece eğriyle [0,5, −0,2, 0,2, 0,8] rad'a,
  koşu 3 s. Ortamlar: Dünya 9,81, Ay 1,62, yüksek g 24,79 m/s².
- **Çember:** varsayılan çember (düşey, merkez (200, 0, 150) mm, yarıçap 30 mm, periyot 4 s), referans duruştan
  başlar, koşu 10 s. Başlangıç q0 = 0 alınınca belgenin çember sayıları çıkmıyor, referans duruştan çıkıyor.
- **Al-bırak:** varsayılan A→B görevi, q0 = 0, süre görev planından. Kontrolcünün modeli bloğu hiç bilmez (model 0).
- **Kodlayıcı:** 4096 sayım/tur ve 1 mrad gürültü, referans hareket, kol 0,3 / model 0.
- **PS-STSMC ayarları** (varsayılanlar): Λ, k1, k2 STSMC ile aynı; T↑ = 0,02 s, T↓ = 0,1 s, T_f = 0,02 s,
  m_max = 0,5 kg, Y_min = 0,2 N·m/kg, m̂(0) = ayarlardaki tahmini yük, sarsıntısız aktarım kapalı.

### Ölçütler

| Ölçüt | Tanım |
|---|---|
| En büyük eklem hatası | Koşu boyunca (durduysa durana kadar) max_t max_i \|q_ref,i − q_i\|, rad |
| Son tutucu hatası | Son örnekte takım noktasının referanstan uzaklığı, mm (durduysa durma anında) |
| Ort. \|Δτ\| | Ardışık tork komutları farkının ortalaması: Σ_k Σ_i \|τ_i(k) − τ_i(k−1)\| / (4·N), N denetim örneği sayısı, N·m. Titreşimin göstergesi. |
| Durma | Koşuyu durduran olayın zamanı ve nedeni |

### Fark işaretleri

İşaretler yalnız PS-STSMC satırlarındadır ve belgedeki PS-STSMC değeriyle karşılaştırır:
**≈** fark %20'den az, **▼** bizdeki değer %20'den fazla küçük (daha iyi), **▲** bizdeki değer %20'den fazla büyük
(daha kötü). CT, STSMC ve FF-STSMC satırlarında **=** belgedeki değerin aynen çıktığını, **≠** çıkmadığını gösterir.
Tablo 4'te iki işaret vardır: önce eklem hatası, sonra tutucu hatası.

## Tablo 4: referans hareket

**Dünya, kol 0,3 / model 0,3 (tam model)**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|
| CT | 2,2·10⁻⁶ | 0,0000 | 0,00046 | yok | 2,2·10⁻⁶; 0,000 | = |
| STSMC | 1,4·10⁻⁴ | 0,0133 | 0,0328 | yok | 1,4·10⁻⁴; 0,013 | = |
| FF-STSMC | 1,4·10⁻⁴ | 0,0132 | 0,0329 | yok | 1,4·10⁻⁴; 0,013 | = |
| PS-STSMC, bulanık kapalı | 1,28·10⁻⁴ | 0,0189 | 0,0528 | yok | 1,4·10⁻⁴; 0,013 | ≈ / ▲ |
| PS-STSMC, bulanık açık | 1,55·10⁻⁵ | 0,0003 | 0,0084 | yok | 1,4·10⁻⁴; 0,013 | ▼ / ▼ |

**Dünya, kol 0,3 / model 0 (yük eksik bildirilmiş)**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|
| CT | 0,447 | 31,2 | 0,00052 | yok | 0,447; 31,2 | = |
| STSMC | 2,48 | 286 | 0,0028 | 1,44 s, eklem 4 sınırı | durma 1,44 s | = |
| FF-STSMC | 1,70 | 145 | 0,0017 | 1,74 s, eklem 3 sınırı | durma 1,74 s | = |
| PS-STSMC, bulanık kapalı | 0,107 | 0,0218 | 0,0667 | yok | 0,110; 0,013 | ≈ / ▲ |
| PS-STSMC, bulanık açık | 0,111 | 0,0012 | 0,0103 | yok | 0,110; 0,013 | ≈ / ▼ |

**Dünya, kol 0 / model 0,3 (yük fazla bildirilmiş)**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|
| CT | 1,11 | 136 | 7,82 | 0,48 s, eklem 3 sınırı | durma 0,48 s | = |
| STSMC | 0,0236 | 1,29 | 0,466 | yok | 0,024; 1,29 | = |
| FF-STSMC | 0,0543 | 1,55 | 0,651 | yok | 0,054; 1,55 | = |
| PS-STSMC, bulanık kapalı | 0,0227 | 0,0039 | 0,0081 | yok | 0,020; 0,011 | ≈ / ▼ |
| PS-STSMC, bulanık açık | 0,0254 | 0,0008 | 0,0046 | yok | 0,020; 0,011 | ▲ (+%27) / ▼ |

**Ay, kol 0,3 / model 0**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|
| CT | 0,080 | 5,25 | 0,00015 | yok | 0,080; 5,25 | = |
| STSMC | 1,32 | 43,6 | 0,0030 | yok | 1,32; 43,6 | = |
| FF-STSMC | 0,249 | 26,6 | 0,0020 | yok | 0,249; 26,6 | = |
| PS-STSMC, bulanık kapalı | 0,0045 | 0,0221 | 0,0701 | yok | 0,0036; 0,023 | ▲ (+%25) / ≈ |
| PS-STSMC, bulanık açık | 0,0050 | 0,0046 | 0,0203 | yok | 0,0036; 0,023 | ▲ (+%39) / ▼ |

**Ay, kol 0 / model 0,3**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|
| CT | 0,869 | 161 | 6,16 | yok (3,0 s boyunca tork sınırda) | 0,869; 161 | = |
| STSMC | 0,0285 | 1,30 | 0,456 | yok | 0,029; 1,30 | = |
| FF-STSMC | 0,0537 | 1,90 | 0,682 | yok | 0,054; 1,90 | = |
| PS-STSMC, bulanık kapalı | 0,0042 | 0,0039 | 0,0157 | yok | 0,0045; 0,011 | ≈ / ▼ |
| PS-STSMC, bulanık açık | 0,0042 | 0,0011 | 0,0094 | yok | 0,0045; 0,011 | ≈ / ▼ |

**Yüksek g, kol 0,3 / model 0**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|
| CT | 0,766 | 55,6 | 0,0013 | yok | 0,766; 55,6 | = |
| STSMC | 0,786 | 215 | 0,0115 | 0,20 s, uç masaya çarptı | durma 0,20 s (masa) | = |
| FF-STSMC | 0,798 | 205 | 0,0114 | 0,28 s, uç masaya çarptı | durma 0,28 s (masa) | = |
| PS-STSMC, bulanık kapalı | 0,405 | 0,0069 | 0,0604 | yok (0,03 s tork sınırda) | 0,410; 0,011 | ≈ / ▼ |
| PS-STSMC, bulanık açık | 0,409 | 0,0019 | 0,0148 | yok (0,03 s tork sınırda) | 0,410; 0,011 | ≈ / ▼ |

**Yüksek g, kol 0 / model 0,3**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|
| CT | 1,23 | 71,5 | 7,21 | 0,16 s, eklem 3 sınırı | durma 0,16 s | = |
| STSMC | 0,234 | 0,303 | 0,404 | yok | 0,234; 0,30 | = |
| FF-STSMC | 0,0862 | 1,66 | 0,602 | yok | 0,086; 1,66 | = |
| PS-STSMC, bulanık kapalı | 0,239 | 0,0039 | 0,0063 | yok | 0,226; 0,011 | ≈ / ▼ |
| PS-STSMC, bulanık açık | 0,247 | 0,0006 | 0,0036 | yok | 0,226; 0,011 | ≈ / ▼ |

## Tablo 5: diğer deneyler (Dünya)

"Belgenin ölçütü" belgenin Tablo 5'te kullandığı tutucu hatasıdır: çemberde 4 s'den sonraki en büyük değer,
al-bırakta 2 s'lik yaklaşmadan sonraki en büyük değer. Fark işareti bu sütuna göredir.

**Çember, kol 0,3 / model 0**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Belgenin ölçütü (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|---|
| CT | 0,699 | 67,7 | 67,7 | 0,00025 | yok | 67,7 | = |
| STSMC | 1,59 | 360 | — | 0,0030 | 1,31 s, eklem 4 sınırı | durma 1,31 s | = |
| FF-STSMC | 1,38 | 128 | — | 0,0022 | 2,19 s, eklem 4 sınırı | durma 2,19 s | = |
| PS-STSMC, bulanık kapalı | 0,107 | 0,0185 | 0,0242 | 0,0636 | yok | 0,013 | ▲ (+%86) |
| PS-STSMC, bulanık açık | 0,111 | 0,0006 | 0,0030 | 0,0085 | yok | 0,013 | ▼ |

**Çember, kol 0 / model 0,3**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Belgenin ölçütü (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|---|
| CT | 1,04 | 151 | — | 5,84 | 0,71 s, eklem 3 sınırı | durma 0,77 s | ≠ |
| STSMC | 0,0229 | 1,44 | 2,72 | 0,355 | yok | 2,72 | = |
| FF-STSMC | 0,0569 | 1,58 | 4,37 | 0,499 | yok | 4,94 | ≠ |
| PS-STSMC, bulanık kapalı | 0,0227 | 0,0034 | 0,0229 | 0,0034 | yok | 0,013 | ▲ (+%76) |
| PS-STSMC, bulanık açık | 0,0254 | 0,0007 | 0,0031 | 0,0017 | yok | 0,013 | ▼ |

**Al-bırak, 0,3 kg blok, model 0**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Belgenin ölçütü (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|---|
| CT | 0,0864 | 0,0005 | 8,1 | 0,00023 | yok | 8,1 | = |
| STSMC | 0,297 | 30,5 | — | 0,0046 | 3,18 s, uç masaya çarptı | durma 3,18 s (masa) | = |
| FF-STSMC | 0,462 | 25,7 | — | 0,0036 | 4,36 s, eklem 4 sınırı | durma 4,36 s | = |
| PS-STSMC, bulanık kapalı | 0,059 | 0,0021 | 9,07 | 0,0168 | yok, döngü tamam | 8,9, döngü tamam | ≈ |
| PS-STSMC, bulanık açık | 0,061 | 0,0008 | 9,40 | 0,0057 | yok, döngü tamam | 8,9, döngü tamam | ≈ |

**Al-bırak, 0,1 kg referans blok, model 0**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Belgenin ölçütü (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|---|
| CT | 0,0313 | 0,0002 | 2,76 | 0,00014 | yok | 2,8 | = |
| STSMC | 0,0372 | 0,0188 | 7,49 | 0,0047 | yok | 7,5 | = |
| FF-STSMC | 0,0132 | 0,0170 | 2,57 | 0,0039 | yok | 2,6 | = |
| PS-STSMC, bulanık kapalı | 0,0260 | 0,0021 | 4,83 | 0,0083 | yok | 4,0 | ▲ (+%21) |
| PS-STSMC, bulanık açık | 0,0278 | 0,0004 | 5,22 | 0,0023 | yok | 4,0 | ▲ (+%31) |

**Kodlayıcı 4096 + 1 mrad gürültü, referans hareket, kol 0,3 / model 0**

| Kontrolcü | En büyük eklem hatası (rad) | Son tutucu hatası (mm) | Ort. \|Δτ\| (N·m) | Durma | Belge | Fark |
|---|---|---|---|---|---|---|
| CT | 0,459 | 33,5 | 1,98 | yok (0,62 s tork sınırda) | 0,459 rad, 0,6 s sınırda | = |
| STSMC | 2,48 | 340 | 0,192 | 1,40 s, eklem 4 sınırı | durma 1,40 s | = |
| FF-STSMC | 1,72 | 132 | 0,181 | 1,34 s, eklem 3 sınırı | durma 1,34 s | = |
| PS-STSMC, bulanık kapalı | 0,0926 | 0,241 | 1,02 | yok | 0,096 rad, durma yok | ≈ |
| PS-STSMC, bulanık açık | 0,0988 | 0,211 | 1,03 | yok | 0,096 rad, durma yok | ≈ |

Son 1 saniyede m̂ ortalaması: bulanık kapalı 0,342 ± 0,039 kg, bulanık açık 0,345 ± 0,048 kg. Belgede
0,336 ± 0,034 kg.

## Yük kestirimi

Referans hareket, Dünya:

| | Bizde (bulanık kapalı / açık) | Belgede |
|---|---|---|
| 0,3 kg'ı %5 içinde öğrenme süresi (kol 0,3 / başlangıç 0) | 0,300 s / 0,300 s | 0,29 s |
| Olmayan yükü %5 içinde bırakma süresi (kol 0 / başlangıç 0,3) | 0,296 s / 0,296 s | 0,38 s |
| m̂'nin 0,5 kg sınırında kaldığı süre (kol 0,3 / başlangıç 0) | 0,056 s / 0,058 s | 0,06 s |

Kapı görevinde (PS-STSMC, 2 müşteri) m̂ en çok 0,0003 kg olur. Belgeye göre 0'da kalıyordu. Yörüngede (g = 0)
hareketsiz kolda imza sıfırdır ve m̂ hiç değişmez.

## Bulgular

1. **Temel kontrolcüler belgeyi aynen veriyor.** Tablo 4'ün 21 CT/STSMC/FF-STSMC hücresinin hepsi ve Tablo 5'in
   15 hücresinden 13'ü belgedeki sayıyla aynı. Farklı olan iki hücre çemberde, kol 0 / model 0,3 durumunda:
   CT 0,71 s'de duruyor (belgede 0,77 s), FF-STSMC'nin 4 s sonrası hatası 4,37 mm (belgede 4,94 mm). Bunların
   nedenini bulamadım. Aynı çemberin diğer dört hücresi aynen çıkıyor.
2. **PS-STSMC 12 deneyin hepsini iki kipte de bitiriyor.** Mevcut kontrolcülerin 13 kez durduğu deneylerde PS-STSMC
   hiç durmuyor. Eklem hatası tepeleri belgedekine yakın (Dünya 0,107–0,111 rad, yüksek g 0,405–0,409 rad).
3. **Bulanık kapalı PS-STSMC'nin son tutucu hatası belgeden büyük:** belgede 0,013 mm, bizde 0,018–0,024 mm
   (tam model, eksik yük, çember). Olası neden: bu projedeki STSMC ve FF-STSMC tork hesabını yarım örnek sonrası
   için öngörülen q ile yapıyor. PS-STSMC ise şartnamenin c) adımındaki gibi ölçülen q, q̇ ile hesaplıyor. Belgenin
   tam model satırında PS-STSMC değeri STSMC ile birebir aynı (1,4·10⁻⁴; 0,013), yani prototip büyük olasılıkla
   öngörüyü kullanıyordu. Bunu ayrıca denemedim.
4. **Bulanık denetleyici sürekli rejimi çok iyileştiriyor.** Gürültüsüz deneylerde son tutucu hatası 2,5–60 kat,
   ortalama |Δτ| 1,7–7,5 kat küçülüyor. Bedeli tepe hatada: bulanık kapalıya göre tepe eklem hatası çoğu durumda
   %1–12 artıyor (tam modelde 8 kat küçülüyor, Ay 0 / 0,3'te %1 azalıyor). RAL.IT.28 testindeki "en çok %10 büyük"
   koşulu test edilen durumda (Dünya, 0,3 / 0) tutuyor (+%3,7). Ama Dünya 0 / 0,3 (+%12), Ay 0,3 / 0 (+%11) ve
   çember 0 / 0,3 (+%12) durumlarında %10'u geçiyor.
5. **Al-bırakta yakalama anı.** Yakalamadan önce kol duruyor, kayma küçük ve γ ≈ 0,4. Blok aniden gelince ilk
   örneklerde kazanç düşük kalıyor, bu yüzden bulanık açıkken yakalama sonrası tepe biraz daha büyük (9,40 mm'ye
   karşı 9,07 mm; 0,1 kg blokta 5,22 mm'ye karşı 4,83 mm). 0,1 kg blokta iki kip de belgeden kötü (4,0 mm).
6. **Gürültüde bulanık denetleyicinin kazancı yok.** 1 mrad gürültü kaymayı 0,05 rad/s'nin üstünde tutuyor, γ 1'de
   kalıyor. Ortalama |Δτ| 1,03 N·m'ye karşı 1,02 N·m.

## Uygulama notları ve şartnameden sapmalar

- **Sarsıntısız aktarım formülü.** Şartnamedeki dv = dm·M̂_eski⁻¹·Y(q, q̇, q̈_ref) torku tam korumuyor:
  ID_{m̂+dm}(a − dv) − ID_m̂(a) = dm·[ΔM(a − q̈_ref) − dm·ΔM·M̂_eski⁻¹·Y] (ΔM = M1 − M0). 20 rastgele durumda bu
  fark en çok 2,6·10⁻³ N·m çıktı, dolayısıyla 1e-9 N·m testi bu formülle geçemez. Uygulamada tam formül var:
  dv = dm·M̂_yeni⁻¹·Y(q, q̇, a). Bununla fark en çok 2,2·10⁻¹⁶ N·m. Düzeltme v'ye ayrı bir birikim vektörüyle
  ekleniyor, SuperTwistingTerm değişmedi.
- **Süzgeç katsayısı** min(1, dt/T_f) olarak kırpılıyor. Ts = 2 ms ve T_f = 20 ms iken bu 0,1'dir, sonuçları
  etkilemez. Yalnız T_f < Ts girilirse süzgecin ıraksamasını önler.
- **Eski bir test değişti:** `ComparisonListsPdGravityAsFifthController` kontrolcü listesinin 5 ad içermesini
  bekliyordu. PS-STSMC listeye eklendiği için 6 yapıldı. Başka eski test değişmedi.
- **CSV'ye m̂ sütunu eklenmedi**, çünkü iki eski test CSV'nin 32 sütun olmasını bekliyor. m̂ kayıtta
  (`SimulationSample.EstimatedPayloadKg`), canlı okumada ve "Yük kestirimi" grafiğinde var.
