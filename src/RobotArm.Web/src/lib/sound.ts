import { useSyncExternalStore } from 'react'

// Sayfanın sesleri. Ses dosyası yok: her ses tarayıcının ses motorunda (Web Audio) o an üretilir.
// Sesler yalnız sayfada çalar; simülasyona ve sunucuya dokunmaz. Varsayılan kapalı; seçim tarayıcıda saklanır.

const KEY = 'robot-kol-ses'

let enabled = (() => {
  try { return localStorage.getItem(KEY) === '1' } catch { return false }
})()
const listeners = new Set<() => void>()

let ctx: AudioContext | null = null
let out: GainNode | null = null
let noiseBuffer: AudioBuffer | null = null

/** Ses motoru; ses kapalıysa ya da tarayıcı desteklemiyorsa null. İlk çağrıda kurulur (kullanıcı tıklamasından sonra). */
function audio(): { c: AudioContext; out: GainNode } | null {
  if (!enabled) return null
  if (!ctx || !out) {
    const AC = window.AudioContext
      ?? (window as unknown as { webkitAudioContext?: typeof AudioContext }).webkitAudioContext
    if (!AC) return null
    ctx = new AC()
    // Ana ses seviyesi ve sınırlayıcı: üst üste gelen sesler patlamasın.
    const limiter = ctx.createDynamicsCompressor()
    limiter.threshold.value = -16
    limiter.ratio.value = 4
    out = ctx.createGain()
    out.gain.value = 0.7
    out.connect(limiter)
    limiter.connect(ctx.destination)
  }
  if (ctx.state === 'suspended') void ctx.resume()
  return { c: ctx, out }
}

interface ToneOptions {
  type?: OscillatorType
  /** en yüksek ses seviyesi (0–1) */
  gain?: number
  /** yükselme süresi, s */
  attack?: number
  /** sesin süresi sonunda varacağı frekans (kayma) */
  glideTo?: number
  /** kaç saniye sonra başlasın */
  delay?: number
  /** temel frekansın katları: çan gibi tınılar için üst sesler */
  partials?: number[]
}

/** Tek bir nota: yumuşak başlar, üstel olarak söner. */
function tone(freq: number, dur: number, o: ToneOptions = {}) {
  const a = audio()
  if (!a) return
  const { c } = a
  const t0 = c.currentTime + (o.delay ?? 0)
  const env = c.createGain()
  env.gain.setValueAtTime(0.0001, t0)
  env.gain.exponentialRampToValueAtTime(o.gain ?? 0.15, t0 + (o.attack ?? 0.006))
  env.gain.exponentialRampToValueAtTime(0.0001, t0 + dur)
  env.connect(a.out)
  ;(o.partials ?? [1]).forEach((mult, i) => {
    const osc = c.createOscillator()
    osc.type = o.type ?? 'sine'
    osc.frequency.setValueAtTime(freq * mult, t0)
    if (o.glideTo) osc.frequency.exponentialRampToValueAtTime(o.glideTo * mult, t0 + dur)
    const level = c.createGain()
    level.gain.value = i === 0 ? 1 : 0.4 / (i + 1)
    osc.connect(level)
    level.connect(env)
    osc.start(t0)
    osc.stop(t0 + dur + 0.05)
  })
}

interface NoiseOptions {
  /** süzgecin frekansı, Hz */
  freq: number
  q?: number
  gain?: number
  delay?: number
  filter?: BiquadFilterType
  /** süzgecin ses sonunda varacağı frekans (ör. "vınn" süpürmesi) */
  sweepTo?: number
  attack?: number
}

/** Süzülmüş gürültü: tık, tak, hışırtı, çarpma. */
function noise(dur: number, o: NoiseOptions) {
  const a = audio()
  if (!a) return
  const { c } = a
  if (!noiseBuffer) {
    noiseBuffer = c.createBuffer(1, c.sampleRate, c.sampleRate)
    const d = noiseBuffer.getChannelData(0)
    for (let i = 0; i < d.length; i++) d[i] = Math.random() * 2 - 1
  }
  const t0 = c.currentTime + (o.delay ?? 0)
  const src = c.createBufferSource()
  src.buffer = noiseBuffer
  const f = c.createBiquadFilter()
  f.type = o.filter ?? 'bandpass'
  f.frequency.setValueAtTime(o.freq, t0)
  if (o.sweepTo) f.frequency.exponentialRampToValueAtTime(o.sweepTo, t0 + dur)
  f.Q.value = o.q ?? 1
  const env = c.createGain()
  env.gain.setValueAtTime(0.0001, t0)
  env.gain.exponentialRampToValueAtTime(o.gain ?? 0.2, t0 + (o.attack ?? 0.003))
  env.gain.exponentialRampToValueAtTime(0.0001, t0 + dur)
  src.connect(f)
  f.connect(env)
  env.connect(a.out)
  src.start(t0, Math.random() * 0.4)
  src.stop(t0 + dur + 0.05)
}

/** Çan tınısı (zil, "tamamlandı"): temel ses + üst sesler. */
const BELL = [1, 2.0, 3.01, 4.2]

