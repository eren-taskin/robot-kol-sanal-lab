import type { Frame } from '../types/robotArm'
import type { ConnectionState, RunStatus } from '../hooks/useSimulationConnection'
import { setTheme, useTheme, type Theme } from '../lib/theme'
import { setSoundEnabled, sfx, useSoundEnabled } from '../lib/sound'

// Üst çubuk (kılavuz 7.7, adım 6): Başlat / Duraklat / Devam / Durdur, koşunun durumu, simülasyon zamanı, bağlantı ve
// deney föyü. Gösterilen her sayı karededir (zaman frame.tS); burada hesap yok.

interface Props {
  subtitle: string
  /** Sol ayar paneli açık mı (üç çizgili düğme açar / daraltır). */
  menuOpen: boolean
  onMenu: () => void
  status: RunStatus
  /** Koşunun neden bittiği ya da neden reddedildiği (sunucunun mesajı). */
  endReason: string | null
  connection: ConnectionState
  frame: Frame | null
  durationS: number
  /** Ayarlar henüz gelmediyse Başlat kapalıdır. */
  canStart: boolean
  onStart: () => void
  onPause: () => void
  onResume: () => void
  onStop: () => void
  onSheet: () => void
  sheetBusy: boolean
  /** Föy düğmesinin sonucu: "Föy henüz yüklenmedi" ya da indirme hatası. */
  sheetNote: string | null
}


// Apple tarzı ince simgeler (karakter simgeleri ▶ ⏸ ⏹ ⤓ her sistemde farklı ve iri görünüyordu).
const Ico = ({ d, fill }: { d: string; fill?: boolean }) => (
  <svg viewBox="0 0 12 12" className="size-3" aria-hidden fill={fill ? 'currentColor' : 'none'} stroke={fill ? 'none' : 'currentColor'}
    strokeWidth="1.6" strokeLinecap="round" strokeLinejoin="round"><path d={d} /></svg>
)
const PLAY = 'M3.5 2v8l6.5-4z'
const PAUSE = 'M3 2h2v8H3zM7 2h2v8H7z'
const STOP = 'M2.5 2.5h7v7h-7z'
const DOWN = 'M6 1.5v7M3 5.5l3 3 3-3M2 10.5h8'
const SUN = 'M6 3.7a2.3 2.3 0 1 0 0 4.6a2.3 2.3 0 1 0 0-4.6M6 .8v1M6 10.2v1M.8 6h1M10.2 6h1M2.3 2.3l.7.7M9 9l.7.7M2.3 9.7l.7-.7M9 3l.7-.7'
const MOON = 'M10.2 7.4A4.6 4.6 0 0 1 4.6 1.8a4.6 4.6 0 1 0 5.6 5.6z'

const THEMES: { key: Theme; label: string; icon: string }[] = [
  { key: 'light', label: 'Gündüz', icon: SUN },
  { key: 'dark', label: 'Gece', icon: MOON },
]

/** Gündüz / gece seçici: seçili tarafa kayan bir düğme (Apple'ın bölmeli denetimi gibi). */
function ThemeSwitch() {
  const theme = useTheme()
  return (
    <div role="radiogroup" aria-label="Görünüm" data-testid="theme-switch"
      className="relative grid shrink-0 grid-cols-2 rounded-full bg-gradient-to-b from-[color:var(--c-ececf0)] to-[color:var(--c-f5f5f7)] p-0.5 shadow-[inset_0_1px_2px_rgba(0,0,0,0.10)] ring-1 ring-[color:var(--c-000000)]">
      <span aria-hidden
        className="absolute inset-y-0.5 left-0.5 w-[calc(50%-2px)] rounded-full bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] shadow-[0_1px_3px_rgba(0,0,0,0.30)] transition-transform duration-300 ease-[cubic-bezier(0.25,0.1,0.25,1)]"
        style={{ transform: theme === 'dark' ? 'translateX(100%)' : 'none' }} />
      {THEMES.map(t => (
        <button key={t.key} type="button" role="radio" aria-checked={theme === t.key} onClick={() => {
          if (theme !== t.key) sfx.theme(t.key === 'dark')
          setTheme(t.key)
        }}
          data-testid={`theme-${t.key}`} title={t.label} aria-label={t.label}
          className={`relative z-10 grid h-7 w-9 place-items-center rounded-full ${theme === t.key
            ? 'text-[color:var(--on-acc)]' : 'text-[color:var(--c-3a3a3c)] hover:text-[color:var(--c-000000)]'}`}>
          <Ico d={t.icon} />
        </button>
      ))}
    </div>
  )
}

