// OpenMANIPULATOR-X parça modellerini sayfa için sadeleştirir. Bağımlılıksız Node betiği; bir kez çalışır, çıktısı depoya
// girer. Çalıştırmak için depo kökünden:  node tools/mesh/simplify-omx.mjs
//
// Girdi : legacy/updated-interface/RobotArmLab.Forms/Assets/OpenManipulatorX/*.stl (ikili STL, mm; ROBOTIS, Apache-2.0)
// Çıktı : src/RobotArm.Web/public/models/omx/<parça>.json  { vertices: [x,y,z,…] (m), triangles: [i,j,k,…] }
//         src/RobotArm.Web/public/models/omx/parts.json     her parçanın çerçevesi, kayması, rengi (ArmModel3D, README)
//         src/RobotArm.Web/public/models/omx/LICENSE.txt     Apache-2.0 metni (değiştirilmeden kopyalanır)
//
// Yöntem: köşe kümeleme (vertex clustering). Parça eşit hücreli bir ızgaraya bölünür; bir hücreye düşen bütün köşeler tek
// köşeye iner. Hücrenin köşesi, hücreye değen üçgenlerin düzlemlerine olan uzaklık karelerinin toplamını en küçük yapan
// noktadır (ikinci dereceden hata matrisi, Lindstrom 2000): böylece düz yüzler düz, keskin kenarlar keskin kalır. Matris
// tekilse ya da nokta hücreden taşarsa hücredeki köşelerin ortalaması alınır. İki köşesi aynı hücreye düşen üçgenler ve
// aynı yönde tekrarlanan üçgenler atılır; kalanların yönü (dışa bakan yüz) STL'deki gibidir. Her parçanın hücre boyu,
// parçanın üçgen payını aşmayan en küçük boy olarak ikiye bölmeyle bulunur; ızgaranın sekiz kayması denenir ve özgün
// yüzeye ortalama uzaklığı en küçük olan seçilir. Paylar yüzey alanıyla orantılıdır; toplam en çok BUDGET.
//
// STL bulunamazsa parts.json "meshes": false yazılır; sayfa o zaman WinForms ArmModel3D.BuildFallback'teki gibi kolun
// gerçek ölçülerinden (RunInfo.armGeometry) kutu ve silindirlerle yedek gövde kurar.

import fs from 'node:fs'
import path from 'node:path'
import { fileURLToPath } from 'node:url'

const ROOT = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..')
const SOURCE = path.join(ROOT, 'legacy', 'updated-interface', 'RobotArmLab.Forms', 'Assets', 'OpenManipulatorX')
const OUT = path.join(ROOT, 'src', 'RobotArm.Web', 'public', 'models', 'omx')

/**
 * Bütün parçaların toplam üçgen bütçesi. Görevin üst sınırı 4000'dir; 3000 seçildi, çünkü 1366×768'de A→B koşusu
 * sırasında döndürürken 4000 üçgenle 3B görünüm 21–26 kare/s'ye düşüyordu, 3000 ile 24–30 (docs/web_olcumler.md).
 * Başka bir bütçe için: OMX_BUDGET=4000 node tools/mesh/simplify-omx.mjs
 */
const BUDGET = Number(process.env.OMX_BUDGET ?? 3000)
/** Bir parçanın en az payı (taban gibi küçük yüzeyli parçalar da biçimini korusun). */
const MIN_SHARE = 220
const MM_TO_M = 0.001

