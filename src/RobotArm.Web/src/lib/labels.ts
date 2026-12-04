import type { ControllerType, TaskKind } from '../types/robotArm'

// Seçeneklerin Türkçe adları. Sıralar sözleşmedeki enum sıralarıyla aynıdır (docs/web_sozlesme.md, types/robotArm.ts).

export const SOLVERS = ['Euler', 'Heun', 'RK4', 'Dormand–Prince']
export const ENVIRONMENTS = ['Dünya', 'Ay', 'Mars', 'Yüksek g', 'Yörünge', 'Özel g']
export const CONTROLLERS = [
  'PID',
  'Hesaplanmış tork (CT)',
  'Süper-büküm kayan kip (STSMC)',
  'İleri beslemeli STSMC (FF-STSMC)',
  'PD + yerçekimi (PD+G)',
  'Yük imzalı süper-büküm (PS-STSMC)',
]
export const CONTROLLER_SHORT = ['PID', 'CT', 'STSMC', 'FF-STSMC', 'PD+G', 'PS-STSMC']
export const ACTUATORS = ['İdeal tork', 'DC motor']
export const SENSORS = ['İdeal', 'Enkoder']
export const INPUT_TYPES = ['Tork (N·m)', 'Gerilim (V)']
export const SIGNAL_SHAPES = ['Sabit', 'Basamak', 'Sinüs']
export const JOINTS = ['Taban', 'Omuz', 'Dirsek', 'Bilek']

export interface TaskInfo {
  kind: TaskKind
  name: string
  text: string
}

export interface TaskCategory {
  name: string
  color: string
  tasks: TaskInfo[]
}

/**
 * Görevler, hocanın isteğiyle üç grupta: referans hareketler, çizim ve yazı, otomasyon. Numaralar sözleşmedeki
 * TaskKind'dır; on ikisi de web sürümünde vardır (sözleşme 2.2) ve hepsi seçilebilir.
 */
export const TASK_CATEGORIES: TaskCategory[] = [
  {
    name: 'Referans hareketler', color: '#38bdf8', tasks: [
      { kind: 0, name: 'Eklem basamağı', text: 'Hedef açılara anında atlayan referans' },
      { kind: 1, name: 'Beşinci derece yörünge', text: 'Hedef açılara yumuşak eklem hareketi' },
      { kind: 2, name: 'Kartezyen hedef', text: 'Uç noktasını bir noktaya götürür (ters kinematik sunucuda)' },
    ],
  },
  {
    name: 'Çizim ve yazı', color: '#a78bfa', tasks: [
      { kind: 3, name: 'Çember', text: 'Uç noktası bir çember izler' },
      { kind: 5, name: 'Şekil ve yazı çizme', text: 'Kalemle kâğıda şekil ya da yazı çizer' },
    ],
  },
  {
    name: 'Otomasyon', color: '#f59e0b', tasks: [
      { kind: 4, name: 'A→B taşıma', text: 'Bloğu A alanından alıp B alanına bırakır' },
      { kind: 7, name: 'Kutuya bırakma', text: 'Bloğu kaidenin üstündeki kutuya bırakır' },
      { kind: 8, name: 'Engelden kaçınma', text: 'Bloğu engelin üstünden aşırır' },
      { kind: 9, name: 'Üst üste dizme', text: 'Üç bloktan kule yapar' },
      { kind: 10, name: 'Reçel paketleme', text: 'Banttan dört kavanozu koliye dizer' },
      { kind: 11, name: 'Restoran kapısı', text: 'Zil çalınca kapıyı açar, tutar, kapatır' },
      { kind: 6, name: 'Basket atışı', text: 'Topu potaya atar' },
    ],
  },
]

export function taskName(kind: TaskKind): string {
  for (const c of TASK_CATEGORIES) for (const t of c.tasks) if (t.kind === kind) return t.name
  return String(kind)
}

export function controllerShort(kind: ControllerType): string {
  return CONTROLLER_SHORT[kind]
}
