import { useState, type ReactNode } from 'react'
import type {
  ActuatorType, ControllerType, EnvironmentType, InputType, PlanInfo, RobotArmParameters, SensorType, SignalShape, SolverType,
  SuperTwistingSettings, TaskKind,
} from '../../types/robotArm'
import {
  ACTUATORS, CONTROLLER_SHORT, CONTROLLERS, ENVIRONMENTS, INPUT_TYPES, JOINTS, SENSORS, SIGNAL_SHAPES, SOLVERS, TASK_CATEGORIES,
  taskName,
} from '../../lib/labels'
import { COUNT, DEG, DEG_S, HZ, KG, MM, MPS2, MS, NM, NONE, S, type Unit } from '../../lib/units'
import { CheckField, NumberField, Section, SelectField, VectorField } from './fields'
import { Duration, TaskSettingsFields } from './TaskSettingsFields'
import { Disclosure, ICONS, LinkRow, RailButton } from './Disclosure'

/** Ayarlar üzerinde bir değişiklik: kopyanın üstünde çalışır, panel yeni nesneyi yukarı verir. */
export type Edit = (draft: RobotArmParameters) => void

interface Props {
  parameters: RobotArmParameters
  onEdit: (edit: Edit) => void
  /** Koşu sürerken panel kilitlidir; canlı girişler (hedef, yük, hız) ayrı çubuktan gider. */
  locked: boolean
  /** Görevin bir turu ve koşunun süresi (POST /plan); henüz yoksa null. */
  plan: PlanInfo | null
  /** "Parametre dosyası" satırının içeriği (kaydet / yükle). */
  file: ReactNode
  /** "Robot parçaları" bölümünü açar; verilmezse satır "Yakında" yazar. */
  onOpenParts?: () => void
  /** Panel daraltılmış: yalnız simgeler görünür (Gmail'in kenar şeridi gibi). */
  collapsed: boolean
  /** Şeritteki bir simgeye basılınca paneli açar. */
  onExpand: () => void
}

const TABS = ['Görev', 'Kontrolcü', 'Çözücü', 'Ortam ve yük', 'Algılayıcı', 'Giriş'] as const
type Tab = (typeof TABS)[number] | 'Parametre dosyası'

const TAB_ICONS: Record<(typeof TABS)[number], string> = {
  'Görev': ICONS.task, 'Kontrolcü': ICONS.controller, 'Çözücü': ICONS.solver,
  'Ortam ve yük': ICONS.environment, 'Algılayıcı': ICONS.sensor, 'Giriş': ICONS.input,
}

const num = (x: number, digits = 3) => x.toLocaleString('tr-TR', { maximumFractionDigits: digits })

/** Kapalı satırın altında görünen özet: o bölümde seçili olan. Yalnız yazı; değerler ayarlardan okunur. */
function summary(p: RobotArmParameters, tab: (typeof TABS)[number]): string {
  const closed = p.loopMode === 1
  switch (tab) {
    case 'Görev': return closed ? taskName(p.taskKind) : 'Açık çevrim'
    case 'Kontrolcü': return closed ? CONTROLLER_SHORT[p.controller] : 'Açık çevrimde yok'
    case 'Çözücü': return p.solver === 3 ? `${SOLVERS[p.solver]} · değişken adım` : `${SOLVERS[p.solver]} · adım ${num(p.stepS * 1000)} ms`
    case 'Ortam ve yük': return `${ENVIRONMENTS[p.environment]} · yük ${num(p.payloadKg)} kg`
    case 'Algılayıcı': return `${SENSORS[p.sensor.type]} · ${ACTUATORS[p.actuator]}`
    case 'Giriş': return closed ? `${INPUT_TYPES[p.inputType]} · yalnız açık çevrimde` : INPUT_TYPES[p.inputType]
  }
}

const XYZ = ['x', 'y', 'z']
const VOLT: Unit = { label: 'V', scale: 1, digits: 3 }
const GAIN: Unit = { ...NONE, digits: 4 }

/**
 * Parametre paneli (kılavuz 7.7). Değerler sunucunun varsayılanlarından başlar (GET defaults); panelin kendi varsayılanı
 * yoktur. Her alan görüntü biriminde gösterilir (°, mm, ms), düzenlenince SI'ya çevrilip verilir. Kuralları sunucu
 * denetler: bandda görünen sorunlar POST /validate'in cevabıdır.
 */