// Parçalar, çerçeveleri ve kaymaları: Assets/OpenManipulatorX/README.md (URDF) ve ArmModel3D.LoadMeshes.
// frame: −1 sabit taban; 0..3 sözleşmedeki linkFrames sırası (taban dönüşü, omuz, dirsek, bilek).
// finger: 0 parmak değil, +1 sol (+y), −1 sağ (−y); parmak bilek çerçevesinde ±y yönünde kayar.
const PARTS = [
  { name: 'link1', file: 'link1.stl', frame: -1, offsetM: [-0.012, 0, 0], color: 'armDark', finger: 0 },
  { name: 'link2', file: 'link2.stl', frame: 0, offsetM: [0, 0, 0.019], color: 'armLight', finger: 0 },
  { name: 'link3', file: 'link3.stl', frame: 1, offsetM: [0, 0, 0], color: 'armLight', finger: 0 },
  { name: 'link4', file: 'link4.stl', frame: 2, offsetM: [0, 0, 0], color: 'armLight', finger: 0 },
  { name: 'link5', file: 'link5.stl', frame: 3, offsetM: [0, 0, 0], color: 'armDark', finger: 0 },
  { name: 'gripper_left_palm', file: 'gripper_left_palm.stl', frame: 3, offsetM: [0.0817, 0.021, 0], color: 'armDark', finger: 1 },
  { name: 'gripper_right_palm', file: 'gripper_right_palm.stl', frame: 3, offsetM: [0.0817, -0.021, 0], color: 'armDark', finger: -1 },
]

/** İkili STL: 80 baytlık başlık, üçgen sayısı, her üçgende normal, üç köşe ve 2 baytlık ek. Köşeler mm. */
function readStl(file) {
  const b = fs.readFileSync(file)
  const n = b.readUInt32LE(80)
  if (84 + 50 * n !== b.length) throw new Error(`${file}: ikili STL değil (boy ${b.length}, ${n} üçgen)`)
  const v = new Float64Array(9 * n)
  for (let t = 0; t < n; t++) {
    const o = 84 + 50 * t + 12
    for (let k = 0; k < 9; k++) v[9 * t + k] = b.readFloatLE(o + 4 * k) * MM_TO_M
  }
  return v
}

function area(v) {
  let a = 0
  for (let t = 0; t < v.length; t += 9) {
    const ax = v[t + 3] - v[t], ay = v[t + 4] - v[t + 1], az = v[t + 5] - v[t + 2]
    const bx = v[t + 6] - v[t], by = v[t + 7] - v[t + 1], bz = v[t + 8] - v[t + 2]
    a += 0.5 * Math.hypot(ay * bz - az * by, az * bx - ax * bz, ax * by - ay * bx)
  }
  return a
}

