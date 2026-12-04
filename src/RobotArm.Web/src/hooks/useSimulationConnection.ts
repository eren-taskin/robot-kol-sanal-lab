import { useCallback, useEffect, useRef, useState } from 'react'
import * as signalR from '@microsoft/signalr'
import { API_BASE } from '../api/robotArmApi'
import type { Frame, ReferenceSettings, RobotArmParameters, RunInfo, TaskKind } from '../types/robotArm'
import { useFrameBuffer } from './useFrameBuffer'

/**
 * Koşunun durumu, sayfanın gözünden.
 * - finished: süre doldu (SimulationComplete) ya da koşu erken durdu (SimulationError, kareler geldikten sonra:
 *   eklem sınırı, zemin, sayısal patlama). Nedeni `endReason`'dadır.
 * - rejected: sunucu Başlat'ı reddetti (SimulationError, hiç kare gelmeden).
 * - stopped: kullanıcı durdurdu.
 * - error: bağlantı koptu ya da bir çağrı başarısız oldu.
 */
export type RunStatus = 'idle' | 'running' | 'paused' | 'finished' | 'stopped' | 'rejected' | 'error'
export type ConnectionState = 'connecting' | 'connected' | 'reconnecting' | 'disconnected'

/** İlk bağlantı kurulamazsa (API henüz açılmamışsa) bu kadar beklenip yeniden denenir. */
const RETRY_MS = 3000

/** Kopan bağlantı için bekleme: 0, 1, 2, 4, 8 s, sonra hep 10 s. null dönmediği için denemeler hiç bitmez. */
const reconnectPolicy: signalR.IRetryPolicy = {
  nextRetryDelayInMilliseconds: ctx =>
    Math.min(10_000, ctx.previousRetryCount === 0 ? 0 : 1000 * 2 ** (ctx.previousRetryCount - 1)),
}

const UNREACHABLE = 'Sunucuya ulaşılamıyor (http://localhost:5063). Sunucu çalışıyor mu? (dotnet run --project src/RobotArm.Api)'

/**
 * Canlı koşu (kılavuz 7.4, sözleşme bölüm 4). Sayfa hub ile YALNIZ burada konuşur.
 *
 * - Bağlantı bir useEffect içinde kurulur; etkinin temizleme fonksiyonu onu kapatır. Sekme kapanınca bağlantı da kapanır,
 *   sunucu OnDisconnectedAsync'te koşuyu durdurur: sunucuda sahipsiz koşu kalmaz.
 * - Gelen: RunStarted (koşunun gerçek süresi, sabit sahne), FrameBatch, SimulationComplete, SimulationError. Giden:
 *   StartSimulation, PauseSimulation, ResumeSimulation, StopSimulation ve canlı girişler SetReference, SetPayload,
 *   SetSpeed, PressBell.
 * - Canlı girişlerin döndürdüğü mesaj listesi gösterilir ama koşuyu hata durumuna geçirmez (sözleşme 4.1).
 * - Kareler useFrameBuffer'daki tampona gider (useRef, tavanlı).
 *
 * Bu kanca hiçbir fiziksel büyüklük hesaplamaz.
 */
