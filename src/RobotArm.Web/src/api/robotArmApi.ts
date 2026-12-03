import type { RobotArmParameters, RunResult } from '../types/robotArm'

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
