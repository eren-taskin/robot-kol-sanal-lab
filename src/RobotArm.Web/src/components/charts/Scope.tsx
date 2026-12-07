import { useCallback, useEffect, useMemo, useRef, useState } from 'react'
import Plot from 'react-plotly.js'
import type { Data, Layout, PlotRelayoutEvent } from 'plotly.js'
import type { Frame } from '../../types/robotArm'
import { DEG, type Unit } from '../../lib/units'
import { BUFFER_SECONDS } from '../../hooks/useFrameBuffer'
import { downloadPng } from './exportPng'
import { useTheme, type Theme } from '../../lib/theme'

// Canlı grafikler (kılavuz 7.6). İzler tampondan (readFrames) kurulur. Sayfa hiçbir değer hesaplamaz: yalnız birim
// çevirir (rad → °) ve çok uzun koşularda çizilecek noktaları seyreltir (her k. kare; bu bir çizim kararıdır).
// Bütün grafiklerin zaman ekseni ortaktır: biri yakınlaştırılınca hepsi aynı aralığa geçer.
//
// Grafikler her karede DEĞİL, en çok REDRAW_MS'de bir yeniden çizilir. Sunucudan saniyede ~15 yığın gelir; binlerce
// noktalı dört Plotly grafiğini her yığında (hele her karede, saniyede 100) çizmek tarayıcıyı boğar. Saniyede 10 çizim
// gözle akıcıdır ve ucuzdur. Ölçülen çizim sayısı ilk grafiğin başlığında yazar.

/** İki çizim arasındaki en kısa süre: saniyede en çok 10 çizim. */
const REDRAW_MS = 100
/** Bir izde en çok bu kadar nokta çizilir: grafik ~500 px geniş, pikselde iki noktadan fazlası görünmez. */
const MAX_POINTS = 1200

const Down = () => <svg viewBox="0 0 12 12" className="size-2.5" fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round" aria-hidden><path d="M6 1.5v7M3 5.5l3 3 3-3M2 10.5h8" /></svg>

// Sabit nesneler: her çizimde yeni nesne verilirse react-plotly grafiği fazladan yeniden çizer.
// Plotly'nin kendi araç çubuğu açık kalır (onun "Download plot as a png" düğmesi de).
const CONFIG = { displaylogo: false, responsive: true, modeBarButtonsToRemove: ['lasso2d', 'select2d'] }
// Grafik kutusunu mutlak konumla doldurur: Plotly'nin kendi yüksekliği (450 px) kartı büyütmesin.
const STYLE = { position: 'absolute', inset: 0, width: '100%', height: '100%' } as const

// Beyaz zeminde birbirinden kolay ayrılan dört renk: mavi, turuncu, yeşil, mor.
const APPLE_FONT = '-apple-system, BlinkMacSystemFont, "SF Pro Text", "Helvetica Neue", Helvetica, Arial, sans-serif'
const COLORS: Record<Theme, string[]> = {
  light: ['#0066cc', '#e8590c', '#2f9e44', '#9c36b5'],
  // Gece: siyah zeminde parlayan Apple sistem renkleri.
  dark: ['#409cff', '#ff9f0a', '#30d158', '#bf5af2'],
}
/** Grafik zemini, yazı, ızgara ve çerçeve renkleri (gündüz / gece). */
const PLOT: Record<Theme, { bg: string; ink: string; grid: string; zero: string; hoverBg: string; hoverLine: string }> = {
  light: { bg: '#ffffff', ink: '#1d1d1f', grid: '#ececf0', zero: '#8e8e93', hoverBg: '#ffffff', hoverLine: '#d2d2d7' },
  dark: { bg: '#000000', ink: '#f5f5f7', grid: '#2c2c2e', zero: '#636366', hoverBg: '#1c1c1e', hoverLine: '#3a3a3c' },
}
const JOINT = ['q1 taban', 'q2 omuz', 'q3 dirsek', 'q4 bilek']

type Range = [number, number]

