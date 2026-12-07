import { useSyncExternalStore } from 'react'
import { setSceneTheme } from '../components/animation/scene3d/palette'

// Gündüz / gece görünümü. Seçim tarayıcıda saklanır (localStorage); varsayılan gündüz.
// Sayfanın renkleri index.css'teki değişkenlerden gelir: <html class="dark"> olunca hepsi gece değerine geçer.
// Plotly ve 3B sahne CSS değişkeni okuyamadığı için temayı useTheme ile alır.

export type Theme = 'light' | 'dark'

const KEY = 'robot-kol-tema'

function initial(): Theme {
  try {
    const v = localStorage.getItem(KEY)
    if (v === 'light' || v === 'dark') return v
  } catch { /* gizli pencere vb.: varsayılan */ }
  return 'light'
}

let current: Theme = initial()
const listeners = new Set<() => void>()

function apply() {
  const root = document.documentElement
  root.classList.toggle('dark', current === 'dark')
  root.style.colorScheme = current
  setSceneTheme(current)
}
apply()

export function setTheme(t: Theme) {
  if (t === current) return
  current = t
  try { localStorage.setItem(KEY, t) } catch { /* saklanamazsa yalnız bu oturumda geçerli */ }
  // Geçiş sırasında renkler yumuşakça kaysın (yalnız bu kısa süre için).
  const root = document.documentElement
  root.classList.add('theme-fade')
  apply()
  window.setTimeout(() => root.classList.remove('theme-fade'), 500)
  listeners.forEach(l => l())
}

const subscribe = (cb: () => void) => {
  listeners.add(cb)
  return () => { listeners.delete(cb) }
}

export function useTheme(): Theme {
  return useSyncExternalStore(subscribe, () => current)
}
