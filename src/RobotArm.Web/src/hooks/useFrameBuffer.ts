import { useCallback, useEffect, useRef, useState } from 'react'
import type { Frame } from '../types/robotArm'

/**
 * Tampon en çok bu kadar saniyelik kare tutar. Kare aralığı 10 ms ise 6001 kare: grafiklerde son bir dakika görünür.
 * Daha uzun bir koşuda en eski kareler atılır; sayfanın belleği koşu ne kadar uzarsa uzasın büyümez (kılavuz 7.4).
 */
export const BUFFER_SECONDS = 60

/** Bir kare aralığı için tamponun kare sayısı tavanı. */
export function capacityFor(outputIntervalS: number): number {
  const interval = Number.isFinite(outputIntervalS) && outputIntervalS > 0 ? outputIntervalS : 0.01
  return Math.ceil(BUFFER_SECONDS / interval) + 1
}

/**
 * Gelen karelerin tamponu (kılavuz 7.4).
 *
 * Kareler React state'i DEĞİLDİR, useRef'tedir. Sunucu saniyede ~15 yığın gönderir (10 ms'lik karelerle saniyede 100
 * kare). Her yığın state'e yazılsaydı her seferinde bütün sayfa yeniden çizilirdi; dizi her seferinde kopyalansaydı uzun
 * bir koşuda sayfa gittikçe yavaşlardı. Ref'e eklemek çizime yol açmaz. Ayrı bir döngü (requestAnimationFrame, ekranın
 * her yenilenişinden önce) yeni bir şey geldiyse yalnız üç küçük değeri state'e koyar.
 *
 * Bu kanca hiçbir fiziksel büyüklük hesaplamaz: kareleri yalnız saklar.
 */
export function useFrameBuffer() {
  const frames = useRef<Frame[]>([])
  const capacity = useRef(capacityFor(0.01))
  const received = useRef(0)

  const [latest, setLatest] = useState<Frame | null>(null)
  const [frameCount, setFrameCount] = useState(0)
  // Şimdiye dek alınan kare sayısı. Çizimler bunun değişmesini bekler: tampon dolunca frameCount sabit kalır
  // (en eskiler atılır), alınan sayı ise artmaya devam eder.
  const [receivedCount, setReceivedCount] = useState(0)

  /** Bir yığını tamponun sonuna ekler, tavanı aşan en eski kareleri atar. State'e dokunmaz. */
  const append = useCallback((batch: Frame[]) => {
    const buffer = frames.current
    for (const f of batch) buffer.push(f)
    const excess = buffer.length - capacity.current
    if (excess > 0) buffer.splice(0, excess)
    received.current += batch.length
  }, [])

  /** Yeni bir koşudan önce: tamponu boşaltır ve tavanı koşunun kare aralığına göre ayarlar. */
  const reset = useCallback((outputIntervalS: number) => {
    frames.current = []
    capacity.current = capacityFor(outputIntervalS)
    received.current = 0
    setLatest(null)
    setFrameCount(0)
    setReceivedCount(0)
  }, [])

  // Ekranın her yenilenişinde en çok bir kez, ve yalnız yeni bir şey geldiyse state'i günceller.
  useEffect(() => {
    let handle = 0
    let shown = -1
    const tick = () => {
      if (received.current !== shown) {
        shown = received.current
        const buffer = frames.current
        setLatest(buffer.length > 0 ? buffer[buffer.length - 1] : null)
        setFrameCount(buffer.length)
        setReceivedCount(received.current)
      }
      handle = requestAnimationFrame(tick)
    }
    handle = requestAnimationFrame(tick)
    return () => cancelAnimationFrame(handle)
  }, [])

  /** Şimdiye dek alınan kare sayısı, render'ı beklemeden (olay işleyicileri için). */
  const receivedNow = useCallback(() => received.current, [])

  /**
   * Tamponun o anki içeriği. Çizimler bunu receivedCount değişince çağırır; dönen dizi okunur, değiştirilmez. Ref'in
   * kendisi dışarı verilmez: tampona yalnız append ve reset yazar.
   */
  const readFrames = useCallback((): readonly Frame[] => frames.current, [])

  return { readFrames, latest, frameCount, receivedCount, append, reset, receivedNow }
}
