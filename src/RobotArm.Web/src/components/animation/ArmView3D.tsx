import { useCallback, useEffect, useRef, useState, type ReactNode } from 'react'
import type { Frame, RunInfo } from '../../types/robotArm'
import { basis, defaultCamera, orbit, pan, presetCamera, zoom, type Camera, type Preset } from './scene3d/camera'
import { armShadow, drawArm, fallbackArm, loadArmModel, partMatrices, type ArmModel } from './scene3d/armModel'
import { collisionHighlight } from './scene3d/collision'
import { drawScene, type Label } from './scene3d/sceneBuilder'
import type { Gait } from './scene3d/human'
import { useTheme } from '../../lib/theme'
import { Renderer } from './scene3d/renderer'

// Kolun ve sahnenin 3B görünümü (WinForms ArmView3D'nin karşılığı), SVG ile. Sayfa kinematik hesaplamaz (WEB.S.5):
// kolun parçaları karedeki uzuv çerçevelerine (linkFrames) oturtulur, nesneler RunInfo.staticObjects ve
// Frame.sceneObjects'ten gelir. Bu bileşen yalnız parçaları yerleştirir ve kamera izdüşümü yapar (scene3d/).
//
// Başarım: üçgenler React ile tek tek çizilmez. Bir <g> öğesine useRef ile erişilir; sahne en çok 30 Hz'de tek bir SVG
// dizgesi olarak yazılır (innerHTML). Geometri ve dönüşümler tipli dizilerdedir (Float32Array). Çizim yalnız gösterilen
// kare, kamera ya da boyut değiştiğinde yapılır.
//
// Oynatma: sunucu kareleri saniyede ~15 yığında gönderir (10 ms'lik karelerle yığında 7 kare). Yalnız son kare
// gösterilseydi görünüm saniyede 15 kez değişirdi. Bu yüzden görünüm, tampondaki kareleri sırayla oynatır: gösterilen
// zaman duvar saatiyle, karelerin geliş hızında ilerler ve en son kareyi geçmez (en çok bir yığın geriden gelir). Kare
// seçmektir, hesap değildir: gösterilen her kare sunucunundur.

/** Çizimler arası en kısa ortalama süre (en çok 30 Hz). */
const DRAW_PERIOD_MS = 1000 / 30
/** Oynatma, en son kareden en çok bu kadar (simülasyon saniyesi) geride kalır. */
const MAX_LAG_S = 0.25

const PRESETS: { key: Preset; label: string }[] = [
  { key: 'iso', label: 'İzometrik' },
  { key: 'front', label: 'Ön' },
  { key: 'side', label: 'Yan' },
  { key: 'top', label: 'Üst' },
]

interface Props {
  frame: Frame | null
  /** Koşunun başında gelenler (sabit sahne, kolun ölçüleri, uç izinin ayarı). */
  runInfo: RunInfo | null
  /** Koşunun kare tamponu: uç izi buradan seçilir. */
  readFrames: () => readonly Frame[]
  receivedCount: number
  /** Bandın hızı, m/s: ok işaretlerinin akışı (çizim süsü; koşunun ayarı). */
  beltSpeedMps: number
  /** Sağ üst köşeye eklenecek denetimler (3B | 2B düğmesi). */
  toolbar?: ReactNode
}

