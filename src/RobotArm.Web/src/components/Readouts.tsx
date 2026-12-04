import type { Frame } from '../types/robotArm'
import { DEG, KG, MM, NONE, format } from '../lib/units'

// Canlı okumalar: karedeki değerler, yalnız birimi çevrilerek. Hiçbir değer burada hesaplanmaz.

function Tile({ label, value, unit, wide }: { label: string; value: string; unit?: string; wide?: boolean }) {
  return (
    <div className={`${wide ? 'col-span-2 ' : ''}min-w-0 rounded-lg border border-slate-800 bg-slate-900/70 px-2.5 py-1.5`}>
      <div className="truncate text-[10px] font-semibold uppercase tracking-wider text-slate-500">{label}</div>
      <div className="truncate font-mono text-[13px] text-slate-100" title={value}>
        {value}{unit && <span className="ml-1 text-xs text-slate-500">{unit}</span>}
      </div>
    </div>
  )
}

export function Readouts({ frame: f }: { frame: Frame | null }) {
  const tool = f ? f.toolPosM.map(v => format(v, MM, 0)).join(' / ') : '—'
  const payload = f?.estimatedPayloadKg !== null && f?.estimatedPayloadKg !== undefined
    ? `${format(f.estimatedPayloadKg, KG)} / ${format(f.payloadKg, KG)} kg · γ ${format(f.gainScale, { ...NONE, digits: 2 })}`
    : `${format(f?.payloadKg, KG)} kg`
  return (
    <div className="grid grid-cols-4 gap-1.5">
      <Tile label="Uç x / y / z" value={tool} unit="mm" wide />
      <Tile label={(f?.estimatedPayloadKg ?? null) !== null ? 'Kestirilen / gerçek yük' : 'Yük'} value={payload} wide />
      <Tile label="En büyük hata" value={format(f?.maxErrorRad, DEG)} unit="°" />
      <Tile label="Aşama" value={f?.taskPhase || '—'} />
      <Tile label="Durum" value={f?.statusText || '—'} wide />
    </div>
  )
}
