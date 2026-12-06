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

/**
 * Sunucu isteği yerine getiremedi (500 ya da başka bir hata durumu): sunucunun mesaj listesi. Sunucu beklenmeyen her
 * hatada `["sunucu: beklenmeyen bir hata oluştu (…)."]` gönderir (sözleşme 3); gövde liste değilse tek mesaj
 * `yol: HTTP durum` olur.
 */
export class ServerError extends Error {
  readonly status: number
  readonly problems: string[]

  constructor(status: number, problems: string[]) {
    super(problems.join(' '))
    this.status = status
    this.problems = problems
  }
}

/** Sunucunun mesaj listesi (RefusedError, ServerError) ya da yoksa null. */
export function problemsOf(e: unknown): string[] | null {
  return e instanceof RefusedError || e instanceof ServerError ? e.problems : null
}

/** Başarısız bir cevabın gövdesindeki mesaj listesini okur. */
async function serverError(path: string, r: Response): Promise<ServerError> {
  const body: unknown = await r.json().catch(() => null)
  const problems = Array.isArray(body) && body.length > 0 ? body.map(String) : [`${path}: HTTP ${r.status}`]
  return new ServerError(r.status, problems)
}

/** Varsayılanlar; sayfa bunlardan başlar, kendi varsayılanı yoktur. */
export async function fetchDefaults(): Promise<RobotArmParameters> {
  const r = await fetch(`${API_BASE}/api/simulation/defaults`)
  if (!r.ok) throw await serverError('defaults', r)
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
  // 500 (ve başka her hata): sunucunun mesajları gösterilir, yalnız "HTTP 500" değil.
  if (!r.ok) throw await serverError(path, r)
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
  if (!r.ok) throw await serverError('experiment-sheet', r)
  const disposition = r.headers.get('Content-Disposition') ?? ''
  const named = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)
  return { blob: await r.blob(), fileName: named ? decodeURIComponent(named[1]) : 'RobotArm_Deney_Foyu.pdf' }
}
