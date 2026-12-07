import { useEffect, useRef } from 'react'
import type { ConnectionState, RunStatus } from './useSimulationConnection'
import type { Frame } from '../types/robotArm'
import { sfx } from '../lib/sound'

// Sayfadaki olayları seslere bağlar: koşunun durumu, bağlantı ve karedeki olaylar (çarpışma, zil, basket, kavanoz,
// kule, tutucu). Yalnız dinler, hiçbir şeyi değiştirmez. Ses kapalıyken sfx hiçbir şey çalmaz.

interface Args {
  status: RunStatus
  endReason: string | null
  connection: ConnectionState
  /** Koşunun son karesi; koşu yokken null (başlangıç pozu ses çıkarmaz). */
  frame: Frame | null
}

/** Bir karede seslerin baktığı durum. */
interface Seen {
  t: number
  collision: boolean
  bell: boolean
  ball: '' | 'basket' | 'miss'
  jars: number
  stacked: number
  toppled: boolean
  /** tutucu sesinin en son çaldığı açıklık */
  grip: number
}

function seen(f: Frame): Seen {
  const text = f.sceneText ?? ''
  const jars = /(\d+)\s*\/\s*\d+\s*kavanoz/.exec(text)
  return {
    t: f.tS,
    collision: f.collision !== null,
    bell: f.sceneObjects.some(o => o.type === 15 && o.stateText === 'yanıyor'),
    ball: text.includes('Basket!') ? 'basket' : text.includes('Kaçtı') ? 'miss' : '',
    jars: jars ? Number(jars[1]) : 0,
    stacked: f.stackInfo?.stacked ?? 0,
    toppled: f.stackInfo?.toppledBlock != null,
    grip: f.gripperOpening,
  }
}

export function useSoundEffects({ status, endReason, connection, frame }: Args) {
  // Düğme tıkları: sayfadaki bütün düğmeler için tek dinleyici.
  useEffect(() => {
    const onDown = (e: PointerEvent) => {
      const button = e.target instanceof Element ? e.target.closest('button') : null
      if (button && !button.disabled) sfx.click()
    }
    document.addEventListener('pointerdown', onDown, true)
    return () => document.removeEventListener('pointerdown', onDown, true)
  }, [])

  // Koşunun durumu.
  const prevStatus = useRef(status)
  useEffect(() => {
    const prev = prevStatus.current
    prevStatus.current = status
    if (prev === status) return
    if (status === 'running') {
      if (prev === 'paused') sfx.resume()
      else sfx.start()
    } else if (status === 'paused') sfx.pause()
    else if (status === 'stopped') sfx.stop()
    else if (status === 'finished') {
      if (endReason) sfx.error()
      else sfx.finished()
    } else if (status === 'rejected' || status === 'error') sfx.error()
  }, [status, endReason])

  // Sunucu bağlantısı (açılıştaki ilk bağlanma ses çıkarmaz).
  const prevConnection = useRef(connection)
  useEffect(() => {
    const prev = prevConnection.current
    prevConnection.current = connection
    if (prev === connection) return
    if (prev === 'connected' && (connection === 'disconnected' || connection === 'reconnecting')) sfx.disconnected()
    else if (connection === 'connected' && (prev === 'disconnected' || prev === 'reconnecting')) sfx.reconnected()
  }, [connection])

  // Karedeki olaylar.
  const last = useRef<Seen | null>(null)
  useEffect(() => {
    if (!frame) {
      last.current = null
      return
    }
    const cur = seen(frame)
    const p = last.current
    // Yeni koşunun ilk karesi (zaman geri gitti): yalnız kaydedilir, eski koşuyla karşılaştırılmaz.
    if (!p || frame.tS < p.t) {
      last.current = cur
      return
    }
    if (cur.collision && !p.collision) sfx.collision()
    if (cur.bell && !p.bell) sfx.doorbell()
    if (cur.ball !== p.ball && cur.ball === 'basket') sfx.basket()
    if (cur.ball !== p.ball && cur.ball === 'miss') sfx.miss()
    if (cur.jars > p.jars) sfx.clink()
    if (cur.stacked > p.stacked) sfx.clack()
    if (cur.toppled && !p.toppled) sfx.topple()
    if (Math.abs(cur.grip - p.grip) > 0.5) sfx.gripper(cur.grip > p.grip)
    else cur.grip = p.grip
    last.current = cur
  }, [frame])
}
