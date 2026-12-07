import { useState } from 'react'
import type { Frame, RunInfo } from '../../types/robotArm'
import { ArmView } from './ArmView'
import { ArmView3D } from './ArmView3D'

// Ortadaki kol paneli: varsayılan tek büyük 3B görünüm; köşedeki "3B | 2B" düğmesiyle eski iki görünüm (yandan x–z ve
// üstten x–y) aynen geri gelir.

interface Props {
  frame: Frame | null
  runInfo: RunInfo | null
  readFrames: () => readonly Frame[]
  receivedCount: number
  beltSpeedMps: number
}

export function ArmPanel({ frame, runInfo, readFrames, receivedCount, beltSpeedMps }: Props) {
  const [mode, setMode] = useState<'3d' | '2d'>('3d')
  const toggle = (
    <div className="ml-1 flex overflow-hidden rounded-full ring-1 ring-[color:var(--c-000000)] shadow-[0_1px_2px_rgba(0,0,0,0.06)]" data-testid="view-mode">
      {(['3d', '2d'] as const).map(m => (
        <button key={m} type="button" onClick={() => setMode(m)} aria-pressed={mode === m}
          className={`px-2 py-0.5 text-[11px] font-semibold ${mode === m ? 'bg-gradient-to-b from-[color:var(--acc-from)] to-[color:var(--acc-to)] shadow-[inset_0_1px_0_rgba(255,255,255,0.22),0_2px_6px_rgba(0,0,0,0.32)] dark:shadow-[inset_0_1px_0_rgba(255,255,255,0.9),0_2px_8px_rgba(0,0,0,0.7)] text-[color:var(--on-acc)]' : 'bg-[color:var(--c-ffffff)] text-[color:var(--c-3a3a3c)] hover:bg-neutral-100'}`}>
          {m === '3d' ? '3B' : '2B'}
        </button>
      ))}
    </div>
  )
  if (mode === '3d')
    return <ArmView3D frame={frame} runInfo={runInfo} readFrames={readFrames} receivedCount={receivedCount} beltSpeedMps={beltSpeedMps} toolbar={toggle} />
  return (
    <div className="relative h-full min-h-0">
      <ArmView frame={frame} readFrames={readFrames} receivedCount={receivedCount} />
      <div className="absolute right-2 top-2 z-10">{toggle}</div>
    </div>
  )
}
