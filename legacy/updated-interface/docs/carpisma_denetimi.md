# Çarpışma denetimi: kol ve taşınan nesne sahnenin içinden geçiyor mu?

Bu belge, `updated-interface` içindeki bütün görevlerde kolun, tutucunun ve taşınan nesnenin sahnedeki başka bir
katının içinden geçip geçmediğini ölçer. Önce düzeltmeden önceki ölçüm, sonra düzeltmeler ve düzeltmeden sonraki
ölçüm gelir. Sonraki ölçümün kalıcı biçimi RAL.IT.29 testleridir (`RobotArmLab.Tests/CollisionClearanceTests.cs`).

## Eski denetim neyi görmüyordu

`LabSession.Collision.cs` çarpışmayı yalnız `TaskGeometry.Obstacles` listesiyle arıyordu. Liste pota direği ve panosu,
kutunun bütün hacmi, engel ve reçel kolisinin çevreleyen kutusundan oluşur. Kol üç kapsülle anlatılıyordu. Taşınan
blok yalnız A→B taşıma, kutuya bırakma ve engel görevlerinde, küre olarak ekleniyordu. Bu yüzden şunlar hiç
denetlenmiyordu:

- masa (kolun masaya inmesi ayrıca simülatörde, yalnız eklem noktalarıyla denetleniyor),
- bant, raylar, merdaneler, dolum makinesi,
- koli tabanı, duvarları ve ara duvarları (tek tek),
- banttaki ve kolideki kavanozlar ve taşınan kavanoz,
- masadaki ve kuledeki bloklar,
- kutunun cam duvarları ve kaide (tek tek),
- çember halkası, kapı kanadı, tutamak, duvar, müşteriler, restoranın masası ve sandalyeleri,
- top ve kalem,
- tutucunun gerçek boyu: parmak uçları takım noktasının 21 mm ötesine, açık parmaklar yanlara 68 mm'ye uzanır.

## Yeni çarpışma modeli

Model `RobotArmLab.Core/Collision` klasöründedir. Düzeltmeden sonra oturuma da bağlandı: durum etiketindeki
çarpışma uyarısı artık bu modelden gelir (bkz. "Canlı denetim").

- **Kol:** 17 kutu (`ArmBody`). Her ROBOTIS parçası (`Assets/OpenManipulatorX/*.stl`) kendi uzuv çerçevesinde
  boyuna 1–3 dilime bölündü. Her dilimin kutusu o dilimdeki bütün STL köşelerini içine alır. Parmaklar açıklığa göre
  ekrandaki gibi yana kayar. Test, bütün köşelerin kutuların içinde kaldığını doğrular. Kutular gerçek parçadan biraz
  büyüktür, bu yüzden ölçülen açıklıklar gerçek açıklığın alt sınırıdır.
- **Sahne:** `CollisionScene`, 3B görünümün çizdiği ölçülerle kurulur. Döndürülmüş nesneler yönlü kutu, kavanoz,
  direk, merdane ve müşteri silindir, top ve baş küre, çember halkası 24 kapsül olarak anlatılır.
- **Taşınan nesne:** blok, kavanoz, top ve kalem takım çerçevesine bağlanır. Bu nesneler tutucuyla değil, sahneyle
  karşılaştırılır.
- **Uzaklık:** iki dışbükey katı arasında GJK ile kesin en kısa uzaklık hesaplanır. Kesişmede batma derinliği iki
  katının iç noktalarından 7×7×7 ızgarayla kestirilir. Bu kestirimin belirsizliği ızgara aralığı kadardır.

### Çift türleri

| Tür | Çift | Çarpışma sayılır | Açıklık istenir |
|---|---|---|---|
| Engel | kol ya da taşınan nesne ile engel, masa, başka nesne | her kesişme | evet (hedef ≥ 10 mm) |
| Kavrama | tutucu (tutucu gövdesi, parmaklar) ile o an kavranacak nesne | 1 mm'den derin batma | hayır |
| Taşıyan yüzey | taşınan nesne ile oturduğu yüzey (masa, bant, koli tabanı, kuledeki blok) | 1 mm'den derin batma | hayır |

Kavranacak nesne şudur: blok görevlerinde blok, kulede o bacağın bloğu, reçelde o bacağın kavanozu, kapıda tutamak.
Tabana bağlı iki parça (taban ve omuz gövdesi) masayla karşılaştırılmaz.

