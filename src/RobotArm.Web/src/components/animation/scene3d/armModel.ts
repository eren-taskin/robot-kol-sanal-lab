// Kolun 3B gövdesi (WinForms ArmModel3D). Parçalar ROBOTIS OpenMANIPULATOR-X modelleridir (public/models/omx,
// tools/mesh/simplify-omx.mjs ile sadeleştirildi, Apache-2.0); bulunamazsa kolun sunucudan gelen ölçüleriyle
// (RunInfo.armGeometry) kutu ve silindirlerden yedek gövde kurulur (ArmModel3D.BuildFallback). Bu dosya açı hesaplamaz:
// her parça sunucunun verdiği uzuv çerçevesine (Frame.linkFrames) oturtulur; parmaklar bilek çerçevesinde
// gripperOpening ile fingerClosedM'den fingerOpenM'ye kayar (sözleşme 2.4, LinkFrame).

import type { ArmGeometry, Frame } from '../../../types/robotArm'
import { frameMatrix, mul, pipe, scaleAt, translate, type Mat } from './math3d'
import { box, cone, meshFrom, sphere, type Mesh } from './meshes'
import { C } from './palette'
import type { Material, Renderer } from './renderer'

export interface ArmPart {
  name: string
  /** −1 sabit taban; 0..3 linkFrames sırası. */
  frame: number
  /** 0 parmak değil; +1 sol, −1 sağ. */
  finger: number
  mesh: Mesh
  /** Parçanın kendi çerçevesine göre yerel dönüşümü (URDF kayması ya da yedek gövdenin ölçeği). */
  local: Mat
  material: Material
  /** Yalnız görünüş için eklenen parça (eklem kapağı); gerçek kolda yok. */
  decor?: boolean
}

export interface ArmModel {
  /** Parça modelleri mi (false: yedek gövde). */
  meshes: boolean
  parts: ArmPart[]
}

interface PartsFile {
  meshes: boolean
  colors: Record<string, string>
  parts: { name: string; file: string; frame: number; offsetM: number[]; color: string; finger: number }[]
}

interface PartFile {
  vertices: number[]
  triangles: number[]
}

const LIGHT: Material = { color: C.armLight, shiny: true }
const DARK: Material = { color: C.armMotor, shiny: true }

/** public/models/omx'teki parçaları yükler; bulunamazsa ya da meshes false ise null (yedek gövde kullanılır). */
export async function loadArmModel(): Promise<ArmModel | null> {
  const base = `${import.meta.env.BASE_URL}models/omx/`
  try {
    const r = await fetch(`${base}parts.json`)
    if (!r.ok) return null
    const desc = (await r.json()) as PartsFile
    if (!desc.meshes) return null
    const parts = await Promise.all(desc.parts.map(async p => {
      const f = await fetch(base + p.file)
      if (!f.ok) throw new Error(p.file)
      const data = (await f.json()) as PartFile
      return {
        name: p.name,
        frame: p.frame,
        finger: p.finger,
        mesh: meshFrom(data.vertices, data.triangles),
        local: translate(p.offsetM[0], p.offsetM[1], p.offsetM[2]),
        material: p.color === 'armLight' ? LIGHT : DARK,
      }
    }))
    return { meshes: true, parts: [...parts, ...jointCaps()] }
  } catch {
    return null
  }
}

/** Eklem kapaklarının malzemesi: çelik grisi, parlak (açık temada eklemler boğum gibi öne çıksın). */
const CAP: Material = { color: C.armCap, shiny: true }

/**
 * Omuz, dirsek ve bilek eklemlerine yuvarlak kapaklar (yalnız görünüş; gerçek kolda yok). Her kapak eklem ekseni (y)
 * boyunca uzamış bir elipsoit; eklem çerçevesinin başlangıcında durur. Adları o eklemin parçasıyla aynıdır, böylece
 * çarpışmada parçayla birlikte kırmızı olur. Kapak başına 168 üçgen.
 */
function jointCaps(): ArmPart[] {
  return ['link3', 'link4', 'link5'].map((name, i) => ({
    name, frame: i + 1, finger: 0, mesh: sphere(12, 8), local: scaleAt(0, 0, 0, 0.022, 0.032, 0.022), material: CAP, decor: true,
  }))
}

/**
 * Yedek gövde (ArmModel3D.BuildFallback): uzuv boyları sunucunun ölçülerinden, kesitler gerçek kola yakın (3–5 cm);
 * uzuv 2 L biçimlidir.
 */
export function fallbackArm(g: ArmGeometry): ArmModel {
  const parts: ArmPart[] = []
  const add = (name: string, frame: number, mesh: Mesh, local: Mat, material: Material, finger = 0) =>
    parts.push({ name, frame, finger, mesh, local, material })
  const cube = box()
  add('link1', -1, cone(16, 1), pipe([0, 0, 0], [0, 0, 0.04], 0.06), DARK)
  add('link2', 0, cube, scaleAt(0, 0, 0.045, 0.045, 0.045, 0.03), LIGHT)
  add('link3', 1, cube, scaleAt(0, 0, g.a2zM / 2, 0.03, 0.04, g.a2zM + 0.03), LIGHT)
  add('link3', 1, cube, scaleAt(g.a2xM / 2, 0, g.a2zM, g.a2xM + 0.03, 0.04, 0.03), LIGHT)
  add('link4', 2, cube, scaleAt(g.l3M / 2, 0, 0, g.l3M + 0.03, 0.04, 0.03), LIGHT)
  add('link5', 3, cube, scaleAt(0.04, 0, 0, 0.08, 0.05, 0.035), DARK)
  for (const side of [-1, 1])
    add(side > 0 ? 'gripper_left_palm' : 'gripper_right_palm', 3, cube,
      scaleAt(g.fingerXM + 0.025, side * (g.fingerYM - 0.0085), 0, 0.045, 0.006, 0.02), DARK, side)
  for (let f = 1; f <= 3; f++) add(['link3', 'link4', 'link5'][f - 1], f, cone(16, 1), pipe([0, -0.026, 0], [0, 0.026, 0], 0.036), DARK)
  return { meshes: false, parts }
}