export function ParameterPanel({ parameters: p, onEdit, locked, plan, file, onOpenParts, collapsed, onExpand }: Props) {
  // Aynı anda tek bölüm açık (Apple'ın Ayarlar listesi gibi). Açılışta hepsi kapalı; hepsi kapatılabilir.
  const [open, setOpen] = useState<Tab | null>(null)
  const toggle = (t: Tab) => setOpen(o => (o === t ? null : t))

  if (collapsed) {
    const go = (t: Tab) => {
      setOpen(t)
      onExpand()
    }
    return (
      <nav aria-label="Ayar bölümleri" data-testid="settings-rail"
        className="fade-in flex flex-row flex-wrap items-center justify-center gap-2 p-2 lg:flex-col lg:flex-nowrap lg:pt-3">
        {TABS.map(t => (
          <RailButton key={t} icon={TAB_ICONS[t]} title={`${t}: ${summary(p, t)}`} active={open === t} onClick={() => go(t)} />
        ))}
        <RailButton icon={ICONS.file} title="Parametre dosyası" active={open === 'Parametre dosyası'} onClick={() => go('Parametre dosyası')} />
        <span className="my-1 h-px w-6 bg-[color:var(--hair)] max-lg:hidden" aria-hidden />
        <RailButton icon={ICONS.parts} title={onOpenParts ? 'Robot parçaları' : 'Robot parçaları (yakında)'} active={false}
          onClick={onOpenParts} />
      </nav>
    )
  }

  return (
    <div className="fade-in h-full min-h-0 overflow-y-auto px-3 pb-3 pt-0.5 lg:min-w-[314px]">
      {locked && (
        <p className="mb-2 rounded-xl bg-gradient-to-b from-[color:var(--c-f5f5f7)] to-[color:var(--c-ececf0)] px-3 py-1.5 text-xs text-[color:var(--c-6e6e73)]">
          Koşu sürerken ayarlar kilitli. Hedef ve yük ortadaki “Canlı girişler” çubuğundan değişir.
        </p>
      )}
      <div className="flex flex-col gap-2">
        {TABS.map(t => (
          <Disclosure key={t} title={t} icon={TAB_ICONS[t]} summary={summary(p, t)} open={open === t} onToggle={() => toggle(t)}
            testId={`section-${t}`}>
            <fieldset disabled={locked} className="disabled:opacity-60">
              {t === 'Görev' && <TaskTab p={p} onEdit={onEdit} plan={plan} />}
              {t === 'Kontrolcü' && <ControllerTab p={p} onEdit={onEdit} />}
              {t === 'Çözücü' && <SolverTab p={p} onEdit={onEdit} />}
              {t === 'Ortam ve yük' && <EnvironmentTab p={p} onEdit={onEdit} />}
              {t === 'Algılayıcı' && <SensorTab p={p} onEdit={onEdit} />}
              {t === 'Giriş' && <InputTab p={p} onEdit={onEdit} />}
            </fieldset>
          </Disclosure>
        ))}
        <Disclosure title="Parametre dosyası" icon={ICONS.file} summary="Ayarları kaydet ya da yükle (.json)"
          open={open === 'Parametre dosyası'} onToggle={() => toggle('Parametre dosyası')} testId="section-file">
          {file}
        </Disclosure>
        <LinkRow title="Robot parçaları" icon={ICONS.parts} summary="Kolu parça parça ayırıp inceleyin"
          onClick={onOpenParts} badge={onOpenParts ? undefined : 'Yakında'} testId="open-parts" />
      </div>
    </div>
  )
}

interface TabProps { p: RobotArmParameters; onEdit: (edit: Edit) => void }

