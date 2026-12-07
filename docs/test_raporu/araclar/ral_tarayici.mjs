// RAL-TRP 1.0: RAL-TST 2.1 RAL.WT.7 ve RAL.WT.8'in tarayıcı adımları (ve WT.7'ye eklenen RAL.I.18, RAL.I.19 adımları).
//
// Gerçek Api (dotnet run, 5063), gerçek sayfa (npm run dev, 5173) ve Chrome (başsız, 1366×768) açar; Chrome'u DevTools
// protokolüyle (bağımlılıksız; Node'un WebSocket'i) sürer. Sayfanın hub'dan aldığı her mesaj (SignalR JSON, WebSocket
// çerçeveleri) kaydedilir: "bir yığın içinde" gibi ölçümler bu kayıttan, ekranda okunanlar data-testid'li alanlardan.
// İndirilen dosyalar ral_kosu/wt/indirilen/, sonuç ral_kosu/wt/tarayici.json.
//
// Kullanım (depo kökünden; önce dotnet build RobotArm.slnx):  node docs/test_raporu/araclar/ral_tarayici.mjs <geçici klasör>
import { spawn, execSync } from 'node:child_process'
import crypto from 'node:crypto'
import fs from 'node:fs'
import path from 'node:path'
import zlib from 'node:zlib'

const ROOT = path.resolve(import.meta.dirname, '../../..')
const OUT = path.join(ROOT, 'docs/test_raporu/ral_kosu/wt')
const DL = path.join(OUT, 'indirilen')
const TMP = process.argv[2] ?? path.join(OUT, '.chrome')
const CHROME = 'C:/Program Files/Google/Chrome/Application/chrome.exe'
const API = 'http://localhost:5063'
const PAGE = 'http://localhost:5173'
const sleep = ms => new Promise(r => setTimeout(r, ms))
const result = { date: new Date().toISOString(), steps: {}, console: [], requests: [] }
const procs = []

fs.rmSync(DL, { recursive: true, force: true })
fs.mkdirSync(DL, { recursive: true })
for (const f of fs.readdirSync(OUT)) if (f.startsWith('robotarm_parametreler_')) fs.rmSync(path.join(OUT, f))

function start(cmd, args, cwd, name) {
  const p = spawn(cmd, args, { cwd, shell: process.platform === 'win32' && !cmd.endsWith('.exe'), windowsHide: true })
  const log = fs.createWriteStream(path.join(TMP, `${name}.log`))
  p.stdout.pipe(log)
  p.stderr.pipe(log)
  procs.push(p)
  return p
}

function kill(p) {
  try { execSync(`taskkill /PID ${p.pid} /T /F`, { stdio: 'ignore' }) } catch { /* zaten kapanmış */ }
}

async function until(what, f, ms = 30000, every = 100) {
  const end = Date.now() + ms
  for (;;) {
    try { const v = await f(); if (v) return v } catch { /* henüz değil */ }
    if (Date.now() > end) throw new Error(`zaman aşımı: ${what}`)
    await sleep(every)
  }
}

// ------------------------------------------------------------------ DevTools protokolü
class Cdp {
  constructor(url) {
    this.ws = new WebSocket(url)
    this.id = 0
    this.pending = new Map()
    this.listeners = []
    this.ws.onmessage = e => {
      const m = JSON.parse(e.data)
      if (m.id !== undefined) {
        const p = this.pending.get(m.id)
        this.pending.delete(m.id)
        if (m.error) p.reject(new Error(`${p.method}: ${JSON.stringify(m.error)}`))
        else p.resolve(m.result)
      } else for (const l of this.listeners) l(m)
    }
  }
  open() { return new Promise((res, rej) => { this.ws.onopen = res; this.ws.onerror = rej }) }
  send(method, params = {}, sessionId) {
    const id = ++this.id
    this.ws.send(JSON.stringify({ id, method, params, sessionId }))
    return new Promise((resolve, reject) => this.pending.set(id, { resolve, reject, method }))
  }
  on(f) { this.listeners.push(f) }
}

