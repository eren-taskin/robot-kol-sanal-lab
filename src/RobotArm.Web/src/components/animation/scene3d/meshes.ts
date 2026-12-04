// Birim ağlar: kutu, silindir, kesik koni, küre, simit ve düzlem. Sahnedeki her nesne bunlardan biri ya da birkaçıdır;
// ölçü ve yer çizimde matrisle verilir (math3d.ts). Bu bir çizim işidir, kinematik değil (WEB.S.5). Ağlar bir kez kurulur
// ve önbellekte tutulur. Üçgenlerin köşe sırası dışarıdan bakınca saat yönünün tersinedir (normal dışa bakar).

export interface Mesh {
  /** Köşeler: x, y, z ardışık. */
  pos: Float32Array
  /** Üçgenler: üç köşe indisi ardışık. */
  tri: Uint16Array | Uint32Array
}

const cache = new Map<string, Mesh>()

function cached(key: string, build: () => { p: number[]; t: number[] }): Mesh {
  let m = cache.get(key)
  if (!m) {
    const { p, t } = build()
    m = { pos: Float32Array.from(p), tri: p.length / 3 > 65535 ? Uint32Array.from(t) : Uint16Array.from(t) }
    cache.set(key, m)
  }
  return m
}

/** Hazır köşe ve üçgen dizilerinden ağ (STL parçaları). */
export function meshFrom(vertices: number[], triangles: number[]): Mesh {
  return {
    pos: Float32Array.from(vertices),
    tri: vertices.length / 3 > 65535 ? Uint32Array.from(triangles) : Uint16Array.from(triangles),
  }
}

/**
 * Birim kutu, merkezi orijinde, kenarı 1. Yüzler nx × ny × nz ızgarasına bölünür: büyük yüzlü nesnelerde (bant, duvar,
 * masa) ressam algoritmasının sıralaması üçgen merkezine göre yapıldığı için küçük parçalar daha doğru sıralanır.
 */
export function box(nx = 1, ny = 1, nz = 1): Mesh {
  return cached(`box${nx},${ny},${nz}`, () => {
    const p: number[] = []
    const t: number[] = []
    // Yüz: orijin o, iki kenar u (nu parça) ve v (nv parça); normal u × v yönünde.
    const face = (o: number[], u: number[], v: number[], nu: number, nv: number) => {
      const base = p.length / 3
      for (let j = 0; j <= nv; j++)
        for (let i = 0; i <= nu; i++)
          p.push(o[0] + u[0] * i / nu + v[0] * j / nv, o[1] + u[1] * i / nu + v[1] * j / nv, o[2] + u[2] * i / nu + v[2] * j / nv)
      for (let j = 0; j < nv; j++)
        for (let i = 0; i < nu; i++) {
          const a = base + j * (nu + 1) + i
          t.push(a, a + 1, a + nu + 2, a, a + nu + 2, a + nu + 1)
        }
    }
    const h = 0.5
    face([-h, -h, h], [1, 0, 0], [0, 1, 0], nx, ny) // +z
    face([-h, h, -h], [1, 0, 0], [0, -1, 0], nx, ny) // −z
    face([h, -h, -h], [0, 1, 0], [0, 0, 1], ny, nz) // +x
    face([-h, h, -h], [0, -1, 0], [0, 0, 1], ny, nz) // −x
    face([h, h, -h], [-1, 0, 0], [0, 0, 1], nx, nz) // +y
    face([-h, -h, -h], [1, 0, 0], [0, 0, 1], nx, nz) // −y
    return { p, t }
  })
}

/** Yalnız üst yüz (z = 0'da, kenarı 1, ortası orijinde): kâğıt, alan, zemin gibi ince levhalar. */
export function plane(nx = 1, ny = 1): Mesh {
  return cached(`plane${nx},${ny}`, () => {
    const p: number[] = []
    const t: number[] = []
    for (let j = 0; j <= ny; j++) for (let i = 0; i <= nx; i++) p.push(-0.5 + i / nx, -0.5 + j / ny, 0)
    for (let j = 0; j < ny; j++)
      for (let i = 0; i < nx; i++) {
        const a = j * (nx + 1) + i
        t.push(a, a + 1, a + nx + 2, a, a + nx + 2, a + nx + 1)
      }
    return { p, t }
  })
}