/** Parmağın bilek çerçevesinde yana kayması, m (WinForms GripperGeometry.FingerShift; açıklık 0–1'e sıkıştırılır). */
function fingerShift(g: ArmGeometry, opening: number): number {
  const o = Math.min(1, Math.max(0, opening))
  return g.fingerClosedM + (g.fingerOpenM - g.fingerClosedM) * o
}

/** Her parçanın dünya matrisi: çerçeve · (parmak kayması) · yerel. */
export function partMatrices(model: ArmModel, frame: Frame, g: ArmGeometry): Mat[] {
  const frames = frame.linkFrames.map(l => frameMatrix(l.rotation, l.originM))
  const d = fingerShift(g, frame.gripperOpening)
  return model.parts.map(p => {
    let m = p.local
    if (p.finger !== 0) m = mul(translate(0, p.finger * d, 0), m)
    return p.frame >= 0 ? mul(frames[p.frame], m) : m
  })
}

const HIGHLIGHT: Material = { color: C.rim, shiny: true }

/** Kolu çizer; çarpışmada adı geçen parçalar kırmızı. */
export function drawArm(r: Renderer, model: ArmModel, matrices: Mat[], highlight: ReadonlySet<string>) {
  model.parts.forEach((p, k) => r.mesh(p.mesh, matrices[k], highlight.has(p.name) ? HIGHLIGHT : p.material))
}

// Gölge: parçanın köşeleri, ana ışığın yönüne yakın (yumuşatılmış: her metre yükseklikte −0,3 m x, +0,4 m y) masaya
// düşürülür; her parçanın gölgesi düşen noktaların dış bükey zarfıdır. Yumuşak kenar için süzgeç (blur) kullanılmaz,
// yazılımla boyayan tarayıcıda pahalıdır: zarf merkezinden büyütülmüş üç katman, dıştakiler daha soluk çizilir.
const SHADOW_X = -0.3, SHADOW_Y = 0.4
/** Katmanlar: zarfın büyütülmesi (merkezinden, m) ve saydamlığı. */
const SHADOW_LAYERS = [{ grow: 0.012, alpha: 0.1 }, { grow: 0.006, alpha: 0.12 }, { grow: 0, alpha: 0.16 }]

/** Kolun masadaki yumuşak gölgesi: SVG dizgesi (üç yarı saydam katman). */
export function armShadow(r: Renderer, model: ArmModel, matrices: Mat[]): string {
  const hulls: number[][][] = []
  model.parts.forEach((p, k) => {
    const m = matrices[k]
    const pos = p.mesh.pos
    const pts: number[][] = []
    // Seyrek örnek yeter (zarf için): en çok ~80 köşe.
    const step = Math.max(1, Math.floor(pos.length / 3 / 80))
    for (let i = 0; i < pos.length / 3; i += step) {
      const x = pos[3 * i], y = pos[3 * i + 1], z = pos[3 * i + 2]
      const X = m[0] * x + m[1] * y + m[2] * z + m[3], Y = m[4] * x + m[5] * y + m[6] * z + m[7], Z = m[8] * x + m[9] * y + m[10] * z + m[11]
      const h = Math.max(0, Z)
      pts.push([X + SHADOW_X * h, Y + SHADOW_Y * h])
    }
    hulls.push(convexHull(pts))
  })
  let out = ''
  for (const layer of SHADOW_LAYERS) {
    let d = ''
    for (const hull of hulls) {
      if (hull.length < 3) continue
      let cx = 0, cy = 0
      for (const [x, y] of hull) { cx += x; cy += y }
      cx /= hull.length; cy /= hull.length
      let first = true
      for (const [x, y] of hull) {
        const dx = x - cx, dy = y - cy, l = Math.hypot(dx, dy) || 1
        const s = r.project(x + (dx / l) * layer.grow, y + (dy / l) * layer.grow, 0.0005)
        if (!s) continue
        d += `${first ? 'M' : 'L'}${Math.round(s[0] * 10) / 10} ${Math.round(s[1] * 10) / 10}`
        first = false
      }
      if (!first) d += 'Z'
    }
    if (d) out += `<path d="${d}" fill="#000" fill-opacity="${layer.alpha}"/>`
  }
  return out
}

/** Andrew'un tek yönlü zinciri: düzlemdeki noktaların dış bükey zarfı. */
function convexHull(points: number[][]): number[][] {
  const p = points.slice().sort((a, b) => a[0] - b[0] || a[1] - b[1])
  if (p.length < 3) return p
  const cross = (o: number[], a: number[], b: number[]) => (a[0] - o[0]) * (b[1] - o[1]) - (a[1] - o[1]) * (b[0] - o[0])
  const lower: number[][] = []
  for (const q of p) {
    while (lower.length >= 2 && cross(lower[lower.length - 2], lower[lower.length - 1], q) <= 0) lower.pop()
    lower.push(q)
  }
  const upper: number[][] = []
  for (let i = p.length - 1; i >= 0; i--) {
    const q = p[i]
    while (upper.length >= 2 && cross(upper[upper.length - 2], upper[upper.length - 1], q) <= 0) upper.pop()
    upper.push(q)
  }
  return lower.slice(0, -1).concat(upper.slice(0, -1))
}
