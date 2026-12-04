// Çizim için 3B matris yardımcıları. Bunlar kinematik değildir: sunucunun verdiği çerçeveleri (linkFrames, nesnelerin
// rotation/posM'i) parçalara uygular ve parçaların kendi yerel çizim dönüşümlerini (ölçek, kayma) birleştirir.
//
// Afin matris: 12 sayı, satır satır [r00 r01 r02 tx | r10 r11 r12 ty | r20 r21 r22 tz]; p' = R·p + t.

export type Mat = Float64Array
export type Vec3 = [number, number, number]

export function identity(): Mat {
  return Float64Array.of(1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0)
}

/** Dönme (3×3, satır satır; null = birim) ve öteleme. Sözleşmedeki LinkFrame ve SceneObject biçimi. */
export function frameMatrix(rotation: number[][] | null, origin: number[]): Mat {
  const r = rotation
  return r
    ? Float64Array.of(r[0][0], r[0][1], r[0][2], origin[0], r[1][0], r[1][1], r[1][2], origin[1], r[2][0], r[2][1], r[2][2], origin[2])
    : Float64Array.of(1, 0, 0, origin[0], 0, 1, 0, origin[1], 0, 0, 1, origin[2])
}

/** a·b (önce b uygulanır). */
export function mul(a: Mat, b: Mat): Mat {
  const o = new Float64Array(12)
  for (let i = 0; i < 3; i++) {
    const a0 = a[4 * i], a1 = a[4 * i + 1], a2 = a[4 * i + 2]
    o[4 * i] = a0 * b[0] + a1 * b[4] + a2 * b[8]
    o[4 * i + 1] = a0 * b[1] + a1 * b[5] + a2 * b[9]
    o[4 * i + 2] = a0 * b[2] + a1 * b[6] + a2 * b[10]
    o[4 * i + 3] = a0 * b[3] + a1 * b[7] + a2 * b[11] + a[4 * i + 3]
  }
  return o
}

export function translate(x: number, y: number, z: number): Mat {
  return Float64Array.of(1, 0, 0, x, 0, 1, 0, y, 0, 0, 1, z)
}

/** Eksenlere hizalı ölçek ve merkez (birim kutu, birim küre gibi ağları yerine koyar). */
export function scaleAt(cx: number, cy: number, cz: number, sx: number, sy: number, sz: number): Mat {
  return Float64Array.of(sx, 0, 0, cx, 0, sy, 0, cy, 0, 0, sz, cz)
}

export function rotZ(a: number): Mat {
  const c = Math.cos(a), s = Math.sin(a)
  return Float64Array.of(c, -s, 0, 0, s, c, 0, 0, 0, 0, 1, 0)
}

export function rotX(a: number): Mat {
  const c = Math.cos(a), s = Math.sin(a)
  return Float64Array.of(1, 0, 0, 0, 0, c, -s, 0, 0, s, c, 0)
}

/** c noktası çevresinde x ekseninde döndürme (insan figürünün eklemleri). */
export function rotXAt(a: number, c: Vec3): Mat {
  return mul(translate(c[0], c[1], c[2]), mul(rotX(a), translate(-c[0], -c[1], -c[2])))
}

export function apply(m: Mat, x: number, y: number, z: number): Vec3 {
  return [
    m[0] * x + m[1] * y + m[2] * z + m[3],
    m[4] * x + m[5] * y + m[6] * z + m[7],
    m[8] * x + m[9] * y + m[10] * z + m[11],
  ]
}

/** Yalnız dönme kısmı (yön vektörleri için). */
export function applyDir(m: Mat, x: number, y: number, z: number): Vec3 {
  return [m[0] * x + m[1] * y + m[2] * z, m[4] * x + m[5] * y + m[6] * z, m[8] * x + m[9] * y + m[10] * z]
}

/**
 * Birim silindiri (yarıçap 1, ekseni z, z = 0…1) a'dan b'ye, verilen çapta uzanan boruya taşıyan matris (HelixToolkit
 * PipeVisual3D'nin Point1, Point2, Diameter'ı). Ağın tabanı a'da, tepesi b'dedir.
 */
export function pipe(a: Vec3, b: Vec3, diameter: number): Mat {
  const dx = b[0] - a[0], dy = b[1] - a[1], dz = b[2] - a[2]
  const len = Math.hypot(dx, dy, dz) || 1e-9
  const zx = dx / len, zy = dy / len, zz = dz / len
  // z'ye dik bir x ekseni: z'ye en az paralel dünya ekseninden.
  let ux = 0, uy = 0, uz = 0
  if (Math.abs(zx) < 0.9) ux = 1
  else uy = 1
  const d = ux * zx + uy * zy + uz * zz
  ux -= d * zx; uy -= d * zy; uz -= d * zz
  const ul = Math.hypot(ux, uy, uz)
  ux /= ul; uy /= ul; uz /= ul
  const vx = zy * uz - zz * uy, vy = zz * ux - zx * uz, vz = zx * uy - zy * ux
  const r = diameter / 2
  return Float64Array.of(ux * r, vx * r, zx * len, a[0], uy * r, vy * r, zy * len, a[1], uz * r, vz * r, zz * len, a[2])
}

export function add(a: Vec3, b: Vec3): Vec3 {
  return [a[0] + b[0], a[1] + b[1], a[2] + b[2]]
}

export function scale(a: Vec3, k: number): Vec3 {
  return [a[0] * k, a[1] * k, a[2] * k]
}

export function sub(a: Vec3 | number[], b: Vec3 | number[]): Vec3 {
  return [a[0] - b[0], a[1] - b[1], a[2] - b[2]]
}

export function norm(a: Vec3): Vec3 {
  const l = Math.hypot(a[0], a[1], a[2]) || 1
  return [a[0] / l, a[1] / l, a[2] / l]
}

export function dist(a: number[], b: number[]): number {
  return Math.hypot(a[0] - b[0], a[1] - b[1], a[2] - b[2])
}
