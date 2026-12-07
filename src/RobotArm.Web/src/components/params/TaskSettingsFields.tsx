import type { CirclePlaneType, DrawingShapeType, PlanInfo, RobotArmParameters } from '../../types/robotArm'
import { COUNT, DEG, KG, MM, S, type Unit } from '../../lib/units'
import { CheckField, NumberField, SelectField, TextField, VectorField } from './fields'
import { SketchPad } from './SketchPad'
import type { Edit } from './ParameterPanel'

// Görevlerin ayar alanları (taskSettings.*), WinForms görev panelindeki alanlarla aynı: çember paneli (merkez, yarıçap,
// düzlem, tur süresi, yaklaşma, yumuşak başlama, eğim, dirsek) ve plan görevleri paneli (ScenarioPanel: blok kütlesi ve
// yeri, şekil, yazı, serbest çizim, pota, top, kaide, engel, bant, kapı, yaklaşma). Değerler görüntü biriminde, sunucuya
// SI gider; kuralları sunucu denetler. Görevin bir turu ve koşunun süresi sunucudan (POST /plan) gelir; sayfa hesaplamaz.

const MM_S: Unit = { label: 'mm/s', scale: 1000, digits: 0 }
const SHAPES = ['Kare', 'Üçgen', 'Yıldız', 'Yazı', 'Serbest çizim']
const PLANES = ['Yatay', 'Düşey']
/** WinForms ScenarioPanel.Door: zile elle basılırken kutuda gösterilen zil anı ve "yalnız düğmeyle" değeri, s. */
const SHOWN_BELL_S = 1, MANUAL_BELL_S = -1
/** Çizimdeki yazının en çok karakteri (WinForms ScenarioPanel: DrawingPlan.MaxTextLength; sunucu da denetler). */
const MAX_TEXT = 10

interface Props { p: RobotArmParameters; onEdit: (edit: Edit) => void; plan: PlanInfo | null }

