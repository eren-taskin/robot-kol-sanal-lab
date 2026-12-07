// SVG için küçük bir 3B çizici. Hesap değil çizimdir (WEB.S.5): sahnenin yerleri sunucudan gelir; burada yalnız
// parçaların köşeleri verilen matrislerle dünyaya, oradan perspektif kamerayla ekrana taşınır.
//
// Her karede:
//  1. Ağlar (Mesh) bir matrisle dünyaya konur, köşeler kameranın uzayına ve ekrana izdüşürülür (Float32Array'ler).
//  2. Arka yüz ayıklama: normali kameraya bakmayan üçgen çizilmez (iki yüzlü malzemeler hariç: cam, ince levha).
//  3. Düz gölgelendirme: üçgenin tek rengi = taban rengi × (ortam ışığı + Σ yönlü ışık · max(0, n·l)) + parlama
//     (WinForms ArmView3D'nin ışıkları; Theme.Material parlak, Theme.Glow kendi ışığını yayar).
//  4. Ressam algoritması: "zemin" katmanı (masa, kâğıt, alanlar, ızgara, mürekkep) önce ve verildiği sırayla; kalan
//     üçgenler ve 3B çizgiler kameraya uzaklıklarına göre uzaktan yakına sıralanır.
//  5. Tek bir SVG dizgesi: aynı renkte art arda gelen üçgenler tek <path>'te birleşir.

import { AMBIENT, LIGHTS, type Rgb } from './palette'
import type { Mat } from './math3d'
import type { Mesh } from './meshes'
import type { Basis } from './camera'

export interface Material {
  color: Rgb
  /** Saydamlık, 0–1. */
  alpha?: number
  /** Parlak (WinForms Theme.Material: aynasal yansıma). */
  shiny?: boolean
  /** Kendi ışığını yayar (Theme.Glow). */
  glow?: boolean
  /** İki yüzlü: arka yüz de çizilir (cam, ince levha). */
  twoSided?: boolean
}

export interface LineStyle {
  color: Rgb
  alpha?: number
  /** Piksel kalınlık (HelixToolkit LinesVisual3D.Thickness gibi). */
  widthPx?: number
  /** Dünya biriminde kalınlık, m (boru gibi uzaklıkla incelir); verilirse widthPx yerine. */
  widthM?: number
}

export const GROUND = 0
export const SORTED = 1

const NEAR = 0.01
const SPECULAR_POWER = 60
const SPECULAR = 0.35 // düz gölgelendirmede üçgen başına parlama; WPF'in köşe başına parlamasından yumuşak
const GLOW = 110 / 255 // Theme.Glow: yayılan renk, saydamlık 110
/** Işık çarpanının yuvarlama adımı. Büyüdükçe daha çok üçgen tek <path>'te birleşir, boyama hızlanır. */
const LIGHT_STEP = 0.09 // açık temada gölge geçişleri daha yumuşak görünsün
/** Öbekleri birleştirirken kullanılan ekran ızgarasının hücresi, px. */
const CELL_PX = 2

// Işık yönleri (yüzeyden ışığa doğru, birim) bir kez hesaplanır.
const L = LIGHTS.map(l => {
  const n = Math.hypot(...l.dir)
  return { c: l.color.map(v => v / 255) as Rgb, x: -l.dir[0] / n, y: -l.dir[1] / n, z: -l.dir[2] / n }
})
const AMB = AMBIENT.map(v => v / 255) as Rgb

function grow<T extends Float32Array | Int32Array | Uint8Array>(a: T, need: number, make: (n: number) => T): T {
  if (a.length >= need) return a
  const b = make(Math.max(need, a.length * 2))
  b.set(a)
  return b
}

export class Renderer {
  // Bir ağın köşeleri: dünya (w) ve ekran (s), kameraya uzaklık (z).
  private wx = new Float32Array(1024)
  private wy = new Float32Array(1024)
  private wz = new Float32Array(1024)
  private sx = new Float32Array(1024)
  private sy = new Float32Array(1024)
  private sz = new Float32Array(1024)

