import { useState } from 'react'
import type { ConnectionState } from '../../hooks/useSimulationConnection'
import type { Frame } from '../../types/robotArm'
import { firstNonFinite } from './messageText'
import { ProblemText } from './ProblemText'

// Durum ve hata iletileri (Yavuz Selim; kılavuz Tablo 6 adım 7, RAL-TST WT.8). Sayfa iletileri App'te toplar ve
// `messages` ile verir (koşu reddedildi, motor hatası, koşu erken durdu, ayar sorunları). Bant bunlara iki şeyi kendisi
// ekler: bağlantının durumu (`connection`) ve karede sayı olmayan değer (`frame`). Hiçbiri hesap değildir.

export type StatusTone = 'error' | 'warning' | 'info'

export interface StatusMessage {
  tone: StatusTone
  text: string
}

interface Props {
  /** App'te toplanan iletiler. */
  messages: StatusMessage[]
  /** Hub bağlantısının durumu (useSimulationConnection). Verilmezse bağlantı iletisi çıkmaz. */
  connection?: ConnectionState
  /** Gösterilen son kare. Verilirse karede NaN/∞ gelince uyarı çıkar. */
  frame?: Frame | null
}

const TONE: Record<StatusTone, string> = {
  error: 'border-red-300 dark:border-red-800 bg-red-50 dark:bg-red-950/50 text-red-800 dark:text-red-300',
  warning: 'border-amber-300 dark:border-amber-800 bg-amber-50 dark:bg-amber-950/50 text-amber-800 dark:text-amber-300',
  info: 'border-[color:var(--hair)] bg-[color:var(--c-f2f2f4)] text-[color:var(--c-3a3a3c)]',
}
const LABEL: Record<StatusTone, string> = { error: 'Hata', warning: 'Uyarı', info: 'Bilgi' }
const ORDER: Record<StatusTone, number> = { error: 0, warning: 1, info: 2 }

const UNREACHABLE_PREFIX = 'Sunucuya ulaşılamıyor'
const DISCONNECTED = `${UNREACHABLE_PREFIX}: canlı bağlantı (SignalR, /hubs/simulation) kurulamadı. API çalışıyor mu? `
  + 'Başka bir terminalde: dotnet run --project src/RobotArm.Api. Sayfa 3 s\'de bir yeniden deniyor; sunucu açılınca '
  + 'kendiliğinden bağlanır.'
const RECONNECTING = 'Sunucu bağlantısı koptu, yeniden bağlanılıyor… Sunucu kopan bağlantının koşusunu durdurur; bağlantı '
  + 'gelince koşuyu yeniden başlatın.'

const keyOf = (m: StatusMessage) => `${m.tone}:${m.text}`

/** Bir koşuda görülen ilk sonlu olmayan değer: hangi alan, hangi karede. */
interface NonFinite { field: string; tS: number }

/** Sayfanın üstündeki ileti bandı. Her ileti kapatılabilir; kapatılan ileti listeden çıkınca unutulur. */
export function StatusBand({ messages, connection, frame }: Props) {
  const [dismissed, setDismissed] = useState<ReadonlySet<string>>(new Set())
  const [nonFinite, setNonFinite] = useState<NonFinite | null>(null)

  // NaN tek bir karede gelip geçebilir: koşu boyunca akılda tutulur, yeni koşu (zaman geri gidince) siler.
  const found = firstNonFinite(frame)
  const tS = typeof frame?.tS === 'number' ? frame.tS : Number.NaN
  if (found && !nonFinite) setNonFinite({ field: found, tS })
  else if (!found && nonFinite && tS < nonFinite.tS) setNonFinite(null)

  const all: StatusMessage[] = []
  if (connection === 'disconnected') all.push({ tone: 'error', text: DISCONNECTED })
  else if (connection === 'reconnecting') all.push({ tone: 'warning', text: RECONNECTING })
  const connectionSaid = all.length > 0
  for (const m of messages) {
    // Bağlantı iletisi "ulaşılamıyor"u zaten söylüyorsa aynı şey bir daha yazılmaz.
    if (connectionSaid && m.text.startsWith(UNREACHABLE_PREFIX)) continue
    if (!all.some(a => keyOf(a) === keyOf(m))) all.push(m)
  }
  if (nonFinite) {
    all.push({
      tone: 'warning',
      text: `${nonFinite.field}: karede sayı olmayan bir değer (NaN ya da ∞) geldi`
        + `${Number.isFinite(nonFinite.tS) ? ` (t = ${nonFinite.tS.toFixed(2)} s)` : ''}. Bağlantı sürüyor, ama bu `
        + 'koşunun sonuçlarına güvenmeyin; ayarları (adım, kazançlar, yük) denetleyin.',
    })
  }
  all.sort((a, b) => ORDER[a.tone] - ORDER[b.tone])

  // Artık listede olmayan kapatılmış iletiler unutulur: aynı ileti sonra yeniden çıkarsa yine görünür.
  const keys = new Set(all.map(keyOf))
  if ([...dismissed].some(k => !keys.has(k))) setDismissed(new Set([...dismissed].filter(k => keys.has(k))))

  const visible = all.filter(m => !dismissed.has(keyOf(m)))
  const hidden = all.length - visible.length
  if (all.length === 0) return null

  const dismiss = (key: string) => setDismissed(new Set([...dismissed, key]))
  return (
    <div className="flex flex-col gap-1 px-4 pt-2" data-testid="status-band">
      {visible.map(m => (
        <div key={keyOf(m)} role={m.tone === 'error' ? 'alert' : 'status'} data-tone={m.tone}
          className={`flex items-start gap-2 rounded-xl border px-3 py-1.5 text-xs ${TONE[m.tone]}`}>
          <span className="shrink-0 pt-px text-[10px] font-bold uppercase tracking-wider opacity-80">{LABEL[m.tone]}</span>
          <div className="min-w-0 flex-1 break-words"><ProblemText message={m.text} /></div>
          <button type="button" onClick={() => dismiss(keyOf(m))} aria-label="İletiyi kapat" title="Kapat"
            className="shrink-0 rounded px-1 leading-none opacity-70 hover:bg-[color:var(--tint)] hover:opacity-100">×</button>
        </div>
      ))}
      {(visible.length > 1 || hidden > 0) && (
        <div className="flex justify-end gap-3 text-[11px] text-[color:var(--c-6e6e73)]">
          {visible.length > 1 && (
            <button type="button" className="hover:text-[color:var(--c-000000)]" onClick={() => setDismissed(new Set(keys))}>Tümünü kapat</button>
          )}
          {hidden > 0 && (
            <button type="button" className="hover:text-[color:var(--c-000000)]" onClick={() => setDismissed(new Set())}>
              Kapatılanları göster ({hidden})
            </button>
          )}
        </div>
      )}
    </div>
  )
}
