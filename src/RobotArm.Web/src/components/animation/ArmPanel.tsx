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
    <div className="ml-1 flex overflow-hidden rounded-md ring-1 ring-violet-400/50" data-testid="view-mode">
      {(['3d', '2d'] as const).map(m => (
        <button key={m} type="button" onClick={() => setMode(m)} aria-pressed={mode === m}
          className={`px-2 py-0.5 text-[11px] font-semibold ${mode === m ? 'bg-violet-500/40 text-white' : 'bg-slate-950/60 text-slate-400 hover:bg-slate-800'}`}>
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