/** Alınan kare sayısı değiştikçe, ama en çok REDRAW_MS'de bir artan sayaç. Bütün grafikler bunu bekler. */
function useThrottledRevision(receivedCount: number): number {
  const [revision, setRevision] = useState(0)
  const last = useRef(0)
  useEffect(() => {
    const wait = REDRAW_MS - (performance.now() - last.current)
    const fire = () => {
      last.current = performance.now()
      setRevision(r => r + 1)
    }
    const handle = window.setTimeout(fire, Math.max(0, wait))
    return () => window.clearTimeout(handle)
  }, [receivedCount])
  return revision
}

/** Plotly'nin saniyede kaç kez çizdiği (onUpdate sayılır). */
function useRedrawRate() {
  const count = useRef(0)
  const [rate, setRate] = useState(0)
  useEffect(() => {
    const handle = window.setInterval(() => {
      setRate(count.current)
      count.current = 0
    }, 1000)
    return () => window.clearInterval(handle)
  }, [])
  const onUpdate = useCallback(() => { count.current++ }, [])
  return { rate, onUpdate }
}

function sample(buffer: readonly Frame[]): readonly Frame[] {
  if (buffer.length <= MAX_POINTS) return buffer
  const stride = Math.ceil(buffer.length / MAX_POINTS)
  const out: Frame[] = []
  for (let i = 0; i < buffer.length; i += stride) out.push(buffer[i])
  if (out[out.length - 1] !== buffer[buffer.length - 1]) out.push(buffer[buffer.length - 1])
  return out
}

// İzler SVG'dir ('scatter'), WebGL ('scattergl') değil: bir izde en çok MAX_POINTS nokta olduğundan SVG yeter. Ölçümde
// (docs/web_olcumler.md) WebGL'li dört grafik GPU'suz bir tarayıcıda saniyede 4 çizime düşürdü, SVG 8–10 çizdi.
function line(name: string, x: number[], y: (number | null)[], color: string, axis = 'y', dash?: 'dash' | 'dot'): Data {
  return {
    type: 'scatter', mode: 'lines', name, x, y, yaxis: axis,
    line: { color, width: 1.6, dash },
    hovertemplate: `${name}: %{y:.4g}<extra></extra>`,
  } as Data
}

const conv = (v: number | null | undefined, u: Unit) => (v === null || v === undefined ? null : v * u.scale)

/**
 * Zaman ekseninin aralığı. Koşu tampondan kısaysa eksen koşunun süresine sabitlenir ve grafik soldan sağa büyür.
 * Daha uzunsa tampon yalnız son BUFFER_SECONDS saniyeyi tutar; eksen de onunla birlikte kayar.
 */
function timeWindow(durationS: number, latestTime: number): Range {
  if (durationS <= BUFFER_SECONDS) return [0, durationS]
  const end = Math.max(BUFFER_SECONDS, latestTime)
  return [end - BUFFER_SECONDS, end]
}

function layoutFor(range: Range, zoom: Range | null, yTitle: string, revision: number, theme: Theme): Partial<Layout> {
  const c = PLOT[theme]
  return {
    paper_bgcolor: 'rgba(0,0,0,0)',
    plot_bgcolor: c.bg,
    font: { color: c.ink, size: 11, family: APPLE_FONT },
    hoverlabel: { bgcolor: c.hoverBg, bordercolor: c.hoverLine, font: { color: c.ink, family: APPLE_FONT } },
    margin: { l: 52, r: 14, t: 6, b: 30 },
    hovermode: 'x unified',
    showlegend: true,
    legend: { orientation: 'h', x: 0, y: 1.0, yanchor: 'bottom', font: { size: 10 } },
    xaxis: { range: zoom ?? range, autorange: false, gridcolor: c.grid, zeroline: false, showline: true, mirror: true, linecolor: c.ink, title: { text: 't (s)', standoff: 2 } },
    yaxis: { title: { text: yTitle }, gridcolor: c.grid, zerolinecolor: c.zero, showline: true, mirror: true, linecolor: c.ink },
    // Kullanıcının y yakınlaştırması çizimler arasında korunur; ortak x yakınlaştırması değişince yeniden kurulur.
    uirevision: zoom ? `zoom ${zoom[0]} ${zoom[1]}` : 'live',
    datarevision: revision,
  }
}

