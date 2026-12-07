import { lazy, Suspense, useCallback, useEffect, useRef, useState } from 'react'
import {
  fetchDefaults, fetchExperimentSheet, fetchPlan, isUnreachable, problemsOf, RefusedError, runWhole, ServerError, validate,
} from './api/robotArmApi'
import { useSimulationConnection } from './hooks/useSimulationConnection'
import { useSoundEffects } from './hooks/useSoundEffects'
import { ParameterPanel, type Edit } from './components/params/ParameterPanel'
import { LiveInputs } from './components/params/LiveInputs'
import { ArmPanel } from './components/animation/ArmPanel'
import { Scope } from './components/charts/Scope'
import { Readouts } from './components/Readouts'
import { TopBar } from './components/TopBar'
import { FilePanel } from './components/files/FilePanel'
import { StatusBand, type StatusMessage, type StatusTone } from './components/status/StatusBand'
import { controllerShort, taskName } from './lib/labels'
import type { Frame, PlanInfo, RobotArmParameters, RunInfo } from './types/robotArm'

/** PS-STSMC'nin numarası (types/robotArm.ts: ControllerType 5). */
const PS_STSMC = 5
/** Ayar değişikliğinden sonra sunucuya sormadan önce beklenen süre. */
const ASK_DELAY_MS = 300

const UNREACHABLE = 'Sunucuya ulaşılamıyor (http://localhost:5063). API çalışıyor mu? Başka bir terminalde: '
  + 'dotnet run --project src/RobotArm.Api'

interface Run { id: number; parameters: RobotArmParameters }

// Robot parçaları bölümü (three.js) yalnız açılınca yüklenir: sayfanın ilk açılışı yavaşlamasın.
const PartsView = lazy(() => import('./components/parts/PartsView').then(m => ({ default: m.PartsView })))

const say = (tone: StatusTone) => (text: string): StatusMessage => ({ tone, text })

/** Bir isteğin hatası bantta: ayar sorunları (400) uyarı, sunucunun beklenmeyen hatası (500) hata olarak. */
function refusal(e: unknown): StatusMessage[] {
  if (e instanceof RefusedError) return e.problems.map(say('warning'))
  if (e instanceof ServerError) return e.problems.map(say('error'))
  return [say('warning')(isUnreachable(e) ? UNREACHABLE : String(e))]
}

/** Varsayılanlar ya da föy alınamadıysa yazılacak tek satır. */
function failureText(e: unknown, unreachable: string): string {
  return isUnreachable(e) ? unreachable : problemsOf(e)?.join(' ') ?? String(e)
}

/** Başlat'tan önce gösterilen: ilk kare ve koşunun başında bilinenler (tek karelik POST /run). */
interface Preview { frame: Frame | null; info: RunInfo }

/**
 * Laboratuvarın sayfası. Sayfa yalnız çizer: varsayılanlar, denetim ve her kare sunucudan gelir; sayfada fizik, kontrol
 * ya da integrasyon hesabı yoktur.
 * Akış: ayarlar → (sunucu denetler) → Başlat → kareler hub'dan gelir → kol çizimi ve grafikler güncellenir.
 * Düzen: solda parametre paneli (altında Dosya), ortada canlı girişler, kolun 3B görünümü (köşedeki düğmeyle eski iki 2B
 * görünüş) ve okumalar, sağda grafikler.
 */