## Yöntem

- Her görev varsayılan ayarlarıyla, hesaplanmış tork (CT) kontrolcüsüyle koşturuldu. Kontrolcünün modeli kolun kendisi
  için kesindir, tahmini yük 0'dır. Taşınan nesnenin kütlesi kontrolcüye bildirilmez, çünkü kontrolcünün modeli koşu
  sırasında değişmiyor.
- Koşu süresi görevin planından alındı (plan süresi + 1 s). Eklem, Kartezyen ve çember görevlerinde koşu 10 s'dir.
- Her 10 ms'de iki kol ölçüldü:
  - **Referans kol:** o anın q_ref'i, ileri kinematikle. Bu, kontrolcüden bağımsız planlanan yoldur.
  - **Gerçek kol:** simülasyonun q'su.
- Hareketli nesneler (bloklar, kavanozlar, kapı, müşteriler) iki ölçümde de oturumdaki yerlerindedir. Taşınan nesne
  her kolun kendi takım çerçevesine bağlanır.
- Fırlatılmış top ve kutuya düşen blok bırakılınca kendi fizik modelleriyle çarpışır. Bu nesnelerin bırakıldıktan
  sonra kolla teması ölçülmedi.

## Önce: ölçüm sonuçları

Açıklık, engel türündeki çiftlerin en küçük uzaklığıdır. Eksi değer, en derin batmadır.

| Görev | Kol | Çarpışma | İlk çarpışma anı (s) | İlk çarpışan | En küçük açıklık (mm) ve çift |
|---|---|---|---|---|---|
| Eklem basamağı | referans | yok | — | — | 35,9 · üst kol ↔ masa |
| | gerçek (CT) | yok | — | — | 35,9 · üst kol ↔ masa |
| Beşinci derece yörünge | referans | yok | — | — | 35,9 · üst kol ↔ masa |
| | gerçek (CT) | yok | — | — | 35,9 · üst kol ↔ masa |
| Kartezyen hedef | referans | yok | — | — | 32,4 · üst kol ↔ masa |
| | gerçek (CT) | yok | — | — | 32,4 · üst kol ↔ masa |
| Çember izleme | referans | yok | — | — | 31,2 · üst kol ↔ masa |
| | gerçek (CT) | yok | — | — | 31,2 · üst kol ↔ masa |
| A→B taşıma | referans | yok | — | — | 9,3 · sol parmak ↔ masa (kavrarken) |
| | gerçek (CT) | **var** | 3,13 | taşınan blok ↔ masa, 2,3 mm | 6,9 · sol parmak ↔ masa |
| Engelden kaçınma (açık) | referans | yok | — | — | 9,3 · sol parmak ↔ masa (kavrarken) |
| | gerçek (CT) | **var** | 3,13 | taşınan blok ↔ masa, 2,3 mm | 6,9 · sol parmak ↔ masa |
| Engelden kaçınma (kapalı) | referans | **var** (bilerek) | 5,16 | sağ parmak ↔ engel | −20,0 · taşınan blok ↔ engel |
| | gerçek (CT) | **var** (bilerek) | 3,13 | taşınan blok ↔ masa; 5,16'da sağ parmak ↔ engel | −20,0 · sağ parmak ↔ engel |
| Kutuya bırakma | referans | yok | — | — | **1,0** · sağ parmak ↔ kutu duvarı |
| | gerçek (CT) | **var** | 3,13 | taşınan blok ↔ masa; 5,72'de sağ parmak ↔ kutu duvarı, 2,4 mm | −2,4 · sağ parmak ↔ kutu duvarı |
| Üst üste dizme | referans | yok | — | — | **3,4** · sol parmak ↔ 3. blok |
| | gerçek (CT) | **var** | 3,13 | taşınan blok ↔ masa; 15,94'te ↔ 1. blok, 24,48'de ↔ 2. blok | 3,4 · sol parmak ↔ 3. blok |
| Şekil ve yazı çizimi | referans | **var** | 2,24 | sol ve sağ parmak ↔ masa, 10,7 mm | −10,7 · parmaklar ↔ masa |
| | gerçek (CT) | **var** | 2,24 | sol ve sağ parmak ↔ masa, 10,7 mm | −10,7 · parmaklar ↔ masa |
| Basket atışı | referans | yok | — | — | 31,2 · üst kol ↔ masa |
| | gerçek (CT) | yok | — | — | 31,2 · üst kol ↔ masa |
| Reçel paketleme | referans | **var** | 15,87 | taşınan kavanoz ↔ 1. kavanoz | −11,7 · taşınan kavanoz ↔ 3. kavanoz |
| | gerçek (CT) | **var** | 4,84 | taşınan kavanoz ↔ bant, 2,0 mm | −11,6 · taşınan kavanoz ↔ 3. kavanoz |
| Restoran kapısı | referans | yok | — | — | **7,4** · sol parmak ↔ kapı kanadı |
| | gerçek (CT) | yok | — | — | 7,4 · sol parmak ↔ kapı kanadı |

