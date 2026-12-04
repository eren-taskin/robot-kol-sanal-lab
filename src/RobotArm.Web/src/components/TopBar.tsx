import type { Frame } from '../types/robotArm'
import type { ConnectionState, RunStatus } from '../hooks/useSimulationConnection'

// Üst çubuk (kılavuz 7.7, adım 6): Başlat / Duraklat / Devam / Durdur, koşunun durumu, simülasyon zamanı, bağlantı ve
// deney föyü. Gösterilen her sayı karededir (zaman frame.tS); burada hesap yok.

interface Props {
  subtitle: string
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

const BUTTON = 'rounded-lg bg-slate-800 px-3 py-1.5 text-sm font-medium text-slate-100 ring-1 ring-slate-600 hover:bg-slate-700 disabled:opacity-40'

/** Koşunun durumu, kullanıcının okuyacağı biçimde; "bitti" ise nedeni de yazılır. */
function describe(status: RunStatus, endReason: string | null): { text: string; tone: string } {
  switch (status) {
    case 'running': return { text: 'Koşuyor', tone: 'text-emerald-300 ring-emerald-500/50' }
    case 'paused': return { text: 'Duraklatıldı', tone: 'text-amber-300 ring-amber-500/50' }
    case 'finished': return endReason
      ? { text: `Bitti: ${endReason}`, tone: 'text-red-300 ring-red-500/50' }
      : { text: 'Bitti: süre doldu', tone: 'text-slate-200 ring-slate-500/50' }
    case 'stopped': return { text: 'Bitti: kullanıcı durdurdu', tone: 'text-slate-200 ring-slate-500/50' }
    case 'rejected': return { text: 'Reddedildi', tone: 'text-red-300 ring-red-500/60' }
    case 'error': return { text: 'Hata', tone: 'text-red-300 ring-red-500/60' }
    default: return { text: 'Hazır', tone: 'text-slate-300 ring-slate-600' }
  }
}

const CONNECTION: Record<ConnectionState, { text: string; color: string }> = {
  connected: { text: 'sunucuya bağlı', color: 'text-emerald-400' },
  connecting: { text: 'bağlanıyor…', color: 'text-amber-300' },
  reconnecting: { text: 'yeniden bağlanıyor…', color: 'text-amber-300' },
  disconnected: { text: 'sunucu bağlantısı yok', color: 'text-red-400' },
}

export function TopBar(p: Props) {
  const busy = p.status === 'running' || p.status === 'paused'
  const s = describe(p.status, p.endReason)
  const c = CONNECTION[p.connection]
  return (
    <header className="flex flex-wrap items-center gap-x-3 gap-y-2 border-b border-slate-800 bg-gradient-to-r from-violet-950/70 via-slate-950 to-sky-950/60 px-4 py-2">
      <div className="mr-1 min-w-0">
        <h1 className="text-[15px] font-bold tracking-tight text-white">Robot Kol Sanal Laboratuvarı</h1>
        <p className="truncate text-[11px] text-slate-400">{p.subtitle}</p>
      </div>

      <button type="button" disabled={busy || !p.canStart} onClick={p.onStart} data-testid="start"
        className="rounded-lg bg-gradient-to-r from-violet-500 to-sky-500 px-4 py-1.5 text-sm font-semibold text-white shadow-lg shadow-violet-900/40 disabled:opacity-40">
        ▶ Başlat
      </button>
      <button type="button" disabled={p.status !== 'running'} onClick={p.onPause} className={BUTTON}>⏸ Duraklat</button>
      <button type="button" disabled={p.status !== 'paused'} onClick={p.onResume} className={BUTTON}>⏵ Devam</button>
      <button type="button" disabled={!busy} onClick={p.onStop} className={BUTTON}>⏹ Durdur</button>

      <div className="ml-auto flex min-w-0 flex-wrap items-center justify-end gap-x-3 gap-y-1">
        <span data-testid="run-status" title={s.text}
          className={`max-w-[26rem] truncate rounded-full px-3 py-1 text-xs font-semibold ring-1 ${s.tone}`}>
          {s.text}
        </span>
        <span data-testid="sim-time" className="font-mono text-xs text-slate-300" title="Simülasyon zamanı (son karenin zamanı) / koşunun süresi">
          t = {p.frame ? p.frame.tS.toFixed(2) : '0.00'} / {p.durationS.toFixed(1)} s
        </span>
        <span className={`text-[11px] ${c.color}`} data-testid="connection">● {c.text}</span>
        <div className="flex flex-col items-end">
          <button type="button" onClick={p.onSheet} disabled={p.sheetBusy} data-testid="sheet"
            className="rounded-lg px-3 py-1.5 text-xs font-medium text-slate-200 ring-1 ring-slate-600 hover:bg-slate-800 disabled:opacity-50">
            ⤓ Deney föyünü indir
          </button>
          {p.sheetNote && <span data-testid="sheet-note" className="pt-0.5 text-[11px] text-amber-300">{p.sheetNote}</span>}
        </div>
      </div>
    </header>
  )
}