/**
 * Kesik koni: tabanı z = 0'da yarıçap 1, tepesi z = 1'de yarıçap `top`. top = 1 silindirdir (boru). Kapaklı ya da
 * kapaksız.
 */
export function cone(seg = 12, top = 1, caps = true): Mesh {
  return cached(`cone${seg},${top},${caps}`, () => {
    const p: number[] = []
    const t: number[] = []
    for (let i = 0; i < seg; i++) {
      const a = (2 * Math.PI * i) / seg, c = Math.cos(a), s = Math.sin(a)
      p.push(c, s, 0, c * top, s * top, 1)
    }
    for (let i = 0; i < seg; i++) {
      const j = (i + 1) % seg
      t.push(2 * i, 2 * j, 2 * j + 1, 2 * i, 2 * j + 1, 2 * i + 1)
    }
    if (caps) {
      const b = p.length / 3
      p.push(0, 0, 0, 0, 0, 1)
      for (let i = 0; i < seg; i++) {
        const j = (i + 1) % seg
        t.push(b, 2 * j, 2 * i) // alt kapak (−z)
        if (top > 0) t.push(b + 1, 2 * i + 1, 2 * j + 1) // üst kapak (+z)
      }
    }
    return { p, t }
  })
}

/** Birim küre (yarıçap 1): lon dilim, lat kuşak. */
export function sphere(lon = 12, lat = 8): Mesh {
  return cached(`sphere${lon},${lat}`, () => {
    const p: number[] = [0, 0, 1]
    const t: number[] = []
    for (let j = 1; j < lat; j++) {
      const th = (Math.PI * j) / lat
      for (let i = 0; i < lon; i++) {
        const ph = (2 * Math.PI * i) / lon
        p.push(Math.sin(th) * Math.cos(ph), Math.sin(th) * Math.sin(ph), Math.cos(th))
      }
    }
    p.push(0, 0, -1)
    const south = p.length / 3 - 1
    const ring = (j: number, i: number) => 1 + (j - 1) * lon + (i % lon)
    for (let i = 0; i < lon; i++) t.push(0, ring(1, i), ring(1, i + 1))
    for (let j = 1; j < lat - 1; j++)
      for (let i = 0; i < lon; i++) t.push(ring(j, i), ring(j + 1, i), ring(j + 1, i + 1), ring(j, i), ring(j + 1, i + 1), ring(j, i + 1))
    for (let i = 0; i < lon; i++) t.push(south, ring(lat - 1, i + 1), ring(lat - 1, i))
    return { p, t }
  })
}

/** Simit: ekseni z, borunun ortasına yarıçap 1, borunun yarıçapı `tube`. */
export function torus(tube: number, seg = 24, tubeSeg = 6): Mesh {
  return cached(`torus${tube},${seg},${tubeSeg}`, () => {
    const p: number[] = []
    const t: number[] = []
    for (let i = 0; i < seg; i++) {
      const a = (2 * Math.PI * i) / seg, ca = Math.cos(a), sa = Math.sin(a)
      for (let j = 0; j < tubeSeg; j++) {
        const b = (2 * Math.PI * j) / tubeSeg, r = 1 + tube * Math.cos(b)
        p.push(r * ca, r * sa, tube * Math.sin(b))
      }
    }
    const v = (i: number, j: number) => (i % seg) * tubeSeg + (j % tubeSeg)
    for (let i = 0; i < seg; i++)
      for (let j = 0; j < tubeSeg; j++) t.push(v(i, j), v(i + 1, j), v(i + 1, j + 1), v(i, j), v(i + 1, j + 1), v(i, j + 1))
    return { p, t }
  })
}
