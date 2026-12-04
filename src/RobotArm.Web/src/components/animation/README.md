# animation

Kolun ve sahnenin çizimi (SVG, kılavuz 2.12 ve 7.5). Sayfa kinematik hesaplamaz (WEB.S.5): kolun parçaları karedeki uzuv
çerçevelerine (`linkFrames`), nesneler `RunInfo.staticObjects` ∪ `Frame.sceneObjects`'e göre yerleşir.

- `ArmPanel.tsx`: ortadaki panel. Varsayılan 3B; köşedeki "3B | 2B" düğmesiyle eski iki görünüş geri gelir.
- `ArmView3D.tsx`: WinForms `ArmView3D`'nin karşılığı. Bir `<g>`'ye `useRef` ile erişir ve sahneyi en çok 30 Hz'de tek bir
  SVG dizgesi olarak yazar (üçgenler React ile tek tek çizilmez). Tampondaki kareleri sırayla oynatır (sunucu saniyede
  ~15 yığın gönderir, her yığında 7 kare). Fare: sol sürükle döndür, tekerlek yakınlaştır, sağ sürükle kaydır, çift tık
  sıfırla; hazır görünümler İzometrik, Ön, Yan, Üst. Köşede `sceneText` ve zilin durumu. Ölçüm için `data-fps`,
  `data-draw-ms`, `data-triangles`, `data-elements` öznitelikleri (ekranda gösterilmez).
- `ArmView.tsx`: 2B, yandan (x–z) ve üstten (x–y) iki görünüş (eski görünüm, değişmedi).
- `scene3d/`: küçük SVG çizicisi.
  - `renderer.ts`: köşeleri tipli dizilerde (Float32Array) dünyaya ve perspektif kamerayla ekrana taşır, arka yüzleri
    ayıklar, düz gölgelendirir (WinForms'un ortam ışığı ve üç yönlü ışığı), ressam algoritmasıyla sıralar (zemin
    katmanı önce), aynı renkli ve ekranda araya başka öbek girmeyen üçgenleri tek `<path>`'te birleştirir.
  - `armModel.ts`: `public/models/omx` parçaları (ROBOTIS OpenMANIPULATOR-X, Apache-2.0; `tools/mesh/simplify-omx.mjs`
    ile 2874 üçgene sadeleştirildi) ya da `armGeometry`'den yedek gövde (ArmModel3D.BuildFallback); masadaki yumuşak
    gölge.
  - `sceneBuilder.ts`: sahne nesnelerinin her türü WinForms `ArmScene3D`, `TaskProps3D`, `Markers3D`, `Belt3D`, `Jam3D`,
    `DoorProps3D`, `Restaurant3D`'deki biçim, ölçü ve renkle; uç izi (dört soluklukta), çarpışma küresi, uçtaki yük.
  - `human.ts`: müşteri figürü (`Human3D`): oranlar, renkler, yürüyüş ve oturuş duruşu.
  - `collision.ts`: çarpışma metnindeki adları ("parça ↔ katı") nesnelere ve kol parçalarına eşler; ilgili nesne kırmızı.
  - `camera.ts`, `meshes.ts`, `math3d.ts`, `palette.ts`: kamera, birim ağlar, matrisler, renkler.

**Sorumlu:** Hasan Ata
