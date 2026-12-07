// 3B sahnenin renkleri ve ışıkları: WinForms Theme (koyu tema; Theme.Palettes.cs) ve ArmView3D.CreateLights ile aynı.
// Nesnelere özgü renkler (karton, reçel, ahşap …) ilgili WinForms sınıflarındaki sabitlerdir.

export type Rgb = [number, number, number]

function hex(h: string): Rgb {
  const n = parseInt(h.slice(1), 16)
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255]
}

export const C = {
  // Theme.Common
  armLight: hex('#9ba2ac'), // gümüş-gri alüminyum: beyaz zeminden ayrışsın (açık tema)
  armDark: hex('#2b3345'),
  /** Kolun motorları (koyu parçalar): açık zeminde öne çıksın diye uzay grisi. */
  armMotor: hex('#3a3d44'),
  /** Eklem kapakları: koyu çelik grisi, gümüş uzuvlarla motorlar arasında. */
  armCap: hex('#6f7782'),
  pad: hex('#8b5cf6'),
  padB: hex('#06b6d4'),
  block: hex('#f97316'),
  paper: hex('#ffffff'),
  inkLine: hex('#7c3aed'),
  payload: hex('#facc15'),
  ball: hex('#ea6c1a'),
  rim: hex('#ef4444'),
  pen: hex('#8b5cf6'),
  wood: hex('#a86b3c'),
  metal: hex('#c9d1dc'),
  // Theme.DarkPalette (masa, ızgara ve kılavuz çizgileri aşağıda, gündüz/gece için ayrı: `scene`)
  trail: hex('#0891b2'),
  target: hex('#10b981'),
  warn: hex('#fbbf24'),
  /** Theme.Series (koyu): müşterilerin gömlekleri. */
  series: ['#60a5fa', '#fb923c', '#34d399', '#facc15', '#f472b6'].map(hex),
  // Markers3D: kulenin ikinci bloğu
  pink: hex('#ec4899'),
  // Jam3D
  cardboard: hex('#b07a45'),
  jam: hex('#9f1239'),
  lid: hex('#dc2626'),
  label: hex('#fef3c7'),
  // DoorProps3D, Restaurant3D
  plinth: hex('#3a3f46'),
  fascia: hex('#1f4d3a'),
  runner: hex('#7a1624'),
  woodFloor: hex('#8a5a34'),
  darkWood: hex('#4a2e1c'),
  cloth: hex('#f4ecdc'),
  porcelain: hex('#ffffff'),
  burgundy: hex('#8c1c2c'),
  leaf: hex('#2f8a3c'),
  stone: hex('#9a9ea6'),
  terracotta: hex('#b85c38'),
  slate: hex('#262b30'),
  warmLight: hex('#ffd27a'),
  gold: hex('#ffd700'),
  whiteSmoke: hex('#f5f5f5'),
  glass: hex('#d6ecf8'),
  // TaskProps3D
  board: hex('#f5f8ff'),
  seam: hex('#1f130c'),
  net: hex('#f5f8fc'),
} as const

/** Ortam ışığı (açık "beyaz laboratuvar" teması; nötr, renksiz ışıklar) ve üç yönlü ışık: renk ve ışığın gidiş yönü (WinForms ArmView3D.CreateLights). */
export const AMBIENT: Rgb = [0x6e, 0x72, 0x7a]
export const LIGHTS: { color: Rgb; dir: [number, number, number] }[] = [
  { color: [0xe6, 0xe6, 0xea], dir: [-0.6, 0.8, -1.0] },
  { color: [0x5a, 0x5a, 0x5e], dir: [0.7, 0.9, -0.4] },
  { color: [0x48, 0x50, 0x5c], dir: [-0.9, -0.6, 0.3] },
]

/** Zemine bağlı renkler: gündüz (açık) ve gece (koyu). Arka planın kendisi index.css'te (--scene-top/--scene-bottom). */
const SCENE_THEMES = {
  light: { table: hex('#e6e9ed'), gridGlow: hex('#cdd2d9'), guide: hex('#8a94a3') },
  dark: { table: hex('#1c1e22'), gridGlow: hex('#3a3f47'), guide: hex('#6b7480') },
}

/** O anki temanın renkleri (lib/theme setSceneTheme ile değiştirir). */
export const scene = { ...SCENE_THEMES.light }

/**
 * Kolun renkleri de temaya göre değişir: gündüz koyu gümüş/uzay grisi (beyaz zeminden ayrışsın), gece açık
 * gümüş-beyaz ve açık gri (siyah zeminden ayrışsın; motorlar ve tutucu kaybolmasın). Malzemeler (armModel) bu
 * dizileri tuttuğu ve renderer rengi her çizimde okuduğu için diziler yerinde güncellenir.
 */
const ARM_THEMES = {
  light: { armLight: '#9ba2ac', armMotor: '#3a3d44', armCap: '#6f7782', armDark: '#2b3345' },
  dark: { armLight: '#eef0f3', armMotor: '#b4bac2', armCap: '#d4d8dd', armDark: '#a7aeb7' },
}

export function setSceneTheme(mode: 'light' | 'dark') {
  Object.assign(scene, SCENE_THEMES[mode])
  for (const [key, value] of Object.entries(ARM_THEMES[mode]) as [keyof typeof ARM_THEMES.light, string][]) {
    const target = C[key]
    const rgb = hex(value)
    target[0] = rgb[0]
    target[1] = rgb[1]
    target[2] = rgb[2]
  }
}

export function css(c: Rgb): string {
  return `rgb(${c[0]},${c[1]},${c[2]})`
}