/** Plotly'nin yakınlaştırma olayından ortak x aralığı: yeni aralık, sıfırlama (null) ya da x değişmediyse undefined. */
function zoomFrom(e: PlotRelayoutEvent): Range | null | undefined {
  const a = e['xaxis.range[0]']
  const b = e['xaxis.range[1]']
  if (typeof a === 'number' && typeof b === 'number') return [a, b]
  const r = (e as { 'xaxis.range'?: unknown })['xaxis.range']
  if (Array.isArray(r) && typeof r[0] === 'number' && typeof r[1] === 'number') return [r[0], r[1]]
  if (e['xaxis.autorange']) return null
  return undefined
}

interface CardProps {
  title: string
  /** İndirilen dosyanın adının başı, ör. eklem_acilari → eklem_acilari_2026-12-01_14-30.png */
  fileBase: string
  data: Data[]
  layout: Partial<Layout>
  revision: number
  onZoom: (r: Range | null) => void
  onUpdate?: () => void
  extra?: React.ReactNode
}

/** Tek bir grafik: başlık, "PNG indir" düğmesi ve Plotly. */
function ChartCard({ title, fileBase, data, layout, revision, onZoom, onUpdate, extra }: CardProps) {
  const box = useRef<HTMLDivElement>(null)
  const [saving, setSaving] = useState(false)
  const save = async () => {
    setSaving(true)
    try {
      await downloadPng(box.current, fileBase, title)
    } finally {
      setSaving(false)
    }
  }
  return (
    <div className="reveal card-hover flex min-h-[200px] flex-[1_1_0] flex-col rounded-[18px] border border-[color:var(--hair)] bg-gradient-to-b from-[color:var(--card-from)] to-[color:var(--card-to)] shadow-[0_1px_2px_rgba(0,0,0,0.04),0_8px_24px_rgba(0,0,0,0.06)]">
      <div className="flex items-center gap-2 px-4 pt-2.5">
        <h3 className="min-w-0 truncate text-[13px] font-semibold tracking-[-0.01em] text-[color:var(--c-1d1d1f)]">{title}</h3>
        <div className="ml-auto flex shrink-0 items-center gap-2">
          {extra}
          <button type="button" onClick={save} disabled={saving} data-png={fileBase}
            className="inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-[11px] font-medium bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] text-[color:var(--c-1d1d1f)] ring-1 ring-[color:var(--c-000000)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)] disabled:opacity-50">
            {saving ? 'Hazırlanıyor…' : <><Down /> PNG indir</>}
          </button>
        </div>
      </div>
      <div ref={box} className="relative min-h-0 flex-1">
        <Plot data={data} layout={layout} revision={revision} onUpdate={onUpdate} useResizeHandler config={CONFIG} style={STYLE}
          onRelayout={(e: PlotRelayoutEvent) => {
            const z = zoomFrom(e)
            if (z !== undefined) onZoom(z)
          }} />
      </div>
    </div>
  )
}

interface ScopeProps {
  /** Koşunun kare tamponu (useFrameBuffer): her çizim turunda bir kez okunur. */
  readFrames: () => readonly Frame[]
  /** Şimdiye dek alınan kare sayısı: değiştikçe (en çok REDRAW_MS'de bir) yeniden çizilir. */
  receivedCount: number
  durationS: number
  /** PS-STSMC seçiliyse yük kestirimi grafiği de çizilir. */
  showPayload: boolean
}

/**
 * Grafik sütunu: (a) eklem açıları ve referansları, (b) takip hatası, (c) eklem torkları, (d) PS-STSMC seçiliyse
 * kestirilen ve gerçek yük. Sayfa her yeni koşuda bileşeni baştan kurar (App'te key): önceki yakınlaştırma kalmaz.
 */
