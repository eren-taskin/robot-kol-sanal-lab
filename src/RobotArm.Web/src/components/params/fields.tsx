import { useState } from 'react'
import { toDisplay, toSi, type Unit } from '../../lib/units'

// Parametre panelinin alanları. Her alan SI değeri alır, görüntü biriminde gösterir, düzenlenince SI'ya çevirip verir.
// Girişte virgül de kabul edilir (Türkçe klavye); gösterimde hep nokta kullanılır.

function parse(text: string): number {
  return Number(text.trim().replace(',', '.'))
}

function show(si: number, unit: Unit): string {
  if (!Number.isFinite(si)) return String(si)
  const v = toDisplay(si, unit)
  // Gereksiz sıfırları yazmadan en çok 6 anlamlı basamak.
  return String(Number(v.toPrecision(6)))
}

interface NumberInputProps { value: number; unit: Unit; onChange: (si: number) => void; title?: string; disabled?: boolean }

/**
 * Tek sayı kutusu: Enter'da ya da odaktan çıkınca değeri verir. Sayı değilse eski değere döner. Düzenlenirken kutu
 * yazılanı tutar (text), düzenlenmezken her zaman gelen değeri gösterir.
 */
export function NumberInput({ value, unit, onChange, title, disabled }: NumberInputProps) {
  const [text, setText] = useState<string | null>(null)
  const commit = () => {
    if (text === null) return
    const v = parse(text)
    if (Number.isFinite(v) && toSi(v, unit) !== value) onChange(toSi(v, unit))
    setText(null)
  }
  return (
    <input
      className="w-full min-w-0 rounded-lg border border-[color:var(--c-000000)] bg-gradient-to-b from-[color:var(--field-from)] to-[color:var(--field-to)] shadow-[inset_0_1px_2px_rgba(0,0,0,0.06)] px-2 py-1 text-right font-mono text-[13px] text-[color:var(--c-1d1d1f)] outline-none focus:ring-2 focus:ring-neutral-300 disabled:opacity-50"
      value={text ?? show(value, unit)}
      title={title}
      disabled={disabled}
      inputMode="decimal"
      onFocus={() => setText(show(value, unit))}
      onChange={e => setText(e.target.value)}
      onBlur={commit}
      onKeyDown={e => { if (e.key === 'Enter') (e.target as HTMLInputElement).blur(); }}
    />
  )
}

function Row({ label, unit, children }: { label: string; unit?: string; children: React.ReactNode }) {
  return (
    <label className="grid grid-cols-[minmax(0,1fr)_minmax(0,1.15fr)_2.4rem] items-center gap-2 py-0.5 text-[13px]">
      <span className="truncate text-[color:var(--c-3a3a3c)]" title={label}>{label}</span>
      {children}
      <span className="text-xs text-[color:var(--c-6e6e73)]">{unit}</span>
    </label>
  )
}

export function NumberField({ label, value, unit, onChange, disabled }: { label: string; value: number; unit: Unit; onChange: (si: number) => void; disabled?: boolean }) {
  return <Row label={label} unit={unit.label}><NumberInput value={value} unit={unit} onChange={onChange} disabled={disabled} /></Row>
}

/** Dört eklemlik dizi (q, kazançlar …): dört kutu yan yana. */
export function VectorField({ label, values, unit, onChange, names, disabled }: { label: string; values: number[]; unit: Unit; onChange: (si: number[]) => void; names?: string[]; disabled?: boolean }) {
  return (
    <div className="py-1 text-[13px]">
      <div className="mb-1 flex justify-between text-[color:var(--c-3a3a3c)]"><span>{label}</span><span className="text-xs text-[color:var(--c-6e6e73)]">{unit.label}</span></div>
      <div className={`grid gap-1 ${values.length === 3 ? 'grid-cols-3' : values.length === 2 ? 'grid-cols-2' : 'grid-cols-4'}`}>
        {values.map((v, i) => (
          <NumberInput key={i} value={v} unit={unit} title={names?.[i] ?? `Eklem ${i + 1}`} disabled={disabled}
            onChange={si => onChange(values.map((old, k) => (k === i ? si : old)))} />
        ))}
      </div>
    </div>
  )
}

export function SelectField({ label, value, options, onChange }: { label: string; value: number; options: string[]; onChange: (v: number) => void }) {
  return (
    <Row label={label}>
      <select
        className="w-full min-w-0 rounded-lg border border-[color:var(--c-000000)] bg-gradient-to-b from-[color:var(--field-from)] to-[color:var(--field-to)] shadow-[inset_0_1px_2px_rgba(0,0,0,0.06)] px-1.5 py-1 text-[13px] text-[color:var(--c-1d1d1f)] outline-none focus:ring-2 focus:ring-neutral-300"
        value={value}
        onChange={e => onChange(Number(e.target.value))}
      >
        {options.map((o, i) => <option key={i} value={i}>{o}</option>)}
      </select>
    </Row>
  )
}

export function CheckField({ label, value, onChange }: { label: string; value: boolean; onChange: (v: boolean) => void }) {
  return (
    <label className="flex cursor-pointer items-center gap-2 py-1 text-[13px] text-[color:var(--c-3a3a3c)]">
      <input type="checkbox" className="accent-[color:var(--c-000000)]" checked={value} onChange={e => onChange(e.target.checked)} />
      {label}
    </label>
  )
}

export function Section({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div className="mb-3">
      <div className="mb-1.5 border-b border-[color:var(--hair)] pb-1 text-[12px] font-semibold tracking-[-0.01em] text-[color:var(--c-86868b)]">{title}</div>
      {children}
    </div>
  )
}

/** Metin kutusu: Enter'da ya da odaktan çıkınca değeri verir (çizimdeki yazı). */
export function TextField({ label, value, onChange, maxLength }: { label: string; value: string; onChange: (v: string) => void; maxLength?: number }) {
  const [text, setText] = useState<string | null>(null)
  const commit = () => {
    if (text !== null && text !== value) onChange(text)
    setText(null)
  }
  return (
    <Row label={label}>
      <input
        className="w-full min-w-0 rounded-lg border border-[color:var(--c-000000)] bg-gradient-to-b from-[color:var(--field-from)] to-[color:var(--field-to)] shadow-[inset_0_1px_2px_rgba(0,0,0,0.06)] px-2 py-1 font-mono text-[13px] text-[color:var(--c-1d1d1f)] outline-none focus:ring-2 focus:ring-neutral-300"
        value={text ?? value}
        maxLength={maxLength}
        onFocus={() => setText(value)}
        onChange={e => setText(e.target.value)}
        onBlur={commit}
        onKeyDown={e => { if (e.key === 'Enter') (e.target as HTMLInputElement).blur() }}
      />
    </Row>
  )
}
