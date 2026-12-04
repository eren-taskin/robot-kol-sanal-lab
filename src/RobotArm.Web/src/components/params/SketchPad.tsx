import { useRef, useState } from 'react'

// Serbest çizim tahtası (WinForms SketchPad): kolun çizebildiği kâğıt bölgesinin ölçekli resmi. Basılı tutup sürükleyince
// çizgi çizilir. Noktalar taban çerçevesinde metredir: yatay eksen y (sol −9 cm, sağ +9 cm), düşey eksen x (üst 12 cm,
// alt 20 cm), kola karşıdan bakan biri gibi. Çizgiler `sketchXyM` olarak gider ([x0, y0, x1, y1, …]); çizilebilir mi
// sunucu denetler (çizginin erişilebilirliği, boş olmaması) ve seyreltir.

/** Tahtanın sınırları, m (WinForms FreehandSketch.MinX, MaxX, HalfY; yalnız giriş alanının ölçüsü). */
const MIN_X = 0.12, MAX_X = 0.2, HALF_Y = 0.09
/** Bir çizgide iki nokta arasındaki en kısa uzaklık, m (sunucu ayrıca seyreltir). */
const STEP_M = 0.002
const W = 360, H = (W * (MAX_X - MIN_X)) / (2 * HALF_Y)

interface Props {
  strokes: number[][]
  onChange: (strokes: number[][]) => void
}

const toScreen = (x: number, y: number) => [((y + HALF_Y) / (2 * HALF_Y)) * W, ((x - MIN_X) / (MAX_X - MIN_X)) * H]

export function SketchPad({ strokes, onChange }: Props) {
  const svg = useRef<SVGSVGElement>(null)
  const [current, setCurrent] = useState<number[] | null>(null)

  const toMeters = (e: React.PointerEvent): [number, number] => {
    const r = svg.current!.getBoundingClientRect()
    const u = (e.clientX - r.left) / r.width, v = (e.clientY - r.top) / r.height
    const clamp = (a: number, lo: number, hi: number) => Math.min(hi, Math.max(lo, a))
    return [clamp(MIN_X + v * (MAX_X - MIN_X), MIN_X, MAX_X), clamp(-HALF_Y + u * 2 * HALF_Y, -HALF_Y, HALF_Y)]
  }
  const path = (s: number[]) => s.reduce((d, _, i) => {
    if (i % 2) return d
    const [px, py] = toScreen(s[i], s[i + 1])
    return `${d}${i ? 'L' : 'M'}${px.toFixed(1)} ${py.toFixed(1)}`
  }, '')

  const dots = []
  for (let y = -HALF_Y; y <= HALF_Y + 1e-9; y += 0.01)
    for (let x = MIN_X; x <= MAX_X + 1e-9; x += 0.01) {
      const [px, py] = toScreen(x, y)
      dots.push(<circle key={`${x.toFixed(2)},${y.toFixed(2)}`} cx={px} cy={py} r={1.4} fill="#cbd5e1" />)
    }

  return (
    <div className="py-1">
      <div className="mb-1 flex items-center justify-between text-[13px] text-slate-300">
        <span>Çizim tahtası <span className="text-xs text-slate-500">(sürükleyerek çizin)</span></span>
        <button type="button" onClick={() => onChange([])} className="rounded px-2 py-0.5 text-xs text-slate-300 ring-1 ring-slate-600 hover:bg-slate-800">
          Temizle
        </button>
      </div>
      <svg ref={svg} viewBox={`0 0 ${W} ${H}`} className="w-full cursor-crosshair touch-none rounded-lg bg-white ring-2 ring-cyan-500/70" data-testid="sketch-pad"
        onPointerDown={e => {
          e.currentTarget.setPointerCapture(e.pointerId)
          setCurrent(toMeters(e))
        }}
        onPointerMove={e => {
          if (!current) return
          const [x, y] = toMeters(e)
          const n = current.length
          if (Math.hypot(x - current[n - 2], y - current[n - 1]) < STEP_M) return
          setCurrent([...current, x, y])
        }}
        onPointerUp={() => {
          if (current && current.length >= 4) onChange([...strokes, current.map(v => Math.round(v * 1e5) / 1e5)])
          setCurrent(null)
        }}>
        {dots}
        {[...strokes, ...(current ? [current] : [])].map((s, i) => (
          <path key={i} d={path(s)} fill="none" stroke="#7c3aed" strokeWidth={3.5} strokeLinecap="round" strokeLinejoin="round" />
        ))}
      </svg>
      <p className="pt-0.5 text-[11px] text-slate-500">{strokes.length} çizgi · y −9…+9 cm (soldan sağa), x 12…20 cm (yukarıdan aşağı)</p>
    </div>
  )
}