/** Mod (açık / kapalı çevrim), görev seçimi ve görevin hedefi ya da ayarları. */
function TaskTab({ p, onEdit, plan }: TabProps & { plan: PlanInfo | null }) {
  const closed = p.loopMode === 1
  const task = p.taskKind
  const initial = TASK_CATEGORIES.findIndex(cat => cat.tasks.some(t => t.kind === task))
  const [category, setCategory] = useState(Math.max(0, initial))
  const r = p.reference
  // Görev seçilince süre değiştirilmez: plan görevinde sunucu koşuyu en az ⌈tur⌉ + 1 s'ye uzatır ve süreyi POST /plan
  // bildirir (sözleşme 2.2); sayfa turu hesaplamaz.
  const pick = (kind: TaskKind) => onEdit(d => {
    d.taskKind = kind
    d.loopMode = 1
  })
  const cat = TASK_CATEGORIES[category]
  return (
    <>
      <Section title="Mod">
        <div className="grid grid-cols-2 gap-1">
          {['Açık çevrim', 'Kapalı çevrim'].map((label, i) => (
            <button key={label} type="button" onClick={() => onEdit(d => { d.loopMode = i as 0 | 1 })}
              className={`rounded-full px-2 py-1.5 text-xs font-medium ring-1 ${p.loopMode === i
                ? 'bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_2px_6px_rgba(0,0,0,0.32)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.9),0_2px_8px_rgba(0,0,0,0.7)] text-[color:var(--on-acc)] ring-[color:var(--c-000000)]'
                : 'bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] text-[color:var(--c-3a3a3c)] ring-[color:var(--c-000000)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)]'}`}>
              {label}
            </button>
          ))}
        </div>
        {!closed && (
          <p className="mt-2 rounded-xl bg-amber-50 dark:bg-amber-950/50 px-3 py-2 text-xs text-amber-800 dark:text-amber-300 ring-1 ring-amber-300 dark:ring-amber-800">
            Açık çevrimde görev ve kontrolcü yoktur; Giriş sekmesindeki torklar ya da gerilimler doğrudan uygulanır.
          </p>
        )}
      </Section>

      {closed && <>
        <Section title="Görev">
          <div className="mb-2 flex flex-wrap gap-1">
            {TASK_CATEGORIES.map((c, i) => (
              <button key={c.name} type="button" onClick={() => setCategory(i)}
                className="rounded-full px-2.5 py-0.5 text-xs font-medium"
                style={i === category
                  ? { background: 'linear-gradient(180deg, var(--acc-from) 0%, var(--acc-to) 100%)', color: 'var(--on-acc)', boxShadow: 'inset 0 0 0 1px var(--c-000000), inset 0 2px 0 rgba(255,255,255,0.18), 0 2px 6px rgba(0,0,0,0.32)' }
                  : { background: 'linear-gradient(180deg, var(--btn-from) 0%, var(--btn-to) 100%)', color: 'var(--c-3a3a3c)', boxShadow: 'inset 0 0 0 1px var(--c-000000), 0 1px 3px rgba(0,0,0,0.14)' }}>
                {c.name}
              </button>
            ))}
          </div>
          <div className="grid gap-1.5">
            {cat.tasks.map(t => {
              const selected = t.kind === task
              return (
                <button key={t.kind} type="button" onClick={() => pick(t.kind)}
                  className="rounded-xl border bg-gradient-to-b from-[color:var(--tile-from)] to-[color:var(--tile-to)] lift px-3 py-2 text-left shadow-[inset_0_1px_0_var(--tile-shine),0_1px_3px_rgba(0,0,0,0.10)] hover:from-[color:var(--tile-hover-from)] hover:to-[color:var(--tile-hover-to)]"
                  style={{
                    borderColor: 'var(--c-000000)', borderLeftWidth: selected ? 5 : 1,
                    background: selected ? 'linear-gradient(180deg, var(--tile-sel-from) 0%, var(--tile-sel-to) 100%)' : undefined,
                  }}>
                  <div className="flex items-center justify-between gap-2 text-[13px] font-semibold text-[color:var(--c-1d1d1f)]">
                    <span>{t.name}</span>
                    {selected && <span className="text-[color:var(--c-1d1d1f)]">✓</span>}
                  </div>
                  <div className="text-xs text-[color:var(--c-6e6e73)]">{t.text}</div>
                </button>
              )
            })}
          </div>
        </Section>

        <Section title={task <= 2 ? 'Hedef' : 'Görevin ayarları'}>
          {(task === 0 || task === 1) && (
            <VectorField label="Hedef açılar" unit={DEG} values={r.targetQRad} names={JOINTS}
              onChange={v => onEdit(d => { d.reference.targetQRad = v })} />
          )}
          {task === 2 && <>
            <VectorField label="Hedef nokta (x, y, z)" unit={MM} values={r.targetPosM} names={XYZ}
              onChange={v => onEdit(d => { d.reference.targetPosM = v })} />
            <NumberField label="Takım eğimi ψ" unit={DEG} value={r.pitchRad} onChange={v => onEdit(d => { d.reference.pitchRad = v })} />
            <CheckField label="Dirsek yukarı" value={r.elbowUp} onChange={v => onEdit(d => { d.reference.elbowUp = v })} />
          </>}
          {task <= 2 && <>
            <NumberField label={task === 0 ? 'Basamak anı' : 'Başlama anı'} unit={S} value={r.startTimeS}
              onChange={v => onEdit(d => { d.reference.startTimeS = v })} />
            {task !== 0 && (
              <NumberField label="Hareket süresi" unit={S} value={r.motionDurationS}
                onChange={v => onEdit(d => { d.reference.motionDurationS = v })} />
            )}
          </>}
          {task <= 2 && <Duration p={p} plan={plan} />}
          {task >= 3 && <TaskSettingsFields p={p} onEdit={onEdit} plan={plan} />}
        </Section>
      </>}
    </>
  )
}