  // Çizilecek öğeler: tür (0 üçgen, 1 çizgi), 6 ekran koordinatı, derinlik, stil, katman.
  private kind = new Uint8Array(4096)
  private xy = new Float32Array(6 * 4096)
  private depth = new Float32Array(4096)
  private style = new Int32Array(4096)
  private layer = new Uint8Array(4096)
  private count = 0
  private order = new Uint32Array(4096)

  // Stiller (path açılış etiketleri) karelerden karelere korunur; sayısı sınırlıdır.
  private styleIndex = new Map<string | number, number>()
  private styleOpen: string[] = []

  private b!: Basis
  private f = 1
  private cx = 0
  private cy = 0
  private width = 1
  private height = 1

  /** Çizilen üçgen sayısı ve SVG öğesi sayısı (ölçüm için). */
  triangles = 0
  elements = 0

  begin(b: Basis, hfov: number, width: number, height: number) {
    this.b = b
    this.width = width
    this.height = height
    this.cx = width / 2
    this.cy = height / 2
    this.f = width / 2 / Math.tan(hfov / 2)
    this.count = 0
    this.triangles = 0
    this.elements = 0
    if (this.styleOpen.length > 20000) {
      this.styleIndex.clear()
      this.styleOpen = []
    }
  }

  /** Bir dünya noktasının ekran yeri ve uzaklığı; kameranın arkasındaysa null. */
  project(x: number, y: number, z: number): [number, number, number] | null {
    const b = this.b
    const dx = x - b.eye[0], dy = y - b.eye[1], dz = z - b.eye[2]
    const zc = dx * b.f[0] + dy * b.f[1] + dz * b.f[2]
    if (zc < NEAR) return null
    const xc = dx * b.r[0] + dy * b.r[1] + dz * b.r[2]
    const yc = dx * b.u[0] + dy * b.u[1] + dz * b.u[2]
    return [this.cx + (this.f * xc) / zc, this.cy - (this.f * yc) / zc, zc]
  }

  /** Ekrana göre ölçek: uzaklığı zc olan 1 m kaç piksel. */
  pixelsPerMeter(zc: number): number {
    return this.f / zc
  }

  private ensure(n: number) {
    if (this.kind.length >= n) return
    this.kind = grow(this.kind, n, k => new Uint8Array(k))
    this.depth = grow(this.depth, n, k => new Float32Array(k))
    this.style = grow(this.style, n, k => new Int32Array(k))
    this.layer = grow(this.layer, n, k => new Uint8Array(k))
    this.xy = grow(this.xy, 6 * n, k => new Float32Array(k))
    this.order = new Uint32Array(this.kind.length)
  }

  private styleOf(key: string | number, open: () => string): number {
    let i = this.styleIndex.get(key)
    if (i === undefined) {
      i = this.styleOpen.length
      this.styleOpen.push(open())
      this.styleIndex.set(key, i)
    }
    return i
  }