export function useSimulationConnection() {
  const buffer = useFrameBuffer()
  const { append, reset, receivedNow } = buffer

  const connection = useRef<signalR.HubConnection | null>(null)
  const [status, setStatusState] = useState<RunStatus>('idle')
  // Bağlantı olaylarının işleyicileri bir kez kurulur; o anki durumu state'ten değil bu ref'ten okurlar.
  const statusRef = useRef<RunStatus>('idle')
  const setStatus = useCallback((s: RunStatus) => {
    statusRef.current = s
    setStatusState(s)
  }, [])

  /** Koşunun neden bittiği ya da neden reddedildiği (sunucunun mesajı). */
  const [endReason, setEndReason] = useState<string | null>(null)
  /** Bağlantı ya da çağrı hatası. */
  const [error, setError] = useState<string | null>(null)
  /** Son canlı girişin sunucudan dönen mesaj listesi (boşsa kabul edildi). */
  const [liveProblems, setLiveProblems] = useState<string[]>([])
  const [connectionState, setConnectionState] = useState<ConnectionState>('connecting')
  /** Koşunun başında sunucudan gelenler (RunStarted): gerçek süre, plan süresi, sabit sahne. */
  const [runInfo, setRunInfo] = useState<RunInfo | null>(null)
  // PressBell yolda mı: kapı görevi değilse sunucu SimulationError gönderir ama koşu sürer (sözleşme 4.1). Sunucu o
  // mesajı çağrının dönüşünden önce gönderir; bu bayrak açıkken gelen SimulationError koşuyu bitirmez.
  const bellPending = useRef(false)

  useEffect(() => {
    const conn = new signalR.HubConnectionBuilder()
      .withUrl(`${API_BASE}/hubs/simulation`)
      .withAutomaticReconnect(reconnectPolicy)
      .configureLogging(signalR.LogLevel.Warning)
      .build()

    // İşleyiciler değer döndürmez (süslü parantez): değer döndüren bir işleyici SignalR'ın her mesajda uyarı yazmasına
    // yol açar.
    conn.on('RunStarted', (info: RunInfo) => {
      setRunInfo(info)
    })
    conn.on('FrameBatch', (frames: Frame[]) => {
      append(frames)
    })
    conn.on('SimulationComplete', () => {
      setEndReason(null)
      setStatus('finished')
    })
    conn.on('SimulationError', (message: string) => {
      if (bellPending.current) {
        setLiveProblems([message])
        return
      }
      setEndReason(message)
      // Hiç kare gelmediyse Başlat reddedilmiştir; geldiyse koşu erken durmuştur (sözleşme 4.2).
      setStatus(receivedNow() === 0 ? 'rejected' : 'finished')
    })

    // Bağlantı koparsa sunucu bu sekmenin koşusunu durdurur; sayfa da bunu söyler.
    const lost = () => {
      if (statusRef.current === 'running' || statusRef.current === 'paused') {
        setError('Sunucu bağlantısı koptu; koşu sunucuda durdu.')
        setStatus('error')
      }
    }
    conn.onreconnecting(() => {
      setConnectionState('reconnecting')
      lost()
    })
    conn.onreconnected(() => {
      setConnectionState('connected')
      setError(null)
    })

    let disposed = false
    let retry = 0
    const connect = () => {
      if (disposed) return
      setConnectionState('connecting')
      conn.start()
        .then(() => {
          if (disposed) return
          setConnectionState('connected')
          setError(null)
        })
        .catch(() => {
          if (disposed) return
          setConnectionState('disconnected')
          retry = window.setTimeout(connect, RETRY_MS) // API sonradan açılırsa sayfa kendiliğinden bağlanır
        })
    }
    // Otomatik yeniden bağlanma da vazgeçerse bağlantı kapanır; yine de denemeyi sürdür.
    conn.onclose(() => {
      if (disposed) return
      setConnectionState('disconnected')
      lost()
      retry = window.setTimeout(connect, RETRY_MS)
    })

    // Bağlantı bir sonraki turda başlatılır: geliştirmede React (StrictMode) etkiyi kurup hemen söker ve yeniden kurar;
    // böylece sökülen ilk bağlantı hiç başlamaz.
    const starting = window.setTimeout(connect, 0)
    connection.current = conn
    return () => {
      disposed = true
      window.clearTimeout(starting)
      window.clearTimeout(retry)
      connection.current = null
      void conn.stop()
    }
  }, [append, receivedNow, setStatus])

  /** Bağlı bir bağlantı, yoksa hata yazıp null. */
  const connected = useCallback((): signalR.HubConnection | null => {
    const conn = connection.current
    if (!conn || conn.state !== signalR.HubConnectionState.Connected) {
      setError(UNREACHABLE)
      return null
    }
    return conn
  }, [])

  /** Komut (Başlat, Duraklat …): çağrı başarısız olursa hata durumu. */
  const command = useCallback(async (method: string, ...args: unknown[]): Promise<boolean> => {
    const conn = connected()
    if (!conn) {
      setStatus('error')
      return false
    }
    try {
      await conn.invoke(method, ...args)
      return true
    } catch (e: unknown) {
      setError(`${method}: ${String(e)}`)
      setStatus('error')
      return false
    }
  }, [connected, setStatus])

  /** Canlı giriş: sunucunun döndürdüğü listeyi gösterir; koşunun durumuna dokunmaz. Kabul edildiyse true. */
  const live = useCallback(async (method: string, ...args: unknown[]): Promise<boolean> => {
    const conn = connected()
    if (!conn) return false
    try {
      const problems = await conn.invoke<string[]>(method, ...args)
      setLiveProblems(problems)
      return problems.length === 0
    } catch (e: unknown) {
      setLiveProblems([`${method}: ${String(e)}`])
      return false
    }
  }, [connected])

  const start = useCallback(async (parameters: RobotArmParameters) => {
    reset(parameters.outputIntervalS)
    setError(null)
    setEndReason(null)
    setLiveProblems([])
    setRunInfo(null)
    setStatus('running')
    await command('StartSimulation', parameters)
  }, [command, reset, setStatus])

  const pause = useCallback(async () => {
    if (await command('PauseSimulation')) setStatus('paused')
  }, [command, setStatus])

  const resume = useCallback(async () => {
    if (await command('ResumeSimulation')) setStatus('running')
  }, [command, setStatus])

  const stop = useCallback(async () => {
    if (await command('StopSimulation')) setStatus('stopped')
  }, [command, setStatus])

  const setReference = useCallback(
    (taskKind: TaskKind, reference: ReferenceSettings) => live('SetReference', taskKind, reference), [live])
  const setPayload = useCallback((payloadKg: number) => live('SetPayload', payloadKg), [live])
  const setSpeed = useCallback((speedFactor: number) => live('SetSpeed', speedFactor), [live])
  const pressBell = useCallback(async () => {
    bellPending.current = true
    try {
      return await live('PressBell')
    } finally {
      bellPending.current = false
    }
  }, [live])
  const clearLiveProblems = useCallback(() => setLiveProblems([]), [])

  return {
    readFrames: buffer.readFrames,
    latest: buffer.latest,
    frameCount: buffer.frameCount,
    receivedCount: buffer.receivedCount,
    status, endReason, error, liveProblems, connectionState, runInfo,
    start, pause, resume, stop, setReference, setPayload, setSpeed, pressBell, clearLiveProblems,
  }
}

export type Simulation = ReturnType<typeof useSimulationConnection>