let cdp, sid
const page = (method, params) => cdp.send(method, params, sid)
async function js(expr) {
  const r = await page('Runtime.evaluate', { expression: expr, awaitPromise: true, returnByValue: true })
  if (r.exceptionDetails) throw new Error(`${expr.slice(0, 80)}: ${r.exceptionDetails.exception?.description ?? r.exceptionDetails.text}`)
  return r.result.value
}
const tid = id => `document.querySelector('[data-testid="${id}"]')`
const text = id => js(`(${tid(id)}?.innerText ?? null)`)
const click = id => js(`${tid(id)}.click()`)
const clickButton = label => js(`[...document.querySelectorAll('button')].find(b => b.innerText.includes(${JSON.stringify(label)})).click()`)
const simTime = async () => Number((await text('sim-time')).match(/t = ([\d.]+)/)[1])
// Sayı kutusu (NumberInput): odakla, yaz, odaktan çık (sayfa değeri odaktan çıkınca alır).
const typeInto = (selector, value) => js(`(() => {
  const el = ${selector}
  el.focus()
  Object.getOwnPropertyDescriptor(HTMLInputElement.prototype, 'value').set.call(el, ${JSON.stringify(String(value))})
  el.dispatchEvent(new Event('input', { bubbles: true }))
  el.blur()
  return el.value })()`)
const fieldByLabel = label => `[...document.querySelectorAll('label')].find(l => l.querySelector('span')?.innerText === ${JSON.stringify(label)}).querySelector('input')`

// ------------------------------------------------------------------ hub mesajları ve indirmeler
const hub = []          // {at, dir, target, args}
const downloads = new Map()
let batchCount = 0
function onEvent(m) {
  const p = m.params
  if (m.method === 'Network.webSocketFrameReceived' || m.method === 'Network.webSocketFrameSent') {
    for (const part of p.response.payloadData.split('\x1e')) {
      if (!part) continue
      let msg
      try { msg = JSON.parse(part) } catch { continue }
      if (msg.type !== 1) continue
      const dir = m.method.endsWith('Sent') ? 'out' : 'in'
      if (dir === 'in' && msg.target === 'FrameBatch') batchCount++
      hub.push({ at: Date.now(), ts: p.timestamp, dir, target: msg.target, args: msg.arguments, batch: batchCount })
    }
  } else if (m.method === 'Browser.downloadWillBegin') {
    downloads.set(p.guid, { name: p.suggestedFilename, state: 'started', at: Date.now() })
  } else if (m.method === 'Browser.downloadProgress') {
    const d = downloads.get(p.guid)
    if (d) d.state = p.state
  } else if (m.method === 'Runtime.consoleAPICalled' && (p.type === 'error' || p.type === 'warning')) {
    result.console.push({ type: p.type, text: p.args.map(a => a.value ?? a.description ?? '').join(' ').slice(0, 300) })
  } else if (m.method === 'Runtime.exceptionThrown') {
    result.console.push({ type: 'exception', text: (p.exceptionDetails.exception?.description ?? p.exceptionDetails.text).slice(0, 300) })
  } else if (m.method === 'Log.entryAdded' && p.entry.level === 'error') {
    result.console.push({ type: 'log', text: `${p.entry.text} ${p.entry.url ?? ''}`.slice(0, 300) })
  } else if (m.method === 'Network.requestWillBeSent') {
    const u = new URL(p.request.url)
    if (u.port === '5063') result.requests.push(`${p.request.method} ${u.pathname}`)
  }
}

async function download(action, count = 1, ms = 20000) {
  const before = new Set(downloads.keys())
  await action()
  const done = await until('indirme', () => {
    const fresh = [...downloads.entries()].filter(([k]) => !before.has(k)).map(([, v]) => v)
    return fresh.length >= count && fresh.every(d => d.state === 'completed') ? fresh : null
  }, ms)
  return done.map(d => {
    const file = path.join(DL, d.name)
    const bytes = fs.readFileSync(file)
    return { name: d.name, bytes: bytes.length, sha256: crypto.createHash('sha256').update(bytes).digest('hex'), file }
  })
}

