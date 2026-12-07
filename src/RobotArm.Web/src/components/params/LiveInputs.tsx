import { useState } from 'react'
import type { ReferenceSettings, RobotArmParameters, TaskKind } from '../../types/robotArm'
import { DEG, KG, MM, S } from '../../lib/units'
import { JOINTS } from '../../lib/labels'
import { NumberInput } from './fields'

// Canlı girişler: koşu sürerken değiştirilebilen tek şeyler (kılavuz 7.7). Her biri aynı adlı hub metodunu çağırır
// (SetReference, SetPayload, PressBell); sunucu girişi denetler, kabul ederse bir sonraki kareden önce uygular. Oynatma
// hızı yoktur: koşu hep gerçek zamanda (1×) yürür (hocanın isteği).
// Reddederse döndürdüğü liste altta görünür, koşu sürer. Sayfa bir girişin etkisini hesaplamaz.

interface Props {
  running: boolean
  /** Koşunun başladığı ayarlar: girişler bunlardan başlar. */
  run: RobotArmParameters
  problems: string[]
  onReference: (taskKind: TaskKind, reference: ReferenceSettings) => Promise<boolean>
  onPayload: (kg: number) => Promise<boolean>
  /** Kapı görevinde zile basar (PressBell). */
  onBell: () => Promise<boolean>
  /**
   * Karedeki zilin durumu (bell.stateText "yanıyor"); zil yoksa null. PressBell'in boş listesi yalnız "iletildi" demektir:
   * kol bir döngüdeyken basış sayılmaz, sayıldıysa zil yanar.
   */
  bellLit: boolean | null
}

const CHIP = (on: boolean) =>
  `rounded-full px-2.5 py-0.5 text-[11px] font-medium ring-1 disabled:opacity-40 ${on
    ? 'bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_2px_6px_rgba(0,0,0,0.32)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.9),0_2px_8px_rgba(0,0,0,0.7)] text-[color:var(--on-acc)] ring-[color:var(--c-000000)]' : 'bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] text-[color:var(--c-3a3a3c)] ring-[color:var(--c-000000)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)]'}`
const SEND = 'rounded-full bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_2px_6px_rgba(0,0,0,0.32)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.9),0_2px_8px_rgba(0,0,0,0.7)] px-2 py-0.5 text-[11px] font-semibold text-[color:var(--on-acc)] ring-1 ring-[color:var(--c-000000)] hover:from-[color:var(--acc-hover-from)] hover:to-[color:var(--acc-hover-to)] disabled:opacity-40'

/**
 * Girişlerin kendi taslağı vardır; koşu her başladığında App bu bileşeni yeni `key` ile kurar, taslak koşunun
 * ayarlarından başlar. Hedef yalnız kapalı çevrimde ve referans görevlerinde (0–2) gönderilebilir (sözleşme 4.1).
 */
