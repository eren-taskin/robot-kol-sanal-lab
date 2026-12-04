// 3B sahnenin renkleri ve ışıkları: WinForms Theme (koyu tema; Theme.Palettes.cs) ve ArmView3D.CreateLights ile aynı.
// Nesnelere özgü renkler (karton, reçel, ahşap …) ilgili WinForms sınıflarındaki sabitlerdir.

export type Rgb = [number, number, number]

function hex(h: string): Rgb {
  const n = parseInt(h.slice(1), 16)
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255]
}

export const C = {
  // Theme.Common
  armLight: hex('#e8ecf3'),
  armDark: hex('#2b3345'),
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
  // Theme.DarkPalette
  table: hex('#1b233a'),
  gridGlow: hex('#2d3b63'),
  guide: hex('#cbd5e1'),
  trail: hex('#22d3ee'),
  target: hex('#34d399'),
  warn: hex('#fbbf24'),
  sceneTop: '#1e1b4b',
  sceneBottom: '#070b18',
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

/** Ortam ışığı (koyu tema) ve üç yönlü ışık: renk ve ışığın gidiş yönü (WinForms ArmView3D.CreateLights). */
export const AMBIENT: Rgb = [0x3a, 0x40, 0x55]
export const LIGHTS: { color: Rgb; dir: [number, number, number] }[] = [
  { color: [0xf2, 0xf2, 0xff], dir: [-0.6, 0.8, -1.0] },
  { color: [0x70, 0x58, 0x48], dir: [0.7, 0.9, -0.4] },
  { color: [0x30, 0x7a, 0x9a], dir: [-0.9, -0.6, 0.3] },
]

export function css(c: Rgb): string {
  return `rgb(${c[0]},${c[1]},${c[2]})`
}
