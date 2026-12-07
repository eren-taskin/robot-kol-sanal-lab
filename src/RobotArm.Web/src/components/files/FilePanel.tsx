import { useRef, useState } from 'react'
import type { RobotArmParameters } from '../../types/robotArm'
import { ProblemText } from '../status/ProblemText'
import { checkParameterFile, parameterFileName, parameterFileText } from './parameterFile'

// Parametre dosyası kaydet / yükle (Yavuz Selim; kılavuz 7.7, Tablo 6 adım 6, RAL-TST WT.8).
// Kaydet: o anki ayarlar tarayıcıdan .json olarak iner. Yükle: seçilen dosyanın içeriği olduğu gibi sunucuya gider
// (POST /api/simulation/validate); geçerliyse panele sunucunun okuduğu ayarlar konur, değilse sunucunun mesajları burada
// listelenir. Sayfa dosyayı kendisi denetlemez: karar sunucunundur (WEB.S.8).

interface Props {
  /** O anki ayarlar (panelin gösterdiği). */
  parameters: RobotArmParameters | null
  /** Sunucunun denetiminden geçmiş yeni ayarlar. */
  onLoad: (parameters: RobotArmParameters) => void
  /** Koşu sürerken yükleme kapalıdır (kaydetmek serbest). */
  locked: boolean
}

type Note =
  | { tone: 'ok' | 'info'; text: string }
  | { tone: 'error'; text: string; problems: string[] }

const BUTTON = 'flex-1 rounded-full px-2 py-1 bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] text-xs font-medium text-[color:var(--c-1d1d1f)] ring-1 ring-[color:var(--c-000000)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)] '
  + 'disabled:cursor-not-allowed disabled:opacity-40'

export function FilePanel({ parameters, onLoad, locked }: Props) {
  const picker = useRef<HTMLInputElement>(null)
  const [checking, setChecking] = useState(false)
  const [note, setNote] = useState<Note | null>(null)

  const save = () => {
    if (!parameters) return
    const at = new Date()
    const name = parameterFileName(at)
    const url = URL.createObjectURL(new Blob([parameterFileText(parameters, at)], { type: 'application/json' }))
    const a = document.createElement('a')
    a.href = url
    a.download = name
    a.click()
    window.setTimeout(() => URL.revokeObjectURL(url), 1000)
    setNote({ tone: 'info', text: `${name} indirildi.` })
  }

  const load = async (file: File) => {
    setChecking(true)
    setNote({ tone: 'info', text: `${file.name} sunucuya denetletiliyor…` })
    try {
      const verdict = await checkParameterFile(await file.text())
      switch (verdict.kind) {
        case 'accepted':
          onLoad(verdict.parameters)
          setNote({ tone: 'ok', text: `${file.name} yüklendi: sunucu dosyayı denetledi ve kabul etti.` })
          break
        case 'refused':
          setNote({ tone: 'error', text: `${file.name} yüklenmedi; sunucu reddetti:`, problems: verdict.problems })
          break
        case 'unreachable':
          setNote({ tone: 'error', text: `${file.name} yüklenmedi: sunucuya ulaşılamıyor, dosya denetlenemedi.`, problems: [] })
          break
        case 'failed':
          setNote({ tone: 'error', text: `${file.name} yüklenmedi; sunucuda bir hata oluştu:`, problems: verdict.problems })
          break
      }
    } catch (e: unknown) {
      setNote({ tone: 'error', text: `${file.name} okunamadı: ${String(e)}`, problems: [] })
    } finally {
      setChecking(false)
    }
  }

  return (
    <div className="border-t border-[color:var(--hair)] px-4 py-3" data-testid="file-panel">
      <div className="mb-1.5 text-[13px] font-semibold tracking-[-0.01em] text-[color:var(--c-1d1d1f)]">Parametre dosyası</div>
      <div className="flex gap-1.5">
        <button type="button" className={BUTTON} disabled={!parameters} onClick={save}
          title="O anki ayarları .json dosyası olarak indirir" data-testid="file-save">
          Parametreleri kaydet
        </button>
        <button type="button" className={BUTTON} disabled={locked || checking} onClick={() => picker.current?.click()}
          title={locked ? 'Koşu sürerken dosya yüklenemez' : 'Bir .json dosyası seçin; sunucu denetler'} data-testid="file-load">
          {checking ? 'Denetleniyor…' : 'Parametreleri yükle'}
        </button>
      </div>
      <input ref={picker} type="file" accept=".json,application/json" className="hidden" data-testid="file-input"
        onChange={e => {
          const file = e.target.files?.[0]
          e.target.value = '' // aynı dosya yeniden seçilebilsin
          if (file) void load(file)
        }} />
      {locked && <p className="pt-1 text-[11px] text-[color:var(--c-6e6e73)]">Koşu sürerken dosya yüklenemez; kaydetmek serbest.</p>}
      {note && (
        <div data-testid="file-note" role={note.tone === 'error' ? 'alert' : 'status'}
          className={`mt-1.5 rounded-xl px-2.5 py-1.5 text-[11px] ${
            note.tone === 'error' ? 'bg-red-50 dark:bg-red-950/50 text-red-700 dark:text-red-300 ring-1 ring-red-400'
              : note.tone === 'ok' ? 'bg-emerald-50 dark:bg-emerald-950/50 text-emerald-700 dark:text-emerald-400 ring-1 ring-emerald-500'
                : 'text-[color:var(--c-6e6e73)]'}`}>
          <div className="flex items-start gap-2">
            <span className="min-w-0 flex-1 break-words">{note.text}</span>
            <button type="button" aria-label="Kapat" onClick={() => setNote(null)}
              className="shrink-0 leading-none opacity-70 hover:opacity-100">×</button>
          </div>
          {note.tone === 'error' && note.problems.length > 0 && (
            <ul className="mt-1 flex list-disc flex-col gap-0.5 pl-4">
              {note.problems.map(p => <li key={p}><ProblemText message={p} /></li>)}
            </ul>
          )}
        </div>
      )}
    </div>
  )
}