export function LiveInputs({ running, run, problems, onReference, onPayload, onBell, bellLit }: Props) {
  const referenceTask = run.loopMode === 1 && run.taskKind <= 2
  const doorTask = run.loopMode === 1 && run.taskKind === 11
  const [task, setTask] = useState<TaskKind>(referenceTask ? run.taskKind : 1)
  const [reference, setReference] = useState<ReferenceSettings>(run.reference)
  const [payload, setPayload] = useState(run.payloadKg)
  const [sent, setSent] = useState<string | null>(null)

  const confirm = (what: string) => (ok: boolean) => setSent(ok ? `${what} gönderildi` : null)

  return (
    <div className="rounded-[18px] border border-[color:var(--hair)] bg-gradient-to-b from-[color:var(--card-from)] to-[color:var(--card-to)] shadow-[0_1px_2px_rgba(0,0,0,0.04),0_8px_24px_rgba(0,0,0,0.06)] px-4 py-3 text-[12px]" data-testid="live-inputs">
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1.5">
        <span className="text-[13px] font-semibold tracking-[-0.01em] text-[color:var(--c-1d1d1f)]">Canlı girişler</span>
        {!running && <span className="text-[11px] text-[color:var(--c-6e6e73)]">Koşu sürerken etkin.</span>}
        {sent && running && <span className="text-[11px] text-emerald-600 dark:text-emerald-400">✓ {sent}</span>}
      </div>

      {referenceTask && (
        <div className="mt-1.5 flex flex-wrap items-center gap-1.5">
          <span className="w-12 text-[color:var(--c-6e6e73)]">Hedef</span>
          {([0, 1, 2] as TaskKind[]).map(k => (
            <button key={k} type="button" disabled={!running} className={CHIP(task === k)} onClick={() => setTask(k)}>
              {k === 0 ? 'Basamak' : k === 1 ? '5. derece' : 'Kartezyen'}
            </button>
          ))}
          <div className={`grid min-w-[12rem] flex-1 gap-1 ${task === 2 ? 'grid-cols-3' : 'grid-cols-4'}`}>
            {task === 2
              ? reference.targetPosM.map((v, i) => (
                <NumberInput key={`p${i}`} value={v} unit={MM} title={`${'xyz'[i]} (mm)`} disabled={!running}
                  onChange={si => setReference(r => ({ ...r, targetPosM: r.targetPosM.map((o, k) => (k === i ? si : o)) }))} />
              ))
              : reference.targetQRad.map((v, i) => (
                <NumberInput key={`q${i}`} value={v} unit={DEG} title={`${JOINTS[i]} (°)`} disabled={!running}
                  onChange={si => setReference(r => ({ ...r, targetQRad: r.targetQRad.map((o, k) => (k === i ? si : o)) }))} />
              ))}
          </div>
          <span className="text-[color:var(--c-6e6e73)]">{task === 2 ? 'mm' : '°'}</span>
          {task !== 0 && (
            <div className="flex w-20 items-center gap-1" title="Hareket süresi">
              <NumberInput value={reference.motionDurationS} unit={S} disabled={!running}
                onChange={si => setReference(r => ({ ...r, motionDurationS: si }))} />
              <span className="text-[color:var(--c-6e6e73)]">s</span>
            </div>
          )}
          <button type="button" disabled={!running} className={SEND} data-testid="send-reference"
            onClick={() => { void onReference(task, reference).then(confirm('Hedef')) }}>
            Gönder
          </button>
        </div>
      )}

      <div className="mt-1.5 flex flex-wrap items-center gap-x-4 gap-y-1.5">
        <div className="flex items-center gap-1.5">
          <span className="w-12 text-[color:var(--c-6e6e73)]">Yük</span>
          <div className="w-20"><NumberInput value={payload} unit={KG} disabled={!running} onChange={setPayload} /></div>
          <span className="text-[color:var(--c-6e6e73)]">kg</span>
          <button type="button" disabled={!running} className={SEND} data-testid="send-payload"
            onClick={() => { void onPayload(payload).then(confirm('Yük')) }}>
            Uygula
          </button>
        </div>
        {doorTask && (
          <div className="flex items-center gap-1.5">
            <button type="button" disabled={!running} className={SEND} data-testid="press-bell"
              title="Müşteri zile basar; kol beklerken sayılır (WinForms'taki Zile bas)"
              onClick={() => { void onBell().then(ok => setSent(ok ? 'Zil isteği iletildi; basış sayıldıysa zil yanar' : null)) }}>
              Zile bas
            </button>
            {bellLit !== null && (
              <span data-testid="bell-lit" title="Karedeki zilin durumu (sunucu)"
                className={`text-[11px] ${bellLit ? 'font-semibold text-amber-600 dark:text-amber-400' : 'text-[color:var(--c-6e6e73)]'}`}>
                {bellLit ? '● zil yanıyor' : '○ zil sönük'}
              </span>
            )}
          </div>
        )}
      </div>

      {problems.length > 0 && (
        <ul data-testid="live-problems" className="mt-1.5 list-inside list-disc rounded-xl bg-amber-50 dark:bg-amber-950/50 px-2.5 py-1.5 text-[11px] text-amber-800 dark:text-amber-300 ring-1 ring-amber-300 dark:ring-amber-800">
          {problems.map(t => <li key={t}>{t}</li>)}
        </ul>
      )}
    </div>
  )
}
