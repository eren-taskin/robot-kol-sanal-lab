// Sahne nesnelerinin 3B çizimi: WinForms ArmScene3D, TaskProps3D, Markers3D, Belt3D, Jam3D, DoorProps3D, Restaurant3D
// ve Human3D'deki her nesne aynı biçim, boyut ve renkle. Yer, boyut, yön ve durum sunucudandır (RunInfo.staticObjects ∪
// Frame.sceneObjects: posM, sizeM, rotation, dimsM, stateText; sözleşme 2.4, 2.6). Burada kinematik yoktur: kutu,
// silindir, küre ve düzlem ağları verilen merkeze ve yöne konur. Yalnız çizim süsü olan ölçüler (pencerenin yeri, tente,
// saksı, tabaklar, kutunun yazısı …) WinForms'taki sabitlerdir ve sunucunun verdiği nesnelere göre yerleşir.

import type { Frame, SceneObject } from '../../../types/robotArm'
import { add, apply, frameMatrix, mul, pipe, rotX, scaleAt, translate, type Mat, type Vec3 } from './math3d'
import { box, cone, plane, sphere, torus } from './meshes'
import { C, scene, type Rgb } from './palette'
import { GROUND, type LineStyle, type Material, type Renderer } from './renderer'
import { drawCustomer, type Gait } from './human'

export interface Label { at: Vec3; text: string; color: Rgb; size: number }

export interface SceneContext {
  /** Sabit nesneler ve karedeki nesneler birlikte (kimlikler tektir). */
  objects: SceneObject[]
  frame: Frame | null
  /** Çarpışmada adı geçen nesnelerin kimlikleri. */
  highlight: ReadonlySet<string>
  /** Bandın hızı, m/s (ok işaretlerinin akışı; çizim süsü, koşunun ayarından). */
  beltSpeedMps: number
  /** Müşterilerin yürüyüş evreleri (kimliğe göre). */
  gaits: Map<string, Gait>
  /** Uç izi: x, y, z ardışık, eskisi önce (sayfa karelerden seçer; RunInfo.trail*). */
  trail: Float32Array
  trailCount: number
}

const deg = Math.PI / 180

// ---- Malzemeler (Theme.Material parlak, Theme.Glow ışıyan) ----
const shiny = (color: Rgb, alpha = 1): Material => ({ color, alpha, shiny: true })
const glow = (color: Rgb, alpha = 1): Material => ({ color, alpha, glow: true })

// ---- WinForms'taki çizim sabitleri (fiziğe girmez) ----
const TrailBuckets = 4 // ArmScene3D: iz dört parçaya bölünür, eskisi soluk
const ChevronStepM = 0.04 // Belt3D
const BlinkS = 0.5 // DoorProps3D.Decor: zil yarım saniyede bir yanıp söner
const WindowZ = 0.72, WindowWidth = 0.6, WindowHeight = 0.32, HandleLegFraction = 0.8 // DoorProps3D.Parts
const WallAlpha = 38 / 255, WindowAlpha = 90 / 255
const PlinthM = 0.03, PaneM = 0.075, MullionM = 0.004, MullionProudM = 0.002, FasciaProudM = 0.004
const BellPlateM = 0.003, BellPlateScale = 3, BellDepthM = 0.004
const TopThicknessM = 0.004, ClothDropM = 0.01, ClothOverhangM = 0.003, LegDiameterM = 0.004, LegInsetM = 0.006 // Restaurant3D
const PlateRadiusM = 0.009, PlateThicknessM = 0.0015, PlateInsetM = 0.012, GlassRadiusM = 0.0028, GlassHeightM = 0.011
const VaseRadiusM = 0.004, VaseHeightM = 0.014, FlowerRadiusM = 0.006
const ChairHalfM = 0.015, ChairBackHeightM = 0.04, ChairBoardM = 0.003
const AwningTopZ = 0.235, AwningDropM = 0.03, AwningDepthM = 0.07, AwningOverhangM = 0.02, AwningStripes = 7, AwningSheetM = 0.002, ValanceM = 0.012
const LampZ = 0.165, LampOutM = 0.012, LampRadiusM = 0.005, LampSideM = 0.018
const PotHeightM = 0.03, PotTopRadiusM = 0.012, PotBottomRadiusM = 0.009, PlantRadiusM = 0.012, PlantOutM = 0.03, PlantSideM = 0.045
const MenuX = 0.36, MenuOutM = 0.07, MenuWidthM = 0.035, MenuHeightM = 0.05, MenuLeanDeg = 12

const RED = C.rim

/** Nesnenin yerel → dünya matrisi (posM + R·p; R null ise eksenlere hizalı). */
function objectMatrix(o: SceneObject): Mat {
  return frameMatrix(o.rotation, o.posM)
}

/** Büyük yüzlü kutuyu ~4 cm'lik parçalara böler (ressam algoritmasının sıralaması için). */
function boxFor(lx: number, ly: number, lz: number, step = 0.04) {
  const n = (l: number) => Math.min(16, Math.max(1, Math.ceil(l / step)))
  return box(n(lx), n(ly), n(lz))
}

