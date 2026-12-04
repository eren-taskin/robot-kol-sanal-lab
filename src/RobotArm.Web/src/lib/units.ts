// Görüntü birimleri. Kablodaki her değer SI'dır; sayfa yalnız gösterirken çevirir (WEB.S.5 buna izin verir).
// Sayılar toFixed ile yazılır, toLocaleString ile değil: Türkçe tarayıcı ondalık virgül yazardı.

export interface Unit {
  /** Ekranda görünen ad. */
  label: string
  /** SI değeri bu çarpanla çarpılınca görüntü değeri çıkar. */
  scale: number
  /** Ondalık basamak. */
  digits: number
}

export const DEG: Unit = { label: '°', scale: 180 / Math.PI, digits: 2 }
export const DEG_S: Unit = { label: '°/s', scale: 180 / Math.PI, digits: 1 }
export const MM: Unit = { label: 'mm', scale: 1000, digits: 1 }
export const MS: Unit = { label: 'ms', scale: 1000, digits: 2 }
export const S: Unit = { label: 's', scale: 1, digits: 2 }
export const KG: Unit = { label: 'kg', scale: 1, digits: 3 }
export const NM: Unit = { label: 'N·m', scale: 1, digits: 3 }
export const MPS2: Unit = { label: 'm/s²', scale: 1, digits: 2 }
export const HZ: Unit = { label: 'Hz', scale: 1, digits: 3 }
export const SPEED: Unit = { label: '×', scale: 1, digits: 2 }
export const NONE: Unit = { label: '', scale: 1, digits: 3 }
/** Tamsayı alanları (sayım, tohum). */
export const COUNT: Unit = { label: '', scale: 1, digits: 0 }

export function toDisplay(si: number, unit: Unit): number {
  return si * unit.scale
}

export function toSi(display: number, unit: Unit): number {
  return display / unit.scale
}

/** Bir SI değerini görüntü biriminde yazar; değer yoksa "—". */
export function format(si: number | null | undefined, unit: Unit, digits = unit.digits): string {
  if (si === null || si === undefined || !Number.isFinite(si)) return '—'
  return toDisplay(si, unit).toFixed(digits)
}