export function ArmView3D({ frame, runInfo, readFrames, receivedCount, beltSpeedMps, toolbar }: Props) {
  const box = useRef<HTMLDivElement>(null)
  const svg = useRef<SVGSVGElement>(null)
  const scene = useRef<SVGGElement>(null)
  const [size, setSize] = useState<[number, number]>([800, 500])
  const [modelState, setModelState] = useState<'loading' | 'meshes' | 'fallback'>('loading')

  // Çizimin girdileri ref'lerde: değişmeleri React'i yeniden çizdirmez, yalnız "kirli" bayrağını kaldırır.
  const dirty = useRef(true)
  const sizeRef = useRef(size)
  const camera = useRef<Camera>(defaultCamera())
  const frameRef = useRef(frame)
  // Oynatma başı: gösterilen simülasyon zamanı ve karelerin geliş hızı (simülasyon s / duvar s).
  const play = useRef({ t: -Infinity, rate: 1, wall: 0, arrivalT: -Infinity, arrivalWall: 0, shown: null as Frame | null })
  const infoRef = useRef(runInfo)
  const beltRef = useRef(beltSpeedMps)
  const model = useRef<ArmModel | null>(null)
  const fallback = useRef<{ geometry: RunInfo['armGeometry']; model: ArmModel } | null>(null)
  const gaits = useRef(new Map<string, Gait>())
  const renderer = useRef(new Renderer())
  // Uç izi: en çok trailMaxPoints nokta, en az trailSpacingS arayla (WinForms ToolTrail; sözleşme 2.6).
  const trail = useRef({ points: new Float32Array(3 * 160), count: 0, lastT: -Infinity, buffer: null as readonly Frame[] | null, lastFrame: null as Frame | null })

  useEffect(() => { frameRef.current = frame; dirty.current = true }, [frame])
  useEffect(() => {
    infoRef.current = runInfo
    gaits.current.clear()
    dirty.current = true
  }, [runInfo])
  useEffect(() => { beltRef.current = beltSpeedMps; dirty.current = true }, [beltSpeedMps])
  // Gündüz/gece değişince masa ve ızgara renkleri değişir: sahne yeniden çizilir.
  const theme = useTheme()
  useEffect(() => { dirty.current = true }, [theme])

  // Parça modelleri bir kez yüklenir; yoksa yedek gövde.
  useEffect(() => {
    let alive = true
    void loadArmModel().then(m => {
      if (!alive) return
      model.current = m
      setModelState(m ? 'meshes' : 'fallback')
      dirty.current = true
    })
    return () => { alive = false }
  }, [])

  // Boyut: kutu değişince SVG'nin piksel ölçüsü (viewBox) da değişir.
  useEffect(() => {
    const el = box.current
    if (!el) return
    const ro = new ResizeObserver(entries => {
      const r = entries[0].contentRect
      const s: [number, number] = [Math.max(50, Math.round(r.width)), Math.max(50, Math.round(r.height))]
      sizeRef.current = s
      setSize(s)
      dirty.current = true
    })
    ro.observe(el)
    return () => ro.disconnect()
  }, [])

  // Uç izi: yalnız yeni gelen kareler işlenir. Yeni koşu (yeni tampon) izi sıfırlar.
  useEffect(() => {
    const tr = trail.current
    const info = runInfo
    const buffer = readFrames()
    const max = info?.trailMaxPoints ?? 160
    if (buffer !== tr.buffer || tr.points.length !== 3 * max) {
      tr.buffer = buffer
      tr.points = new Float32Array(3 * max)
      tr.count = 0
      tr.lastT = -Infinity
      tr.lastFrame = null
    }
    if (!info || !info.trailShown || buffer.length === 0) return
    // Son işlenen kareden sonrakiler (tampon önden kırpılabilir; zamana göre bulunur).
    let i = buffer.length - 1
    while (i > 0 && buffer[i - 1] !== tr.lastFrame && buffer[i - 1].tS > tr.lastT) i--
    for (; i < buffer.length; i++) {
      const f = buffer[i]
      if (f.tS - tr.lastT < info.trailSpacingS - 1e-9) continue
      if (tr.count === max) {
        tr.points.copyWithin(0, 3)
        tr.count--
      }
      tr.points.set(f.toolPosM, 3 * tr.count++)
      tr.lastT = f.tS
    }
    tr.lastFrame = buffer[buffer.length - 1]
    dirty.current = true
  }, [receivedCount, readFrames, runInfo])

  // Bir çizim: sahne → tek SVG dizgesi.
  const stats = useRef({ draws: [] as number[], ms: [] as number[] })
  const draw = useCallback(() => {
    const g = scene.current
    if (!g) return
    const t0 = performance.now()
    const [w, h] = sizeRef.current
    const cam = camera.current
    const r = renderer.current
    r.begin(basis(cam), cam.hfov, w, h)
    const f = play.current.shown ?? frameRef.current
    const info = infoRef.current
    const objects = [...(info?.staticObjects ?? []), ...(f?.sceneObjects ?? [])]
    const hl = collisionHighlight(f?.collision ?? null, objects)
    const tr = trail.current
    const labels = drawScene(r, {
      objects, frame: f, highlight: hl.objects, beltSpeedMps: beltRef.current, gaits: gaits.current,
      trail: tr.points, trailCount: info?.trailShown ? tr.count : 0,
    })
    let shadow = ''
    const geometry = info?.armGeometry
    if (f && f.linkFrames?.length === 5 && geometry) {
      let arm = model.current
      if (!arm) {
        if (fallback.current?.geometry !== geometry) fallback.current = { geometry, model: fallbackArm(geometry) }
        arm = fallback.current.model
      }
      const m = partMatrices(arm, f, geometry)
      drawArm(r, arm, m, hl.arm)
      shadow = armShadow(r, arm, m)
    }
    const out = r.render()
    g.innerHTML = out.ground + shadow + out.sorted + labelSvg(r, labels)
    // Ölçüm (ekranda gösterilmez): son 1 s'deki çizim sayısı, son 30 çizimin ortalama süresi, üçgen sayısı.
    const t1 = performance.now()
    const s = stats.current
    s.draws.push(t1)
    while (s.draws[0] < t1 - 1000) s.draws.shift()
    s.ms.push(t1 - t0)
    if (s.ms.length > 30) s.ms.shift()
    const el = svg.current
    if (el) {
      el.dataset.fps = String(s.draws.length)
      el.dataset.drawMs = (s.ms.reduce((a, b) => a + b, 0) / s.ms.length).toFixed(2)
      el.dataset.triangles = String(r.triangles)
      el.dataset.elements = String(r.elements)
    }
  }, [])

  // Oynatma başını ilerletir ve gösterilecek kareyi seçer (tampondaki, zamanı oynatma başını geçmeyen son kare).
  const advance = useCallback((now: number) => {
    const p = play.current
    const buffer = readFrames()
    // Tampon React'i beklemeden dolar: en son kare tampondan okunur (koşu yoksa önizlemenin karesi).
    const latest = buffer.length > 0 ? buffer[buffer.length - 1] : frameRef.current
    if (!latest || buffer.length === 0) {
      // Koşu yok (önizleme): kare olduğu gibi.
      p.t = latest?.tS ?? -Infinity
      p.wall = now
      if (p.shown !== latest) { p.shown = latest; dirty.current = true }
      return
    }
    if (latest.tS !== p.arrivalT) {
      // Yeni yığın: geliş hızını yumuşatarak güncelle.
      const dw = (now - p.arrivalWall) / 1000
      if (latest.tS > p.arrivalT && dw > 0.005 && dw < 1) p.rate = 0.7 * p.rate + 0.3 * Math.min(100, (latest.tS - p.arrivalT) / dw)
      if (latest.tS < p.arrivalT || p.t < latest.tS - 4 * MAX_LAG_S) p.t = latest.tS - MAX_LAG_S / 4 // yeni koşu ya da kopukluk
      p.arrivalT = latest.tS
      p.arrivalWall = now
    }
    p.t = Math.min(latest.tS, Math.max(latest.tS - MAX_LAG_S, p.t + ((now - p.wall) / 1000) * p.rate))
    p.wall = now
    // İkili arama: tS ≤ p.t olan son kare.
    let lo = 0, hi = buffer.length - 1
    while (lo < hi) {
      const mid = (lo + hi + 1) >> 1
      if (buffer[mid].tS <= p.t + 1e-9) lo = mid
      else hi = mid - 1
    }
    const f = buffer[lo]
    if (f !== p.shown) { p.shown = f; dirty.current = true }
  }, [readFrames])

  // Çizim döngüsü: kirliyse ve sırası geldiyse. Çizimlerin zamanı 33,3 ms'lik adımlarla ilerler: ekranın yenilenmesi
  // düzensizken de ortalama 30 Hz tutar, aşmaz.
  useEffect(() => {
    let handle = 0
    let due = 0
    const tick = (now: number) => {
      advance(now)
      if (dirty.current && now >= due - 2) {
        dirty.current = false
        due = now - due > DRAW_PERIOD_MS ? now + DRAW_PERIOD_MS : due + DRAW_PERIOD_MS
        draw()
      }
      handle = requestAnimationFrame(tick)
    }
    handle = requestAnimationFrame(tick)
    return () => cancelAnimationFrame(handle)
  }, [draw, advance])

  // Fare: sol sürükle döndür, sağ sürükle kaydır, tekerlek yakınlaştır, çift tık sıfırla.
  const drag = useRef<{ x: number; y: number; button: number } | null>(null)
  const setCamera = (c: Camera) => {
    camera.current = c
    dirty.current = true
  }
  useEffect(() => {
    const el = svg.current
    if (!el) return
    const wheel = (e: WheelEvent) => {
      e.preventDefault()
      setCamera(zoom(camera.current, e.deltaY))
    }
    el.addEventListener('wheel', wheel, { passive: false })
    return () => el.removeEventListener('wheel', wheel)
  }, [])

  const sceneText = frame?.sceneText
  const bell = frame?.sceneObjects.find(o => o.type === 15)
  return (
    <div ref={box} className="relative h-full min-h-0 select-none overflow-hidden rounded-[18px] border border-[color:var(--hair)] shadow-[0_1px_2px_rgba(0,0,0,0.04),0_8px_24px_rgba(0,0,0,0.06)]"
      style={{ background: 'linear-gradient(180deg, var(--scene-top) 0%, var(--scene-bottom) 100%)' }}>
      <svg ref={svg} viewBox={`0 0 ${size[0]} ${size[1]}`} width={size[0]} height={size[1]} className="absolute inset-0 block cursor-grab active:cursor-grabbing"
        data-testid="arm-3d" data-model={modelState}
        onPointerDown={e => {
          if (e.button !== 0 && e.button !== 2) return
          drag.current = { x: e.clientX, y: e.clientY, button: e.button }
          e.currentTarget.setPointerCapture(e.pointerId)
        }}
        onPointerMove={e => {
          const d = drag.current
          if (!d) return
          const dx = e.clientX - d.x, dy = e.clientY - d.y
          d.x = e.clientX
          d.y = e.clientY
          setCamera(d.button === 0 ? orbit(camera.current, dx, dy) : pan(camera.current, dx, dy, sizeRef.current[0]))
        }}
        onPointerUp={() => { drag.current = null }}
        onPointerCancel={() => { drag.current = null }}
        onContextMenu={e => e.preventDefault()}
        onDoubleClick={() => setCamera(defaultCamera())}>
        <g ref={scene} />
      </svg>

      <div className="pointer-events-none absolute left-3 top-2 flex max-w-[60%] flex-col items-start gap-1">
        <span className="text-[13px] font-semibold tracking-[-0.01em] text-[color:var(--c-1d1d1f)]">3B görünüm</span>
        {sceneText && (
          <span data-testid="scene-text" title="Sahnenin durumu (sunucunun sceneText'i)"
            className="rounded-full bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] px-2.5 py-0.5 text-[12px] backdrop-blur font-medium text-[color:var(--c-1d1d1f)] ring-1 ring-[color:var(--c-000000)]">
            {sceneText}
          </span>
        )}
        {bell && (
          <span data-testid="bell-state"
            className={`rounded-full bg-[color:var(--c-ffffff)]/90 px-2.5 py-0.5 text-[11px] backdrop-blur ring-1 ${bell.stateText === 'yanıyor'
              ? 'text-amber-700 dark:text-amber-300 ring-amber-500' : 'text-[color:var(--c-6e6e73)] ring-[color:var(--c-000000)]'}`}>
            {bell.stateText === 'yanıyor' ? '● Zil yanıyor' : '○ Zil sönük'}
          </span>
        )}
      </div>

      <div className="absolute right-2 top-2 flex flex-wrap items-center justify-end gap-1">
        {PRESETS.map(p => (
          <button key={p.key} type="button" onClick={() => setCamera(presetCamera(p.key))} data-testid={`view-${p.key}`}
            className="rounded-full bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] px-2.5 py-0.5 text-[11px] font-medium text-[color:var(--c-3a3a3c)] ring-1 ring-[color:var(--c-000000)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)]">
            {p.label}
          </button>
        ))}
        {toolbar}
      </div>

      {frame?.collision && (
        <div className="pointer-events-none absolute bottom-2 right-3 rounded-full bg-red-50 dark:bg-red-950/50 px-2.5 py-0.5 text-[11px] font-semibold text-red-700 dark:text-red-300 ring-1 ring-red-500">
          Çarpışma: {frame.collision.text}
        </div>
      )}
      {!frame?.collision && (
        <div className="pointer-events-none absolute bottom-2 left-3 text-[10px] text-[color:var(--c-6e6e73)]">
          {frame ? 'Sol sürükle: döndür · tekerlek: yakınlaştır · sağ sürükle: kaydır · çift tık: sıfırla' : 'Kol, ayarlar sunucuda denetlenince çizilir.'}
        </div>
      )}
    </div>
  )
}

/** Etiketler (alan harfleri, "KUTU", "REÇEL", "RESTORAN") en üstte, ekrana izdüşürülmüş noktalarında. */
function labelSvg(r: Renderer, labels: Label[]): string {
  let out = ''
  for (const l of labels) {
    const p = r.project(l.at[0], l.at[1], l.at[2])
    if (!p) continue
    out += `<text x="${p[0].toFixed(1)}" y="${p[1].toFixed(1)}" fill="rgb(${l.color.join(',')})" font-size="${l.size}" font-weight="700" `
      + `text-anchor="middle" paint-order="stroke" stroke="rgba(255,255,255,.9)" stroke-width="3">${escapeXml(l.text)}</text>`
  }
  return out
}

function escapeXml(s: string): string {
  return s.replace(/[&<>"]/g, c => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' })[c] ?? c)
}