/** Yerel çerçevede merkez ve ölçüyle kutu. */
function slab(r: Renderer, m: Mat, c: Vec3, s: Vec3, mat: Material, layer?: number) {
  r.mesh(boxFor(s[0], s[1], s[2]), mul(m, scaleAt(c[0], c[1], c[2], s[0], s[1], s[2])), mat, layer)
}

function tube(r: Renderer, m: Mat, a: Vec3, b: Vec3, diameter: number, mat: Material, seg = 12) {
  r.mesh(cone(seg, 1, true), mul(m, pipe(a, b, diameter)), mat)
}

function ball(r: Renderer, m: Mat, c: Vec3, radius: number, mat: Material, lon = 12, lat = 8) {
  r.mesh(sphere(lon, lat), mul(m, scaleAt(c[0], c[1], c[2], radius, radius, radius)), mat)
}

/** Yerel noktaları dünyaya çevirip çizgi olarak çizer. */
function lines(r: Renderer, m: Mat, pts: Vec3[], style: LineStyle, layer?: number, pairs = false) {
  const flat = new Float32Array(3 * pts.length)
  pts.forEach((p, i) => flat.set(apply(m, p[0], p[1], p[2]), 3 * i))
  r.line(flat, style, layer, pairs)
}

function worldLine(r: Renderer, pts: number[][], style: LineStyle, layer?: number, pairs = false) {
  const flat = new Float32Array(3 * pts.length)
  pts.forEach((p, i) => { flat[3 * i] = p[0]; flat[3 * i + 1] = p[1]; flat[3 * i + 2] = p[2] })
  r.line(flat, style, layer, pairs)
}

const IDENT = frameMatrix(null, [0, 0, 0])

/** Zemin katmanındaki nesnelerin sırası: masa, zeminler, kâğıt, alanlar (üsttekiler sonra). */
function groundRank(o: SceneObject): number {
  if (o.type === 17) return 0
  if (o.id === 'restaurantFloor' || o.id === 'sidewalk') return 1
  if (o.id === 'runner' || o.id === 'doorMat') return 2
  if (o.type === 18) return 3
  if (o.type === 1) return 4
  return -1
}

