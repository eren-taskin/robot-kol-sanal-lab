import { useMemo } from 'react'
import type { Frame, SceneObject } from '../../types/robotArm'

// Kolun ve sahnenin SVG çizimi (kılavuz 7.5). Sayfa hiçbir fiziksel değer hesaplamaz: eklem noktaları (jointPosM),
// nesneler (sceneObjects) ve çarpışma uyarısı karede 3B olarak gelir. Burada yalnız çizim kararları vardır: iki dik
// izdüşüm (yandan x–z, üstten x–y; biri bir koordinatı atar), dünya → ekran eşlemesi (bir ölçek ve bir başlangıç
// noktası), renkler ve boyutlar. İleri kinematik yoktur.

type P3 = number[]

interface Bounds { u0: number; u1: number; v0: number; v1: number }

/** Dünya (m) → ekran (px). Bütün noktalar bu tek fonksiyondan geçer; v yukarı doğrudur, ekranın y'si aşağı. */
function makeMap(b: Bounds, width: number, height: number, pad = 14) {
  const scale = Math.min((width - 2 * pad) / (b.u1 - b.u0), (height - 2 * pad) / (b.v1 - b.v0))
  const ox = pad + (width - 2 * pad - scale * (b.u1 - b.u0)) / 2
  const oy = pad + (height - 2 * pad - scale * (b.v1 - b.v0)) / 2
  return {
    scale,
    x: (u: number) => ox + (u - b.u0) * scale,
    y: (v: number) => oy + (b.v1 - v) * scale,
  }
}

type Map2 = ReturnType<typeof makeMap>
type Project = (p: P3) => [number, number]

const side: Project = p => [p[0], p[2]] // yandan: y atılır
const top: Project = p => [p[0], p[1]] // üstten: z atılır

function pt(m: Map2, proj: Project, p: P3): [number, number] {
  const [u, v] = proj(p)
  return [m.x(u), m.y(v)]
}

function polyline(m: Map2, proj: Project, points: P3[]): string {
  return points.map((p, i) => {
    const [x, y] = pt(m, proj, p)
    return `${i === 0 ? 'M' : 'L'}${x.toFixed(1)} ${y.toFixed(1)}`
  }).join(' ')
}

const LINK_COLORS = ['#3a3d44', '#7d8590', '#9ba2ac', '#6f7782']
/** Nesne türlerinin renkleri (sözleşme 2.4: 0 blok, 1 hedef alanı, 2 kutu, 3 engel …). */
const OBJECT_COLORS = ['#f59e0b', '#f59e0b', '#a3a3a3', '#ef4444', '#be123c', '#475569', '#92400e', '#a855f7',
  '#f97316', '#fb923c', '#94a3b8', '#7dd3fc', '#fbbf24', '#f472b6', '#78716c', '#facc15', '#38bdf8']

const SIDE: Bounds = { u0: -0.12, u1: 0.42, v0: -0.03, v1: 0.36 }
const TOP: Bounds = { u0: -0.12, u1: 0.42, v0: -0.27, v1: 0.27 }

interface Props {
  frame: Frame | null
  /** Koşunun kare tamponu (useFrameBuffer): uç izi buradan okunur. */
  readFrames: () => readonly Frame[]
  /** Şimdiye dek alınan kare sayısı (yeni kare geldiğinde değişir). */
  receivedCount: number
}

/** Yandan (büyük) ve üstten (küçük) iki görünüş. */
export function ArmView({ frame, readFrames, receivedCount }: Props) {
  // İz yalnız yeni kareler geldiğinde tampondan yeniden okunur. receivedCount bilerek bağımlılıktır: tampon bir ref'tir.
  const trail = useMemo(() => recentTrail(readFrames(), frame, receivedCount), [readFrames, frame, receivedCount])
  return (
    <div className="grid h-full min-h-0 grid-rows-[3fr_2fr] gap-2">
      <View title="Yandan (x–z)">
        <svg viewBox="0 0 400 290" preserveAspectRatio="xMidYMid meet" className="h-full w-full" data-testid="arm-side">
          <Scene frame={frame} trail={trail} b={SIDE} proj={side} view="side" />
        </svg>
      </View>
      <View title="Üstten (x–y)">
        <svg viewBox="0 0 400 250" preserveAspectRatio="xMidYMid meet" className="h-full w-full">
          <Scene frame={frame} trail={trail} b={TOP} proj={top} view="top" />
        </svg>
      </View>
    </div>
  )
}