  /** Bir ağı m matrisiyle dünyaya koyup çizim listesine ekler. */
  mesh(mesh: Mesh, m: Mat, mat: Material, layer = SORTED) {
    const n = mesh.pos.length / 3
    if (this.wx.length < n) {
      const k = Math.max(n, this.wx.length * 2)
      this.wx = new Float32Array(k); this.wy = new Float32Array(k); this.wz = new Float32Array(k)
      this.sx = new Float32Array(k); this.sy = new Float32Array(k); this.sz = new Float32Array(k)
    }
    const p = mesh.pos
    const b = this.b
    const ex = b.eye[0], ey = b.eye[1], ez = b.eye[2]
    const { wx, wy, wz, sx, sy, sz } = this
    const m0 = m[0], m1 = m[1], m2 = m[2], m3 = m[3], m4 = m[4], m5 = m[5], m6 = m[6], m7 = m[7], m8 = m[8], m9 = m[9], m10 = m[10], m11 = m[11]
    for (let i = 0; i < n; i++) {
      const x = p[3 * i], y = p[3 * i + 1], z = p[3 * i + 2]
      const X = m0 * x + m1 * y + m2 * z + m3, Y = m4 * x + m5 * y + m6 * z + m7, Z = m8 * x + m9 * y + m10 * z + m11
      wx[i] = X; wy[i] = Y; wz[i] = Z
      const dx = X - ex, dy = Y - ey, dz = Z - ez
      const zc = dx * b.f[0] + dy * b.f[1] + dz * b.f[2]
      sz[i] = zc
      if (zc >= NEAR) {
        const k = this.f / zc
        sx[i] = this.cx + k * (dx * b.r[0] + dy * b.r[1] + dz * b.r[2])
        sy[i] = this.cy - k * (dx * b.u[0] + dy * b.u[1] + dz * b.u[2])
      }
    }
    const t = mesh.tri
    const nt = t.length / 3
    this.ensure(this.count + nt)
    const alpha = mat.alpha ?? 1
    const aq = Math.round(alpha * 50)
    const [br, bg, bb] = mat.color
    for (let k = 0; k < nt; k++) {
      const a = t[3 * k], c = t[3 * k + 1], d = t[3 * k + 2]
      if (sz[a] < NEAR || sz[c] < NEAR || sz[d] < NEAR) continue
      const ux = wx[c] - wx[a], uy = wy[c] - wy[a], uz = wz[c] - wz[a]
      const vx = wx[d] - wx[a], vy = wy[d] - wy[a], vz = wz[d] - wz[a]
      let nx = uy * vz - uz * vy, ny = uz * vx - ux * vz, nz = ux * vy - uy * vx
      const nl = Math.hypot(nx, ny, nz)
      if (nl === 0) continue
      nx /= nl; ny /= nl; nz /= nl
      // Kameraya doğru vektör (üçgenin ilk köşesinden).
      const gx = ex - wx[a], gy = ey - wy[a], gz = ez - wz[a]
      if (nx * gx + ny * gy + nz * gz < 0) {
        if (!mat.twoSided) continue
        nx = -nx; ny = -ny; nz = -nz
      }
      // Işık.
      let r = AMB[0], g = AMB[1], bl = AMB[2], spec = 0
      const gl = Math.hypot(gx, gy, gz)
      for (let i = 0; i < L.length; i++) {
        const l = L[i]
        const dot = nx * l.x + ny * l.y + nz * l.z
        if (dot <= 0) continue
        r += l.c[0] * dot; g += l.c[1] * dot; bl += l.c[2] * dot
        if (mat.shiny && i === 0) {
          // Blinn: ışık ile bakışın ortası.
          let hx = l.x + gx / gl, hy = l.y + gy / gl, hz = l.z + gz / gl
          const hl = Math.hypot(hx, hy, hz)
          hx /= hl; hy /= hl; hz /= hl
          const nh = nx * hx + ny * hy + nz * hz
          if (nh > 0) spec = SPECULAR * Math.pow(nh, SPECULAR_POWER)
        }
      }
      // Işık çarpanları LIGHT_STEP'lik adımlara yuvarlanır (renk mutlak değil, göreli yuvarlanır: koyu renk tonunu
      // korur). Komşu üçgenler aynı rengi alıp tek <path>'te birleşir; tek path'in içinde kenar yumuşatma çizgisi olmaz.
      if (mat.glow) { r += GLOW; g += GLOW; bl += GLOW }
      r = Math.round(r / LIGHT_STEP) * LIGHT_STEP
      g = Math.round(g / LIGHT_STEP) * LIGHT_STEP
      bl = Math.round(bl / LIGHT_STEP) * LIGHT_STEP
      spec = Math.round(spec / LIGHT_STEP) * LIGHT_STEP * 255
      const qr = Math.min(255, Math.round(br * r + spec))
      const qg = Math.min(255, Math.round(bg * g + spec))
      const qb = Math.min(255, Math.round(bb * bl + spec))
      const key = ((qr << 16) | (qg << 8) | qb) * 64 + aq
      const s = this.styleOf(key, () => {
        const fill = `#${((qr << 16) | (qg << 8) | qb).toString(16).padStart(6, '0')}`
        // Opak üçgenler aynı renkte ince bir kenarla çizilir: komşu üçgenlerin arasındaki kenar yumuşatma çizgisi kapanır.
        return alpha < 1
          ? `<path fill="${fill}" fill-opacity="${(aq / 50).toFixed(2)}" d="`
          : `<path fill="${fill}" stroke="${fill}" stroke-width=".6" d="`
      })
      const o = this.count++
      this.kind[o] = 0
      this.layer[o] = layer
      this.style[o] = s
      this.depth[o] = (sz[a] + sz[c] + sz[d]) / 3
      const j = 6 * o
      this.xy[j] = sx[a]; this.xy[j + 1] = sy[a]
      this.xy[j + 2] = sx[c]; this.xy[j + 3] = sy[c]
      this.xy[j + 4] = sx[d]; this.xy[j + 5] = sy[d]
      this.triangles++
    }
  }