/** Hücre boyu `cell` ve ızgara kayması `shift` (hücrenin kesri, eksen başına) ile kümeler; { vertices, triangles }. */
function cluster(v, cell, shift = [0, 0, 0]) {
  const n = v.length / 9
  const lo = [Infinity, Infinity, Infinity]
  for (let i = 0; i < v.length; i++) lo[i % 3] = Math.min(lo[i % 3], v[i])
  for (let a = 0; a < 3; a++) lo[a] -= shift[a] * cell
  const cells = new Map() // anahtar → { id, q: Float64Array(10), sum: [x,y,z], count, key }
  const corner = new Int32Array(3 * n)
  const keyOf = (x, y, z) => {
    const i = Math.floor((x - lo[0]) / cell), j = Math.floor((y - lo[1]) / cell), k = Math.floor((z - lo[2]) / cell)
    return `${i},${j},${k}`
  }
  for (let t = 0; t < n; t++) {
    // Üçgenin düzlemi (alanla ağırlıklı): n·p + d = 0
    const o = 9 * t
    const ax = v[o + 3] - v[o], ay = v[o + 4] - v[o + 1], az = v[o + 5] - v[o + 2]
    const bx = v[o + 6] - v[o], by = v[o + 7] - v[o + 1], bz = v[o + 8] - v[o + 2]
    let nx = ay * bz - az * by, ny = az * bx - ax * bz, nz = ax * by - ay * bx
    const len = Math.hypot(nx, ny, nz)
    const w = len / 2
    if (len > 0) { nx /= len; ny /= len; nz /= len }
    const d = -(nx * v[o] + ny * v[o + 1] + nz * v[o + 2])
    for (let c = 0; c < 3; c++) {
      const x = v[o + 3 * c], y = v[o + 3 * c + 1], z = v[o + 3 * c + 2]
      const key = keyOf(x, y, z)
      let e = cells.get(key)
      if (!e) {
        e = { id: cells.size, q: new Float64Array(10), sum: [0, 0, 0], count: 0 }
        cells.set(key, e)
      }
      e.sum[0] += x; e.sum[1] += y; e.sum[2] += z; e.count++
      if (len > 0) {
        const q = e.q
        q[0] += w * nx * nx; q[1] += w * nx * ny; q[2] += w * nx * nz; q[3] += w * nx * d
        q[4] += w * ny * ny; q[5] += w * ny * nz; q[6] += w * ny * d
        q[7] += w * nz * nz; q[8] += w * nz * d; q[9] += w
      }
      corner[3 * t + c] = e.id
    }
  }
  const pos = new Float64Array(3 * cells.size)
  for (const [key, e] of cells) {
    const avg = [e.sum[0] / e.count, e.sum[1] / e.count, e.sum[2] / e.count]
    const p = solveQuadric(e.q, avg)
    const [i, j, k] = key.split(',').map(Number)
    const inside = p && [i, j, k].every((c, a) => p[a] >= lo[a] + (c - 0.25) * cell && p[a] <= lo[a] + (c + 1.25) * cell)
    const r = inside ? p : avg
    pos.set(r, 3 * e.id)
  }
  // Üçgenleri yeniden numaralandır; çökenleri ve aynı yönde tekrarlananları at. Yönü ters olan eşi (ince bir duvarın
  // ön ve arka yüzü aynı hücrelere çökünce) kalır: yoksa arkadan bakınca yüz ayıklanır ve parçada delik görünür.
  const seen = new Set()
  const tris = []
  for (let t = 0; t < n; t++) {
    const a = corner[3 * t], b = corner[3 * t + 1], c = corner[3 * t + 2]
    if (a === b || b === c || a === c) continue
    const m = Math.min(a, b, c)
    const s = m === a ? `${a},${b},${c}` : m === b ? `${b},${c},${a}` : `${c},${a},${b}`
    if (seen.has(s)) continue
    seen.add(s)
    tris.push(a, b, c)
  }
  // Kullanılmayan köşeleri at.
  const map = new Int32Array(cells.size).fill(-1)
  const vertices = []
  const triangles = tris.map(i => {
    if (map[i] < 0) {
      map[i] = vertices.length / 3
      vertices.push(pos[3 * i], pos[3 * i + 1], pos[3 * i + 2])
    }
    return map[i]
  })
  return { vertices, triangles }
}

/**
 * Düzlemlere uzaklık karelerinin toplamını en küçük yapan nokta: A·p = −b (A simetrik 3×3). Ortalamaya doğru küçük bir
 * düzenleme terimi tekil (düz yüz, kenar) durumları kararlı kılar. Çözülemezse null.
 */
function solveQuadric(q, avg) {
  if (q[9] <= 0) return null
  const lambda = 1e-3 * (q[0] + q[4] + q[7])
  const a = [[q[0] + lambda, q[1], q[2]], [q[1], q[4] + lambda, q[5]], [q[2], q[5], q[7] + lambda]]
  const b = [-q[3] + lambda * avg[0], -q[6] + lambda * avg[1], -q[8] + lambda * avg[2]]
  const det = (m) => m[0][0] * (m[1][1] * m[2][2] - m[1][2] * m[2][1]) - m[0][1] * (m[1][0] * m[2][2] - m[1][2] * m[2][0])
    + m[0][2] * (m[1][0] * m[2][1] - m[1][1] * m[2][0])
  const D = det(a)
  if (!(Math.abs(D) > 1e-30)) return null
  const p = [0, 1, 2].map(col => det(a.map((row, r) => row.map((x, c) => (c === col ? b[r] : x)))) / D)
  return p.every(Number.isFinite) ? p : null
}

/** Bir ızgara kaymasıyla, üçgen sayısı `share`'i aşmayan en küçük hücre boyu (ikiye bölme). */
function simplifyShifted(v, share, shift) {
  let lo = 1e-5, hi = 0.05 // m
  let best = cluster(v, hi, shift)
  for (let it = 0; it < 30; it++) {
    const mid = Math.sqrt(lo * hi)
    const r = cluster(v, mid, shift)
    if (r.triangles.length / 3 <= share) { hi = mid; best = r } else lo = mid
    if (hi / lo < 1.01) break
  }
  return { ...best, cellM: hi }
}

