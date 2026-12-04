import type { PlanInfo, RobotArmParameters, RunResult } from '../types/robotArm'

// Geliştirmede sayfa (5173) Api'ye (5063) doğrudan gider; yayında ikisi aynı adrestedir.
export const API_BASE = import.meta.env.PROD ? '' : 'http://localhost:5063'

/** Sunucunun reddettiği istek: mesaj listesi (400). */
export class RefusedError extends Error {
  readonly problems: string[]

  constructor(problems: string[]) {
    super(problems.join(' '))
    this.problems = problems
  }
}

/** Varsayılanlar; sayfa bunlardan başlar, kendi varsayılanı yoktur. */
export async function fetchDefaults(): Promise<RobotArmParameters> {
  const r = await fetch(`${API_BASE}/api/simulation/defaults`)
  if (!r.ok) throw new Error(`defaults: HTTP ${r.status}`)
  return r.json() as Promise<RobotArmParameters>
}

/** Bütün koşu, olabildiğince hızlı. Geçersiz parametrede RefusedError. */
export async function runWhole(parameters: RobotArmParameters): Promise<RunResult> {
  const r = await post('/api/simulation/run', parameters)
  return r.json() as Promise<RunResult>
}

/**
 * Koşudan önce gösterilecek süreler: görevin bir turu (plan görevi değilse null) ve canlı koşunun gerçek süresi (plan
 * görevinde en az ⌈tur⌉ + 1 s). Geçersiz parametrede RefusedError.
 */
export async function fetchPlan(parameters: RobotArmParameters): Promise<PlanInfo> {
  const r = await post('/api/simulation/plan', parameters)
  return r.json() as Promise<PlanInfo>
}

/** Yüklenen dosyanın sunucu denetimi. Geçersizse RefusedError. Dosyanın ham içeriği gönderilebilir. */
export async function validate(parameters: unknown): Promise<void> {
  await post('/api/simulation/validate', parameters)
}

async function post(path: string, body: unknown): Promise<Response> {
  const r = await fetch(`${API_BASE}${path}`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
  })
  if (r.status === 400) throw new RefusedError((await r.json()) as string[])
  if (!r.ok) throw new Error(`${path}: HTTP ${r.status}`)
  return r
}

/** Sunucuya hiç ulaşılamadı (fetch'in kendisi başarısız): API çalışmıyor ya da adres yanlış. */
export function isUnreachable(e: unknown): boolean {
  return e instanceof TypeError
}

/** Deney föyü: dosyanın içeriği ve kaydedilecek adı. */
export interface ExperimentSheet {
  blob: Blob
  fileName: string
}

/**
 * Deney föyü (PDF), GET /api/simulation/experiment-sheet. Föy sunucuya henüz konmadıysa (404) null döner.
 * Dosya adı Content-Disposition başlığından okunur; başlık tarayıcıya açılmamışsa (CORS) sunucunun varsayılan adı.
 */
export async function fetchExperimentSheet(): Promise<ExperimentSheet | null> {
  const r = await fetch(`${API_BASE}/api/simulation/experiment-sheet`)
  if (r.status === 404) return null
  if (!r.ok) throw new Error(`experiment-sheet: HTTP ${r.status}`)
  const disposition = r.headers.get('Content-Disposition') ?? ''
  const named = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)
  return { blob: await r.blob(), fileName: named ? decodeURIComponent(named[1]) : 'RobotArm_Deney_Foyu.pdf' }
}