export default function App() {
  const sim = useSimulationConnection()
  const [parameters, setParameters] = useState<RobotArmParameters | null>(null)
  const [loadError, setLoadError] = useState<string | null>(null)
  const [problems, setProblems] = useState<StatusMessage[]>([])
  const [preview, setPreview] = useState<Preview | null>(null)
  // Görevin bir turu ve canlı koşunun gerçek süresi: sunucudan (POST /plan), sayfa hesaplamaz.
  const [plan, setPlan] = useState<PlanInfo | null>(null)
  const [run, setRun] = useState<Run | null>(null)
  // Son koşudan beri ayarlar değişti mi: değiştiyse "reddedildi" iletisi artık yeni ayarlar için değildir, gizlenir.
  const [editedSinceRun, setEditedSinceRun] = useState(false)
  const [sheetNote, setSheetNote] = useState<string | null>(null)
  const [sheetBusy, setSheetBusy] = useState(false)
  // "Robot parçaları" bölümü açık mı (sol listedeki satır açar).
  const [partsOpen, setPartsOpen] = useState(false)
  // Sol ayar paneli açık mı (üç çizgili düğme). Seçim tarayıcıda saklanır.
  const [menuOpen, setMenuOpen] = useState(() => {
    try { return localStorage.getItem('robot-kol-menu') !== '0' } catch { return true }
  })
  const setMenu = (open: boolean) => {
    setMenuOpen(open)
    try { localStorage.setItem('robot-kol-menu', open ? '1' : '0') } catch { /* yalnız bu oturumda */ }
  }
  // Panel genişleyip daralınca grafikler (Plotly yalnız pencere boyutunu dinler) yeni genişliğe otursun.
  useEffect(() => {
    const handle = window.setTimeout(() => window.dispatchEvent(new Event('resize')), 330)
    return () => window.clearTimeout(handle)
  }, [menuOpen])

  // Açılışta (ve "Yeniden dene"de) varsayılanlar sunucudan gelir. Sayfanın kendi varsayılanı yoktur.
  const load = useCallback(() => {
    fetchDefaults().then(
      d => {
        setLoadError(null)
        setParameters(d)
      },
      (e: unknown) => setLoadError(failureText(e, UNREACHABLE)),
    )
  }, [])
  useEffect(load, [load])

  // Ayarlar değişince (biraz bekleyerek) sunucu denetler. Geçerliyse kolun başlangıç pozu için tek karelik bir koşu
  // istenir (POST /run, süre = bir kare aralığı): kol ve sahne Başlat'tan önce de görünür. Aynı anda koşunun süresi
  // sorulur (POST /plan: görevin bir turu ve StartSimulation'ın koşacağı süre).
  const asked = useRef(0)
  useEffect(() => {
    if (!parameters) return
    const id = ++asked.current
    const handle = window.setTimeout(() => {
      void (async () => {
        try {
          await validate(parameters)
        } catch (e: unknown) {
          if (id !== asked.current) return
          setProblems(refusal(e))
          setPreview(null)
          setPlan(null)
          return
        }
        const [first, planned] = await Promise.allSettled([
          runWhole({ ...parameters, durationS: parameters.outputIntervalS }),
          fetchPlan(parameters),
        ])
        if (id !== asked.current) return
        const found: StatusMessage[] = []
        if (first.status === 'fulfilled') setPreview({ frame: first.value.frames[0] ?? null, info: first.value.runInfo })
        else { setPreview(null); found.push(...refusal(first.reason)) }
        if (planned.status === 'fulfilled') setPlan(planned.value)
        else { setPlan(null); found.push(...refusal(planned.reason)) }
        setProblems(found.filter((m, i) => found.findIndex(o => o.text === m.text) === i))
      })()
    }, ASK_DELAY_MS)
    return () => window.clearTimeout(handle)
  }, [parameters])

  const edit = (change: Edit) => {
    if (!parameters) return
    const next = structuredClone(parameters)
    change(next)
    setParameters(next)
    setEditedSinceRun(true)
  }

  const busy = sim.status === 'running' || sim.status === 'paused'
  // Sesler (lib/sound; varsayılan kapalı): koşu, bağlantı ve karedeki olaylar.
  useSoundEffects({ status: sim.status, endReason: sim.endReason, connection: sim.connectionState, frame: busy ? sim.latest : null })

  const start = () => {
    if (!parameters) return
    const p = structuredClone(parameters)
    setRun(r => ({ id: (r?.id ?? 0) + 1, parameters: p }))
    setEditedSinceRun(false)
    void sim.start(p)
  }

  // Deney föyü sunucudan iner; sunucuda yoksa (404) "Föy henüz yüklenmedi".
  const downloadSheet = async () => {
    setSheetBusy(true)
    try {
      const sheet = await fetchExperimentSheet()
      if (!sheet) {
        setSheetNote('Föy henüz yüklenmedi.')
        return
      }
      const url = URL.createObjectURL(sheet.blob)
      const a = document.createElement('a')
      a.href = url
      a.download = sheet.fileName
      a.click()
      window.setTimeout(() => URL.revokeObjectURL(url), 1000)
      setSheetNote(null)
    } catch (e: unknown) {
      setSheetNote(failureText(e, 'Sunucuya ulaşılamıyor; föy indirilemedi.'))
    } finally {
      setSheetBusy(false)
    }
  }

  if (!parameters) {
    return (
      <div className="flex h-full items-center justify-center p-6">
        {loadError
          ? <div className="max-w-md rounded-[18px] border border-red-300 dark:border-red-800 bg-red-50 dark:bg-red-950/50 p-5 text-sm text-red-800 dark:text-red-300">
            <p className="mb-3 font-semibold">{loadError}</p>
            <button type="button" onClick={load} className="rounded-full bg-red-100 dark:bg-red-900/50 px-3.5 py-1.5 text-xs font-semibold ring-1 ring-red-400 hover:bg-red-200 dark:hover:bg-red-900">
              Yeniden dene
            </button>
          </div>
          : <p className="text-sm text-[color:var(--c-6e6e73)]">Varsayılanlar sunucudan alınıyor…</p>}
      </div>
    )
  }

  // Koşu karesi varsa o, yoksa başlangıç pozu. Gösterilen ayarlar da koşu varsa koşununkiler.
  const hasRun = sim.frameCount > 0
  const frame = hasRun ? sim.latest : preview?.frame ?? null
  const runInfo = hasRun || busy ? sim.runInfo : preview?.info ?? null
  const shown = (hasRun || busy) && run ? run.parameters : parameters
  const closed = shown.loopMode === 1
  // Gösterilen süre: koşu varsa sunucunun RunStarted'da bildirdiği, yoksa POST /plan'ın söylediği (plan görevinde uzar).
  const durationS = (hasRun || busy) && sim.runInfo ? sim.runInfo.runDurationS : plan?.runDurationS ?? shown.durationS
  const bell = frame?.sceneObjects.find(o => o.type === 15)

  const messages: StatusMessage[] = []
  if (sim.error) messages.push({ tone: 'error', text: sim.error })
  const rejected = sim.status === 'rejected' && sim.endReason !== null && !editedSinceRun
  if (rejected) messages.push({ tone: 'error', text: `Sunucu koşuyu reddetti: ${sim.endReason}` })
  if (sim.status === 'finished' && sim.endReason) messages.push({ tone: 'error', text: `Koşu erken durdu: ${sim.endReason}` })
  // Denetimin sorunları; reddetme iletisi aynı sorunu zaten söylüyorsa bir daha yazılmaz.
  if (!busy) problems.filter(m => !(rejected && sim.endReason?.includes(m.text))).forEach(m => messages.push(m))

  return (
    <div className="flex h-full flex-col">
      <TopBar menuOpen={menuOpen} onMenu={() => setMenu(!menuOpen)}
        subtitle={`4 eklemli kol · ${closed ? `${controllerShort(shown.controller)} · ${taskName(shown.taskKind)}` : 'açık çevrim'}`}
        status={sim.status} endReason={sim.endReason} connection={sim.connectionState} frame={frame}
        durationS={durationS}
        canStart={sim.connectionState === 'connected'}
        onStart={start} onPause={() => void sim.pause()} onResume={() => void sim.resume()} onStop={() => void sim.stop()}
        onSheet={() => void downloadSheet()} sheetBusy={sheetBusy} sheetNote={sheetNote} />

      {/* Bant bağlantının durumunu ve karede NaN/∞ gelen alanı da kendisi yazar. */}
      <StatusBand messages={messages} connection={sim.connectionState} frame={frame} />

      <main className="grid min-h-0 flex-1 grid-cols-1 gap-4 overflow-y-auto overflow-x-hidden p-4 lg:grid-cols-[auto_minmax(0,1fr)_minmax(0,1.1fr)] lg:overflow-hidden">
        <aside className={`reveal flex ${menuOpen ? 'min-h-[420px] lg:w-[316px]' : 'lg:w-16'} min-w-0 flex-col overflow-hidden rounded-[18px] lg:transition-[width] lg:duration-300 lg:ease-[cubic-bezier(0.25,0.1,0.25,1)] border border-[color:var(--hair)] bg-gradient-to-b from-[color:var(--card-from)] to-[color:var(--card-to)] shadow-[0_1px_2px_rgba(0,0,0,0.04),0_8px_24px_rgba(0,0,0,0.06)] lg:min-h-0`}>
          {menuOpen && <div className="whitespace-nowrap px-4 pb-2.5 pt-4 text-[15px] font-semibold tracking-[-0.016em] text-[color:var(--c-1d1d1f)]">Deney ayarları<span className="text-[color:var(--c-86868b)]">. Koşudan önce seçin.</span></div>}
          <div className="min-h-0 flex-1">
            <ParameterPanel parameters={parameters} onEdit={edit} locked={busy} plan={plan}
              file={<FilePanel parameters={parameters} onLoad={setParameters} locked={busy} />}
              collapsed={!menuOpen} onExpand={() => setMenu(true)} onOpenParts={() => setPartsOpen(true)} />
          </div>
        </aside>

        <section className="reveal reveal-2 flex min-h-[520px] min-w-0 flex-col gap-3 lg:min-h-0">
          <LiveInputs key={run?.id ?? 0} running={busy} run={run?.parameters ?? parameters} problems={sim.liveProblems}
            onReference={sim.setReference} onPayload={sim.setPayload} onBell={sim.pressBell}
            bellLit={bell ? bell.stateText === 'yanıyor' : null} />
          <div className="min-h-0 flex-1">
            <ArmPanel frame={frame} runInfo={runInfo} readFrames={sim.readFrames} receivedCount={sim.receivedCount}
              beltSpeedMps={shown.taskSettings.jamPacking.beltSpeedMps} />
          </div>
          <div className="rounded-[18px] border border-[color:var(--hair)] bg-gradient-to-b from-[color:var(--card-from)] to-[color:var(--card-to)] shadow-[0_1px_2px_rgba(0,0,0,0.04),0_8px_24px_rgba(0,0,0,0.06)] p-3">
            <div className="mb-2 flex items-baseline justify-between px-1 text-[11px] text-[color:var(--c-6e6e73)]">
              <span className="text-[13px] font-semibold tracking-[-0.01em] text-[color:var(--c-1d1d1f)]">Karedeki değerler</span>
              <span className="font-mono" data-testid="buffer-count">{sim.frameCount} kare tamponda</span>
            </div>
            <Readouts frame={frame} />
          </div>
        </section>

        <section className="reveal reveal-3 min-h-0 min-w-0 lg:overflow-y-auto lg:pr-1">
          <Scope key={run?.id ?? 0} readFrames={sim.readFrames} receivedCount={sim.receivedCount}
            durationS={durationS}
            showPayload={closed && shown.controller === PS_STSMC} />
        </section>
      </main>

      {partsOpen && (
        <Suspense fallback={null}>
          <PartsView frame={frame} geometry={runInfo?.armGeometry ?? null} onClose={() => setPartsOpen(false)} />
        </Suspense>
      )}
    </div>
  )
}