### Çarpışan bütün çiftler

| Görev | Kol | Çift | İlk anı (s) | En derin batma (mm) |
|---|---|---|---|---|
| A→B taşıma, engel (açık) | gerçek | taşınan blok ↔ masa | 3,13 | 2,3 |
| Engel (kapalı) | referans ve gerçek | sağ parmak ↔ engel | 5,16 | 20,0 |
| | referans ve gerçek | taşınan blok ↔ engel | 5,34 | 20,0 |
| | referans ve gerçek | sol parmak ↔ engel | 5,51 | 20,0 |
| Kutuya bırakma | gerçek | taşınan blok ↔ masa | 3,13 | 2,0 |
| | gerçek | sağ parmak ↔ kutu duvarı | 5,72 | 2,4 |
| | gerçek | taşınan blok ↔ kutu duvarı | 5,83 | 1,1 |
| Üst üste dizme | gerçek | taşınan blok ↔ masa | 3,13 | 2,3 |
| | gerçek | taşınan blok ↔ 1. blok | 15,94 | 2,3 |
| | gerçek | taşınan blok ↔ 2. blok | 24,48 | 2,1 |
| Çizim | referans ve gerçek | sol ve sağ parmak ↔ masa | 2,24 | 10,7 |
| Reçel paketleme | gerçek | taşınan kavanoz ↔ bant | 4,84 | 2,0 |
| | gerçek | taşınan kavanoz ↔ koli tabanı | 8,13 | 2,3 |
| | referans ve gerçek | taşınan kavanoz ↔ 1. kavanoz | 15,87 | 6,6 |
| | referans ve gerçek | sağ parmak ↔ 1. kavanoz | 17,2 | 10,2 |
| | referans ve gerçek | taşınan kavanoz ↔ 3. kavanoz | 34,51 | 11,7 |
| | referans ve gerçek | sağ parmak ↔ 3. kavanoz | 35,8 | 10,2 |

## Nedenler

- **Çizim:** kalemle çizerken takım noktası kâğıdın 10 mm üstündedir (`DrawingPlan.PenDownZM`). Parmak uçları takım
  noktasının 20,7 mm ötesindedir. Bu yüzden parmaklar her çizgide masaya 10,7 mm girer. Kalemin ucu parmakların
  ötesine taşmıyor.
- **Reçel paketleme:**
  - Taşıma yüksekliğinde kavanozun altı koli duvarlarının 12 mm üstündedir. Kolideki kavanozların tepesi ise 52 mm'dedir.
    Taşınan kavanoz yatay giderken daha önce konan kavanozların içinden geçer.
  - Kapalı parmak uçlarının dış yüzü eksenden 36,7 mm uzaktadır, bırakırken (açıklık 0,5) 44,5 mm. Yandaki bölmedeki
    kavanozun kenarı ise eksenden 32,3 mm uzaktadır (bölme aralığı 45 mm). Kavanoz bölmesine inerken parmak uçları komşu
    kavanoza girer, kapalıyken bile.
  - Parmaklar bu kolda hep tabana dik yönde açılır, bileğin kendi ekseninde dönmesi yoktur. Bu yüzden 2×2 kolide her
    yan komşu parmak doğrultusundadır.
- **Kutuya bırakma:** 45° eğik bırakma duruşunda sağ parmak kutunun cam duvarına 1,0 mm yaklaşır. CT'nin küçük izleme
  hatası bunu 2,4 mm batmaya çevirir. Blok ağzın 3 cm üstünden bırakılıyor, kutuya inmiyor.
