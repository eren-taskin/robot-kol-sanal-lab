import { useEffect, useMemo, useRef, useState } from 'react'
import * as THREE from 'three'
import { OrbitControls } from 'three/examples/jsm/controls/OrbitControls.js'
import { RoomEnvironment } from 'three/examples/jsm/environments/RoomEnvironment.js'
import { RoundedBoxGeometry } from 'three/examples/jsm/geometries/RoundedBoxGeometry.js'
import { toCreasedNormals } from 'three/examples/jsm/utils/BufferGeometryUtils.js'
import type { ArmGeometry, Frame } from '../../types/robotArm'
import { useTheme, type Theme } from '../../lib/theme'
import { COMPONENT_TEXT, MOTOR_FACTS, MOTOR_LAYERS, partInfos, ROBOT_FACTS, type PartInfo } from './partsInfo'

// "Robot parçaları" bölümü: kolun patlatılmış (exploded) görünümü, ekran kartıyla (WebGL, three.js) çizilir.
// Bileşenler ROBOTIS'in tam ayrıntılı modellerinden ayrıldı (public/models/omx-parts, tools/mesh/omx_parts.py): her
// bağlantının motoru, braketleri, çerçevesi, yan plakaları ve vidaları ayrı ayrıdır. Kolun toplu duruşu sunucunun
// karesinden (Frame.linkFrames) gelir; sayfa açı hesaplamaz. Ayrılma ve süzülme yalnız çizim kararıdır.
// Kontrol kartı ve güç kaynağının 3B modeli yok: temsili çizilir ve kartta "temsili" yazar.

interface Props {
  /** Kolun duruşu: başlangıç pozu ya da koşunun son karesi; yoksa (sunucu yok) bölüm bunu söyler. */
  frame: Frame | null
  geometry: ArmGeometry | null
  onClose: () => void
}

export type Kind = 'motor' | 'frame' | 'bracket' | 'rail' | 'plate' | 'screw' | 'palm' | 'board' | 'chip' | 'psu'

interface PartsFile {
  links: {
    name: string; frame: number; offsetM: number[]; finger: number
    components: {
      id: string; kind: Kind; label: string; motorId: number | null; explodeM: number[]; centerM: number[]
      positions: [number, number]; indices: [number, number]
    }[]
  }[]
}

/** Katmanlar arası dikey aralık, m. */
const GAP = 0.07
const FINGER_SPREAD = 0.04
const EXPLODE_MS = 1500
const STAGGER = 0.35
/** Masa (gölgeyi alan görünmez zemin) yüksekliği, m: kolun oturduğu yer. */
const TABLE_Z = 0

/** Katman sırası (alttan üste). Kontrol kartı ve güç kaynağı masada kalır (0); kol onların üstünden ayrılır. */
const LAYER: Record<string, number> = {
  opencr: 0, psu: 0, link1: 1, link2: 2, link3: 3, link4: 4, link5: 5, gripper_left_palm: 6, gripper_right_palm: 6,
}

const easeInOut = (x: number) => (x < 0.5 ? 4 * x * x * x : 1 - (-2 * x + 2) ** 3 / 2)
const clamp01 = (x: number) => Math.min(1, Math.max(0, x))

/** Malzemeler: gerçek kola benzer (grafit motor kasası, alüminyum çerçeve, çelik vida); gece biraz açılır. */
function materialFor(kind: Kind, theme: Theme): THREE.MeshPhysicalMaterial {
  const dark = theme === 'dark'
  const m = (color: string, metalness: number, roughness: number, extra: Partial<THREE.MeshPhysicalMaterialParameters> = {}) =>
    new THREE.MeshPhysicalMaterial({ color, metalness, roughness, envMapIntensity: 1, ...extra })
  switch (kind) {
    case 'motor': return m(dark ? '#5a5b61' : '#2a2b2f', 0.35, 0.42, { clearcoat: 0.35, clearcoatRoughness: 0.4 })
    case 'palm': return m(dark ? '#6a6b71' : '#3a3b40', 0.2, 0.5)
    case 'screw': return m('#c9ccd1', 1, 0.22)
    case 'board': return m('#1f6b45', 0.1, 0.55, { clearcoat: 0.6 })
    case 'chip': return m('#1b1b1d', 0.2, 0.45)
    case 'psu': return m(dark ? '#4a4b50' : '#2f3034', 0.3, 0.5)
    default: return m(dark ? '#e4e7eb' : '#d3d7dc', 0.85, 0.3)
  }
}