const SPEAKER_ON = 'M1.5 4.6h2L6.4 2.2v7.6L3.5 7.4h-2zM8.2 4.2a2.4 2.4 0 0 1 0 3.6M9.7 2.8a4.4 4.4 0 0 1 0 6.4'
const SPEAKER_OFF = 'M1.5 4.6h2L6.4 2.2v7.6L3.5 7.4h-2zM8.3 4.4l2.9 3.2M11.2 4.4L8.3 7.6'

/** Ses aç/kapat (lib/sound). Açıkken seçili seçenekler gibi koyu dolgulu. */
function SoundToggle() {
  const on = useSoundEnabled()
  return (
    <button type="button" role="switch" aria-checked={on} data-testid="sound-toggle"
      title={on ? 'Ses açık · kapatmak için basın' : 'Ses kapalı · açmak için basın'} onClick={() => setSoundEnabled(!on)}
      aria-label={on ? 'Ses açık' : 'Ses kapalı'}
      className={`grid size-8 shrink-0 place-items-center rounded-full bg-gradient-to-b ring-1 ring-[color:var(--c-000000)] ${on
        ? 'from-[color:var(--acc-from)] to-[color:var(--acc-to)] text-[color:var(--on-acc)] shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_2px_6px_rgba(0,0,0,0.32)] hover:from-[color:var(--acc-hover-from)] hover:to-[color:var(--acc-hover-to)]'
        : 'from-[color:var(--btn-from)] to-[color:var(--btn-to)] text-[color:var(--c-3a3a3c)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)]'}`}>
      <Ico d={on ? SPEAKER_ON : SPEAKER_OFF} />
    </button>
  )
}

const BUTTON = 'inline-flex items-center gap-1.5 rounded-full bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] px-3 py-1.5 text-sm font-medium text-[color:var(--c-1d1d1f)] ring-1 ring-[color:var(--c-000000)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)] disabled:opacity-40'

/** Koşunun durumu, kullanıcının okuyacağı biçimde; "bitti" ise nedeni de yazılır. */
function describe(status: RunStatus, endReason: string | null): { text: string; tone: string } {
  switch (status) {
    case 'running': return { text: 'Koşuyor', tone: 'bg-emerald-50 dark:bg-emerald-950/50 text-emerald-700 dark:text-emerald-400 ring-emerald-500' }
    case 'paused': return { text: 'Duraklatıldı', tone: 'bg-amber-50 dark:bg-amber-950/50 text-amber-700 dark:text-amber-300 ring-amber-500' }
    case 'finished': return endReason
      ? { text: `Bitti: ${endReason}`, tone: 'bg-red-50 dark:bg-red-950/50 text-red-700 dark:text-red-300 ring-red-500' }
      : { text: 'Bitti: süre doldu', tone: 'bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] text-[color:var(--c-3a3a3c)] ring-[color:var(--c-000000)]' }
    case 'stopped': return { text: 'Bitti: kullanıcı durdurdu', tone: 'bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] text-[color:var(--c-3a3a3c)] ring-[color:var(--c-000000)]' }
    case 'rejected': return { text: 'Reddedildi', tone: 'bg-red-50 dark:bg-red-950/50 text-red-700 dark:text-red-300 ring-red-500' }
    case 'error': return { text: 'Hata', tone: 'bg-red-50 dark:bg-red-950/50 text-red-700 dark:text-red-300 ring-red-500' }
    default: return { text: 'Hazır', tone: 'bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] text-[color:var(--c-3a3a3c)] ring-[color:var(--c-000000)]' }
  }
}

const CONNECTION: Record<ConnectionState, { text: string; color: string }> = {
  connected: { text: 'sunucuya bağlı', color: 'text-emerald-600 dark:text-emerald-400' },
  connecting: { text: 'bağlanıyor…', color: 'text-amber-600 dark:text-amber-400' },
  reconnecting: { text: 'yeniden bağlanıyor…', color: 'text-amber-600 dark:text-amber-400' },
  disconnected: { text: 'sunucu bağlantısı yok', color: 'text-red-600 dark:text-red-400' },
}

