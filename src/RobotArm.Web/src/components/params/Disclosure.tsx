import type { ReactNode } from 'react'

// Sol paneldeki açılır-kapanır satır (Apple'ın Ayarlar listesi gibi): başlık, kapalıyken seçili değerin özeti ve dönen
// ok. İçerik hep kuruludur (sekme değişince yazılan değer kaybolmasın); kapalıyken yüksekliği 0'a kayar ve odak
// almaz (inert).

/** Satır simgeleri: 14 px, ince çizgi. */
export const ICONS = {
  task: 'M7 1.8a5.2 5.2 0 1 0 0 10.4A5.2 5.2 0 1 0 7 1.8M7 4.6a2.4 2.4 0 1 0 0 4.8A2.4 2.4 0 1 0 7 4.6',
  controller: 'M2 4h10M2 10h10M5 2.4v3.2M9.5 8.4v3.2',
  solver: 'M10.5 2.5h-7l3.6 4.5-3.6 4.5h7',
  environment: 'M7 1.8a5.2 5.2 0 1 0 0 10.4A5.2 5.2 0 1 0 7 1.8M1.8 7h10.4M7 1.8c-2.6 2.8-2.6 7.6 0 10.4M7 1.8c2.6 2.8 2.6 7.6 0 10.4',
  sensor: 'M2.2 9.5a5 5 0 0 1 9.6 0M7 9.5l2.4-3.2M7 9.5h0',
  input: 'M1.5 7c1.4-3.8 2.8-3.8 4.2 0s2.8 3.8 4.2 0 1.4-2 2.6-1.2',
  file: 'M3.5 1.8h4.6l2.4 2.4v8H3.5zM8 1.8v2.6h2.5M5.2 7.4h3.6M5.2 9.6h3.6',
  parts: 'M7 1.6l4.8 2.7v5.4L7 12.4 2.2 9.7V4.3zM2.2 4.3 7 7l4.8-2.7M7 7v5.4',
}

export function Icon({ d }: { d: string }) {
  return (
    <svg viewBox="0 0 14 14" className="size-3.5 shrink-0" fill="none" stroke="currentColor" strokeWidth="1.3"
      strokeLinecap="round" strokeLinejoin="round" aria-hidden><path d={d} /></svg>
  )
}

const ROW = 'rounded-2xl ring-1 ring-[color:var(--c-000000)] bg-gradient-to-b from-[color:var(--tile-from)] to-[color:var(--tile-to)] '
  + 'shadow-[inset_0_1px_0_var(--tile-shine),0_1px_3px_rgba(0,0,0,0.10)]'

interface Props {
  title: string
  icon: string
  /** Kapalıyken başlığın altında görünen kısa özet (ör. "PS-STSMC"). */
  summary: string
  open: boolean
  onToggle: () => void
  children: ReactNode
  testId?: string
}

export function Disclosure({ title, icon, summary, open, onToggle, children, testId }: Props) {
  return (
    <div className={`${ROW} overflow-hidden`} data-testid={testId}>
      <button type="button" onClick={onToggle} aria-expanded={open}
        className="flex w-full items-center gap-2.5 px-3 py-2 text-left">
        <span className={`grid size-7 shrink-0 place-items-center rounded-full ring-1 ring-[color:var(--c-000000)] ${open
          ? 'bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] text-[color:var(--on-acc)]'
          : 'bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] text-[color:var(--c-3a3a3c)]'}`}>
          <Icon d={icon} />
        </span>
        <span className="min-w-0 flex-1">
          <span className="block text-[13px] font-semibold tracking-[-0.01em] text-[color:var(--c-1d1d1f)]">{title}</span>
          <span className="block truncate text-[11px] text-[color:var(--c-6e6e73)]">{summary}</span>
        </span>
        <svg viewBox="0 0 12 12" aria-hidden
          className={`size-3 shrink-0 text-[color:var(--c-6e6e73)] transition-transform duration-300 ease-[cubic-bezier(0.25,0.1,0.25,1)] ${open ? 'rotate-90' : ''}`}
          fill="none" stroke="currentColor" strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><path d="M4.5 2.5 8 6l-3.5 3.5" /></svg>
      </button>
      {/* Yükseklik 0fr ↔ 1fr arasında kayar: içerik ne kadar uzun olursa olsun yumuşak açılır. */}
      <div className={`grid transition-[grid-template-rows] duration-300 ease-[cubic-bezier(0.25,0.1,0.25,1)] ${open ? 'grid-rows-[1fr]' : 'grid-rows-[0fr]'}`}>
        <div className="min-h-0 overflow-hidden" inert={!open}>
          <div className={`border-t border-[color:var(--hair)] bg-[color:var(--card-from)] px-3 pb-3 pt-2.5 transition-opacity duration-300 ${open ? 'opacity-100' : 'opacity-0'}`}>
            {children}
          </div>
        </div>
      </div>
    </div>
  )
}

/** Açılmayan, başka bir bölüme götüren satır (ör. Robot parçaları). */
export function LinkRow({ title, icon, summary, onClick, badge, testId }: {
  title: string; icon: string; summary: string; onClick?: () => void; badge?: string; testId?: string
}) {
  return (
    <button type="button" onClick={onClick} disabled={!onClick} data-testid={testId}
      className={`${ROW} lift flex w-full items-center gap-2.5 px-3 py-2 text-left disabled:cursor-default`}>
      <span className="grid size-7 shrink-0 place-items-center rounded-full bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] text-[color:var(--c-3a3a3c)] ring-1 ring-[color:var(--c-000000)]">
        <Icon d={icon} />
      </span>
      <span className="min-w-0 flex-1">
        <span className="block text-[13px] font-semibold tracking-[-0.01em] text-[color:var(--c-1d1d1f)]">{title}</span>
        <span className="block truncate text-[11px] text-[color:var(--c-6e6e73)]">{summary}</span>
      </span>
      {badge
        ? <span className="shrink-0 rounded-full px-2 py-0.5 text-[10px] font-semibold text-[color:var(--c-6e6e73)] ring-1 ring-[color:var(--hair)]">{badge}</span>
        : <svg viewBox="0 0 12 12" aria-hidden className="size-3 shrink-0 text-[color:var(--c-6e6e73)]" fill="none" stroke="currentColor"
          strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><path d="M4.5 2.5 8 6l-3.5 3.5" /></svg>}
    </button>
  )
}

/** Daraltılmış paneldeki yuvarlak simge düğmesi; adı fareyle üzerine gelince görünür. */
export function RailButton({ icon, title, active, onClick }: { icon: string; title: string; active: boolean; onClick?: () => void }) {
  return (
    <button type="button" onClick={onClick} disabled={!onClick} title={title} aria-label={title}
      className={`grid size-10 shrink-0 place-items-center rounded-full bg-gradient-to-b ring-1 ring-[color:var(--c-000000)] disabled:opacity-40 ${active
        ? 'from-[color:var(--acc-from)] to-[color:var(--acc-to)] text-[color:var(--on-acc)] shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_2px_6px_rgba(0,0,0,0.32)]'
        : 'from-[color:var(--btn-from)] to-[color:var(--btn-to)] text-[color:var(--c-3a3a3c)] shadow-[inset_0_1px_0_var(--tile-shine),0_1px_3px_rgba(0,0,0,0.14)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)]'}`}>
      <Icon d={icon} />
    </button>
  )
}