interface Comp {
  id: string
  link: string
  kind: Kind
  label: string
  motorId: number | null
  mesh: THREE.Mesh
  material: THREE.MeshPhysicalMaterial
  /** Bağlantının duruş matrisi (dünya ← parçanın kendi çerçevesi). */
  base: THREE.Matrix4
  /** Bileşenin kendi ayrılması, dünya yönünde (m, tam ayrılmada). */
  explode: THREE.Vector3
  /** Dünyada merkezi (birleşik duruşta). */
  center: THREE.Vector3
}

/** Sunucunun çerçevesi (3×3 satır satır + başlangıç) → THREE.Matrix4. */
function frameMatrix(rotation: number[][] | null, o: number[]): THREE.Matrix4 {
  const r = rotation ?? [[1, 0, 0], [0, 1, 0], [0, 0, 1]]
  return new THREE.Matrix4().set(r[0][0], r[0][1], r[0][2], o[0], r[1][0], r[1][1], r[1][2], o[1], r[2][0], r[2][1], r[2][2], o[2], 0, 0, 0, 1)
}

function defaultView(camera: THREE.PerspectiveCamera, controls: OrbitControls) {
  const target = new THREE.Vector3(0.06, 0, 0.29)
  const dist = 1.48, az = (-55 * Math.PI) / 180, el = (17 * Math.PI) / 180
  camera.position.set(target.x + dist * Math.cos(el) * Math.cos(az), target.y + dist * Math.cos(el) * Math.sin(az), target.z + dist * Math.sin(el))
  controls.target.copy(target)
  controls.update()
}

const esc = (s: string) => s.replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;')