/** Kontrolcü seçimi ve kazançları. Yalnız seçilen kontrolcünün kazançları gösterilir (sunucu da yalnız onu denetler). */
function ControllerTab({ p, onEdit }: TabProps) {
  if (p.loopMode !== 1) return <p className="text-xs text-[color:var(--c-6e6e73)]">Açık çevrimde kontrolcü yoktur.</p>
  const c = p.controller
  const sts = (key: 'superTwisting' | 'feedForwardSuperTwisting' | 'payloadSignature', s: SuperTwistingSettings | RobotArmParameters['payloadSignature']) => <>
    <VectorField label="λ (1/s)" unit={GAIN} values={s.lambdaPerS} onChange={v => onEdit(d => { d[key].lambdaPerS = v })} />
    <VectorField label="k1" unit={GAIN} values={s.k1} onChange={v => onEdit(d => { d[key].k1 = v })} />
    <VectorField label="k2 (rad/s³)" unit={GAIN} values={s.k2RadPerS3} onChange={v => onEdit(d => { d[key].k2RadPerS3 = v })} />
  </>
  return (
    <>
      <Section title="Kontrolcü">
        <SelectField label="Kontrolcü" value={c} options={CONTROLLER_SHORT} onChange={v => onEdit(d => { d.controller = v as ControllerType })} />
        <p className="pb-1 text-right text-xs text-[color:var(--c-6e6e73)]">{CONTROLLERS[c]}</p>
        <NumberField label="Örnekleme Ts" unit={MS} value={p.sampleTimeS} onChange={v => onEdit(d => { d.sampleTimeS = v })} />
      </Section>
      <Section title="Kazançlar">
        {c === 0 && <>
          <VectorField label="Kp (N·m/rad)" unit={GAIN} values={p.pid.kpNmPerRad} onChange={v => onEdit(d => { d.pid.kpNmPerRad = v })} />
          <VectorField label="Ki (N·m/(rad·s))" unit={GAIN} values={p.pid.kiNmPerRadS} onChange={v => onEdit(d => { d.pid.kiNmPerRadS = v })} />
          <VectorField label="Kd (N·m·s/rad)" unit={GAIN} values={p.pid.kdNmSPerRad} onChange={v => onEdit(d => { d.pid.kdNmSPerRad = v })} />
        </>}
        {c === 1 && <>
          <VectorField label="Kp (1/s²)" unit={GAIN} values={p.computedTorque.kpPerS2} onChange={v => onEdit(d => { d.computedTorque.kpPerS2 = v })} />
          <VectorField label="Kd (1/s)" unit={GAIN} values={p.computedTorque.kdPerS} onChange={v => onEdit(d => { d.computedTorque.kdPerS = v })} />
        </>}
        {c === 2 && sts('superTwisting', p.superTwisting)}
        {c === 3 && sts('feedForwardSuperTwisting', p.feedForwardSuperTwisting)}
        {c === 4 && <>
          <VectorField label="Kp (N·m/rad)" unit={GAIN} values={p.pdGravity.kpNmPerRad} onChange={v => onEdit(d => { d.pdGravity.kpNmPerRad = v })} />
          <VectorField label="Kd (N·m·s/rad)" unit={GAIN} values={p.pdGravity.kdNmSPerRad} onChange={v => onEdit(d => { d.pdGravity.kdNmSPerRad = v })} />
          <CheckField label="Yerçekimi ileri beslemesi ĝ(q)" value={p.pdGravity.gravityFeedForward}
            onChange={v => onEdit(d => { d.pdGravity.gravityFeedForward = v })} />
        </>}
        {c === 5 && <>
          {sts('payloadSignature', p.payloadSignature)}
          <CheckField label="Bulanık kazanç denetleyicisi" value={p.payloadSignature.fuzzyEnabled}
            onChange={v => onEdit(d => { d.payloadSignature.fuzzyEnabled = v })} />
          <NumberField label="Yükselme sabiti" unit={MS} value={p.payloadSignature.riseTimeS} onChange={v => onEdit(d => { d.payloadSignature.riseTimeS = v })} />
          <NumberField label="Düşme sabiti" unit={MS} value={p.payloadSignature.fallTimeS} onChange={v => onEdit(d => { d.payloadSignature.fallTimeS = v })} />
          <NumberField label="Süzgeç sabiti" unit={MS} value={p.payloadSignature.filterTimeS} onChange={v => onEdit(d => { d.payloadSignature.filterTimeS = v })} />
          <NumberField label="En büyük yük" unit={KG} value={p.payloadSignature.maxPayloadKg} onChange={v => onEdit(d => { d.payloadSignature.maxPayloadKg = v })} />
        </>}
      </Section>
    </>
  )
}

