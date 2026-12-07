import Plotly from 'plotly.js/dist/plotly'
import type { Data, Layout } from 'plotly.js'

// "PNG indir" düğmesi. Plotly.downloadImage grafiği tarayıcıda, sunucuya gitmeden resme çevirir ve indirir.
// Ekrandaki grafik koyu temalıdır; rapora konacak resim beyaz zeminli olsun diye indirmeden önce grafiğin bir kopyası
// açık renklere boyanır. Ekrandaki grafiğe dokunulmaz. Değerler değişmez: yalnız renkler ve boyut.

/** İndirilen resmin boyu (px). */
export const PNG_WIDTH = 1600
export const PNG_HEIGHT = 900

/** Dosya adının sonu: 2026-12-01_14-30. toLocaleString değil (dile göre değişirdi), sayılar elle yazılır. */
export function timestamp(d = new Date()): string {
  const p = (n: number) => String(n).padStart(2, '0')
  return `${d.getFullYear()}-${p(d.getMonth() + 1)}-${p(d.getDate())}_${p(d.getHours())}-${p(d.getMinutes())}`
}

// Koyu zeminde okunan ama beyazda kaybolan çizgi renkleri.
const ON_WHITE: Record<string, string> = { '#f8fafc': '#0f172a', '#e2e8f0': '#334155', '#f5f5f7': '#1d1d1f' }

function whiteLayout(layout: Partial<Layout>, title: string): Partial<Layout> {
  const out: Record<string, unknown> = { ...layout }
  for (const key of Object.keys(out)) {
    if (/^[xy]axis\d*$/.test(key)) {
      out[key] = {
        ...(out[key] as object),
        gridcolor: '#e2e8f0', zerolinecolor: '#94a3b8', linecolor: '#475569', color: '#0f172a',
      }
    }
  }
  delete out.uirevision
  delete out.datarevision
  return {
    ...(out as Partial<Layout>),
    title: { text: title, font: { size: 20, color: '#0f172a' } },
    paper_bgcolor: '#ffffff',
    plot_bgcolor: '#ffffff',
    font: { color: '#0f172a', size: 16 },
    margin: { l: 80, r: 60, t: 70, b: 60 },
    legend: { ...(layout.legend ?? {}), font: { size: 14, color: '#0f172a' } },
  }
}

function whiteData(data: Data[]): Data[] {
  return data.map(trace => {
    const line = (trace as { line?: { color?: string } }).line
    const color = line?.color
    if (!color || !ON_WHITE[color]) return trace
    return { ...trace, line: { ...line, color: ON_WHITE[color] } } as Data
  })
}

/** Ekrandaki Plotly grafiğinin (div.js-plotly-plot) beyaz zeminli kopyasını PNG olarak indirir. */
export async function downloadPng(container: HTMLElement | null, fileBase: string, title: string): Promise<void> {
  const gd = container?.querySelector('.js-plotly-plot') as (HTMLElement & { data?: Data[]; layout?: Partial<Layout> }) | null
  if (!gd?.data || !gd.layout) return
  // Plotly bir div yerine {data, layout} nesnesi de kabul eder; resim gizli bir kopyadan üretilir.
  await Plotly.downloadImage(
    { data: whiteData(gd.data), layout: whiteLayout(gd.layout, title) },
    { format: 'png', width: PNG_WIDTH, height: PNG_HEIGHT, filename: `${fileBase}_${timestamp()}` },
  )
}