/** Sahneyi çizer; etiketleri (ekranda en üstte yazılacak) döndürür. */
export function drawScene(r: Renderer, ctx: SceneContext): Label[] {
  const labels: Label[] = []
  const { objects, frame } = ctx
  const t = frame?.tS ?? 0
  const hl = (o: SceneObject) => ctx.highlight.has(o.id)
  const tint = (o: SceneObject, c: Rgb) => (hl(o) ? RED : c)
  const byId = new Map(objects.map(o => [o.id, o]))

  // ---- Zemin katmanı: önce, verildiği sırayla ----
  const ground = objects.filter(o => groundRank(o) >= 0).sort((a, b) => groundRank(a) - groundRank(b))
  const spots = objects.filter(o => o.type === 1)
  for (const o of ground) {
    const m = objectMatrix(o)
    const [sx, sy, sz] = o.sizeM
    if (o.type === 17) {
      drawTable(r, o)
    } else if (o.type === 18) {
      // Kâğıt (ArmScene3D): beyaz dikdörtgen, z = 0,3 mm.
      r.mesh(plane(), mul(m, scaleAt(0, 0, 0.0003, sx, sy, 1)), { color: tint(o, C.paper) }, GROUND)
    } else if (o.type === 1) {
      // Hedef alanı: 6 cm'lik parlayan kare (A mor; birden çok alanda sonuncusu camgöbeği) ve yanında harfi.
      const last = spots.length > 1 && spots[spots.length - 1] === o
      const color = tint(o, last ? C.padB : C.pad)
      r.mesh(plane(), mul(m, scaleAt(0, 0, 0.0004, sx, sy, 1)), glow(color, 200 / 255), GROUND)
      const u = [Math.cos(o.yawRad), Math.sin(o.yawRad)]
      labels.push({ at: [o.posM[0] + u[0] * 0.055, o.posM[1] + u[1] * 0.055, 0.01], text: o.id.replace(/^spot/, ''), color, size: 16 })
    } else {
      // Restoranın zemini, kaldırım, yürüme şeridi, paspas: ince levhalar, üst yüzleri.
      const color = o.id === 'restaurantFloor' ? C.woodFloor : o.id === 'sidewalk' ? C.stone : o.id === 'runner' ? C.runner : C.armDark
      r.mesh(plane(Math.ceil(sx / 0.1), Math.ceil(sy / 0.1)), mul(translate(o.posM[0], o.posM[1], o.posM[2] + sz / 2), scaleAt(0, 0, 0, sx, sy, 1)),
        shiny(tint(o, color)), GROUND)
    }
  }
  // Zemindeki çizgiler: kılavuz ve mürekkep (kâğıdın üstünde).
  for (const o of objects) {
    if (!o.pointsM) continue
    if (o.type === 13 && o.id.startsWith('guide')) worldLine(r, o.pointsM, { color: scene.guide, widthPx: 1.5 }, GROUND)
    else if (o.type === 16) worldLine(r, o.pointsM, { color: C.inkLine, widthPx: 3 }, GROUND)
  }

  // ---- Sıralanan katman ----
  let carriesObject = false
  const customers: SceneObject[] = []
  for (const o of objects) {
    if (groundRank(o) >= 0) continue
    const m = objectMatrix(o)
    const [sx, sy, sz] = o.sizeM
    switch (o.type) {
      case 0: { // blok (kule: turuncu, pembe, sarı)
        carriesObject = true
        const n = Number(o.id.replace(/\D/g, '')) || 1
        slab(r, m, [0, 0, 0], [sx, sy, sz], shiny(tint(o, [C.block, C.pink, C.payload][(n - 1) % 3])))
        break
      }
      case 2: drawDropBox(r, o, m, hl(o), labels); break
      case 14: slab(r, m, [0, 0, 0], [sx, sy, sz], shiny(tint(o, C.armDark))); break // kaide
      case 3: drawObstacleLike(r, o, m, byId, hl(o), labels); break
      case 4: carriesObject = true; drawJar(r, o, m, hl(o)); break
      case 5: drawBelt(r, o, m, t, ctx.beltSpeedMps, hl(o)); break
      case 6: drawCrate(r, o, m, hl(o)); break
      case 7: drawPen(r, o, m, hl(o)); break
      case 8: { // top: turuncu küre ve iki dikiş halkası
        carriesObject = true
        const rad = sx / 2
        ball(r, m, [0, 0, 0], rad, shiny(tint(o, C.ball)), 14, 10)
        const ring = (f: (a: number) => Vec3) => Array.from({ length: 33 }, (_, i) => f((2 * Math.PI * i) / 32))
        const rr = rad + 0.0002
        const seam: LineStyle = { color: C.seam, widthM: 0.0012 }
        lines(r, m, ring(a => [rr * Math.cos(a), rr * Math.sin(a), 0]), seam)
        lines(r, m, ring(a => [rr * Math.cos(a), 0, rr * Math.sin(a)]), seam)
        break
      }
      case 9: drawHoop(r, o, byId, hl(o)); break
      case 10: if (o.pointsM) worldLine(r, o.pointsM, { color: C.net, alpha: 235 / 255, widthPx: 1.6 }, undefined, true); break
      case 11: drawDoor(r, o, m, hl(o)); break
      case 12: customers.push(o); break
      case 13: if (o.pointsM && !o.id.startsWith('guide')) worldLine(r, o.pointsM, { color: tint(o, C.target), widthM: 0.003 }); break
      case 15: drawBell(r, o, t, hl(o)); break
      case 19: ball(r, m, [0, 0, 0], sx / 2, glow(tint(o, C.target))); break // hedef: ⌀ 14 mm parlayan küre
      case 20: drawDecor(r, o, hl(o), labels); break
    }
  }

  // Müşteriler (Human3D): oturuyorsa kalça sandalyenin oturağında.
  const chair = objects.find(o => o.id.startsWith('chair'))
  const seat = chair?.dimsM?.seatHeightM ?? 0
  const seen = new Set<string>()
  for (const o of customers) {
    seen.add(o.id)
    let gait = ctx.gaits.get(o.id)
    if (!gait) { gait = { x: NaN, y: NaN, phase: 0 }; ctx.gaits.set(o.id, gait) }
    drawCustomer(r, {
      index: (Number(o.id.replace(/\D/g, '')) || 1) - 1,
      feet: [o.posM[0], o.posM[1], o.posM[2] - o.sizeM[2] / 2],
      headingRad: o.yawRad,
      seated: o.stateText === 'oturdu',
      heightM: o.sizeM[2],
      headRadiusM: o.dimsM?.headRadiusM ?? 0.1 * o.sizeM[2],
      seatHeightM: seat,
      highlight: hl(o),
    }, gait)
  }
  for (const id of ctx.gaits.keys()) if (!seen.has(id)) ctx.gaits.delete(id) // gizlenen figürün evresi sıfırlanır

  // Restoranın dışı (Restaurant3D.Outside): duvarın yerine göre tente, lambalar, saksılar, menü tahtası.
  const wallLeft = byId.get('wallLeft'), wallRight = byId.get('wallRight')
  if (wallLeft && wallRight) drawOutside(r, wallLeft, wallRight)

  if (frame) {
    // Uçtaki yük (ArmScene3D.SetPayload): sarı küre; taşınan nesne görünüyorsa yok.
    if (frame.payloadKg > 0 && !carriesObject) ball(r, IDENT, frame.toolPosM as Vec3, 0.018, shiny(C.payload))
    // Çarpışma noktası (Markers3D.SetCollision): kırmızı yarı saydam küre.
    if (frame.collision) ball(r, IDENT, frame.collision.posM as Vec3, 0.03, shiny(C.rim, 120 / 255))
  }

  // Uç izi (ArmScene3D.SetTrail): dört parça, eskisi soluk ve ince.
  const n = ctx.trailCount
  for (let b = 0; b < TrailBuckets && n > 1; b++) {
    const from = Math.max(0, Math.floor((n * b) / TrailBuckets) - (b > 0 ? 1 : 0)), to = Math.floor((n * (b + 1)) / TrailBuckets)
    if (to - from < 2) continue
    r.line(ctx.trail.subarray(3 * from, 3 * to), { color: C.trail, alpha: (45 + 70 * b) / 255, widthPx: 2 + b * 0.8 })
  }
  return labels
}