/**
 * Izgaranın yeri sonucu değiştirir: sekiz kayma (her eksende 0 ya da yarım hücre) denenir, özgün yüzeye en yakın sonuç
 * seçilir. Ölçüt: özgün üçgenlerin ağırlık merkezlerinden (en çok 3000 örnek) sadeleşmiş yüzeye ortalama uzaklık; delik
 * kalan yerlerde bu uzaklık büyüdüğü için delikler de cezalanır.
 */
function simplifyTo(v, share) {
  let best = null
  for (let k = 0; k < 8; k++) {
    const r = simplifyShifted(v, share, [k & 1 ? 0.5 : 0, k & 2 ? 0.5 : 0, k & 4 ? 0.5 : 0])
    r.errorM = surfaceError(v, r)
    if (!best || r.errorM < best.errorM) best = r
  }
  return best
}

function surfaceError(v, r) {
  const n = v.length / 9
  const step = Math.max(1, Math.floor(n / 3000))
  const P = r.vertices, T = r.triangles
  let sum = 0, count = 0
  for (let t = 0; t < n; t += step) {
    const o = 9 * t
    const p = [(v[o] + v[o + 3] + v[o + 6]) / 3, (v[o + 1] + v[o + 4] + v[o + 7]) / 3, (v[o + 2] + v[o + 5] + v[o + 8]) / 3]
    let d2 = Infinity
    for (let k = 0; k < T.length; k += 3) {
      const e = pointTriangle2(p, P, 3 * T[k], 3 * T[k + 1], 3 * T[k + 2])
      if (e < d2) d2 = e
    }
    sum += Math.sqrt(d2)
    count++
  }
  return sum / count
}

/** Noktanın üçgene uzaklığının karesi (Ericson, Real-Time Collision Detection 5.1.5). */
function pointTriangle2(p, P, ia, ib, ic) {
  const a = [P[ia], P[ia + 1], P[ia + 2]], b = [P[ib], P[ib + 1], P[ib + 2]], c = [P[ic], P[ic + 1], P[ic + 2]]
  const sub = (x, y) => [x[0] - y[0], x[1] - y[1], x[2] - y[2]]
  const dot = (x, y) => x[0] * y[0] + x[1] * y[1] + x[2] * y[2]
  const ab = sub(b, a), ac = sub(c, a), ap = sub(p, a)
  const d1 = dot(ab, ap), d2 = dot(ac, ap)
  let q
  if (d1 <= 0 && d2 <= 0) q = a
  else {
    const bp = sub(p, b), d3 = dot(ab, bp), d4 = dot(ac, bp)
    if (d3 >= 0 && d4 <= d3) q = b
    else {
      const vc = d1 * d4 - d3 * d2
      if (vc <= 0 && d1 >= 0 && d3 <= 0) { const w = d1 / (d1 - d3); q = [a[0] + w * ab[0], a[1] + w * ab[1], a[2] + w * ab[2]] }
      else {
        const cp = sub(p, c), d5 = dot(ab, cp), d6 = dot(ac, cp)
        if (d6 >= 0 && d5 <= d6) q = c
        else {
          const vb = d5 * d2 - d1 * d6
          if (vb <= 0 && d2 >= 0 && d6 <= 0) { const w = d2 / (d2 - d6); q = [a[0] + w * ac[0], a[1] + w * ac[1], a[2] + w * ac[2]] }
          else {
            const va = d3 * d6 - d5 * d4
            if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0) {
              const w = (d4 - d3) / (d4 - d3 + (d5 - d6))
              q = [b[0] + w * (c[0] - b[0]), b[1] + w * (c[1] - b[1]), b[2] + w * (c[2] - b[2])]
            } else {
              const den = 1 / (va + vb + vc), w1 = vb * den, w2 = vc * den
              q = [a[0] + ab[0] * w1 + ac[0] * w2, a[1] + ab[1] * w1 + ac[1] * w2, a[2] + ab[2] * w1 + ac[2] * w2]
            }
          }
        }
      }
    }
  }
  const d = sub(p, q)
  return dot(d, d)
}