export function PartsView({ frame, geometry, onClose }: Props) {
  const theme = useTheme()
  const [exploded, setExploded] = useState(true)
  const [hover, setHover] = useState<string | null>(null)
  const [pinned, setPinned] = useState<string | null>(null)
  const [status, setStatus] = useState<'loading' | 'ready' | 'error'>('loading')
  const [initialPose] = useState(frame)
  const pose = initialPose ?? frame

  const infos = useMemo(() => partInfos(geometry), [geometry])
  const infoByKey = useMemo(() => new Map(infos.map(i => [i.key, i])), [infos])

  const stage = useRef<HTMLDivElement>(null)
  const canvas = useRef<HTMLCanvasElement>(null)
  const overlay = useRef<SVGSVGElement>(null)
  const anim = useRef({ from: 0, to: 1, start: performance.now() + 450 })
  const focus = useRef<string | null>(null)
  const comps = useRef<Comp[]>([])
  const labelsOf = useRef(infoByKey)
  const themeRef = useRef(theme)
  const api = useRef<{ reset: () => void; pick: (x: number, y: number) => string | null } | null>(null)

  focus.current = hover ?? pinned
  labelsOf.current = infoByKey

  const current = (now: number) => {
    const a = anim.current
    return a.from + (a.to - a.from) * easeInOut(clamp01((now - a.start) / EXPLODE_MS))
  }
  useEffect(() => {
    const now = performance.now()
    anim.current = { from: current(now), to: exploded ? 1 : 0, start: now }
  }, [exploded])

  // Esc: simülasyona dön.
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => { if (e.key === 'Escape') onClose() }
    window.addEventListener('keydown', onKey)
    return () => window.removeEventListener('keydown', onKey)
  }, [onClose])

  // Tema değişince malzemelerin rengi yenilenir.
  useEffect(() => {
    themeRef.current = theme
    for (const c of comps.current) {
      const fresh = materialFor(c.kind, theme)
      c.material.color.copy(fresh.color)
      fresh.dispose()
    }
  }, [theme])

  // ---------- Sahne ----------
  useEffect(() => {
    const host = stage.current, cv = canvas.current
    if (!host || !cv || !pose || !geometry) return
    let disposed = false
    const renderer = new THREE.WebGLRenderer({ canvas: cv, antialias: true, alpha: true })
    renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2))
    renderer.setClearColor(0x000000, 0)
    renderer.toneMapping = THREE.ACESFilmicToneMapping
    renderer.toneMappingExposure = 1.05
    renderer.shadowMap.enabled = true
    renderer.shadowMap.type = THREE.PCFSoftShadowMap

    const scene = new THREE.Scene()
    const pmrem = new THREE.PMREMGenerator(renderer)
    const env = pmrem.fromScene(new RoomEnvironment(), 0.04).texture
    scene.environment = env

    const camera = new THREE.PerspectiveCamera(30, 1, 0.01, 20)
    camera.up.set(0, 0, 1)
    const controls = new OrbitControls(camera, cv)
    controls.enableDamping = true
    controls.dampingFactor = 0.08
    controls.minDistance = 0.25
    controls.maxDistance = 3
    defaultView(camera, controls)

    // Işıklar: tepeden-önden ana ışık (yumuşak gölgeli) ve gökyüzü dolgusu.
    const key = new THREE.DirectionalLight(0xffffff, 1.6)
    key.position.set(0.5, -0.6, 1.4)
    key.castShadow = true
    key.shadow.mapSize.set(2048, 2048)
    key.shadow.camera.left = -0.6; key.shadow.camera.right = 0.6; key.shadow.camera.top = 0.6; key.shadow.camera.bottom = -0.6
    key.shadow.camera.near = 0.1; key.shadow.camera.far = 4
    key.shadow.radius = 6
    key.shadow.bias = -0.0004
    key.target.position.set(0.05, 0, 0)
    scene.add(key, key.target)
    scene.add(new THREE.HemisphereLight(0xffffff, 0x9a9ca3, 0.55))

    // Masa: yalnız gölgeyi gösteren görünmez zemin.
    const groundMat = new THREE.ShadowMaterial({ opacity: 0.16 })
    const ground = new THREE.Mesh(new THREE.PlaneGeometry(4, 4), groundMat)
    ground.position.z = TABLE_Z
    ground.receiveShadow = true
    scene.add(ground)

    const list: Comp[] = []
    const addComp = (c: Omit<Comp, 'mesh' | 'material'>, geom: THREE.BufferGeometry) => {
      const material = materialFor(c.kind, themeRef.current)
      const mesh = new THREE.Mesh(geom, material)
      mesh.castShadow = true
      mesh.receiveShadow = true
      mesh.matrixAutoUpdate = false
      mesh.userData.id = c.id
      scene.add(mesh)
      list.push({ ...c, mesh, material })
    }

    // Parmak kayması (WinForms GripperGeometry.FingerShift; armModel ile aynı).
    const opening = clamp01(pose.gripperOpening)
    const fingerShift = geometry.fingerClosedM + (geometry.fingerOpenM - geometry.fingerClosedM) * opening
    const frames = pose.linkFrames.map(l => frameMatrix(l.rotation, l.originM))

    const base = `${import.meta.env.BASE_URL}models/omx-parts/`
    void (async () => {
      try {
        const [desc, bin] = await Promise.all([
          fetch(base + 'omx-parts.json').then(r => { if (!r.ok) throw new Error('json'); return r.json() as Promise<PartsFile> }),
          fetch(base + 'omx-parts.bin').then(r => { if (!r.ok) throw new Error('bin'); return r.arrayBuffer() }),
        ])
        if (disposed) return
        for (const link of desc.links) {
          let m = new THREE.Matrix4().makeTranslation(link.offsetM[0], link.offsetM[1], link.offsetM[2])
          if (link.finger !== 0) m = new THREE.Matrix4().makeTranslation(0, link.finger * fingerShift, 0).multiply(m)
          const linkBase = link.frame >= 0 ? frames[link.frame].clone().multiply(m) : m
          const rot = new THREE.Matrix3().setFromMatrix4(linkBase)
          for (const c of link.components) {
            const g = new THREE.BufferGeometry()
            g.setAttribute('position', new THREE.BufferAttribute(new Float32Array(bin, c.positions[0], c.positions[1]), 3))
            g.setIndex(new THREE.BufferAttribute(new Uint32Array(bin, c.indices[0], c.indices[1]), 1))
            const smooth = toCreasedNormals(g, Math.PI / 5)
            g.dispose()
            const explode = new THREE.Vector3(c.explodeM[0], c.explodeM[1], c.explodeM[2]).applyMatrix3(rot)
            if (link.finger !== 0) explode.add(new THREE.Vector3(0, link.finger * FINGER_SPREAD, 0).applyMatrix3(rot))
            addComp({
              id: c.id, link: link.name, kind: c.kind, label: c.label, motorId: c.motorId, base: linkBase, explode,
              center: new THREE.Vector3(c.centerM[0], c.centerM[1], c.centerM[2]).applyMatrix4(linkBase),
            }, smooth)
          }
        }
        // Temsili: kontrol kartı (devre kartı, işlemci, soketler) ve güç kaynağı, tabanın yanında.
        const board = new THREE.Matrix4().makeTranslation(-0.17, -0.07, TABLE_Z + 0.0015)
        const boardAt = new THREE.Vector3(-0.17, -0.07, TABLE_Z + 0.0015)
        addComp({ id: 'opencr/board', link: 'opencr', kind: 'board', label: 'Devre kartı', motorId: null, base: board,
          explode: new THREE.Vector3(), center: boardAt.clone() }, new RoundedBoxGeometry(0.105, 0.075, 0.003, 2, 0.0012))
        const chip = new THREE.BoxGeometry(0.018, 0.018, 0.003)
        chip.translate(0.012, -0.005, 0.003)
        addComp({ id: 'opencr/chip', link: 'opencr', kind: 'chip', label: 'İşlemci', motorId: null, base: board,
          explode: new THREE.Vector3(0, 0, 0.02), center: boardAt.clone().add(new THREE.Vector3(0.012, -0.005, 0.003)) }, chip)
        const sockets = new THREE.BoxGeometry(0.06, 0.009, 0.008)
        sockets.translate(-0.01, 0.028, 0.0055)
        addComp({ id: 'opencr/sockets', link: 'opencr', kind: 'screw', label: 'Soketler', motorId: null, base: board,
          explode: new THREE.Vector3(0, 0, 0.012), center: boardAt.clone().add(new THREE.Vector3(-0.01, 0.028, 0.0055)) }, sockets)
        const psuAt = new THREE.Vector3(-0.17, 0.08, TABLE_Z + 0.02)
        addComp({ id: 'psu/body', link: 'psu', kind: 'psu', label: 'Güç kaynağı', motorId: null,
          base: new THREE.Matrix4().makeTranslation(psuAt.x, psuAt.y, psuAt.z), explode: new THREE.Vector3(), center: psuAt.clone() },
        new RoundedBoxGeometry(0.09, 0.055, 0.04, 3, 0.006))
        comps.current = list
        setStatus('ready')
      } catch {
        if (!disposed) setStatus('error')
      }
    })()

    // Boyut
    const resize = () => {
      const w = Math.max(100, host.clientWidth), h = Math.max(100, host.clientHeight)
      renderer.setSize(w, h, false)
      camera.aspect = w / h
      camera.updateProjectionMatrix()
      overlay.current?.setAttribute('viewBox', `0 0 ${w} ${h}`)
    }
    const ro = new ResizeObserver(resize)
    ro.observe(host)
    resize()

    const raycaster = new THREE.Raycaster()
    api.current = {
      reset: () => defaultView(camera, controls),
      pick: (x, y) => {
        const r = cv.getBoundingClientRect()
        raycaster.setFromCamera(new THREE.Vector2(((x - r.left) / r.width) * 2 - 1, -((y - r.top) / r.height) * 2 + 1), camera)
        const hit = raycaster.intersectObjects(list.map(c => c.mesh), false)[0]
        return hit ? (hit.object.userData.id as string) : null
      },
    }

    // Etiketler: bağlantı başına bir tane, sahnenin sol ve sağ kenarında; parçaya ince çizgiyle bağlı.
    const drawLabels = (anchors: Map<string, THREE.Vector3>, shift: Map<string, number>, focusLink: string | null) => {
      const svgEl = overlay.current
      if (!svgEl) return
      const w = host.clientWidth, h = host.clientHeight
      const COL = Math.min(210, w * 0.2)
      const left: { key: string; x: number; y: number; ty: number }[] = [], right: typeof left = []
      for (const [key, p] of anchors) {
        const s = p.clone().project(camera)
        if (s.z > 1) continue
        const x = ((s.x + 1) / 2) * w, y = ((1 - s.y) / 2) * h
        ;(x < w * 0.5 ? left : right).push({ key, x, y, ty: y })
      }
      for (const side of [left, right]) {
        side.sort((a, b) => a.ty - b.ty)
        for (let k = 1; k < side.length; k++) side[k].ty = Math.max(side[k].ty, side[k - 1].ty + 44)
        const over = side.length ? side[side.length - 1].ty - (h - 30) : 0
        if (over > 0) side.forEach(s => { s.ty -= over })
      }
      let out = ''
      const label = (s: (typeof left)[number], isLeft: boolean) => {
        const info = labelsOf.current.get(s.key)
        if (!info) return
        const op = (focusLink && focusLink !== s.key ? 0.3 : 1) * clamp01((shift.get(s.key) ?? 0) * 1.5 + 0.35)
        const x = isLeft ? COL : w - COL, tx = isLeft ? x - 8 : x + 8, anchor = isLeft ? 'end' : 'start'
        const active = focusLink === s.key
        out += `<g data-link="${s.key}" class="part-label" opacity="${op.toFixed(2)}">`
          + `<rect x="${isLeft ? 8 : x}" y="${(s.ty - 20).toFixed(1)}" width="${(COL - 8).toFixed(1)}" height="40" fill="transparent"/>`
          + `<line x1="${x}" y1="${s.ty.toFixed(1)}" x2="${s.x.toFixed(1)}" y2="${s.y.toFixed(1)}" style="stroke:var(--c-86868b)" stroke-width="${active ? 1.4 : 0.9}"/>`
          + `<circle cx="${s.x.toFixed(1)}" cy="${s.y.toFixed(1)}" r="${active ? 3.5 : 2.5}" style="fill:var(--c-1d1d1f)"/>`
          + `<circle cx="${x}" cy="${s.ty.toFixed(1)}" r="2" style="fill:var(--c-86868b)"/>`
          + `<text x="${tx}" y="${(s.ty - 3).toFixed(1)}" text-anchor="${anchor}" style="fill:var(--c-1d1d1f);font-size:13px;font-weight:600;letter-spacing:-0.01em">${esc(info.title)}</text>`
          + `<text x="${tx}" y="${(s.ty + 12).toFixed(1)}" text-anchor="${anchor}" style="fill:var(--c-6e6e73);font-size:11px">${esc(info.tag)}</text>`
          + '</g>'
      }
      left.forEach(s => label(s, true))
      right.forEach(s => label(s, false))
      svgEl.innerHTML = out
    }

    const tmp = new THREE.Matrix4(), v = new THREE.Vector3()
    const minLayer = 0, maxLayer = 6
    let raf = 0
    const tick = (now: number) => {
      raf = requestAnimationFrame(tick)
      controls.update()
      const E = current(now)
      const t = now / 1000
      const f = focus.current
      const focusLink = f ? (f.includes('/') ? list.find(c => c.id === f)?.link ?? null : f) : null
      groundMat.opacity = themeRef.current === 'dark' ? 0.45 : 0.16
      // Bağlantı başına ayrılma: alttan üste sırayla; bileşenler bağlantıdan sonra kendi yönlerinde açılır.
      const linkShift = new Map<string, number>()
      const anchors = new Map<string, THREE.Vector3>()
      for (const c of list) {
        const layer = LAYER[c.link] ?? 0
        const rank = (layer - minLayer) / (maxLayer - minLayer)
        const e = easeInOut(clamp01((E - rank * STAGGER) / (1 - STAGGER)))
        const sub = easeInOut(clamp01((e - 0.3) / 0.7))
        const bob = Math.sin(t * 1.25 + layer * 1.1) * 0.003 * E
        linkShift.set(c.link, e)
        v.set(0, 0, Math.max(0, layer - 0.5) * GAP * e + (layer > 0 ? bob : 0)).addScaledVector(c.explode, sub)
        c.mesh.matrix.copy(tmp.makeTranslation(v.x, v.y, v.z).multiply(c.base))
        c.mesh.matrixWorldNeedsUpdate = true
        if (!anchors.has(c.link)) anchors.set(c.link, c.center.clone().add(v))
        // Odak: seçilen bileşen tam, aynı bağlantıdakiler yarı, diğerleri soluk; geçiş yumuşak.
        const target = !f ? 1 : f === c.id || (!f.includes('/') && focusLink === c.link) ? 1 : focusLink === c.link ? 0.45 : 0.12
        const mat = c.material
        mat.opacity += (target - mat.opacity) * 0.18
        const solid = mat.opacity > 0.985
        if (mat.transparent === solid) { mat.transparent = !solid; mat.depthWrite = solid; mat.needsUpdate = true }
        mat.emissive.setScalar(f === c.id ? (c.kind === 'motor' || c.kind === 'palm' || c.kind === 'chip' ? 0.14 : 0.06) : 0)
      }
      renderer.render(scene, camera)
      drawLabels(anchors, linkShift, focusLink)
    }
    raf = requestAnimationFrame(tick)

    return () => {
      disposed = true
      cancelAnimationFrame(raf)
      ro.disconnect()
      controls.dispose()
      for (const c of list) { c.mesh.geometry.dispose(); c.material.dispose() }
      comps.current = []
      ground.geometry.dispose(); groundMat.dispose()
      env.dispose(); pmrem.dispose()
      renderer.dispose()
      api.current = null
    }
  }, [pose, geometry])

  // ---------- Fare: bileşenin üstüne gelince bilgi, tıklayınca sabitle ----------
  const down = useRef<{ x: number; y: number } | null>(null)
  const pickAt = (x: number, y: number, target: EventTarget | null): string | null => {
    const lbl = target instanceof Element ? target.closest('[data-link]')?.getAttribute('data-link') : null
    return lbl ?? api.current?.pick(x, y) ?? null
  }

  const shownKey = focus.current
  const comp = shownKey?.includes('/') ? comps.current.find(c => c.id === shownKey) ?? null : null
  const linkInfo = shownKey ? infoByKey.get(comp ? comp.link : shownKey) ?? null : null

  return (
    <div className="parts-enter fixed inset-0 z-40 flex flex-col" role="dialog" aria-label="Robot parçaları"
      style={{ background: 'radial-gradient(120% 90% at 40% 35%, var(--c-ffffff) 0%, var(--c-f2f2f4) 55%, var(--c-e0e0e5) 100%)' }}>
      <header className="flex flex-wrap items-center gap-3 border-b border-[color:var(--hair)] px-5 py-3">
        <div className="min-w-0 flex-1">
          <h2 className="text-[19px] font-semibold tracking-[-0.022em] text-[color:var(--c-1d1d1f)]">
            Robot parçaları.<span className="text-[color:var(--c-86868b)]"> OpenMANIPULATOR-X, parça parça.</span>
          </h2>
          <p className="text-[12px] text-[color:var(--c-6e6e73)]">
            Bir parçanın üzerine gelin ya da tıklayın · sol sürükle: döndür · tekerlek: yakınlaştır · sağ sürükle: kaydır · çift tık: sıfırla
          </p>
        </div>
        <button type="button" onClick={() => setExploded(x => !x)} data-testid="parts-toggle"
          className="rounded-full bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] px-4 py-1.5 text-sm font-medium text-[color:var(--c-1d1d1f)] ring-1 ring-[color:var(--c-000000)] shadow-[inset_0_1px_0_var(--tile-shine),0_1px_3px_rgba(0,0,0,0.14)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)]">
          {exploded ? 'Birleştir' : 'Parçalara ayır'}
        </button>
        <button type="button" onClick={onClose} data-testid="parts-close"
          className="rounded-full bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] px-4 py-1.5 text-sm font-semibold text-[color:var(--on-acc)] ring-1 ring-[color:var(--c-000000)] shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_2px_6px_rgba(0,0,0,0.32)] hover:from-[color:var(--acc-hover-from)] hover:to-[color:var(--acc-hover-to)]">
          Simülasyona dön
        </button>
      </header>

      <div className="grid min-h-0 flex-1 grid-cols-1 lg:grid-cols-[minmax(0,1fr)_360px]">
        <div ref={stage} className="relative min-h-[420px] select-none overflow-hidden"
          onPointerDown={e => { down.current = { x: e.clientX, y: e.clientY } }}
          onPointerMove={e => { if (e.buttons === 0) setHover(pickAt(e.clientX, e.clientY, e.target)) }}
          onPointerUp={e => {
            const d = down.current
            down.current = null
            if (d && Math.abs(e.clientX - d.x) + Math.abs(e.clientY - d.y) < 4 && e.button === 0) {
              const key = pickAt(e.clientX, e.clientY, e.target)
              setPinned(p => (key && p !== key ? key : null))
            }
          }}
          onPointerLeave={() => setHover(null)}
          onDoubleClick={() => api.current?.reset()}>
          <canvas ref={canvas} className="absolute inset-0 block h-full w-full cursor-grab active:cursor-grabbing" data-testid="parts-stage" />
          <svg ref={overlay} className="pointer-events-none absolute inset-0 h-full w-full [&_.part-label]:pointer-events-auto" />
          {(!pose || status === 'error') && (
            <div className="absolute inset-0 grid place-items-center p-8 text-center text-sm text-[color:var(--c-6e6e73)]">
              {!pose ? 'Parçalar, kolun duruşu sunucudan gelince çizilir. API çalışıyor mu? (dotnet run --project src/RobotArm.Api)'
                : 'Parça modelleri yüklenemedi (public/models/omx-parts).'}
            </div>
          )}
          {pose && status === 'loading' && (
            <div className="absolute inset-0 grid place-items-center text-sm text-[color:var(--c-86868b)]">Parçalar yükleniyor…</div>
          )}
        </div>

        <aside className="min-h-0 overflow-y-auto border-l border-[color:var(--hair)] p-4">
          <InfoCard link={linkInfo} comp={comp} pinned={pinned !== null && pinned === shownKey} onUnpin={() => setPinned(null)} />
        </aside>
      </div>
    </div>
  )
}