// ---------------- Nesneler ----------------

/** Masa (ArmScene3D.CreateTable): koyu parlak levha, 5 cm'de bir ızgara (10 cm'de kalın), kenarında mor-camgöbeği şerit. */
function drawTable(r: Renderer, o: SceneObject) {
  const [cx, cy, cz] = o.posM
  const [lx, ly, lz] = o.sizeM
  r.mesh(box(Math.ceil(lx / 0.1), Math.ceil(ly / 0.1), 1), scaleAt(cx, cy, cz, lx, ly, lz), shiny(scene.table), GROUND)
  const top = cz + lz / 2 + 0.0001
  const x0 = cx - lx / 2, x1 = cx + lx / 2, y0 = cy - ly / 2, y1 = cy + ly / 2
  const minor: number[] = [], major: number[] = []
  const nx = Math.round(lx / 0.05), ny = Math.round(ly / 0.05)
  for (let i = 0; i <= nx; i++) (i % 2 === 0 ? major : minor).push(x0 + i * 0.05, y0, top, x0 + i * 0.05, y1, top)
  for (let j = 0; j <= ny; j++) (j % 2 === 0 ? major : minor).push(x0, y0 + j * 0.05, top, x1, y0 + j * 0.05, top)
  r.line(Float32Array.from(minor), { color: scene.gridGlow, widthPx: 0.8 }, GROUND, true)
  r.line(Float32Array.from(major), { color: scene.gridGlow, widthPx: 1.4 }, GROUND, true)
  const corners = [[x0, y0], [x1, y0], [x1, y1], [x0, y1]]
  for (let k = 0; k < 4; k++) {
    const a = corners[k], b = corners[(k + 1) % 4]
    r.line(Float32Array.of(a[0], a[1], top, b[0], b[1], top), { color: k % 2 === 0 ? C.pad : C.padB, widthPx: 2.5 }, GROUND)
  }
}

/** Kutu (TaskProps3D.SetDropBox): yarı saydam cam taban ve dört duvar, ağzında parlayan kenarlar, üstünde "KUTU". */
function drawDropBox(r: Renderer, o: SceneObject, m: Mat, red: boolean, labels: Label[]) {
  const [sx, , sz] = o.sizeM
  const half = sx / 2, w = o.dimsM?.wallM ?? 0.003, fl = o.dimsM?.floorM ?? 0.003
  const color = red ? RED : C.padB
  const glass = shiny(color, 110 / 255)
  const bottom = -sz / 2
  slab(r, m, [0, 0, bottom + fl / 2], [sx, sx, fl], glass)
  const wh = sz - fl, wz = bottom + fl + wh / 2
  slab(r, m, [half - w / 2, 0, wz], [w, sx, wh], glass)
  slab(r, m, [-half + w / 2, 0, wz], [w, sx, wh], glass)
  slab(r, m, [0, half - w / 2, wz], [sx, w, wh], glass)
  slab(r, m, [0, -half + w / 2, wz], [sx, w, wh], glass)
  const rim = sz / 2
  for (const a of [half, half - w]) {
    const c: Vec3[] = [[-a, -a, rim], [a, -a, rim], [a, a, rim], [-a, a, rim], [-a, -a, rim]]
    lines(r, m, c, { color, widthPx: 2.5 })
  }
  labels.push({ at: apply(m, 0, 0, rim + 0.03), text: 'KUTU', color, size: 13 })
}