  /**
   * Kırık çizgi (dünya noktaları x, y, z ardışık). pairs: noktalar uç uca çiftlerdir (HelixToolkit LinesVisual3D gibi),
   * değilse ardışık noktalar birleşir. Her parça ayrı derinlikle sıralanır.
   */
  line(points: ArrayLike<number>, style: LineStyle, layer = SORTED, pairs = false) {
    const n = points.length / 3
    if (n < 2) return
    const segs = pairs ? n >> 1 : n - 1
    this.ensure(this.count + segs)
    const alpha = style.alpha ?? 1
    let prev: [number, number, number] | null = null
    for (let k = 0; k < segs; k++) {
      const i = pairs ? 2 * k : k
      const a = pairs ? this.project(points[3 * i], points[3 * i + 1], points[3 * i + 2]) : (prev ?? this.project(points[3 * i], points[3 * i + 1], points[3 * i + 2]))
      const c = this.project(points[3 * i + 3], points[3 * i + 4], points[3 * i + 5])
      prev = c
      if (!a || !c) continue
      const zc = (a[2] + c[2]) / 2
      const w = style.widthM !== undefined ? Math.max(0.6, style.widthM * this.f / zc) : (style.widthPx ?? 1)
      const wq = Math.round(w * 4) / 4
      const key = `l${style.color.join(',')}|${alpha}|${wq}`
      const s = this.styleOf(key, () => {
        const [r, g, b] = style.color
        return `<path fill="none" stroke="rgb(${r},${g},${b})"${alpha < 1 ? ` stroke-opacity="${alpha.toFixed(2)}"` : ''} stroke-width="${wq}" stroke-linecap="round" d="`
      })
      const o = this.count++
      this.kind[o] = 1
      this.layer[o] = layer
      this.style[o] = s
      this.depth[o] = zc
      const j = 6 * o
      this.xy[j] = a[0]; this.xy[j + 1] = a[1]; this.xy[j + 2] = c[0]; this.xy[j + 3] = c[1]
    }
  }

  /** Zemin katmanı ve sıralanmış katman, iki ayrı SVG dizgesi (arada gölge çizilir). */
  render(): { ground: string; sorted: string } {
    const n = this.count
    let ng = 0, ns = 0
    const order = this.order
    // Önce zemin (verildiği sıra), sonra sıralanacaklar.
    for (let i = 0; i < n; i++) if (this.layer[i] === GROUND) order[ng++] = i
    const start = ng
    for (let i = 0; i < n; i++) if (this.layer[i] !== GROUND) order[start + ns++] = i
    const depth = this.depth
    order.subarray(start, start + ns).sort((a, b) => depth[b] - depth[a])
    return { ground: this.emit(0, start), sorted: this.emit(start, start + ns) }
  }

  // Öbekler (art arda çizilecek aynı stildeki öğeler): stil, ilk ve son öğe; öğelerin bağlı listesi.
  private bStyle = new Int32Array(1024)
  private bHead = new Int32Array(1024)
  private bTail = new Int32Array(1024)
  private next = new Int32Array(4096)
  // Ekran ızgarası: her hücreye en son dokunan öbek; her stilin en son öbeği.
  private cells = new Int32Array(0)
  private lastOfStyle = new Int32Array(0)

