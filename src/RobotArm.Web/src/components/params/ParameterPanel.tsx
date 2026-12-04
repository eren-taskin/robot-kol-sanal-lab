import { useState } from 'react'
import type {
  ActuatorType, ControllerType, EnvironmentType, InputType, RobotArmParameters, SensorType, SignalShape, SolverType,
  SuperTwistingSettings, TaskKind,
} from '../../types/robotArm'
import {
  ACTUATORS, CONTROLLER_SHORT, CONTROLLERS, ENVIRONMENTS, INPUT_TYPES, JOINTS, PICK_PLACE_DURATION_S, PICK_PLACE_ROUND_S, SENSORS,
  SIGNAL_SHAPES, SOLVERS, TASK_CATEGORIES,
} from '../../lib/labels'
import { COUNT, DEG, DEG_S, HZ, KG, MM, MPS2, MS, NM, NONE, S, SPEED, type Unit } from '../../lib/units'
import { CheckField, NumberField, Section, SelectField, VectorField } from './fields'

/** Ayarlar üzerinde bir değişiklik: kopyanın üstünde çalışır, panel yeni nesneyi yukarı verir. */
export type Edit = (draft: RobotArmParameters) => void

interface Props {
  parameters: RobotArmParameters
  onEdit: (edit: Edit) => void
  /** Koşu sürerken panel kilitlidir; canlı girişler (hedef, yük, hız) ayrı çubuktan gider. */
  locked: boolean
}

const TABS = ['Görev', 'Kontrolcü', 'Çözücü', 'Ortam ve yük', 'Algılayıcı', 'Giriş'] as const
type Tab = (typeof TABS)[number]

const XYZ = ['x', 'y', 'z']
const VOLT: Unit = { label: 'V', scale: 1, digits: 3 }
const GAIN: Unit = { ...NONE, digits: 4 }

/**
 * Parametre paneli (kılavuz 7.7). Değerler sunucunun varsayılanlarından başlar (GET defaults); panelin kendi varsayılanı
 * yoktur. Her alan görüntü biriminde gösterilir (°, mm, ms), düzenlenince SI'ya çevrilip verilir. Kuralları sunucu
 * denetler: bandda görünen sorunlar POST /validate'in cevabıdır.
 */
export function ParameterPanel({ parameters: p, onEdit, locked }: Props) {
  const [tab, setTab] = useState<Tab>('Görev')
  return (
    <div className="flex h-full min-h-0 flex-col">
      <div className="flex flex-wrap gap-1 border-b border-slate-800 px-3 pb-2">
        {TABS.map(t => (
          <button key={t} type="button" onClick={() => setTab(t)}
            className={`rounded-full px-2.5 py-0.5 text-xs font-medium transition ${t === tab
              ? 'bg-violet-500/25 text-violet-200 ring-1 ring-violet-400/50'
              : 'text-slate-400 hover:bg-slate-800 hover:text-slate-200'}`}>
            {t}
          </button>
        ))}
      </div>
      <fieldset disabled={locked} className="min-h-0 flex-1 overflow-y-auto px-3 py-2 disabled:opacity-60">
        {locked && (
          <p className="mb-2 rounded-md bg-slate-800/70 px-2 py-1 text-xs text-slate-400">
            Koşu sürerken ayarlar kilitli. Hedef, yük ve oynatma hızı ortadaki “Canlı girişler” çubuğundan değişir.
          </p>
        )}
        {tab === 'Görev' && <TaskTab p={p} onEdit={onEdit} />}
        {tab === 'Kontrolcü' && <ControllerTab p={p} onEdit={onEdit} />}
        {tab === 'Çözücü' && <SolverTab p={p} onEdit={onEdit} />}
        {tab === 'Ortam ve yük' && <EnvironmentTab p={p} onEdit={onEdit} />}
        {tab === 'Algılayıcı' && <SensorTab p={p} onEdit={onEdit} />}
        {tab === 'Giriş' && <InputTab p={p} onEdit={onEdit} />}
      </fieldset>
    </div>
  )
}

interface TabProps { p: RobotArmParameters; onEdit: (edit: Edit) => void }

