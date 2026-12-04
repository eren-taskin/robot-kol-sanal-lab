import { useState } from 'react'
import type { ReferenceSettings, RobotArmParameters, TaskKind } from '../../types/robotArm'
import { DEG, KG, MM, S } from '../../lib/units'
import { JOINTS } from '../../lib/labels'
import { NumberInput } from './fields'

// Canlı girişler: koşu sürerken değiştirilebilen tek şeyler (kılavuz 7.7). Her biri aynı adlı hub metodunu çağırır
// (SetReference, SetPayload, SetSpeed); sunucu girişi denetler, kabul ederse bir sonraki kareden önce uygular.
// Reddederse döndürdüğü liste altta görünür, koşu sürer. Sayfa bir girişin etkisini hesaplamaz.

/** Oynatma hızının seçenekleri. */
const SPEEDS = [0.25, 0.5, 1, 2, 5, 10]

interface Props {
  running: boolean
  /** Koşunun başladığı ayarlar: girişler bunlardan başlar. */
  run: RobotArmParameters
  problems: string[]
  onReference: (taskKind: TaskKind, reference: ReferenceSettings) => Promise<boolean>
  onPayload: (kg: number) => Promise<boolean>
  onSpeed: (factor: number) => Promise<boolean>
  /** Kapı görevinde zile basar (PressBell). */
  onBell: () => Promise<boolean>
  /**
   * Karedeki zilin durumu (bell.stateText "yanıyor"); zil yoksa null. PressBell'in boş listesi yalnız "iletildi" demektir:
   * kol bir döngüdeyken basış sayılmaz, sayıldıysa zil yanar.
   */
  bellLit: boolean | null
}

const CHIP = (on: boolean) =>
  `rounded-md px-2 py-0.5 text-[11px] font-medium ring-1 disabled:opacity-40 ${on
    ? 'bg-sky-500/25 text-sky-100 ring-sky-400/60' : 'text-slate-300 ring-slate-700 hover:bg-slate-800'}`
const SEND = 'rounded-md bg-violet-500/25 px-2 py-0.5 text-[11px] font-semibold text-violet-100 ring-1 ring-violet-400/50 hover:bg-violet-500/35 disabled:opacity-40'

/**
 * Girişlerin kendi taslağı vardır; koşu her başladığında App bu bileşeni yeni `key` ile kurar, taslak koşunun
 * ayarlarından başlar. Hedef yalnız kapalı çevrimde ve referans görevlerinde (0–2) gönderilebilir (sözleşme 4.1).
 */
export function LiveInputs({ running, run, problems, onReference, onPayload, onSpeed, onBell, bellLit }: Props) {
  const referenceTask = run.loopMode === 1 && run.taskKind <= 2
  const doorTask = run.loopMode === 1 && run.taskKind === 11
  const [task, setTask] = useState<TaskKind>(referenceTask ? run.taskKind : 1)
  const [reference, setReference] = useState<ReferenceSettings>(run.reference)
  const [payload, setPayload] = useState(run.payloadKg)
  const [speed, setSpeed] = useState(run.speedFactor)
  const [sent, setSent] = useState<string | null>(null)

  const confirm = (what: string) => (ok: boolean) => setSent(ok ? `${what} gönderildi` : null)

  return (
    <div className="rounded-xl border border-slate-800 bg-slate-900/50 px-3 py-2 text-[12px]" data-testid="live-inputs">
      <div className="flex flex-wrap items-center gap-x-3 gap-y-1.5">
        <span className="text-[11px] font-semibold uppercase tracking-wider text-slate-500">Canlı girişler</span>
        {!running && <span className="text-[11px] text-slate-500">Koşu sürerken etkin.</span>}
        {sent && running && <span className="text-[11px] text-emerald-400">✓ {sent}</span>}
      </div>

      {referenceTask && (
        <div className="mt-1.5 flex flex-wrap items-center gap-1.5">
          <span className="w-12 text-slate-400">Hedef</span>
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
          <span className="text-slate-500">{task === 2 ? 'mm' : '°'}</span>
          {task !== 0 && (
            <div className="flex w-20 items-center gap-1" title="Hareket süresi">
              <NumberInput value={reference.motionDurationS} unit={S} disabled={!running}
                onChange={si => setReference(r => ({ ...r, motionDurationS: si }))} />
              <span className="text-slate-500">s</span>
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
          <span className="w-12 text-slate-400">Yük</span>
          <div className="w-20"><NumberInput value={payload} unit={KG} disabled={!running} onChange={setPayload} /></div>
          <span className="text-slate-500">kg</span>
          <button type="button" disabled={!running} className={SEND} data-testid="send-payload"
            onClick={() => { void onPayload(payload).then(confirm('Yük')) }}>
            Uygula
          </button>
        </div>
        <div className="flex items-center gap-1" title="Oynatma hızı: fiziği değil, karelerin gönderilme temposunu değiştirir">
          <span className="text-slate-400">Hız</span>
          {SPEEDS.map(f => (
            <button key={f} type="button" disabled={!running} className={CHIP(f === speed)}
              onClick={() => { setSpeed(f); void onSpeed(f).then(confirm(`Hız ${f}×`)) }}>
              {f}×
            </button>
          ))}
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
                className={`text-[11px] ${bellLit ? 'font-semibold text-amber-300' : 'text-slate-500'}`}>
                {bellLit ? '● zil yanıyor' : '○ zil sönük'}
              </span>
            )}
          </div>
        )}
      </div>

      {problems.length > 0 && (
        <ul data-testid="live-problems" className="mt-1.5 list-inside list-disc rounded-md bg-amber-500/10 px-2 py-1 text-[11px] text-amber-300">
          {problems.map(t => <li key={t}>{t}</li>)}
        </ul>
      )}
    </div>
  )
}