/** "Engel" türündeki nesneler: görevin engeli, potanın panosu ve direği, dolum makinesi, restoranın duvarı, masası, sandalyeleri. */
function drawObstacleLike(r: Renderer, o: SceneObject, m: Mat, byId: Map<string, SceneObject>, red: boolean, labels: Label[]) {
  const [sx, sy, sz] = o.sizeM
  const tint = (c: Rgb) => (red ? RED : c)
  if (o.id === 'obstacle') {
    // Engel (Markers3D.SetObstacle): sarı kutu, üst kenarında turuncu parlayan çizgi.
    slab(r, m, [0, 0, 0], [sx, sy, sz], shiny(tint(C.payload)))
    const h = sz / 2, a = sx / 2, b = sy / 2
    lines(r, m, [[-a, -b, h], [a, -b, h], [a, b, h], [-a, b, h], [-a, -b, h]], { color: C.block, widthPx: 3 })
  } else if (o.id === 'hoopBoard') {
    // Pano: beyaz yarı saydam levha ve önünde kırmızı nişan karesi (TaskProps3D.SetHoop, BoardSquare).
    slab(r, m, [0, 0, 0], [sx, sy, sz], shiny(tint(C.board), 225 / 255))
    const hoop = [...byId.values()].find(x => x.type === 9)
    if (hoop) {
      const bx = o.posM[0] - sx / 2 - 0.0008, z0 = hoop.posM[2] + 0.005, z1 = hoop.posM[2] + 0.05, y = 0.035
      worldLine(r, [[bx, -y, z0], [bx, y, z0], [bx, y, z1], [bx, -y, z1], [bx, -y, z0]], { color: C.rim, widthPx: 2.5 })
    }
  } else if (o.id === 'hoopPole') {
    // Direk ve panoya uzanan kol (koyu borular).
    const x = o.posM[0], top = o.posM[2] + sz / 2
    tube(r, IDENT, [x, 0, 0], [x, 0, top], sx, shiny(tint(C.armDark)))
    const board = byId.get('hoopBoard')
    if (board) {
      const bx = board.posM[0] - board.sizeM[0] / 2, mid = board.posM[2]
      tube(r, IDENT, [x, 0, mid], [bx + 0.006, 0, mid], 0.012, shiny(tint(C.armDark)))
    }
  } else if (o.id === 'filler') {
    // Dolum makinesi (Jam3D.Filler): koyu gövde, önünde kavanozların çıktığı parlayan ağız, üstünde reçel kazanı, "REÇEL".
    const [x, y] = o.posM
    slab(r, IDENT, [x, y, 0.05], [0.11, 0.1, 0.1], shiny(tint(C.armDark)))
    slab(r, IDENT, [x, y - 0.051, 0.032], [0.04, 0.003, 0.06], glow(C.lid))
    tube(r, IDENT, [x, y, 0.1], [x, y, 0.14], 0.05, shiny(tint(C.jam)), 16)
    labels.push({ at: [x, y, 0.17], text: 'REÇEL', color: C.lid, size: 13 })
  } else if (o.id === 'wallLeft' || o.id === 'wallRight') {
    drawWall(r, o, byId, red)
  } else if (o.id === 'wallTop') {
    drawFascia(r, o, byId, red)
  } else if (o.id === 'diningTable') {
    drawDiningTable(r, o, byId, red)
  } else if (o.id.startsWith('chair')) {
    drawChair(r, o, m, red)
  } else {
    slab(r, m, [0, 0, 0], [sx, sy, sz], shiny(tint(C.armDark)))
  }
}

/** Kavanoz (Jam3D.BuildJar): reçel, krem etiket, cam gövde, kırmızı kapak; yerel z kavanozun ekseni, taban −h/2'de. */
function drawJar(r: Renderer, o: SceneObject, m: Mat, red: boolean) {
  const rad = o.sizeM[0] / 2, h = o.sizeM[2], b = -h / 2
  const cyl = (z0: number, z1: number, radius: number, mat: Material) => tube(r, m, [0, 0, b + z0], [0, 0, b + z1], 2 * radius, mat, 12)
  cyl(0.0005, 0.74 * h, 0.92 * rad, shiny(red ? RED : C.jam))
  cyl(0.26 * h, 0.58 * h, 1.02 * rad, shiny(C.label))
  cyl(0, 0.86 * h, rad, shiny([230, 240, 255], 70 / 255))
  cyl(0.86 * h, h, rad, shiny(red ? RED : C.lid))
}

/** Bant (Belt3D): koyu kayış, iki yanında parlayan raylar, uçlarında silindirler, üstünde hızla akan ok işaretleri. */
function drawBelt(r: Renderer, o: SceneObject, m: Mat, t: number, speed: number, red: boolean) {
  const [sx, sy, sz] = o.sizeM
  const d = o.dimsM ?? {}
  const half = sx / 2, z0 = -sz / 2
  slab(r, m, [0, 0, 0], [sx, sy, sz], shiny(red ? RED : C.armDark))
  const rw = d.railWidthM ?? 0.004, rh = d.railHeightM ?? 0.02, gap = d.railGapM ?? 0.004
  for (const side of [-1, 1]) slab(r, m, [side * (half + gap), 0, z0 + rh / 2], [rw, sy, rh], glow(C.padB))
  const rz = z0 + (d.rollerZM ?? sz / 2), rr = d.rollerRadiusM ?? sz / 2
  for (const y of [sy / 2, -sy / 2]) tube(r, m, [-half, y, rz], [half, y, rz], 2 * rr, shiny(C.armLight), 12)
  // Ok işaretleri −y yönünde akar: kayma = (hız · t) mod adım (çizim süsü).
  const shift = ((speed * t) % ChevronStepM + ChevronStepM) % ChevronStepM
  const top = sz / 2 + 0.0004
  const pts: Vec3[] = []
  for (let y = sy / 2 - shift; y > -sy / 2 + 0.02; y -= ChevronStepM) {
    const tip: Vec3 = [0, y - 0.012, top]
    pts.push([-0.02, y, top], tip, tip, [0.02, y, top])
  }
  if (pts.length) lines(r, m, pts, { color: C.padB, widthPx: 2 }, undefined, true)
}

