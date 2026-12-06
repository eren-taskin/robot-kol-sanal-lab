# Deney föyü

| Dosya | İçerik |
|---|---|
| `deney_foyu.pdf` | Derlenmiş föy; sitenin indirdiği dosya |
| `deney_foyu.tex` | Kaynak |
| `figures/` | Föydeki ekran görüntüleri (`.tex` onları `figures/...` yoluyla alır) |

Sunucu föyü doğrudan bu klasörden okur (`src/RobotArm.Api/appsettings.json`, `ExperimentSheet:Path`) ve
`GET /api/simulation/experiment-sheet` ile `RobotArm_Deney_Foyu.pdf` adıyla verir. PDF'i değiştirmek için sunucuyu
yeniden derlemek gerekmez. Dosya yokken uç 404 döner.

**Dosya adı değişmemeli.** PDF bu klasörde `deney_foyu.pdf` adıyla durmalı; adı ya da yeri değişirse uç 404 döner.

## Derleme

- **Overleaf:** `deney_foyu.tex` ile `figures/` klasörünü yükleyin (klasör adı aynı kalsın), derleyiciyi **pdfLaTeX**
  seçin, çıkan PDF'i bu klasöre `deney_foyu.pdf` adıyla koyun.
- **Yerelde:** bu klasörde `pdflatex deney_foyu.tex` (çapraz başvurular için iki kez). Derleme artıkları (`.aux`, `.log`,
  `.out`, `.synctex.gz`) `.gitignore`'dadır.

Bir şekil dosyası eksikse föy yerine kesik çizgili bir "SCREENSHOT" kutusu basar; derleme durmaz.

**Sorumlu:** Merve