- **Üst üste dizme:** kol bir sonraki bloğa tam açık parmaklarla iner. Açık parmak 3. blokla arasında 3,4 mm bırakır.
  Bloklar tabandan 17 cm uzakta, 25° arayla durur.
- **Bütün taşıma görevlerinde gerçek kol:** kavrama anında tesisin yükü birden 0,1 kg artar, kontrolcünün modeli ise
  aynı kalır. Kol 2–2,3 mm çöker ve bloğu masaya, kuledeki bloğa ya da koli tabanına bastırır. Referans yolda bu
  batma yoktur. Çökme kontrolcünün yükü bilmemesinden doğar, planın kendisinden değil.
- **A→B taşıma ve engel:** kavrarken parmak uçları masanın 9,3 mm üstündedir (kavrama yüksekliği 30 mm). İstenen
  10 mm payın 0,7 mm altındadır.
- **Kapı:** kapı açılırken sol parmak kapı kanadına 7,4 mm yaklaşır. Çarpışma yoktur, ama istenen 10 mm payın
  altındadır. Mevcut kapı testi STL köşeleriyle 5 mm ister ve geçer.
- **Engel (kaçınma kapalı):** blok bilerek 9 cm yükseklikten düz taşınır ve engele çarpar. Bu öğretici davranıştır,
  korunacak.

### Karşılaştırma: tahmini yük = taşınan nesnenin kütlesi

CT'nin tahmini yükü baştan taşınan nesnenin kütlesine (0,1 kg) eşitlenince, tutucu boşken model bu kez fazla yük
varsayar:

- A→B taşımada parmaklar masaya 3,0 mm, taşınan blok 7,6 mm batar.
- Kutuya bırakmada ve kulede bilek eklemi (q4) sınırını aşar, koşu 7,40 s'de ve 1,98 s'de durur.
- Reçelde kavanozların bir kısmı yakalanamaz.

Bu yüzden ana tablo tahmini yük 0 iledir. Kontrolcünün modeli koşu sırasında değişmedikçe iki ayar da taşıma
görevlerinde "kesin model" sayılamaz.

## Modelin sınırları

- Kol kutuları gerçek parçadan biraz büyüktür. Açıklıklar alt sınırdır.
- Kendi kendine çarpışma (kolun bir parçasının ötekine girmesi) ölçülmedi.
- Topun file ile teması ve bırakılan nesnelerin fiziği bu denetimin dışındadır.
- Kapının açısı ve kavanozların yerleri gerçek koşudan alındığı için referans ölçümü bu nesnelerde gerçek koşuya
  birkaç milimetre bağımlıdır.

## Düzeltmeler

Güvenli yükseklikler sahneden hesaplanır (`Tasks/SafeHeight.cs`). Kural: yol üstündeki en yüksek nesnenin tepesi +
en az 20 mm pay + en alçak noktanın (taşınan nesnenin altı ya da parmak uçları) takım noktasının altındaki uzaklığı.
En alçak noktanın yeri kolun parça kutularından ölçülür. Yaklaşma ve uzaklaşma her görevde dikeydir.