/** Koli (Jam3D.Crate): karton taban, dört duvar, 2×2 bölmeyi ayıran iki ara duvar. */
function drawCrate(r: Renderer, o: SceneObject, m: Mat, red: boolean) {
  const [side, , h] = o.sizeM
  const half = side / 2, d = o.dimsM ?? {}
  const wall = d.boardM ?? 0.004, fl = d.floorM ?? 0.004, div = d.dividerHeightM ?? h * 0.7
  const mat = shiny(red ? RED : C.cardboard)
  const b = -h / 2
  slab(r, m, [0, 0, b + fl / 2], [side, side, fl], mat)
  slab(r, m, [half, 0, 0], [wall, side, h], mat)
  slab(r, m, [-half, 0, 0], [wall, side, h], mat)
  slab(r, m, [0, half, 0], [side, wall, h], mat)
  slab(r, m, [0, -half, 0], [side, wall, h], mat)
  slab(r, m, [0, 0, b + div / 2], [wall, side, div], mat)
  slab(r, m, [0, 0, b + div / 2], [side, wall, div], mat)
}

/** Kalem (TaskProps3D.SetPen): mor gövde ve koyu koni uç; yerel x kalemin ekseni, uç +x'te. */
function drawPen(r: Renderer, o: SceneObject, m: Mat, red: boolean) {
  const len = o.sizeM[0], d = o.sizeM[1]
  const tip: Vec3 = [len / 2, 0, 0], tail: Vec3 = [-len / 2, 0, 0], base: Vec3 = [len / 2 - 0.016, 0, 0]
  r.mesh(cone(12, 1, true), mul(m, pipe(tail, base, d)), glow(red ? RED : C.pen))
  r.mesh(cone(12, 0.0008 / 0.009, true), mul(m, pipe(base, tip, 0.018)), shiny(C.armDark))
}

/** Pota çemberi (TaskProps3D.SetHoop): kırmızı parlayan simit ve panoya bağlayan kısa boru. */
function drawHoop(r: Renderer, o: SceneObject, byId: Map<string, SceneObject>, red: boolean) {
  const R = o.dimsM?.rimRadiusM ?? o.sizeM[0] / 2, tubeR = o.dimsM?.tubeRadiusM ?? o.sizeM[2] / 2
  const [x, y, z] = o.posM
  r.mesh(torus(tubeR / R, 28, 6), scaleAt(x, y, z, R, R, R), glow(red ? RED : C.rim))
  const board = byId.get('hoopBoard')
  if (board) tube(r, IDENT, [board.posM[0] - board.sizeM[0] / 2, 0, z], [x + R, 0, z], 0.006, glow(C.rim), 8)
}

/** Kapı kanadı (DoorProps3D.Leaf): ahşap kanat, camlı pencere, düşey metal tutamak ve iki ayağı. */
function drawDoor(r: Renderer, o: SceneObject, m: Mat, red: boolean) {
  const [w, t, h] = o.sizeM
  const d = o.dimsM ?? {}
  r.mesh(box(3, 1, 6), mul(m, scaleAt(0, 0, 0, w, t, h)), shiny(red ? RED : C.wood))
  slab(r, m, [0, 0, WindowZ * h - h / 2], [WindowWidth * w, t * 1.2, WindowHeight * h], shiny(C.glass, WindowAlpha))
  // Tutamak: dimsM menteşenin dibine göredir (kanadın yerel köşesi −w/2, −t/2, −h/2).
  const o0: Vec3 = [-w / 2, -t / 2, -h / 2]
  const x = d.handleXM ?? 0.08, y = d.handleYM ?? -0.05, zc = d.handleZM ?? 0.1, half = d.handleHalfLengthM ?? 0.03
  const dia = d.handleDiameterM ?? 0.008
  const metal = shiny(C.metal)
  tube(r, m, add(o0, [x, y, zc - half]), add(o0, [x, y, zc + half]), dia, metal, 8)
  for (const s of [-1, 1]) {
    const z = zc + s * HandleLegFraction * half
    tube(r, m, add(o0, [x, y, z]), add(o0, [x, 0, z]), dia, metal, 8)
  }
}

/** Zil (DoorProps3D.Bell): metal plaka ve dışarı (+y) bakan düğme; basılınca yarım saniyede bir yanıp söner. */
function drawBell(r: Renderer, o: SceneObject, t: number, red: boolean) {
  const [x, y, z] = o.posM
  const rad = o.sizeM[0] / 2
  slab(r, IDENT, [x, y + BellPlateM / 2, z], [BellPlateScale * rad, BellPlateM, BellPlateScale * rad], shiny(C.metal))
  const lit = o.stateText === 'yanıyor' && Math.floor(t / BlinkS) % 2 === 0
  tube(r, IDENT, [x, y + BellPlateM, z], [x, y + BellPlateM + BellDepthM, z], 2 * rad,
    red ? shiny(RED) : lit ? glow(C.warn) : shiny(C.armDark), 12)
}

/** Süsler (tür 20): menteşe ve takoz koyu borular, tabelanın yazısı; zeminler zemin katmanında çizilir. */
function drawDecor(r: Renderer, o: SceneObject, red: boolean, labels: Label[]) {
  const [x, y, z] = o.posM
  if (o.id === 'sign') {
    labels.push({ at: [x, y, z], text: o.stateText || 'RESTORAN', color: C.gold, size: 15 })
    return
  }
  const h = o.sizeM[2]
  if (h > 0.003) tube(r, IDENT, [x, y, z - h / 2], [x, y, z + h / 2], o.sizeM[0], shiny(red ? RED : C.armDark), 10)
}