export function TopBar(p: Props) {
  const busy = p.status === 'running' || p.status === 'paused'
  const s = describe(p.status, p.endReason)
  const c = CONNECTION[p.connection]
  return (
    <header className="flex flex-wrap items-center gap-x-2.5 gap-y-2 sticky top-0 z-20 border-b border-[color:var(--hair)] bg-gradient-to-b from-[color:var(--c-ffffff)]/90 to-[color:var(--c-f5f5f7)]/85 backdrop-blur-xl shadow-[0_1px_0_rgba(255,255,255,0.8)_inset] pl-3 pr-5 py-2.5">
      <button type="button" onClick={p.onMenu} aria-expanded={p.menuOpen} data-testid="menu"
        aria-label={p.menuOpen ? 'Ayar panelini daralt' : 'Ayar panelini aç'} title={p.menuOpen ? 'Ayar panelini daralt' : 'Ayar panelini aç'}
        className="grid size-10 shrink-0 place-items-center rounded-full text-[color:var(--c-3a3a3c)] hover:bg-[color:var(--tint)]">
        <svg viewBox="0 0 20 20" className="size-5" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" aria-hidden>
          <path d="M3.5 5.5h13M3.5 10h13M3.5 14.5h13" />
        </svg>
      </button>
      <div className="mr-1 min-w-0">
        <h1 className="text-[17px] font-semibold tracking-[-0.022em] text-[color:var(--c-1d1d1f)]">Robot Kol Sanal Laboratuvarı</h1>
        <p className="truncate text-[11px] text-[color:var(--c-6e6e73)]">{p.subtitle}</p>
      </div>

      <button type="button" disabled={busy || !p.canStart} onClick={p.onStart} data-testid="start"
        className="inline-flex items-center gap-1.5 rounded-full bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_2px_6px_rgba(0,0,0,0.32)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.9),0_2px_8px_rgba(0,0,0,0.7)] px-5 py-1.5 text-sm font-semibold text-[color:var(--on-acc)] ring-1 ring-[color:var(--c-000000)] hover:from-[color:var(--acc-hover-from)] hover:to-[color:var(--acc-hover-to)] disabled:opacity-40">
        <Ico d={PLAY} fill /> Başlat
      </button>
      <button type="button" disabled={p.status !== 'running'} onClick={p.onPause} className={BUTTON}><Ico d={PAUSE} fill /> Duraklat</button>
      <button type="button" disabled={p.status !== 'paused'} onClick={p.onResume} className={BUTTON}><Ico d={PLAY} fill /> Devam</button>
      <button type="button" disabled={!busy} onClick={p.onStop} className={BUTTON}><Ico d={STOP} fill /> Durdur</button>

      <div className="flex flex-1 items-center justify-center gap-2"><ThemeSwitch /><SoundToggle /></div>

      <div className="ml-auto flex min-w-0 flex-wrap items-center justify-end gap-x-3 gap-y-1">
        <span data-testid="run-status" title={s.text}
          className={`max-w-[26rem] truncate rounded-full px-3 py-1 text-xs font-semibold ring-1 ${s.tone}`}>
          {s.text}
        </span>
        <span data-testid="sim-time" className="font-mono text-xs text-[color:var(--c-3a3a3c)]" title="Simülasyon zamanı (son karenin zamanı) / koşunun süresi">
          t = {p.frame ? p.frame.tS.toFixed(2) : '0.00'} / {p.durationS.toFixed(1)} s
        </span>
        <span className={`text-[11px] ${c.color}`} data-testid="connection">● {c.text}</span>
        <div className="flex flex-col items-end">
          <button type="button" onClick={p.onSheet} disabled={p.sheetBusy} data-testid="sheet"
            className="inline-flex items-center gap-1.5 rounded-full px-3.5 py-1.5 bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] text-xs font-medium text-[color:var(--c-1d1d1f)] ring-1 ring-[color:var(--c-000000)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)] disabled:opacity-50">
            <Ico d={DOWN} /> Deney föyünü indir
          </button>
          {p.sheetNote && <span data-testid="sheet-note" className="pt-0.5 text-[11px] text-amber-700 dark:text-amber-300">{p.sheetNote}</span>}
        </div>
      </div>
    </header>
  )
}