export function Scope({ readFrames, receivedCount, durationS, showPayload }: ScopeProps) {
  const theme = useTheme()
  const revision = useThrottledRevision(receivedCount)
  const { rate, onUpdate } = useRedrawRate()
  const [zoom, setZoom] = useState<Range | null>(null)

  // Bir çizim turu: tampondan bir kez okunur, bütün grafikler aynı karelerden çizilir. revision bilerek bağımlılıktır:
  // tampon bir ref'tir, React içeriğinin değiştiğini başka türlü bilemez.
  const view = useMemo(() => {
    const f = sample(readFrames())
    const t = f.map(x => x.tS)
    const latestTime = f.length > 0 ? f[f.length - 1].tS : 0
    return { f, t, range: timeWindow(durationS, latestTime), revision }
  }, [readFrames, revision, durationS])

  const charts = useMemo(() => {
    const { f, t } = view
    const colors = COLORS[theme]
    const angles: Data[] = []
    const errors: Data[] = []
    const torques: Data[] = []
    for (let i = 0; i < 4; i++) {
      // Referans izi açının rengiyle, kesikli; göstergede ayrı satır tutmaz (ikisi birlikte açılıp kapanır).
      angles.push({ ...line(JOINT[i], t, f.map(x => conv(x.qRad[i], DEG)), colors[i]), legendgroup: JOINT[i] } as Data)
      angles.push({
        ...line(`${JOINT[i]} ref`, t, f.map(x => conv(x.qRefRad?.[i], DEG)), colors[i], 'y', 'dash'),
        legendgroup: JOINT[i], showlegend: false,
      } as Data)
      errors.push(line(`e${i + 1}`, t, f.map(x => conv(x.errorRad?.[i], DEG)), colors[i]))
      torques.push(line(`τ${i + 1}`, t, f.map(x => x.tauNm[i]), colors[i]))
    }
    const payload: Data[] = [
      line('gerçek yük', t, f.map(x => x.payloadKg), PLOT[theme].ink),
      line('m̂ kestirim', t, f.map(x => x.estimatedPayloadKg), colors[1], 'y', 'dash'),
    ]
    const hasGamma = f.some(x => x.gainScale !== null)
    if (hasGamma) payload.push(line('γ (bulanık)', t, f.map(x => x.gainScale), colors[2], 'y2'))
    return { angles, errors, torques, payload, hasGamma }
  }, [view, theme])

  // Düzenler de yalnız bir çizim turunda yenilenir. Her sayfa çiziminde yeni bir layout nesnesi verilseydi react-plotly
  // grafiği de her seferinde çizerdi ve REDRAW_MS sınırı boşa giderdi.
  const layouts = useMemo(() => {
    const lay = (yTitle: string) => layoutFor(view.range, zoom, yTitle, view.revision, theme)
    const payload: Partial<Layout> = {
      ...lay('yük (kg)'),
      // Plotly tanımsız bir ekseni kaldıramaz: γ ekseni yalnız γ varsa eklenir.
      ...(charts.hasGamma ? { yaxis2: { title: { text: 'γ' }, overlaying: 'y', side: 'right', range: [0, 1.05], showgrid: false } } : {}),
      margin: { l: 52, r: charts.hasGamma ? 40 : 14, t: 6, b: 30 },
    }
    return { angles: lay('q (°)'), errors: lay('e (°)'), torques: lay('τ (N·m)'), payload }
  }, [view, zoom, charts.hasGamma, theme])

  const common = { revision: view.revision, onZoom: setZoom }
  // Grafikler sütunu eşit paylaşır; ekran kısaysa (1366×768) her biri en az 200 px kalır ve sütun dikey kayar.
  return (
    <div className="flex min-h-full flex-col gap-3">
      <ChartCard title="Eklem açıları q (düz) ve referanslar (kesikli) (°)" fileBase="eklem_acilari" data={charts.angles} layout={layouts.angles}
        onUpdate={onUpdate} {...common}
        extra={<span className="font-mono text-[10px] text-[color:var(--c-6e6e73)]" title="Plotly'nin saniyedeki çizim sayısı">{rate} çizim/s</span>} />
      <ChartCard title="Takip hatası e = q_ref − q (°)" fileBase="takip_hatasi" data={charts.errors} layout={layouts.errors} {...common} />
      <ChartCard title="Eklem torkları τ (N·m)" fileBase="eklem_torklari" data={charts.torques} layout={layouts.torques} {...common} />
      {showPayload && (
        <ChartCard title="PS-STSMC: kestirilen ve gerçek yük (kg)" fileBase="yuk_kestirimi" data={charts.payload}
          layout={layouts.payload} {...common} />
      )}
    </div>
  )
}