/** Vitrin (DoorProps3D.Walls): kapının bir yanında taş süpürgelik, cam ve dikey kayıtlar; kapı aralığının çerçevesi. */
function drawWall(r: Renderer, o: SceneObject, byId: Map<string, SceneObject>, red: boolean) {
  const x0 = o.posM[0] - o.sizeM[0] / 2, x1 = o.posM[0] + o.sizeM[0] / 2, y = o.posM[1], t = o.sizeM[1]
  const top = byId.get('wallTop')
  const h = top ? top.posM[2] - top.sizeM[2] / 2 : o.sizeM[2]
  const w = x1 - x0, cx = (x0 + x1) / 2
  slab(r, IDENT, [cx, y, PlinthM / 2], [w, t, PlinthM], shiny(red ? RED : C.plinth))
  slab(r, IDENT, [cx, y, (PlinthM + h) / 2], [w, t, h - PlinthM], shiny(red ? RED : C.glass, WallAlpha))
  const panes = Math.max(1, Math.round(w / PaneM))
  for (let i = 0; i <= panes; i++)
    r.mesh(box(), scaleAt(x0 + (i * w) / panes, y, (PlinthM + h) / 2, MullionM, t + MullionProudM, h - PlinthM), shiny(C.armDark))
}

/** Tabela bandı (DoorProps3D.Walls) ve kapı aralığının iki yüzdeki parlayan çerçevesi (FrameLines). */
function drawFascia(r: Renderer, o: SceneObject, byId: Map<string, SceneObject>, red: boolean) {
  const left = byId.get('wallLeft'), right = byId.get('wallRight')
  const minX = left ? left.posM[0] - left.sizeM[0] / 2 : o.posM[0] - o.sizeM[0] / 2
  const maxX = right ? right.posM[0] + right.sizeM[0] / 2 : o.posM[0] + o.sizeM[0] / 2
  const h = o.posM[2] - o.sizeM[2] / 2, topZ = o.posM[2] + o.sizeM[2] / 2, y = o.posM[1], t = o.sizeM[1]
  slab(r, IDENT, [(minX + maxX) / 2, y, (h + topZ) / 2], [maxX - minX, t + FasciaProudM, topZ - h], shiny(red ? RED : C.fascia))
  const dx0 = o.posM[0] - o.sizeM[0] / 2, dx1 = o.posM[0] + o.sizeM[0] / 2
  for (const f of [y - t / 2, y + t / 2]) worldLine(r, [[dx0, f, 0], [dx0, f, h], [dx1, f, h], [dx1, f, 0]], { color: C.padB, widthPx: 2.5 })
}

/** Restoran masası (Restaurant3D.Table): dört ayak, tabla, sarkan örtü, her sandalyenin önünde tabak ve bardak, vazo ve çiçek. */
function drawDiningTable(r: Renderer, o: SceneObject, byId: Map<string, SceneObject>, red: boolean) {
  const [cx, cy] = o.posM
  const hx = o.sizeM[0] / 2 - 0.003, hy = o.sizeM[1] / 2 - 0.003, top = o.posM[2] + o.sizeM[2] / 2
  const wood = shiny(red ? RED : C.darkWood)
  for (const i of [-1, 1])
    for (const j of [-1, 1]) {
      const x = cx + i * (hx - LegInsetM), y = cy + j * (hy - LegInsetM)
      tube(r, IDENT, [x, y, 0], [x, y, top - TopThicknessM], LegDiameterM, wood, 6)
    }
  slab(r, IDENT, [cx, cy, top - TopThicknessM / 2], [2 * hx, 2 * hy, TopThicknessM], wood)
  slab(r, IDENT, [cx, cy, top - ClothDropM / 2 + 0.0005], [2 * (hx + ClothOverhangM), 2 * (hy + ClothOverhangM), ClothDropM], shiny(red ? RED : C.cloth))
  const z = top + 0.0005
  for (const chair of [...byId.values()].filter(c => c.id.startsWith('chair'))) {
    const sx = chair.posM[0], sy = chair.posM[1]
    let ux = cx - sx, uy = cy - sy
    const d = Math.hypot(ux, uy) || 1
    ux /= d; uy /= d
    const edge = Math.abs(ux) > 0.5 ? hx : hy
    let px = cx - ux * (edge - PlateInsetM)
    const py = cy - uy * (edge - PlateInsetM)
    if (Math.abs(ux) < 0.5) px = sx
    tube(r, IDENT, [px, py, z], [px, py, z + PlateThicknessM], 2 * PlateRadiusM, shiny(C.porcelain), 10)
    const gx = px + uy * PlateRadiusM * 1.4 + ux * PlateRadiusM, gy = py - ux * PlateRadiusM * 1.4 + uy * PlateRadiusM
    tube(r, IDENT, [gx, gy, z], [gx, gy, z + GlassHeightM], 2 * GlassRadiusM, shiny([0xd8, 0xee, 0xff], 110 / 255), 8)
  }
  tube(r, IDENT, [cx, cy, top], [cx, cy, top + VaseHeightM], 2 * VaseRadiusM, shiny(C.burgundy), 8)
  ball(r, IDENT, [cx, cy, top + VaseHeightM + FlowerRadiusM * 0.6], FlowerRadiusM, shiny(C.gold), 8, 6)
}