function SolverTab({ p, onEdit }: TabProps) {
  return (
    <Section title="Çözücü ve koşu">
      <SelectField label="Çözücü" value={p.solver} options={SOLVERS} onChange={v => onEdit(d => { d.solver = v as SolverType })} />
      {p.solver !== 3
        ? <NumberField label="Adım boyu h" unit={MS} value={p.stepS} onChange={v => onEdit(d => { d.stepS = v })} />
        : <>
          <NumberField label="Bağıl tolerans" unit={{ ...NONE, digits: 9 }} value={p.relativeTolerance} onChange={v => onEdit(d => { d.relativeTolerance = v })} />
          <NumberField label="Mutlak tolerans" unit={{ ...NONE, digits: 12 }} value={p.absoluteTolerance} onChange={v => onEdit(d => { d.absoluteTolerance = v })} />
        </>}
      <NumberField label="Süre" unit={S} value={p.durationS} onChange={v => onEdit(d => { d.durationS = v })} />
      <NumberField label="Kare aralığı" unit={MS} value={p.outputIntervalS} onChange={v => onEdit(d => { d.outputIntervalS = v })} />
      <p className="pt-1 text-xs text-[color:var(--c-6e6e73)]">Koşu gerçek zamanda yürür (1×).</p>
    </Section>
  )
}

function EnvironmentTab({ p, onEdit }: TabProps) {
  return (
    <>
      <Section title="Ortam">
        <div className="mb-2 flex flex-wrap gap-1">
          {ENVIRONMENTS.map((name, i) => (
            <button key={name} type="button" onClick={() => onEdit(d => { d.environment = i as EnvironmentType })}
              className={`rounded-full px-2.5 py-0.5 text-xs ring-1 ${p.environment === i
                ? 'bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_2px_6px_rgba(0,0,0,0.32)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.9),0_2px_8px_rgba(0,0,0,0.7)] text-[color:var(--on-acc)] ring-[color:var(--c-000000)]'
                : 'bg-gradient-to-b from-[color:var(--btn-from)] to-[color:var(--btn-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.95),0_1px_3px_rgba(0,0,0,0.14)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.14),0_1px_3px_rgba(0,0,0,0.7)] text-[color:var(--c-3a3a3c)] ring-[color:var(--c-000000)] hover:from-[color:var(--btn-hover-from)] hover:to-[color:var(--btn-hover-to)]'}`}>
              {name}
            </button>
          ))}
        </div>
        {p.environment === 5 && (
          <NumberField label="Yerçekimi g" unit={MPS2} value={p.customGravityMps2} onChange={v => onEdit(d => { d.customGravityMps2 = v })} />
        )}
      </Section>
      <Section title="Yük">
        <NumberField label="Gerçek yük" unit={KG} value={p.payloadKg} onChange={v => onEdit(d => { d.payloadKg = v })} />
        {p.loopMode === 1 && (
          <NumberField label="Tahmini yük" unit={KG} value={p.estimatedPayloadKg} onChange={v => onEdit(d => { d.estimatedPayloadKg = v })} />
        )}
        <p className="pt-1 text-xs text-[color:var(--c-6e6e73)]">
          Gerçek yük kolun taşıdığıdır; tahmini yük kontrolcünün modelindeki. Fark, kontrolcünün bilmediği yüktür.
        </p>
      </Section>
    </>
  )
}