export function TaskSettingsFields({ p, onEdit, plan }: Props) {
  const s = p.taskSettings
  const approach = (value: number, set: (d: RobotArmParameters, v: number) => void) => (
    <NumberField label="Başlangıca yaklaşma" unit={S} value={value} onChange={v => onEdit(d => set(d, v))} />
  )
  switch (p.taskKind) {
    case 3: {
      const c = s.circle
      return <>
        <VectorField label="Çemberin merkezi (x, y, z)" unit={MM} values={c.centerM} names={['x', 'y', 'z']}
          onChange={v => onEdit(d => { d.taskSettings.circle.centerM = v })} />
        <NumberField label="Çember yarıçapı" unit={MM} value={c.radiusM} onChange={v => onEdit(d => { d.taskSettings.circle.radiusM = v })} />
        <SelectField label="Düzlem" value={c.plane} options={PLANES} onChange={v => onEdit(d => { d.taskSettings.circle.plane = v as CirclePlaneType })} />
        <NumberField label="Tur süresi" unit={S} value={c.periodS} onChange={v => onEdit(d => { d.taskSettings.circle.periodS = v })} />
        <NumberField label="Yaklaşma süresi" unit={S} value={c.approachS} onChange={v => onEdit(d => { d.taskSettings.circle.approachS = v })} />
        <NumberField label="Yumuşak başlama" unit={S} value={c.rampS} onChange={v => onEdit(d => { d.taskSettings.circle.rampS = v })} />
        <NumberField label="Takım eğimi ψ" unit={DEG} value={c.pitchRad} onChange={v => onEdit(d => { d.taskSettings.circle.pitchRad = v })} />
        <CheckField label="Dirsek yukarı" value={c.elbowUp} onChange={v => onEdit(d => { d.taskSettings.circle.elbowUp = v })} />
        <Duration p={p} plan={plan} />
      </>
    }
    case 4: {
      const c = s.pickPlace
      return <>
        <NumberField label="Blok kütlesi" unit={KG} value={c.blockMassKg} onChange={v => onEdit(d => { d.taskSettings.pickPlace.blockMassKg = v })} />
        <VectorField label="Blok yeri (x, y)" unit={MM} values={c.blockStartXyM} names={['x', 'y']}
          onChange={v => onEdit(d => { d.taskSettings.pickPlace.blockStartXyM = v })} />
        {approach(c.approachS, (d, v) => { d.taskSettings.pickPlace.approachS = v })}
        <Duration p={p} plan={plan} what="bir A→B→A turu, sonra tekrarlar" />
      </>
    }
    case 5: {
      const c = s.drawing
      return <>
        <SelectField label="Şekil" value={c.shape} options={SHAPES} onChange={v => onEdit(d => { d.taskSettings.drawing.shape = v as DrawingShapeType })} />
        {c.shape === 3 && (
          <TextField label={`Yazı (en çok ${MAX_TEXT})`} value={c.text} maxLength={MAX_TEXT} onChange={v => onEdit(d => { d.taskSettings.drawing.text = v })} />
        )}
        {c.shape === 4 && <SketchPad strokes={c.sketchXyM} onChange={v => onEdit(d => { d.taskSettings.drawing.sketchXyM = v })} />}
        {approach(c.approachS, (d, v) => { d.taskSettings.drawing.approachS = v })}
        <Duration p={p} plan={plan} />
      </>
    }
    case 6: {
      const c = s.basketball
      return <>
        <NumberField label="Pota uzaklığı" unit={MM} value={c.hoopDistanceM} onChange={v => onEdit(d => { d.taskSettings.basketball.hoopDistanceM = v })} />
        <NumberField label="Çember yüksekliği" unit={MM} value={c.hoopHeightM} onChange={v => onEdit(d => { d.taskSettings.basketball.hoopHeightM = v })} />
        <NumberField label="Top kütlesi" unit={KG} value={c.ballMassKg} onChange={v => onEdit(d => { d.taskSettings.basketball.ballMassKg = v })} />
        {approach(c.approachS, (d, v) => { d.taskSettings.basketball.approachS = v })}
        <Duration p={p} plan={plan} what="atış ve topun uçuşu" />
      </>
    }
    case 7: {
      const c = s.boxDrop
      return <>
        <NumberField label="Blok kütlesi" unit={KG} value={c.blockMassKg} onChange={v => onEdit(d => { d.taskSettings.boxDrop.blockMassKg = v })} />
        <VectorField label="Blok yeri (x, y)" unit={MM} values={c.blockStartXyM} names={['x', 'y']}
          onChange={v => onEdit(d => { d.taskSettings.boxDrop.blockStartXyM = v })} />
        <NumberField label="Kaide yüksekliği" unit={MM} value={c.pedestalM} onChange={v => onEdit(d => { d.taskSettings.boxDrop.pedestalM = v })} />
        {approach(c.approachS, (d, v) => { d.taskSettings.boxDrop.approachS = v })}
        <Duration p={p} plan={plan} />
      </>
    }
    case 8: {
      const c = s.obstacle
      return <>
        <NumberField label="Blok kütlesi" unit={KG} value={c.blockMassKg} onChange={v => onEdit(d => { d.taskSettings.obstacle.blockMassKg = v })} />
        <NumberField label="Engel yüksekliği" unit={MM} value={c.heightM} onChange={v => onEdit(d => { d.taskSettings.obstacle.heightM = v })} />
        <CheckField label="Engelden kaçın (üstünden aşır)" value={c.avoid} onChange={v => onEdit(d => { d.taskSettings.obstacle.avoid = v })} />
        {approach(c.approachS, (d, v) => { d.taskSettings.obstacle.approachS = v })}
        <Duration p={p} plan={plan} />
      </>
    }
    case 9: {
      const c = s.stack
      return <>
        <NumberField label="Blok kütlesi" unit={KG} value={c.blockMassKg} onChange={v => onEdit(d => { d.taskSettings.stack.blockMassKg = v })} />
        {approach(c.approachS, (d, v) => { d.taskSettings.stack.approachS = v })}
        <Duration p={p} plan={plan} />
      </>
    }
    case 10: {
      const c = s.jamPacking
      return <>
        <NumberField label="Kavanoz kütlesi" unit={KG} value={c.jarMassKg} onChange={v => onEdit(d => { d.taskSettings.jamPacking.jarMassKg = v })} />
        <NumberField label="Bant hızı" unit={MM_S} value={c.beltSpeedMps} onChange={v => onEdit(d => { d.taskSettings.jamPacking.beltSpeedMps = v })} />
        {approach(c.approachS, (d, v) => { d.taskSettings.jamPacking.approachS = v })}
        <Duration p={p} plan={plan} />
      </>
    }
    case 11: {
      const c = s.door
      const manual = c.autoPressS < 0
      return <>
        <NumberField label="Müşteri sayısı" unit={COUNT} value={c.customerCount}
          onChange={v => onEdit(d => { d.taskSettings.door.customerCount = Math.round(v) })} />
        <NumberField label="Zil anı" unit={S} value={manual ? SHOWN_BELL_S : c.autoPressS} disabled={manual}
          onChange={v => onEdit(d => { d.taskSettings.door.autoPressS = v })} />
        <CheckField label="Zile ben basacağım (otomatik zil yok)" value={manual}
          onChange={v => onEdit(d => { d.taskSettings.door.autoPressS = v ? MANUAL_BELL_S : SHOWN_BELL_S })} />
        {approach(c.approachS, (d, v) => { d.taskSettings.door.approachS = v })}
        <Duration p={p} plan={plan} what="bir aç-tut-kapat döngüsü" />
        {manual && <p className="mt-1 text-xs text-[color:var(--c-6e6e73)]">Zile koşu sırasında ortadaki “Zile bas” düğmesiyle basılır.</p>}
      </>
    }
    default:
      return null
  }
}

/** Görevin bir turu ve Başlat'ın koşacağı süre: ikisi de sunucudan (POST /api/simulation/plan). */
export function Duration({ p, plan, what }: { p: RobotArmParameters; plan: PlanInfo | null; what?: string }) {
  if (!plan) return <p className="mt-1 text-xs text-[color:var(--c-6e6e73)]" data-testid="plan-duration">Koşunun süresi sunucudan bekleniyor…</p>
  const run = plan.runDurationS.toFixed(1)
  const longer = plan.runDurationS > p.durationS + 1e-9
  return (
    <p className="mt-1 rounded-xl bg-gradient-to-b from-[color:var(--c-f5f5f7)] to-[color:var(--c-ececf0)] px-3 py-2 text-xs text-[color:var(--c-3a3a3c)] ring-1 ring-neutral-300" data-testid="plan-duration">
      {plan.planDurationS !== null
        ? <>Görevin bir turu ≈ <b>{plan.planDurationS.toFixed(2)} s</b>{what ? ` (${what})` : ''}. Başlat'a basınca koşu <b>{run} s</b> sürer
          {longer ? ` (sunucu Çözücü sekmesindeki ${p.durationS.toFixed(1)} s'yi uzattı)` : ''}.</>
        : p.taskKind === 3
          ? <>Çember süresiz döner; koşu Çözücü sekmesindeki süre kadar: <b>{run} s</b>.</>
          : <>Koşu <b>{run} s</b> sürer.</>}
    </p>
  )
}