/** Sandalye (Restaurant3D.Chair): dört ayak, bordo oturak, arkalık; yerel +x masaya bakar, arkalık −x yanında. */
function drawChair(r: Renderer, o: SceneObject, m: Mat, red: boolean) {
  const z = o.dimsM?.seatHeightM ?? o.sizeM[2] - ChairBackHeightM
  // Nesnenin merkezi kutunun ortasında; çizim yerel tabanı (z = 0 masada) kullanır.
  const base = mul(m, translate(0, 0, -o.sizeM[2] / 2))
  const wood = shiny(red ? RED : C.darkWood), seat = shiny(red ? RED : C.burgundy)
  const a = ChairHalfM - LegInsetM / 2
  for (const i of [-1, 1]) for (const j of [-1, 1]) tube(r, base, [i * a, j * a, 0], [i * a, j * a, z - ChairBoardM], LegDiameterM, wood, 6)
  slab(r, base, [0, 0, z - ChairBoardM / 2], [2 * ChairHalfM, 2 * ChairHalfM, ChairBoardM], seat)
  slab(r, base, [-ChairHalfM + ChairBoardM / 2, 0, z + ChairBackHeightM / 2], [ChairBoardM, 2 * ChairHalfM, ChairBackHeightM], wood)
}

/** Restoranın dışı (Restaurant3D.Outside): tente, iki duvar lambası, iki saksı, menü tahtası. Yerleri duvara göre. */
function drawOutside(r: Renderer, left: SceneObject, right: SceneObject) {
  const hingeX = left.posM[0] + left.sizeM[0] / 2
  const doorRight = right.posM[0] - right.sizeM[0] / 2
  const face = left.posM[1] + left.sizeM[1] / 2
  // Tente: kapı aralığının üstünde dışarı ve aşağı eğik, bordo ve krem şeritli, önünde sarkan saçak.
  const x0 = hingeX - AwningOverhangM, x1 = doorRight + AwningOverhangM
  const w = (x1 - x0) / AwningStripes, len = Math.hypot(AwningDepthM, AwningDropM)
  const slope = -Math.atan2(AwningDropM, AwningDepthM)
  for (let k = 0; k < AwningStripes; k++) {
    const mat = shiny(k % 2 === 0 ? C.burgundy : C.cloth)
    const x = x0 + (k + 0.5) * w
    const m = mul(translate(x, face + AwningDepthM / 2, AwningTopZ - AwningDropM / 2), rotX(slope))
    r.mesh(box(1, 2, 1), mul(m, scaleAt(0, 0, 0, w, len, AwningSheetM)), mat)
    slab(r, IDENT, [x, face + AwningDepthM, AwningTopZ - AwningDropM - ValanceM / 2], [w, AwningSheetM, ValanceM], mat)
  }
  for (const [lx, px] of [[hingeX - LampSideM, hingeX - PlantSideM], [doorRight + LampSideM, doorRight + PlantSideM]]) {
    ball(r, IDENT, [lx, face + LampOutM, LampZ], LampRadiusM, glow(C.warmLight), 8, 6)
    tube(r, IDENT, [lx, face, LampZ], [lx, face + LampOutM, LampZ], LegDiameterM, shiny(C.slate), 6)
    // Saksı bitkisi: toprak rengi kesik koni ve üç yaprak kümesi.
    const py = face + PlantOutM
    r.mesh(cone(10, PotTopRadiusM / PotBottomRadiusM, true), pipe([px, py, 0], [px, py, PotHeightM], 2 * PotBottomRadiusM), shiny(C.terracotta))
    const z = PotHeightM + PlantRadiusM * 0.6
    ball(r, IDENT, [px, py, z + PlantRadiusM * 0.8], PlantRadiusM, shiny(C.leaf), 8, 6)
    ball(r, IDENT, [px - PlantRadiusM * 0.6, py, z], PlantRadiusM * 0.85, shiny(C.leaf), 8, 6)
    ball(r, IDENT, [px + PlantRadiusM * 0.6, py, z], PlantRadiusM * 0.85, shiny(C.leaf), 8, 6)
  }
  // Menü tahtası: kaldırımda kapıya doğru hafifçe eğik kara tahta ve üstünde yazı çizgisi.
  const mm = mul(translate(MenuX, face + MenuOutM, 0), rotX(MenuLeanDeg * deg))
  slab(r, mm, [0, 0, MenuHeightM / 2], [MenuWidthM, ChairBoardM, MenuHeightM], shiny(C.slate))
  slab(r, mm, [0, -ChairBoardM, MenuHeightM * 0.85], [MenuWidthM * 0.7, ChairBoardM / 2, MenuHeightM * 0.08], shiny(C.whiteSmoke))
}
