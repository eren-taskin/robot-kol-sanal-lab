// Görüş kamerası: bir hedef noktanın çevresinde dönen, yakınlaşan ve kayan perspektif kamera (HelixToolkit'in fare
// davranışı). Varsayılan açı WinForms ArmView3D.SetUpCamera ile aynıdır: kamera (0,80; −0,78; 0,55) m'de, (0,16; 0;
// 0,09) m'ye bakar, z yukarı, yatay görüş açısı 45° (WPF PerspectiveCamera.FieldOfView yataydır).

export interface Camera {
  /** Bakılan nokta, m. */
  target: [number, number, number]
  /** Kameranın hedefe uzaklığı, m. */
  dist: number
  /** Yatay açı: kamera hedefin (cos az, sin az) yönünde, rad. */
  az: number
  /** Yükseklik açısı (masanın üstünden), rad. */
  el: number
  /** Yatay görüş açısı, rad. */
  hfov: number
}

const LOOK: [number, number, number] = [0.16, 0, 0.09]
const POSITION = [0.8, -0.78, 0.55]

export const MIN_EL = 0
export const MAX_EL = (89.9 * Math.PI) / 180

export function defaultCamera(): Camera {
  const dx = POSITION[0] - LOOK[0], dy = POSITION[1] - LOOK[1], dz = POSITION[2] - LOOK[2]
  return {
    target: [...LOOK],
    dist: Math.hypot(dx, dy, dz),
    az: Math.atan2(dy, dx),
    el: Math.atan2(dz, Math.hypot(dx, dy)),
    hfov: (45 * Math.PI) / 180,
  }
}

export type Preset = 'iso' | 'front' | 'side' | 'top'

/**
 * Hazır görünümler. İzometrik: üç eksene eşit açıyla (az −45°, yükseklik 35,26°). Ön: kolun önünden (+x'ten −x'e),
 * Yan: eski 2B "Yandan (x–z)" görünüşü gibi −y'den (x sağa, z yukarı), Üst: tepeden (x sağa, y yukarı; eski "Üstten").
 * Uzaklık ve hedef varsayılan kameranınkidir.
 */
export function presetCamera(p: Preset): Camera {
  const c = defaultCamera()
  const deg = Math.PI / 180
  switch (p) {
    case 'iso': return { ...c, az: -45 * deg, el: Math.atan(1 / Math.SQRT2) }
    case 'front': return { ...c, az: 0, el: 0 }
    case 'side': return { ...c, az: -90 * deg, el: 0 }
    case 'top': return { ...c, az: -90 * deg, el: MAX_EL }
  }
}

/** Kameranın yeri ve eksenleri: sağ (r), yukarı (u), ileri (f, hedefe doğru). */
export interface Basis {
  eye: [number, number, number]
  r: [number, number, number]
  u: [number, number, number]
  f: [number, number, number]
}

export function basis(c: Camera): Basis {
  const ce = Math.cos(c.el), se = Math.sin(c.el), ca = Math.cos(c.az), sa = Math.sin(c.az)
  const back: [number, number, number] = [ce * ca, ce * sa, se]
  const eye: [number, number, number] = [c.target[0] + c.dist * back[0], c.target[1] + c.dist * back[1], c.target[2] + c.dist * back[2]]
  const f: [number, number, number] = [-back[0], -back[1], -back[2]]
  const r: [number, number, number] = [-sa, ca, 0]
  // u = r × f
  const u: [number, number, number] = [r[1] * f[2] - r[2] * f[1], r[2] * f[0] - r[0] * f[2], r[0] * f[1] - r[1] * f[0]]
  return { eye, r, u, f }
}

/** Sol sürükleme: döndür (piksel başına açı). */
export function orbit(c: Camera, dx: number, dy: number): Camera {
  const k = 0.008
  return { ...c, az: c.az - dx * k, el: Math.min(MAX_EL, Math.max(MIN_EL, c.el + dy * k)) }
}

/** Tekerlek: yakınlaştır ya da uzaklaştır. */
export function zoom(c: Camera, deltaY: number): Camera {
  return { ...c, dist: Math.min(5, Math.max(0.08, c.dist * Math.exp(deltaY * 0.0012))) }
}

/** Sağ sürükleme: hedefi kameranın düzleminde kaydır (fare altındaki nokta fareyle gider). */
export function pan(c: Camera, dx: number, dy: number, widthPx: number): Camera {
  const b = basis(c)
  const perPx = (2 * c.dist * Math.tan(c.hfov / 2)) / Math.max(1, widthPx)
  const mx = -dx * perPx, my = dy * perPx
  return {
    ...c,
    target: [c.target[0] + b.r[0] * mx + b.u[0] * my, c.target[1] + b.r[1] * mx + b.u[1] * my, c.target[2] + b.r[2] * mx + b.u[2] * my],
  }
}
