import { API_BASE } from '../../api/robotArmApi'
import type { RobotArmParameters } from '../../types/robotArm'

// Parametre dosyası (Yavuz Selim; kılavuz 7.7 ve Tablo 6 adım 6).
//
// Biçim: o anki RobotArmParameters'ın bütün alanları (sözleşme 2.1, SI birimleri, ondalık ayırıcı nokta) ve başta üç
// bilgi alanı:
//   fileFormat  "robotarm-parametreler"
//   fileVersion 1 (dosya biçiminin sürümü; biçim değişirse artar)
//   savedAt     kaydedildiği an, ISO 8601 (UTC)
// Sunucu bilinmeyen alanları yok saydığı için dosya olduğu gibi POST /api/simulation/validate'e gönderilir; sayfa dosyayı
// ayrıştırmaz, denetlemez, tamamlamaz. Karar ve panele konacak ayarlar sunucudan gelir (WEB.S.8).

export const FILE_FORMAT = 'robotarm-parametreler'
export const FILE_VERSION = 1

const two = (n: number) => String(n).padStart(2, '0')

/** robotarm_parametreler_2026-12-06_21-30-05.json (yerel saat). */
export function parameterFileName(at: Date): string {
  const date = `${at.getFullYear()}-${two(at.getMonth() + 1)}-${two(at.getDate())}`
  const time = `${two(at.getHours())}-${two(at.getMinutes())}-${two(at.getSeconds())}`
  return `robotarm_parametreler_${date}_${time}.json`
}

/** Dosyanın içeriği: bilgi alanları ve parametreler, iki boşluk girintili JSON. Sayılar JSON'da hep noktalıdır. */
export function parameterFileText(parameters: RobotArmParameters, at: Date): string {
  const file = { fileFormat: FILE_FORMAT, fileVersion: FILE_VERSION, savedAt: at.toISOString(), ...parameters }
  return `${JSON.stringify(file, null, 2)}\n`
}

/** Sunucunun dosya hakkındaki kararı. */
export type FileVerdict =
  | { kind: 'accepted'; parameters: RobotArmParameters }
  | { kind: 'refused'; problems: string[] }
  | { kind: 'unreachable' }
  | { kind: 'failed'; problems: string[] }

/**
 * Dosyanın içeriğini olduğu gibi sunucuya gönderir. 200: sunucunun okuduğu ayarlar (eksik alanlar varsayılanla dolmuş,
 * bilinmeyenler atılmış); 400: sunucunun mesajları; 500: sunucunun mesajları (varsa); fetch'in kendisi başarısızsa
 * sunucuya ulaşılamamıştır.
 */
export async function checkParameterFile(text: string): Promise<FileVerdict> {
  let answer: Response
  try {
    answer = await fetch(`${API_BASE}/api/simulation/validate`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: text,
    })
  } catch {
    return { kind: 'unreachable' }
  }
  const body: unknown = await answer.json().catch(() => null)
  if (answer.ok) {
    return body !== null && typeof body === 'object' && !Array.isArray(body)
      ? { kind: 'accepted', parameters: body as RobotArmParameters }
      : { kind: 'failed', problems: ['Sunucu dosyayı kabul etti ama okuduğu ayarları göndermedi; dosya yüklenmedi.'] }
  }
  const problems = Array.isArray(body) && body.length > 0 ? body.map(String) : [`validate: HTTP ${answer.status}`]
  return answer.status === 400 ? { kind: 'refused', problems } : { kind: 'failed', problems }
}