function Facts({ rows }: { rows: [string, string][] }) {
  return (
    <dl className="divide-y divide-[color:var(--hair)] text-[12px]">
      {rows.map(([k, v]) => (
        <div key={k} className="flex justify-between gap-3 py-1.5">
          <dt className="shrink-0 text-[color:var(--c-6e6e73)]">{k}</dt>
          <dd className="text-right font-medium text-[color:var(--c-1d1d1f)]">{v}</dd>
        </div>
      ))}
    </dl>
  )
}

const CARD = 'rounded-[18px] border border-[color:var(--hair)] bg-gradient-to-b from-[color:var(--card-from)] to-[color:var(--card-to)] p-4 '
  + 'shadow-[0_1px_2px_rgba(0,0,0,0.04),0_8px_24px_rgba(0,0,0,0.06)]'

/** Sağdaki kart: seçili bileşen (motorsa motorun içiyle), seçili bağlantı ya da kolun tamamı. */
function InfoCard({ link, comp, pinned, onUnpin }: {
  link: PartInfo | null; comp: { kind: Kind; label: string } | null; pinned: boolean; onUnpin: () => void
}) {
  if (!link) {
    return (
      <div className={`${CARD} fade-in`} key="robot">
        <p className="text-[11px] font-medium text-[color:var(--c-86868b)]">ROBOTIS · RM-X52-TNM</p>
        <h3 className="mb-1 text-[17px] font-semibold tracking-[-0.02em] text-[color:var(--c-1d1d1f)]">OpenMANIPULATOR-X</h3>
        <p className="mb-3 text-[12px] leading-relaxed text-[color:var(--c-3a3a3c)]">
          Dört eklemli ve tutuculu, açık kaynaklı bir robot kol. Bir parçanın üzerine gelin: motorlar, braketler,
          çerçeveler ve vidalar tek tek seçilebilir; ne işe yaradıkları ve değerleri burada görünür.
        </p>
        <Facts rows={ROBOT_FACTS} />
        <p className="mt-3 text-[10px] leading-snug text-[color:var(--c-86868b)]">
          Değerler: ROBOTIS e-Manual (OpenMANIPULATOR-X, XM430-W350, OpenCR 1.0). Gövde modelleri: ROBOTIS, Apache-2.0;
          renkler temsilidir.
        </p>
      </div>
    )
  }
  const isMotor = comp?.kind === 'motor'
  const own = comp && !isMotor && comp.kind !== 'palm' && !link.representative
  const text = own ? COMPONENT_TEXT[comp.kind] : null
  return (
    <div className="flex flex-col gap-3" key={`${link.key}/${comp?.kind ?? ''}/${comp?.label ?? ''}`}>
      <div className={`${CARD} fade-in`}>
        <div className="flex items-start gap-2">
          <div className="min-w-0 flex-1">
            <p className="text-[11px] font-medium text-[color:var(--c-86868b)]">{isMotor ? `${link.title} · ID ${link.motorId}` : own ? `${link.title} · ${link.tag}` : link.tag}</p>
            <h3 className="mb-1 text-[17px] font-semibold tracking-[-0.02em] text-[color:var(--c-1d1d1f)]">
              {isMotor ? link.tag.replace(/ · ID \d+$/, '') : own ? comp.label : link.title}
            </h3>
          </div>
          {pinned && (
            <button type="button" onClick={onUnpin} title="Seçimi kaldır"
              className="shrink-0 rounded-full px-2 text-[color:var(--c-6e6e73)] hover:bg-[color:var(--tint)]">×</button>
          )}
        </div>
        {text && <p className="mb-2 text-[12px] leading-relaxed text-[color:var(--c-3a3a3c)]">{text}</p>}
        <p className="mb-3 text-[12px] leading-relaxed text-[color:var(--c-3a3a3c)]">
          {own ? <><span className="font-medium">Bağlı olduğu yer: {link.title}.</span> {link.role}</> : link.role}
        </p>
        <Facts rows={link.facts} />
        {link.representative && (
          <p className="mt-2 text-[10px] text-[color:var(--c-86868b)]">Bu parçanın 3B modeli yok; şekli temsilidir.</p>
        )}
      </div>
      {link.motorId !== undefined && (isMotor || !comp) && (
        <div className={`${CARD} fade-in`}>
          <p className="text-[11px] font-medium text-[color:var(--c-86868b)]">{isMotor ? 'Bu motor' : 'Bu bağlantıdaki motor'} · ID {link.motorId}</p>
          <h3 className="mb-2 text-[15px] font-semibold tracking-[-0.016em] text-[color:var(--c-1d1d1f)]">DYNAMIXEL XM430-W350-T</h3>
          <Facts rows={MOTOR_FACTS} />
          <p className="mb-2 mt-3 text-[12px] font-semibold text-[color:var(--c-1d1d1f)]">Motorun içi <span className="font-normal text-[color:var(--c-86868b)]">· dıştan içe, şematik</span></p>
          <ol className="flex flex-col gap-1.5">
            {MOTOR_LAYERS.map((l, i) => (
              <li key={l.name} className="flex gap-2.5 rounded-xl bg-gradient-to-b from-[color:var(--tile-from)] to-[color:var(--tile-to)] px-2.5 py-1.5 ring-1 ring-[color:var(--hair)]"
                style={{ marginLeft: `${i * 6}px` }}>
                <span className="grid size-5 shrink-0 place-items-center rounded-full bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] text-[10px] font-semibold text-[color:var(--on-acc)]">{i + 1}</span>
                <span className="min-w-0">
                  <span className="block text-[12px] font-medium text-[color:var(--c-1d1d1f)]">{l.name}</span>
                  <span className="block text-[11px] leading-snug text-[color:var(--c-6e6e73)]">{l.text}</span>
                </span>
              </li>
            ))}
          </ol>
        </div>
      )}
    </div>
  )
}
