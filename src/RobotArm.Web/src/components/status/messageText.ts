import type { Frame } from '../../types/robotArm'

// Durum bandının ve dosya panelinin metin yardımcıları (Yavuz Selim). Hesap yok: yalnız sunucunun mesajlarını bölmek ve
// karede sonlu olmayan bir değer olup olmadığına bakmak.

/** Sunucunun mesajı sözleşmedeki "alanAdı: açıklama" biçimindeyse alan adı ayrı gösterilir (sözleşme 1). */
export interface MessagePart {
  field: string | null
  text: string
}

// Alan adı: "payloadKg", "q0Rad[2]", "taskSettings.circle.radiusM", "gövde".
const NAME = String.raw`[\p{L}_][\p{L}\p{N}_]*(?:\[\d+\])*(?:\.[\p{L}_][\p{L}\p{N}_]*(?:\[\d+\])*)*`
const FIELD = new RegExp(`^(${NAME}): ([\\s\\S]*)$`, 'u')
const BOUNDARY = new RegExp(`\\s(${NAME}): `, 'gu')

// Tek kelimelik, küçük harfli alan adları. Öbürleri camelCase'tir ya da nokta/köşeli parantez içerir; böylece "Koşu erken
// durdu: …" gibi düz bir cümledeki "durdu" alan adı sanılmaz.
const SINGLE_WORD = new Set(['solver', 'environment', 'controller', 'actuator', 'sensor', 'reference', 'inputs', 'parameters',
  'pid', 'gövde', 'sunucu'])

function isField(name: string): boolean {
  return /[A-Z0-9.[]/.test(name) || SINGLE_WORD.has(name)
}

/** "payloadKg: 0 ile 0.5 arasında …" → { field: "payloadKg", text: "0 ile 0.5 arasında …" }. */
export function splitField(message: string): MessagePart {
  const m = FIELD.exec(message)
  return m && isField(m[1]) ? { field: m[1], text: m[2] } : { field: null, text: message }
}

/**
 * Hub, reddettiği koşunun bütün mesajlarını tek metinde boşlukla birleştirir (SimulationError). Metni yeniden
 * "alanAdı: …" parçalarına böler; böylece her sorun kendi satırında, alan adıyla görünür.
 */
export function splitProblems(message: string): MessagePart[] {
  const starts: number[] = [0]
  for (const m of message.matchAll(BOUNDARY)) {
    if (m.index !== undefined && isField(m[1])) starts.push(m.index + 1)
  }
  return starts.map((start, i) => splitField(message.slice(start, starts[i + 1] ?? message.length).trim()))
}

const NON_FINITE_TEXT = new Set(['NaN', 'Infinity', '-Infinity'])

/**
 * Karede sonlu olmayan ilk değerin yolu (ör. "qRad[0]"), yoksa null. Sunucu NaN'ı JSON'a "NaN" metni olarak yazar
 * (Program.cs'teki emniyet ağı), yani değer sayı yerine metin olarak gelir.
 */
export function firstNonFinite(frame: Frame | null | undefined): string | null {
  return frame ? find(frame, '', 0) : null
}

function find(value: unknown, path: string, depth: number): string | null {
  if (typeof value === 'number') return Number.isFinite(value) ? null : path
  if (typeof value === 'string') return NON_FINITE_TEXT.has(value) ? path : null
  if (value === null || typeof value !== 'object' || depth > 6) return null
  if (Array.isArray(value)) {
    for (let i = 0; i < value.length; i++) {
      const found = find(value[i], `${path}[${i}]`, depth + 1)
      if (found) return found
    }
    return null
  }
  for (const [key, inner] of Object.entries(value)) {
    const found = find(inner, path ? `${path}.${key}` : key, depth + 1)
    if (found) return found
  }
  return null
}