/** Mod (açık / kapalı çevrim), görev seçimi ve görevin hedefi. */
function TaskTab({ p, onEdit }: TabProps) {
  const closed = p.loopMode === 1
  const task = p.taskKind
  const initial = TASK_CATEGORIES.findIndex(cat => cat.tasks.some(t => t.kind === task))
  const [category, setCategory] = useState(Math.max(0, initial))
  const r = p.reference
  const pick = (kind: TaskKind) => onEdit(d => {
    d.taskKind = kind
    d.loopMode = 1
    // A→B taşımanın bir turu 16,8 s'dir; varsayılan 5 s yetmez (sözleşme 2.2). Seçilince süre en az 17 s olur.
    if (kind === 4 && d.durationS < PICK_PLACE_DURATION_S) d.durationS = PICK_PLACE_DURATION_S
  })
  const cat = TASK_CATEGORIES[category]
  return (
    <>
      <Section title="Mod">
        <div className="grid grid-cols-2 gap-1">
          {['Açık çevrim', 'Kapalı çevrim'].map((label, i) => (
            <button key={label} type="button" onClick={() => onEdit(d => { d.loopMode = i as 0 | 1 })}
              className={`rounded-md px-2 py-1.5 text-xs font-medium ring-1 ${p.loopMode === i
                ? 'bg-violet-500/25 text-violet-100 ring-violet-400/60'
                : 'text-slate-400 ring-slate-700 hover:bg-slate-800'}`}>
              {label}
            </button>
          ))}
        </div>
        {!closed && (
          <p className="mt-2 rounded-md bg-amber-500/10 px-2 py-1.5 text-xs text-amber-300">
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
                  ? { background: `${c.color}33`, color: c.color, boxShadow: `inset 0 0 0 1px ${c.color}` }
                  : { color: '#94a3b8', boxShadow: 'inset 0 0 0 1px #334155' }}>
                {c.name}
              </button>
            ))}
          </div>
          <div className="grid gap-1.5">
            {cat.tasks.map(t => {
              const selected = t.kind === task
              return (
                <button key={t.kind} type="button" onClick={() => pick(t.kind)}
                  className="rounded-lg border px-3 py-1.5 text-left transition hover:bg-slate-800/60"
                  style={{
                    borderColor: selected ? cat.color : '#1e293b', borderLeftWidth: selected ? 4 : 1,
                    background: selected ? `${cat.color}14` : undefined,
                  }}>
                  <div className="flex items-center justify-between gap-2 text-[13px] font-semibold text-slate-100">
                    <span>{t.name}</span>
                    {selected ? <span style={{ color: cat.color }}>✓</span>
                      : !t.available && <span className="text-[10px] font-normal text-slate-500">web'de henüz yok</span>}
                  </div>
                  <div className="text-xs text-slate-400">{t.text}</div>
                </button>
              )
            })}
          </div>
        </Section>

        <Section title="Hedef">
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
          {task === 4 && <PickPlace p={p} onEdit={onEdit} />}
          {task === 3 || task >= 5
            ? <p className="text-xs text-slate-400">Bu görevin ayar alanları sayfada henüz yok; sunucunun varsayılanları kullanılır. Bir tur çoğu zaman 5 s'den uzundur: süreyi Çözücü sekmesinden uzatın.</p>
            : null}
        </Section>
      </>}
    </>
  )
}

function PickPlace({ p, onEdit }: TabProps) {
  const s = p.taskSettings.pickPlace
  return <>
    <NumberField label="Blok kütlesi" unit={KG} value={s.blockMassKg} onChange={v => onEdit(d => { d.taskSettings.pickPlace.blockMassKg = v })} />
    <VectorField label="Bloğun yeri (x, y)" unit={MM} values={s.blockStartXyM} names={['x', 'y']}
      onChange={v => onEdit(d => { d.taskSettings.pickPlace.blockStartXyM = v })} />
    <NumberField label="Başlangıca yaklaşma" unit={S} value={s.approachS} onChange={v => onEdit(d => { d.taskSettings.pickPlace.approachS = v })} />
    <p className={`mt-1 text-xs ${p.durationS < PICK_PLACE_ROUND_S ? 'text-amber-300' : 'text-slate-500'}`}>
      Bir tur, yaklaşmayla birlikte {PICK_PLACE_ROUND_S.toFixed(1)} s sürer. Koşunun süresi şu an {p.durationS.toFixed(1)} s
      {p.durationS < PICK_PLACE_ROUND_S ? ': tur bitmeden koşu biter. Süreyi Çözücü sekmesinden uzatın.' : '.'}
    </p>
  </>
}

/** Kontrolcü seçimi ve kazançları. Yalnız seçilen kontrolcünün kazançları gösterilir (sunucu da yalnız onu denetler). */
function ControllerTab({ p, onEdit }: TabProps) {
  if (p.loopMode !== 1) return <p className="text-xs text-slate-400">Açık çevrimde kontrolcü yoktur.</p>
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
        <p className="pb-1 text-right text-xs text-slate-500">{CONTROLLERS[c]}</p>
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
      <NumberField label="Oynatma hızı" unit={SPEED} value={p.speedFactor} onChange={v => onEdit(d => { d.speedFactor = v })} />
      <p className="pt-1 text-xs text-slate-500">
        Oynatma hızı fiziği değiştirmez, karelerin gönderilme temposunu değiştirir; koşu sürerken canlı girişlerden de değişir.
      </p>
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
                ? 'bg-sky-500/20 text-sky-200 ring-sky-400/60'
                : 'text-slate-400 ring-slate-700 hover:bg-slate-800'}`}>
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
        <p className="pt-1 text-xs text-slate-500">
          Gerçek yük kolun taşıdığıdır; tahmini yük kontrolcünün modelindeki. Fark, kontrolcünün bilmediği yüktür.
        </p>
      </Section>
    </>
  )
}

function SensorTab({ p, onEdit }: TabProps) {
  if (p.loopMode !== 1) return <p className="text-xs text-slate-400">Algılayıcı ve eyleyici yalnız kapalı çevrimde kullanılır.</p>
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
        {p.actuator === 1 && <p className="text-xs text-slate-500">Motor eyleyicisinde adım boyu en çok 0,2 ms olabilir.</p>}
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
        {p.loopMode === 1 && <p className="mb-2 text-xs text-slate-500">Bu girişler yalnız açık çevrimde uygulanır.</p>}
        <SelectField label="Giriş türü" value={p.inputType} options={INPUT_TYPES} onChange={v => onEdit(d => { d.inputType = v as InputType })} />
        {p.inputs.map((input, i) => (
          <div key={i} className="mt-2 rounded-md border border-slate-800 p-2">
            <div className="mb-1 text-xs font-semibold text-slate-400">{JOINTS[i]}</div>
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