  /**
   * Sıralı öğeleri öbeklere toplar ve yazar. Bir öğe, kendi stilindeki en son öbeğe katılabilir, yeter ki o öbekten
   * sonra gelen hiçbir öbek öğenin kapladığı ekran hücrelerine (CELL_PX'lik ızgara, çevreleyen kutuyla, temkinli)
   * dokunmamış olsun: o zaman öğeyi öne almak ressam sırasını değiştirmez. Aynı öbekteki öğeler tek <path> olur; öğe
   * sayısı, tarayıcının dizge ayrıştırması ve stil hesabı azalır.
   */
  private emit(from: number, to: number): string {
    const xy = this.xy
    const order = this.order
    if (this.next.length < this.kind.length) this.next = new Int32Array(this.kind.length)
    const next = this.next
    const cols = Math.ceil(this.width / CELL_PX) + 2, rows = Math.ceil(this.height / CELL_PX) + 2
    if (this.cells.length < cols * rows) this.cells = new Int32Array(cols * rows)
    const cells = this.cells
    cells.fill(-1, 0, cols * rows)
    if (this.lastOfStyle.length < this.styleOpen.length) this.lastOfStyle = new Int32Array(this.styleOpen.length * 2)
    const lastOfStyle = this.lastOfStyle
    lastOfStyle.fill(-1)
    const cell = (v: number, n: number) => Math.min(n - 1, Math.max(0, Math.floor(v / CELL_PX) + 1))
    let nb = 0
    for (let k = from; k < to; k++) {
      const i = order[k]
      const s = this.style[i]
      const j = 6 * i
      const m = this.kind[i] === 0 ? 1 : 4 // kenar ya da çizgi kalınlığı payı, px
      const c0 = cell(Math.min(xy[j], xy[j + 2], this.kind[i] === 0 ? xy[j + 4] : xy[j]) - m, cols)
      const c1 = cell(Math.max(xy[j], xy[j + 2], this.kind[i] === 0 ? xy[j + 4] : xy[j]) + m, cols)
      const r0 = cell(Math.min(xy[j + 1], xy[j + 3], this.kind[i] === 0 ? xy[j + 5] : xy[j + 1]) - m, rows)
      const r1_ = cell(Math.max(xy[j + 1], xy[j + 3], this.kind[i] === 0 ? xy[j + 5] : xy[j + 1]) + m, rows)
      let target = lastOfStyle[s]
      if (target >= 0) {
        // Hücrelerinden birine bu öbekten sonra başka öbek dokunduysa katılamaz.
        for (let r = r0; r <= r1_ && target >= 0; r++)
          for (let c = c0; c <= c1; c++) if (cells[r * cols + c] > target) { target = -1; break }
      }
      next[i] = -1
      if (target < 0) {
        if (nb === this.bStyle.length) {
          const grow2 = (a: Int32Array) => { const c = new Int32Array(a.length * 2); c.set(a); return c }
          this.bStyle = grow2(this.bStyle)
          this.bHead = grow2(this.bHead)
          this.bTail = grow2(this.bTail)
        }
        target = nb++
        this.bStyle[target] = s
        this.bHead[target] = i
        this.bTail[target] = i
        lastOfStyle[s] = target
      } else {
        next[this.bTail[target]] = i
        this.bTail[target] = i
      }
      for (let r = r0; r <= r1_; r++)
        for (let c = c0; c <= c1; c++) if (cells[r * cols + c] < target) cells[r * cols + c] = target
    }
    let out = ''
    for (let b = 0; b < nb; b++) {
      out += this.styleOpen[this.bStyle[b]]
      for (let i = this.bHead[b]; i >= 0; i = next[i]) {
        const j = 6 * i
        out += this.kind[i] === 0
          ? `M${r1(xy[j])} ${r1(xy[j + 1])}L${r1(xy[j + 2])} ${r1(xy[j + 3])}L${r1(xy[j + 4])} ${r1(xy[j + 5])}Z`
          : `M${r1(xy[j])} ${r1(xy[j + 1])}L${r1(xy[j + 2])} ${r1(xy[j + 3])}`
      }
      out += '"/>'
    }
    this.elements += nb
    return out
  }

  get size(): [number, number] {
    return [this.width, this.height]
  }
}

/** Bir ondalığa yuvarlar (SVG dizgesi kısa kalsın). */
function r1(v: number): number {
  return Math.round(v * 10) / 10
}