| Görev | Değişiklik |
|---|---|
| A→B taşıma, engel, kutu, kule | Kavrama yüksekliği 30 mm'den 31 mm'ye çıktı: parmak uçları masanın 10 mm üstünde kalır. Taşıma yüksekliği önerilen 90 mm ile güvenli yükseklikten büyüğüdür. |
| Engelden kaçınma (açık) | Aşırma yüksekliği sahneden: engelin tepesi + 20 mm + 45° eğik tutucuda en alçak nokta. |
| Engelden kaçınma (kapalı) | Değişmedi. Blok bilerek engele çarpar (öğretici). |
| Kutuya bırakma | Kol A'nın üstünde 45° eğilip güvenli yüksekliğe çıkar, o yükseklikte bloğun ortası kutunun ortasının tam üstüne gelir, dikey iner ve bloğun altı ağzın 10 mm üstündeyken bırakır. Sonra dikey kalkar, geri çekilir. Bırakmaya kadarki süre aynıdır. |
| Üst üste dizme | Alanlar ve kule tabandan 13 cm'de, kaynak bloklar +10°, +45°, +80°'de. Taşıma yüksekliği kulenin o anki tepesinden hesaplanır (51, 76, 101 mm). Üçüncü blok 17 cm'de taşınamazdı: orada dik tutucu en çok 99 mm'ye çıkar. Tutucu bloklara 0,2 açıklıkla iner. Son bacaktan sonra kol erişebildiği en yüksek noktada durur (parmaklar kulenin 12 mm üstünde). |
| Çizim | Kalemin ucu parmak uçlarının 21 mm önündedir (takım noktasının 42 mm ötesi). Kâğıda yalnız kalem değer. Kalem 12 mm kalkar. Kâğıdın ortası 18 cm'den 17 cm'ye alındı, yoksa on karakterlik yazının uzak ucunda kalem kalkamazdı. Uç hesabı, yol ve 3B kalem aynı sabitleri kullanır. Başka görevlerin uç noktası değişmedi. |
| Reçel paketleme | Bölme aralığı 62 mm, koli 124 mm. Koli tabandan 11,3 cm'de (dört bölme de 106 mm'lik taşıma yüksekliğinde erişilebilir). Bölmeler önce banttan uzak yandan doldurulur. Kavanoz bandın üstünde rayların 20 mm üstüne çıkar, bölmenin sırasının yayından koliye girer, bölmenin tam üstünde dikey iner. Parmaklar bırakırken ve kalkarken kapalı kalır, koliden çekilirken açılır. Ara duvarlar 3 mm kalınlıkla modelde ve 3B'de. |
| Restoran kapısı | Tutamak kanattan 50 mm yerine 56 mm uzakta: kapıya yakın parmak kanada 13 mm'den çok yaklaşmaz. |
| Basket | Değişmedi. Sahneye en az 31 mm uzak kalır. |

### Görevden yük bilgisi (yalnız test)

`ClosedLoopSettings.TaskPayloadOracle` varsayılan olarak kapalıdır. Açıkken taşınan nesnenin kütlesi kavrayınca
kontrolcünün modeline yazılır, bırakınca silinir. Yalnız modeline yük yazılan kontrolcüleri etkiler: CT, STSMC,
FF-STSMC ve PD+G. PS-STSMC'nin kestirimine dokunmaz. Yalnız yolların geometrisini doğrulayan RAL.IT.29 testleri
açar. Kontrolcü karşılaştırmalarında kapalı kalır. Kullanılırsa tabloda ayrı ve "oracle" diye etiketlenmelidir.

### Canlı denetim

Oturum her ilerlemenin sonunda kolu ve taşınan nesneyi bütün sahneyle karşılaştırır. Taşınan nesnenin taşıyan
yüzeye ve tutucunun kavranan nesneye 3 mm'ye kadar batması değme sayılır. Kontrolcü taşınan kütleyi bilmezse kol
kavrayınca birkaç milimetre çöker, tesiste yüzeyin karşı kuvveti yoktur. Engellerle her kesişme çarpışmadır.

## Sonra: ölçüm sonuçları

