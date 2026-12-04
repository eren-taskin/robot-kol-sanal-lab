// YER TUTUCU (Hasan Ata). Bu klasörün sahibi Yavuz Selim'dir; bileşeni o dolduracak. Sayfa yalnız bu arayüzü kullanır:
// iletiler App'te toplanır, bant onları gösterir. Arayüz değişecekse App.tsx'teki tek çağrıyı da değiştirmek yeter.

export type StatusTone = 'error' | 'warning' | 'info'

export interface StatusMessage {
  tone: StatusTone
  text: string
}

const TONE: Record<StatusTone, string> = {
  error: 'border-red-500/40 bg-red-500/10 text-red-200',
  warning: 'border-amber-500/40 bg-amber-500/10 text-amber-200',
  info: 'border-sky-500/40 bg-sky-500/10 text-sky-200',
}

/** Sayfanın üstündeki ileti bandı: sunucuya ulaşılamıyor, koşu reddedildi, ayar sorunları, koşu erken durdu. */
export function StatusBand({ messages }: { messages: StatusMessage[] }) {
  if (messages.length === 0) return null
  return (
    <div className="flex flex-col gap-1 px-4 pt-2" data-testid="status-band">
      {messages.map(m => (
        <div key={`${m.tone}:${m.text}`} className={`rounded-lg border px-3 py-1.5 text-xs ${TONE[m.tone]}`}>{m.text}</div>
      ))}
    </div>
  )
}