function View({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div className="relative min-h-0 overflow-hidden rounded-[18px] border border-[color:var(--hair)] shadow-[0_1px_2px_rgba(0,0,0,0.04),0_8px_24px_rgba(0,0,0,0.06)] arm2d bg-[linear-gradient(180deg,var(--scene-top)_0%,var(--scene-bottom)_100%)]">
      <div className="absolute left-3 top-2 text-[13px] font-semibold tracking-[-0.01em] text-[color:var(--c-1d1d1f)]">{title}</div>
      {children}
    </div>
  )
}

interface SceneProps { frame: Frame | null; trail: P3[]; b: Bounds; proj: Project; view: 'side' | 'top' }

function Scene({ frame, trail, b, proj, view }: SceneProps) {
  const width = 400
  const height = view === 'side' ? 290 : 250
  const m = makeMap(b, width, height)
  return (
    <g>
      <Grid m={m} b={b} />
      {/* masa (yandan): z = 0 */}
      {view === 'side' && <line x1={m.x(b.u0)} x2={m.x(b.u1)} y1={m.y(0)} y2={m.y(0)} stroke="#64748b" strokeWidth={2} />}
      {frame?.sceneObjects.filter(o => !o.carried).map(o => <ObjectShape key={o.id} m={m} proj={proj} o={o} view={view} />)}
      {/* uç noktasının izi (son ~5 s) */}
      {trail.length > 1 && <path d={polyline(m, proj, trail)} fill="none" stroke="#0891b2" strokeOpacity={0.7} strokeWidth={1.5} />}
      {frame && <Arm m={m} proj={proj} frame={frame} />}
      {frame?.sceneObjects.filter(o => o.carried).map(o => <ObjectShape key={o.id} m={m} proj={proj} o={o} view={view} />)}
      {frame?.collision && (() => {
        const [x, y] = pt(m, proj, frame.collision.posM)
        return (
          <g>
            <circle cx={x} cy={y} r={9} fill="none" stroke="#ef4444" strokeWidth={2.5} />
            <text x={x + 12} y={y - 8} className="fill-red-600 dark:fill-red-400 text-[10px] font-semibold">{frame.collision.text}</text>
          </g>
        )
      })()}
      {!frame && <text x={width / 2} y={height / 2} textAnchor="middle" className="fill-neutral-500 text-[12px]">Başlat'a basınca kol burada çizilir</text>}
    </g>
  )
}

function Grid({ m, b }: { m: Map2; b: Bounds }) {
  const lines = []
  for (let k = Math.ceil(b.u0 * 10); k <= b.u1 * 10; k++)
    lines.push(<line key={`u${k}`} x1={m.x(k / 10)} x2={m.x(k / 10)} y1={m.y(b.v0)} y2={m.y(b.v1)} stroke="#cfd3d9" strokeWidth={k === 0 ? 1.2 : 0.6} />)
  for (let k = Math.ceil(b.v0 * 10); k <= b.v1 * 10; k++)
    lines.push(<line key={`v${k}`} x1={m.x(b.u0)} x2={m.x(b.u1)} y1={m.y(k / 10)} y2={m.y(k / 10)} stroke="#cfd3d9" strokeWidth={k === 0 ? 1.2 : 0.6} />)
  return <g>{lines}</g>
}

/** Kol: taban, uzuvlar, eklemler, tutucu (jointPosM: taban, omuz, dirsek, bilek, takım). */
function Arm({ m, proj, frame }: { m: Map2; proj: Project; frame: Frame }) {
  const pts = frame.jointPosM.map(p => pt(m, proj, p))
  const [tx, ty] = pts[pts.length - 1]
  const [wx, wy] = pts[pts.length - 2]
  // Tutucu: bilek → takım doğrultusuna dik iki parmak; aralık gripperOpening (0 kapalı, 1 açık) ile 3–9 px. Çizim kararı.
  const len = Math.hypot(tx - wx, ty - wy) || 1
  const nx = -(ty - wy) / len
  const ny = (tx - wx) / len
  const gap = 3 + 6 * frame.gripperOpening
  return (
    <g>
      <rect x={pts[0][0] - 14} y={pts[0][1] - 4} width={28} height={8} rx={2} fill="#3a3d44" />
      {pts.slice(0, -1).map((p, i) => (
        <line key={i} x1={p[0]} y1={p[1]} x2={pts[i + 1][0]} y2={pts[i + 1][1]}
          stroke={LINK_COLORS[i]} strokeWidth={i === 0 ? 9 : 7} strokeLinecap="round" />
      ))}
      {pts.slice(1, -1).map((p, i) => <circle key={i} cx={p[0]} cy={p[1]} r={4.5} fill="#ffffff" stroke="#1d1d1f" strokeWidth={1.5} />)}
      {[1, -1].map(s => (
        <line key={s} x1={tx + s * gap * nx} y1={ty + s * gap * ny}
          x2={tx + s * gap * nx + 6 * (tx - wx) / len} y2={ty + s * gap * ny + 6 * (ty - wy) / len}
          stroke="#1d1d1f" strokeWidth={2.2} strokeLinecap="round" />
      ))}
      <circle cx={tx} cy={ty} r={2.2} fill="#1d1d1f" />
    </g>
  )
}

/**
 * Bir sahne nesnesi: geometrik merkezi posM, boyutları sizeM, düşey eksen etrafındaki açısı yawRad. Üstten dönmüş bir
 * dikdörtgen, yandan bir dikdörtgen (yükseklik sıfırsa yatay çizgi) olarak çizilir.
 */
function ObjectShape({ m, proj, o, view }: { m: Map2; proj: Project; o: SceneObject; view: 'side' | 'top' }) {
  const color = OBJECT_COLORS[o.type] ?? '#94a3b8'
  const [cx, cy] = pt(m, proj, o.posM)
  const [sx, sy, sz] = o.sizeM
  const isSpot = o.type === 1
  const label = isSpot ? o.id.replace('spot', '') : null
  const title = <title>{o.stateText ? `${o.id}: ${o.stateText}` : o.id}</title>
  // Çizgi türleri (yol, kalem izi; file uç uca nokta çiftleri) noktalarından çizilir.
  if (o.pointsM) {
    const pairs = o.type === 10
    const d = pairs
      ? o.pointsM.map((p, i) => `${i % 2 ? 'L' : 'M'}${pt(m, proj, p).map(v => v.toFixed(1)).join(' ')}`).join('')
      : polyline(m, proj, o.pointsM)
    return <path d={d} fill="none" stroke={color} strokeWidth={o.type === 16 ? 2 : 1} strokeOpacity={o.type === 13 ? 0.6 : 1}
      strokeDasharray={o.type === 13 ? '3 2' : undefined}>{title}</path>
  }
  if (view === 'top') {
    const w = sx * m.scale
    const h = sy * m.scale
    // SVG'nin y ekseni aşağı baktığı için açı ters işaretle döndürülür.
    const deg = (-o.yawRad * 180) / Math.PI
    return (
      <g transform={`rotate(${deg.toFixed(2)} ${cx.toFixed(1)} ${cy.toFixed(1)})`}>
        <rect x={cx - w / 2} y={cy - h / 2} width={w} height={h} rx={isSpot ? 3 : 1.5}
          fill={isSpot ? `${color}14` : color} stroke={isSpot ? color : '#78350f'} strokeDasharray={isSpot ? '4 2' : undefined}>
          {title}
        </rect>
        {label && <text x={cx} y={cy - h / 2 - 4} textAnchor="middle" className="fill-amber-700 dark:fill-amber-400 text-[11px] font-semibold">{label}</text>}
      </g>
    )
  }
  const w = Math.max(sx, sy) * m.scale
  const h = sz * m.scale
  if (h < 1) {
    return (
      <g>
        <line x1={cx - w / 2} x2={cx + w / 2} y1={cy} y2={cy} stroke={color} strokeWidth={3}>{title}</line>
        {label && <text x={cx} y={cy + 13} textAnchor="middle" className="fill-amber-700 dark:fill-amber-400 text-[11px] font-semibold">{label}</text>}
      </g>
    )
  }
  return <rect x={cx - w / 2} y={cy - h / 2} width={w} height={h} rx={1.5} fill={color} stroke="#78350f">{title}</rect>
}

/** Son ~5 s'deki uç noktaları, 30 ms'de bir. Yalnız gelen karelerden okunur; çizim. */
function recentTrail(buffer: readonly Frame[], latest: Frame | null, _receivedCount: number): P3[] {
  if (!latest || buffer.length === 0) return []
  const out: P3[] = []
  let next = Infinity
  for (let i = buffer.length - 1; i >= 0; i--) {
    const f = buffer[i]
    if (f.tS < latest.tS - 5) break
    if (f.tS <= next) {
      out.push(f.toolPosM)
      next = f.tS - 0.03
    }
  }
  return out.reverse()
}