Referans yol ve CT koşusu, yük bilgisi açıkken (RAL.IT.29'un koşulları). Son sütun, yük bilgisi kapalıyken CT
koşusudur (uygulamanın varsayılanı).

| Görev | Referans: çarpışma | Referans: en küçük açıklık (mm) ve çift | CT, yük bilgisi açık | CT, yük bilgisi kapalı |
|---|---|---|---|---|
| Eklem basamağı | yok | 35,9 · üst kol ↔ masa | çarpışma yok | çarpışma yok |
| Beşinci derece yörünge | yok | 35,9 · üst kol ↔ masa | çarpışma yok | çarpışma yok |
| Kartezyen hedef | yok | 32,4 · üst kol ↔ masa | çarpışma yok | çarpışma yok |
| Çember izleme | yok | 31,2 · üst kol ↔ masa | çarpışma yok | çarpışma yok |
| A→B taşıma | yok | 10,3 · sol parmak ↔ masa | çarpışma yok | blok kavrarken masaya 2,3 mm basar |
| Engelden kaçınma (açık) | yok | 10,3 · sol parmak ↔ masa | çarpışma yok | blok kavrarken masaya 2,3 mm basar |
| Engelden kaçınma (kapalı) | **var, bilerek** (5,16 s, yalnız engelle) | −20,0 · taşınan blok ↔ engel | yalnız engelle | yalnız engelle; kavrarken masaya 2,3 mm |
| Kutuya bırakma | yok | 10,3 · sol parmak ↔ masa | çarpışma yok | blok kavrarken masaya 2,0 mm basar |
| Üst üste dizme | yok | 10,3 · sol parmak ↔ masa | çarpışma yok | blok masaya ve alttaki bloğa 2,2 mm basar |
| Şekil ve yazı çizimi | yok | 21,3 · sol parmak ↔ masa | çarpışma yok | çarpışma yok |
| Basket atışı | yok | 31,2 · üst kol ↔ masa | çarpışma yok | çarpışma yok |
| Reçel paketleme | yok | 10,3 · sol parmak ↔ 1. kavanoz | çarpışma yok | kavanoz kavrarken banda 2,0 mm basar |
| Restoran kapısı | yok | 13,3 · sol parmak ↔ kapı kanadı | çarpışma yok | çarpışma yok |

Yük bilgisi kapalıyken CT'de görülen bütün temaslar taşınan nesne ile oturduğu yüzey arasındadır ve 3 mm'nin altındadır.

### PD+G'nin bilinen sınırı: kavanozu banda bastırması

Reçel paketlemede PD+G kavanozu kavrarken banda 5,1 mm bastırır (4,88 s). Canlı denetimin 3 mm sınırını geçtiği için
durum etiketinde "taşınan kavanoz ↔ bant" uyarısı çıkar; uyarı bilerek gizlenmez, eşik değiştirilmedi. Nedeni ayrı
koşularla ayrıldı:

| Koşu | Kavanoz ↔ bant, en derin batma |
|---|---|
| Referans yol (planın kendisi) | 0,8 mm (çarpışma sayılmaz) |
| CT, yük bilgisi kapalı | 2,0 mm |
| PD+G, yük bilgisi kapalı | **5,1 mm** |
| PD+G, yük bilgisi açık | 1 mm'nin altında (çarpışma yok) |

Kavrama yüksekliği bunun nedeni değildir: aynı yol, kontrolcü kavanozun kütlesini bildiğinde banda basmaz. Neden
PD+G'nin yapısıdır. Bu kontrolcü yalnız kendi modelindeki yerçekimini besler; kavanoz kavranınca eklenen 0,1 kg'ı
yalnız PD terimi karşılar, bu da kalıcı bir sarkma demektir. Bu PD+G'nin bilinen sınırıdır.
`JamPackingTests` bu durumu sınar: dört kavanoz kolide, koliye ve kavanozlara çarpma yok, PD+G'nin banda basması
çarpışma kaydında görünüyor.

Referans yoldaki 0,8 mm batma modelin bir ayrıntısıdır: kavanoz masaya (z = 0) oturur, çizilen kayışın üstü ise
0,8 mm'dedir. Bu, değme izin payının (1 mm) içindedir.

### Sınırlar ve görev sonuçları (yük bilgisi açık)

| Görev | En büyük referans eklem hızı (rad/s) | En büyük tork (N·m) | Sonuç |
|---|---|---|---|
| Eklem basamağı | 0,00 | 4,10 (basamakta sınırda) | hedef açılarda |
| Beşinci derece yörünge | 0,75 | 0,44 | hedef açılarda |
| Kartezyen hedef | 0,72 | 0,45 | hedefte |
| Çember izleme | 0,58 | 0,44 | çember çiziliyor |
| A→B taşıma | 1,76 | 0,67 | blok B'ye gitti, A'ya döndü |
| Engelden kaçınma | 1,76 | 0,68 | blok B'de |
| Kutuya bırakma | 2,62 | 0,73 | blok kutuda |
| Üst üste dizme | 2,45 | 0,48 | üç blok kulede, devrilen yok |
| Çizim | 1,40 | 0,64 | çizim bitti |
| Basket | 4,22 | 1,65 | sayı |
| Reçel paketleme | 4,53 | 0,69 | dört kavanoz kolide |
| Restoran kapısı | 1,65 | 0,45 | bir döngü tamam |

Eklem hız sınırı 4,8 rad/s, tork sınırı 4,1 N·m. Hiçbir koşu eklem sınırında durmadı.