function SensorTab({ p, onEdit }: TabProps) {
  if (p.loopMode !== 1) return <p className="text-xs text-[color:var(--c-6e6e73)]">Algılayıcı ve eyleyici yalnız kapalı çevrimde kullanılır.</p>
  const s = p.sensor
  return (
    <>
      <Section title="Algılayıcı">
        <SelectField label="Algılayıcı" value={s.type} options={SENSORS} onChange={v => onEdit(d => { d.sensor.type = v as SensorType })} />
        {s.type === 1 && <>
          <NumberField label="Tur başına sayım" unit={COUNT} value={s.encoderCountsPerRev}
            onChange={v => onEdit(d => { d.sensor.encoderCountsPerRev = Math.round(v) })} />
          <NumberField label="Gürültü σ" unit={DEG} value={s.noiseStdRad} onChange={v => onEdit(d => { d.sensor.noiseStdRad = v })} />
          <NumberField label="Gürültü tohumu" unit={COUNT} value={s.noiseSeed} onChange={v => onEdit(d => { d.sensor.noiseSeed = Math.round(v) })} />
        </>}
      </Section>
      <Section title="Eyleyici">
        <SelectField label="Eyleyici" value={p.actuator} options={ACTUATORS} onChange={v => onEdit(d => { d.actuator = v as ActuatorType })} />
        {p.actuator === 1 && <p className="text-xs text-[color:var(--c-6e6e73)]">Motor eyleyicisinde adım boyu en çok 0,2 ms olabilir.</p>}
      </Section>
    </>
  )
}

/** Başlangıç durumu ve açık çevrim girişleri. */
function InputTab({ p, onEdit }: TabProps) {
  const unit: Unit = p.inputType === 0 ? NM : VOLT
  return (
    <>
      <Section title="Başlangıç durumu">
        <VectorField label="q0" unit={DEG} values={p.q0Rad} names={JOINTS} onChange={v => onEdit(d => { d.q0Rad = v })} />
        <VectorField label="q̇0" unit={DEG_S} values={p.qDot0RadPerS} names={JOINTS} onChange={v => onEdit(d => { d.qDot0RadPerS = v })} />
      </Section>
      <Section title="Açık çevrim girişleri">
        {p.loopMode === 1 && <p className="mb-2 text-xs text-[color:var(--c-6e6e73)]">Bu girişler yalnız açık çevrimde uygulanır.</p>}
        <SelectField label="Giriş türü" value={p.inputType} options={INPUT_TYPES} onChange={v => onEdit(d => { d.inputType = v as InputType })} />
        {p.inputs.map((input, i) => (
          <div key={i} className="mt-2 rounded-xl border border-[color:var(--c-000000)] bg-gradient-to-b from-[color:var(--tile-from)] to-[color:var(--tile-to)] p-2.5 shadow-[inset_0_1px_0_var(--tile-shine)]">
            <div className="mb-1 text-xs font-semibold text-[color:var(--c-6e6e73)]">{JOINTS[i]}</div>
            <SelectField label="Biçim" value={input.shape} options={SIGNAL_SHAPES} onChange={v => onEdit(d => { d.inputs[i].shape = v as SignalShape })} />
            <NumberField label="Genlik" unit={unit} value={input.amplitudeNmOrV} onChange={v => onEdit(d => { d.inputs[i].amplitudeNmOrV = v })} />
            {input.shape === 1 && (
              <NumberField label="Basamak anı" unit={S} value={input.stepTimeS} onChange={v => onEdit(d => { d.inputs[i].stepTimeS = v })} />
            )}
            {input.shape === 2 && (
              <NumberField label="Frekans" unit={HZ} value={input.frequencyHz} onChange={v => onEdit(d => { d.inputs[i].frequencyHz = v })} />
            )}
          </div>
        ))}
      </Section>
    </>
  )
}