function png(file) {
  const b = fs.readFileSync(file)
  const width = b.readUInt32BE(16), height = b.readUInt32BE(20), depth = b[24], colorType = b[25]
  const idat = []
  for (let o = 8; o < b.length;) {
    const len = b.readUInt32BE(o), type = b.toString('ascii', o + 4, o + 8)
    if (type === 'IDAT') idat.push(b.subarray(o + 8, o + 8 + len))
    o += 12 + len
  }
  const raw = zlib.inflateSync(Buffer.concat(idat))
  const ch = colorType === 6 ? 4 : colorType === 2 ? 3 : null
  const stride = 1 + width * ch
  // İlk satırın ilk pikseli her süzgeçte ham değerdir (solu ve üstü sıfır). Son satırın son pikseli için satırları çöz.
  const rows = []
  let prev = Buffer.alloc(width * ch)
  for (let y = 0; y < height; y++) {
    const f = raw[y * stride], line = Buffer.from(raw.subarray(y * stride + 1, (y + 1) * stride))
    for (let i = 0; i < line.length; i++) {
      const a = i >= ch ? line[i - ch] : 0, up = prev[i], c = i >= ch ? prev[i - ch] : 0
      const pa = Math.abs(up - c), pb = Math.abs(a - c), pc = Math.abs(a + up - 2 * c)
      const pred = f === 1 ? a : f === 2 ? up : f === 3 ? (a + up) >> 1 : f === 4 ? (pa <= pb && pa <= pc ? a : pb <= pc ? up : c) : 0
      line[i] = (line[i] + pred) & 255
    }
    rows.push(line)
    prev = line
  }
  const px = (x, y) => [...rows[y].subarray(x * ch, x * ch + 3)]
  return { width, height, depth, colorType, corners: [px(0, 0), px(width - 1, 0), px(0, height - 1), px(width - 1, height - 1)] }
}

const status = () => text('run-status')
async function waitStatus(prefix, ms = 60000) { return until(`durum ${prefix}`, async () => ((await status()) ?? '').startsWith(prefix), ms) }
async function loadFile(name, params) {
  const file = path.join(OUT, name)
  fs.writeFileSync(file, `${JSON.stringify(params, null, 2)}\n`)
  const { root } = await page('DOM.getDocument', {})
  const { nodeId } = await page('DOM.querySelector', { nodeId: root.nodeId, selector: '[data-testid="file-input"]' })
  await page('DOM.setFileInputFiles', { nodeId, files: [file] })
  return until('dosya notu', async () => {
    const t = await text('file-note')
    return t && !t.includes('denetletiliyor') ? t : null
  }, 15000)
}
const framesOf = (from, to = Infinity) => hub.filter(h => h.dir === 'in' && h.target === 'FrameBatch' && h.at >= from && h.at <= to).flatMap(h => h.args[0])
const lastOut = target => hub.filter(h => h.dir === 'out' && h.target === target).at(-1)
const firstBatchAfter = (sent, pred) => hub.find(h => h.dir === 'in' && h.target === 'FrameBatch' && h.at >= sent.at && h.args[0].some(pred))
async function openPage() {
  await page('Page.navigate', { url: PAGE })
  await until('sayfa bağlandı', async () => (await text('connection'))?.includes('sunucuya bağlı')
    && await js(`!${tid('start')}.disabled`), 30000)
}