/** Bütün sesler. Ses kapalıyken hiçbiri bir şey yapmaz. */
export const sfx = {
  /** Düğmeye basma: Apple tarzı kısa, yumuşak tık. */
  click() {
    tone(1500, 0.035, { gain: 0.05, glideTo: 1100 })
    noise(0.02, { freq: 4500, q: 0.8, gain: 0.04, filter: 'highpass' })
  },
  /** Gündüz/gece geçişi: gündüze yükselen, geceye alçalan iki yumuşak nota. */
  theme(dark: boolean) {
    const [a, b] = dark ? [784, 523] : [523, 784]
    tone(a, 0.25, { gain: 0.07, partials: [1, 2] })
    tone(b, 0.35, { gain: 0.07, partials: [1, 2], delay: 0.08 })
  },
  /** Ses açıldı. */
  enabled() {
    tone(660, 0.18, { gain: 0.08 })
    tone(990, 0.3, { gain: 0.08, delay: 0.09 })
  },
  /** Koşu başladı: yükselen üç nota (do–mi–sol). */
  start() {
    ;[523.25, 659.25, 783.99].forEach((f, i) => tone(f, 0.35, { gain: 0.1, partials: [1, 2], delay: i * 0.08 }))
  },
  pause() {
    tone(659.25, 0.18, { gain: 0.08 })
    tone(523.25, 0.25, { gain: 0.08, delay: 0.1 })
  },
  resume() {
    tone(523.25, 0.18, { gain: 0.08 })
    tone(659.25, 0.25, { gain: 0.08, delay: 0.1 })
  },
  /** Kullanıcı durdurdu: alçalan iki nota. */
  stop() {
    tone(783.99, 0.2, { gain: 0.09, partials: [1, 2] })
    tone(392, 0.4, { gain: 0.09, partials: [1, 2], delay: 0.12 })
  },
  /** Koşu süresi doldu: çan tınılı "tamamlandı" akoru. */
  finished() {
    ;[523.25, 659.25, 783.99, 1046.5].forEach((f, i) => tone(f, 1.1, { gain: 0.07, partials: BELL, delay: i * 0.09 }))
  },
  /** Ret, hata, koşu erken durdu: alçak, iki vuruşlu uyarı. */
  error() {
    tone(220, 0.22, { type: 'triangle', gain: 0.16 })
    tone(174.6, 0.35, { type: 'triangle', gain: 0.16, delay: 0.2 })
  },
  /** Çarpışma: tok bir darbe ve kısa vızıltı. */
  collision() {
    noise(0.25, { freq: 180, q: 0.7, gain: 0.35, filter: 'lowpass' })
    tone(110, 0.3, { type: 'sawtooth', gain: 0.07, glideTo: 70 })
  },
  /** Sunucu bağlantısı koptu: aşağı kayan ses. */
  disconnected() {
    tone(660, 0.6, { gain: 0.1, glideTo: 220, type: 'triangle' })
  },
  /** Bağlantı geri geldi. */
  reconnected() {
    tone(440, 0.15, { gain: 0.08 })
    tone(880, 0.3, { gain: 0.08, delay: 0.1 })
  },
  /** Restoran kapısı: zile basıldı, "ding-dong". */
  doorbell() {
    tone(659.25, 1.2, { gain: 0.16, partials: BELL })
    tone(523.25, 1.6, { gain: 0.16, partials: BELL, delay: 0.45 })
  },
  /** Basket: filenin hışırtısı ve sevinçli bir çan. */
  basket() {
    noise(0.35, { freq: 3000, sweepTo: 900, q: 0.9, gain: 0.18, attack: 0.04 })
    ;[783.99, 1046.5, 1318.5].forEach((f, i) => tone(f, 0.6, { gain: 0.08, partials: BELL, delay: 0.2 + i * 0.07 }))
  },
  /** Top kaçtı: boğuk "bonk". */
  miss() {
    tone(196, 0.3, { gain: 0.12, glideTo: 150, type: 'triangle' })
  },
  /** Kavanoz koliye yerleşti: cam tıngırtısı. */
  clink() {
    tone(2400, 0.25, { gain: 0.06, partials: [1, 1.5, 2.7] })
  },
  /** Blok kuleye oturdu: ahşap "tak". */
  clack() {
    noise(0.05, { freq: 1300, q: 2, gain: 0.22 })
    tone(320, 0.08, { type: 'triangle', gain: 0.1 })
  },
  /** Kule devrildi: art arda takırtılar. */
  topple() {
    ;[0, 0.09, 0.16, 0.27, 0.33].forEach((d, i) =>
      noise(0.07, { freq: 900 + i * 180, q: 2, gain: 0.2 - i * 0.025, delay: d }))
    tone(140, 0.4, { type: 'triangle', gain: 0.08, delay: 0.05 })
  },
  /** Tutucu açılıp kapanıyor: kısa servo vızıltısı (açılırken yükselen, kapanırken alçalan). */
  gripper(opening: boolean) {
    tone(opening ? 260 : 380, 0.2, { type: 'sawtooth', gain: 0.025, glideTo: opening ? 380 : 260 })
  },
}

// ---------- Aç / kapat ----------

export function setSoundEnabled(on: boolean) {
  if (on === enabled) return
  enabled = on
  try { localStorage.setItem(KEY, on ? '1' : '0') } catch { /* saklanamazsa yalnız bu oturumda */ }
  if (on) sfx.enabled()
  listeners.forEach(l => l())
}

const subscribe = (cb: () => void) => {
  listeners.add(cb)
  return () => { listeners.delete(cb) }
}

export function useSoundEnabled(): boolean {
  return useSyncExternalStore(subscribe, () => enabled)
}
