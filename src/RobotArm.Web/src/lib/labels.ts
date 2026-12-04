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
  /** Sözleşme 2.2: web sürümünde var mı. Yoksa sunucu reddeder; sayfa sunucunun mesajını gösterir. */
  available: boolean
}

export interface TaskCategory {
  name: string
  color: string
  tasks: TaskInfo[]
}

/**
 * Görevler, hocanın isteğiyle üç grupta: referans hareketler, çizim ve yazı, otomasyon. Numaralar sözleşmedeki
 * TaskKind'dır. Web sürümünde bu hafta yalnız 0, 1, 2 ve 4 vardır.
 */
export const TASK_CATEGORIES: TaskCategory[] = [
  {
    name: 'Referans hareketler', color: '#38bdf8', tasks: [
      { kind: 0, name: 'Eklem basamağı', text: 'Hedef açılara anında atlayan referans', available: true },
      { kind: 1, name: 'Beşinci derece yörünge', text: 'Hedef açılara yumuşak eklem hareketi', available: true },
      { kind: 2, name: 'Kartezyen hedef', text: 'Uç noktasını bir noktaya götürür (ters kinematik sunucuda)', available: true },
    ],
  },
  {
    name: 'Çizim ve yazı', color: '#a78bfa', tasks: [
      { kind: 3, name: 'Çember', text: 'Uç noktası bir çember izler', available: false },
      { kind: 5, name: 'Şekil ve yazı çizme', text: 'Kalemle kâğıda şekil ya da yazı çizer', available: false },
    ],
  },
  {
    name: 'Otomasyon', color: '#f59e0b', tasks: [
      { kind: 4, name: 'A→B taşıma', text: 'Bloğu A alanından alıp B alanına bırakır', available: true },
      { kind: 7, name: 'Kutuya bırakma', text: 'Bloğu kaidenin üstündeki kutuya bırakır', available: false },
      { kind: 8, name: 'Engelden kaçınma', text: 'Bloğu engelin üstünden aşırır', available: false },
      { kind: 9, name: 'Üst üste dizme', text: 'Üç bloktan kule yapar', available: false },
      { kind: 10, name: 'Reçel paketleme', text: 'Banttan dört kavanozu koliye dizer', available: false },
      { kind: 11, name: 'Restoran kapısı', text: 'Zil çalınca kapıyı açar, tutar, kapatır', available: false },
      { kind: 6, name: 'Basket atışı', text: 'Topu potaya atar', available: false },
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

/** Sözleşme 2.2: A→B taşımanın bir turu, yaklaşmayla birlikte (s). Varsayılan 5 s'lik süre buna yetmez. */
export const PICK_PLACE_ROUND_S = 16.8
/** A→B seçilince süre en az buna çıkarılır (s). */
export const PICK_PLACE_DURATION_S = 17