async function main() {
  fs.mkdirSync(TMP, { recursive: true })
  const defaults = async () => (await fetch(`${API}/api/simulation/defaults`)).json()
  let api = start('dotnet', ['run', '--no-build', '--project', 'src/RobotArm.Api', '--urls', API], ROOT, 'api')
  start('npm', ['run', 'dev', '--', '--port', '5173', '--strictPort'], path.join(ROOT, 'src/RobotArm.Web'), 'vite')
  start(CHROME, ['--headless=new', '--remote-debugging-port=9333', `--user-data-dir=${path.join(TMP, 'profil')}`,
    '--window-size=1366,768', '--no-first-run', '--no-default-browser-check', 'about:blank'], ROOT, 'chrome')
  await until('Api', async () => (await fetch(`${API}/api/simulation/defaults`)).ok, 60000, 500)
  await until('Vite', async () => (await fetch(PAGE)).ok, 60000, 500)
  const version = await until('Chrome', async () => (await fetch('http://127.0.0.1:9333/json/version')).json(), 30000, 300)
  result.browser = version.Browser
  cdp = new Cdp(version.webSocketDebuggerUrl)
  await cdp.open()
  cdp.on(onEvent)
  const targets = (await cdp.send('Target.getTargets')).targetInfos
  const target = targets.find(t => t.type === 'page')
  sid = (await cdp.send('Target.attachToTarget', { targetId: target.targetId, flatten: true })).sessionId
  await cdp.send('Browser.setDownloadBehavior', { behavior: 'allow', downloadPath: DL, eventsEnabled: true })
  for (const d of ['Page', 'Runtime', 'Network', 'Log', 'DOM']) await page(`${d}.enable`, {})
  // Başsız pencerenin odağı yoktur: odak/odaktan çıkma olayları (sayı kutusu değeri onBlur'da alır) ancak bununla gelir.
  await page('Emulation.setFocusEmulationEnabled', { enabled: true })
  await page('Emulation.setDeviceMetricsOverride', { width: 1366, height: 768, deviceScaleFactor: 1, mobile: false })
  await openPage()
  result.opened = { status: await status(), connection: await text('connection'),
    scroll: await js('[document.documentElement.scrollWidth, document.documentElement.clientWidth]') }
  const base = await defaults()

  // ---------------------------------------------------------------- WT.7 adım 7 (RAL.I.19): deney föyü, tek tık
  {
    const files = await download(() => click('sheet'))
    const ref = fs.readFileSync(path.join(ROOT, 'docs/deney_foyu/deney_foyu.pdf'))
    const got = fs.readFileSync(files[0].file)
    result.steps['WT.7.7'] = { clicks: 1, file: files[0].name, bytes: files[0].bytes, sha256: files[0].sha256,
      pdf_magic: got.subarray(0, 5).toString('ascii'), same_as_docs: got.equals(ref), sheet_note: await text('sheet-note') }
  }

  // ---------------------------------------------------------------- WT.8 adım 1: kaydet, sayfayı yenile, yükle, koş
  {
    const a = { ...structuredClone(base), payloadKg: 0.2, durationS: 3, controller: 5 }
    a.reference = { ...a.reference, targetQRad: [0.4, -0.3, 0.3, 0.6] }
    const noteA = await loadFile('wt8_A.json', a)
    const runA0 = Date.now()
    await click('start')
    await waitStatus('Bitti')
    const framesA = framesOf(runA0)
    const [saved] = await download(() => click('file-save'))
    await page('Page.reload', {})
    await until('yenilenen sayfa bağlandı', async () => (await text('connection'))?.includes('sunucuya bağlı')
      && await js(`!${tid('start')}.disabled`), 30000)
    const noteB = await loadFile(saved.name, JSON.parse(fs.readFileSync(saved.file, 'utf8')))
    const runB0 = Date.now()
    await click('start')
    await waitStatus('Bitti')
    const framesB = framesOf(runB0)
    const savedJson = JSON.parse(fs.readFileSync(saved.file, 'utf8'))
    const { fileFormat, fileVersion, savedAt, ...savedParams } = savedJson
    const serverA = await (await fetch(`${API}/api/simulation/validate`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify(a) })).json()
    const diff = framesA.length === framesB.length ? framesA.filter((f, i) => JSON.stringify(f) !== JSON.stringify(framesB[i])).length : null
    result.steps['WT.8.1'] = { note_A: noteA, saved_file: saved.name, file_header: { fileFormat, fileVersion, savedAt },
      saved_equals_server_read_of_A: JSON.stringify(savedParams) === JSON.stringify(serverA),
      payload_saved: savedParams.payloadKg, target_saved: savedParams.reference.targetQRad, note_B: noteB,
      frames_A: framesA.length, frames_B: framesB.length, frames_differing: diff,
      last_t: [framesA.at(-1)?.tS, framesB.at(-1)?.tS], last_q_A: framesA.at(-1)?.qRad, last_q_B: framesB.at(-1)?.qRad }

    // ---------------------------------------------------------------- WT.8 adım 2: elle 3 kg
    const edited = { ...savedJson, payloadKg: 3 }
    const before = hub.length
    const note3 = await loadFile('wt8_3kg.json', edited)
    result.steps['WT.8.2'] = { note: note3, run_started: hub.slice(before).some(h => h.target === 'RunStarted') }
  }

  // ---------------------------------------------------------------- WT.8 adım 3: geçersiz set ve Başlat
  {
    await clickButton('Çözücü')
    const typed = await typeInto(fieldByLabel('Süre'), -1)
    await sleep(1500)
    const shown = await js(`${fieldByLabel('Süre')}.value`)
    const bandBefore = await text('status-band')
    const from = Date.now()
    await click('start')
    await until('ret', async () => !['Hazır'].includes(await status()), 6000).catch(() => null)
    await sleep(1500)
    result.steps['WT.8.3'] = { field: 'Süre = -1 s (Çözücü sekmesi)', typed, shown, band_before_start: bandBefore,
      start_enabled: await js(`!${tid('start')}.disabled`), status: await status(), band: await text('status-band'),
      sent: hub.filter(h => h.at >= from && h.dir === 'out').map(h => h.target),
      frames_after_start: framesOf(from).length, run_started: hub.some(h => h.at >= from && h.target === 'RunStarted'),
      errors: hub.filter(h => h.at >= from && h.target === 'SimulationError').map(h => h.args[0]) }
    await openPage()
  }

  // ---------------------------------------------------------------- WT.7 adım 1 ve 2: A→B, PS-STSMC, duraklat, devam, yük, durdur
  {
    const ab = { ...structuredClone(base), taskKind: 4, controller: 5, loopMode: 1 }
    const note = await loadFile('wt7_ab.json', ab)
    const t0 = Date.now()
    await click('start')
    await waitStatus('Koşuyor', 10000)
    await until('t > 0,5 s', async () => (await simTime()) > 0.5, 20000)
    // Canlı yük: 0,2 kg (blok tutulmadan önce; tutulan blok da karedeki yüke eklenir)
    const payloadBefore = framesOf(t0).at(-1).payloadKg
    await typeInto(`${tid('live-inputs')}.querySelector('input')`, '0.2')
    await click('send-payload')
    const sentPayload = await until('SetPayload', () => lastOut('SetPayload'), 3000)
    const shownPayload = await until('yük karede', () => firstBatchAfter(sentPayload, f => f.payloadKg !== payloadBefore), 5000)
    const payloadFrame = shownPayload.args[0].find(f => f.payloadKg !== payloadBefore)
    const payloadAfter = payloadFrame.payloadKg
    const payloadPhase = payloadFrame.taskPhase
    await until('t > 3 s', async () => (await simTime()) > 3, 20000)
    const growing = []
    for (let k = 0; k < 3; k++) {
      growing.push({ t: await simTime(), buffer: await text('buffer-count'), phase: framesOf(t0).at(-1)?.taskPhase })
      await sleep(500)
    }
    const view = await js(`(() => { const v = document.querySelector('[data-testid="arm-3d"] svg, [data-testid="arm-3d"]');
      return v ? { fps: v.getAttribute('data-fps'), elements: v.getAttribute('data-elements') } : null })()`)
    // Duraklat
    const pausedAtBatch = batchCount
    const tp = Date.now()
    await clickButton('Duraklat')
    await waitStatus('Duraklatıldı', 3000)
    const tPause1 = await simTime()
    await sleep(2000)
    const tPause2 = await simTime()
    const batchesDuringPause = hub.filter(h => h.dir === 'in' && h.target === 'FrameBatch' && h.at > tp + 150 && h.at <= Date.now()).length
    const statusPaused = await status()
    await clickButton('Devam')
    await waitStatus('Koşuyor', 3000)
    await sleep(1000)
    const tResume = await simTime()
    await sleep(1500)
    // Durdur
    const stopAt = Date.now()
    await clickButton('Durdur')
    await waitStatus('Bitti', 3000)
    await sleep(1500)
    result.steps['WT.7.1'] = { note, growing, view, batches_before_pause: pausedAtBatch, t_paused: [tPause1, tPause2],
      status_paused: statusPaused, batches_during_pause: batchesDuringPause, t_one_s_after_resume: tResume,
      status_after_stop: await status(), messages_after_stop: hub.filter(h => h.dir === 'in' && h.at > stopAt + 300).map(h => h.target),
      phases: [...new Set(framesOf(t0).map(f => f.taskPhase))] }
    result.steps['WT.7.2'] = { payload: { sent: sentPayload.args, before_kg: payloadBefore, after_kg: payloadAfter, phase: payloadPhase, sent_after_batch: sentPayload.batch, shown_in_batch: shownPayload.batch, delay_ms: Math.round((shownPayload.ts - sentPayload.ts) * 1000),
      batches_later: shownPayload.batch - sentPayload.batch } }

    // ---------------------------------------------------------------- WT.7 adım 6 (RAL.I.18): her grafik PNG
    const buttons = await js(`[...document.querySelectorAll('button[data-png]')].map(b => b.getAttribute('data-png'))`)
    const pngs = []
    for (const b of buttons) {
      const [f] = await download(() => js(`document.querySelector('button[data-png="${b}"]').click()`), 1, 30000)
      pngs.push({ chart: b, name: f.name, ...png(f.file) })
    }
    result.steps['WT.7.6'] = { charts: buttons.length, pngs }
  }

  // ---------------------------------------------------------------- WT.7 adım 2: canlı referans (beşinci derece)
  {
    const r = { ...structuredClone(base), durationS: 12 }
    await loadFile('wt7_ref.json', r)
    const t0 = Date.now()
    await click('start')
    await until('t > 3 s', async () => (await simTime()) > 3, 20000)
    // Yük, beş kez (blok yok: karedeki yük doğrudan canlı yüktür). Her deneme: gönderildiğinde kaç yığın gelmişti, değişiklik
    // kaçıncı yığında göründü, gönderme ile o yığının gelişi arası (tarayıcının zaman damgaları), o yığının önceki yığında
    // görünmediği ve değişikliğin yığının ilk karesinde olup olmadığı.
    const trials = []
    const payloadInput = `[...${tid('live-inputs')}.querySelectorAll('input')].at(-1)`
    for (const kg of [0.2, 0.1, 0.25, 0.05, 0.15]) {
      await typeInto(payloadInput, String(kg))
      await click('send-payload')
      const sent = await until('SetPayload', () => { const h = lastOut('SetPayload'); return h && h.args[0] === kg && h }, 3000)
      const shown = await until('yük karede', () => firstBatchAfter(sent, f => Math.abs(f.payloadKg - kg) < 1e-12), 5000)
      const k = shown.args[0].findIndex(f => Math.abs(f.payloadKg - kg) < 1e-12)
      // Gönderimden sonra gelen ama değişikliği taşımayan yığınlar: gönderimden kaç ms sonra geldiler (yoldaydılar mı).
      const missed = hub.filter(h => h.dir === 'in' && h.target === 'FrameBatch' && h.batch > sent.batch && h.batch < shown.batch)
        .map(h => ({ batch: h.batch, after_send_ms: Math.round((h.ts - sent.ts) * 1000), first_t_s: h.args[0][0].tS }))
      trials.push({ kg, missed, sent_after_batch: sent.batch, shown_in_batch: shown.batch, batches_later: shown.batch - sent.batch,
        delay_ms: Math.round((shown.ts - sent.ts) * 1000), index_in_batch: k, t_first_frame_s: shown.args[0][k].tS })
      await sleep(400)
    }
    result.steps['WT.7.2'].payload_trials = trials
    const before = framesOf(t0).at(-1).qRefRad
    await typeInto(`${tid('live-inputs')}.querySelector('input')`, '20')
    await click('send-reference')
    const sent = await until('SetReference', () => lastOut('SetReference'), 3000)
    const shown = await until('referans karede', () => firstBatchAfter(sent, f => Math.abs(f.qRefRad[0] - before[0]) > 1e-6), 5000)
    await waitStatus('Bitti', 15000)
    result.steps['WT.7.2'].reference = { q1_ref_before_rad: before[0], sent: sent.args, sent_after_batch: sent.batch,
      shown_in_batch: shown.batch, batches_later: shown.batch - sent.batch, delay_ms: Math.round((shown.ts - sent.ts) * 1000), final_q1_ref_rad: framesOf(t0).at(-1).qRefRad[0] }
  }

  // ---------------------------------------------------------------- WT.7 adım 2: kapı görevinde zil
  {
    const d = { ...structuredClone(base), taskKind: 11, controller: 5, loopMode: 1 }
    await loadFile('wt7_kapi.json', d)
    const t0 = Date.now()
    await click('start')
    const bellOf = f => f.sceneObjects.find(o => o.type === 15)?.stateText ?? null
    await until('t > 1 s', async () => (await simTime()) > 1, 20000)
    // Zil koşu başında kendiliğinden yanabilir (ilk müşteri); sönük olduğu bir anda basılır.
    // Zile basış kol beklerken sayılır (düğmenin açıklaması): kol beklerken ve zil sönükken basılır.
    await until('kol bekliyor, zil sönük', () => { const f = framesOf(t0).at(-1); return bellOf(f) === 'sönük' && f.taskPhase.includes('bekliyor') }, 60000)
    const before = bellOf(framesOf(t0).at(-1))
    const phaseAtPress = framesOf(t0).at(-1).taskPhase
    const tAtPress = framesOf(t0).at(-1).tS
    await click('press-bell')
    const sent = await until('PressBell', () => lastOut('PressBell'), 3000)
    const shown = await until('zil karede', () => firstBatchAfter(sent, f => bellOf(f) !== before), 5000).catch(() => null)
    await sleep(1500)
    result.steps['WT.7.2'].bell = { before, phase_at_press: phaseAtPress, t_at_press_s: tAtPress, delay_ms: shown ? Math.round((shown.ts - sent.ts) * 1000) : null, sent_after_batch: sent.batch, shown_in_batch: shown?.batch ?? null,
      batches_later: shown ? shown.batch - sent.batch : null,
      phases_after: [...new Set(framesOf(sent.at).map(f => f.taskPhase))], after: shown ? bellOf(shown.args[0].find(f => bellOf(f) !== before)) : null,
      bell_lit_text: await text('bell-lit'), live_problems: await text('live-problems') }
    await clickButton('Durdur')
    await waitStatus('Bitti', 5000)
  }

  // ---------------------------------------------------------------- WT.8 adım 4: Api durunca Başlat
  {
    kill(api)
    await until('Api kapandı', async () => { try { await fetch(`${API}/api/simulation/defaults`); return false } catch { return true } }, 15000)
    await sleep(1500)
    await js(`${tid('start')}.disabled ? null : ${tid('start')}.click()`)
    await sleep(4000)
    result.steps['WT.8.4'] = { start_enabled: await js(`!${tid('start')}.disabled`), status: await status(),
      connection: await text('connection'), band: await text('status-band') }
  }
  result.console_errors = result.console.length
  result.requests = [...new Set(result.requests)]
}

try {
  await main()
} catch (e) {
  result.error = String(e?.stack ?? e)
  process.exitCode = 1
} finally {
  fs.writeFileSync(path.join(OUT, 'tarayici.json'), JSON.stringify(result, null, 1))
  for (const p of procs) kill(p)
  // Chrome'un indirme klasörüne bıraktığı yarım kalmış iç dosyalar (downloads.htm*.crdownload): ölçülen dosya değiller.
  for (const f of fs.readdirSync(DL)) if (f.startsWith('downloads.htm')) fs.rmSync(path.join(DL, f), { force: true })
  console.log(JSON.stringify(result, null, 1).slice(0, 6000))
}