function round(x) {
  return Math.round(x * 1e6) / 1e6 // 1 µm
}

function main() {
  fs.mkdirSync(OUT, { recursive: true })
  const meshes = PARTS.every(p => fs.existsSync(path.join(SOURCE, p.file)))
  const parts = PARTS.map(({ file, ...p }) => ({ ...p, file: `${p.name}.json`, triangles: 0, sourceTriangles: 0 }))
  if (meshes) {
    const raw = PARTS.map(p => readStl(path.join(SOURCE, p.file)))
    const areas = raw.map(area)
    // Paylar: alanla orantılı, en az MIN_SHARE; toplam BUDGET.
    const total = areas.reduce((s, a) => s + a, 0)
    let shares = areas.map(a => Math.max(MIN_SHARE, Math.floor(BUDGET * a / total)))
    const over = shares.reduce((s, x) => s + x, 0) - BUDGET
    if (over > 0) {
      const flexible = shares.map(s => s - MIN_SHARE)
      const room = flexible.reduce((s, x) => s + x, 0)
      shares = shares.map((s, k) => s - Math.ceil(over * flexible[k] / room))
    }
    let sum = 0
    raw.forEach((v, k) => {
      const r = simplifyTo(v, shares[k])
      const tri = r.triangles.length / 3
      sum += tri
      parts[k].triangles = tri
      parts[k].sourceTriangles = v.length / 9
      fs.writeFileSync(path.join(OUT, parts[k].file), JSON.stringify({
        name: parts[k].name,
        note: 'ROBOTIS OpenMANIPULATOR-X (Apache-2.0); köşe kümelemeyle sadeleştirildi (tools/mesh/simplify-omx.mjs). Değiştirilmiş dosyadır.',
        units: 'm',
        vertices: r.vertices.map(round),
        triangles: r.triangles,
      }))
      console.log(`${parts[k].name.padEnd(20)} ${String(v.length / 9).padStart(6)} → ${String(tri).padStart(4)} üçgen `
        + `(pay ${shares[k]}, hücre ${(r.cellM * 1000).toFixed(2)} mm, ${r.vertices.length / 3} köşe, `
        + `ortalama sapma ${(r.errorM * 1000).toFixed(2)} mm)`)
    })
    console.log(`toplam ${sum} üçgen (bütçe ${BUDGET})`)
    if (sum > BUDGET) throw new Error('bütçe aşıldı')
    fs.copyFileSync(path.join(SOURCE, 'LICENSE.txt'), path.join(OUT, 'LICENSE.txt'))
  } else {
    console.warn(`STL bulunamadı (${SOURCE}); parts.json "meshes": false yazılıyor, sayfa yedek gövdeyi kurar.`)
  }
  fs.writeFileSync(path.join(OUT, 'parts.json'), JSON.stringify({
    source: 'ROBOTIS-GIT/open_manipulator, open_manipulator_description/meshes/open_manipulator_x (Apache-2.0, LICENSE.txt)',
    generator: 'tools/mesh/simplify-omx.mjs',
    units: 'm',
    meshes,
    budget: BUDGET,
    // Her parçanın yerel dönüşümü (ArmModel3D.SetPose): köşe + offsetM, parmakta + (0, finger·kayma, 0), sonra
    // frame ≥ 0 ise linkFrames[frame] (orijin + R·p). Kayma gripperOpening ile armGeometry.fingerClosedM'den
    // fingerOpenM'ye doğrusaldır (sözleşme 2.4, LinkFrame).
    transform: 'world = linkFrames[frame].originM + R · (vertex + offsetM + [0, finger * shift, 0]); frame −1: sabit taban',
    colors: { armLight: '#e8ecf3', armDark: '#2b3345' },
    parts,
  }, null, 2) + '\n')
  console.log(`yazıldı: ${path.relative(ROOT, OUT)}`)
}

main()
