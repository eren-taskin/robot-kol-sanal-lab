import { useEffect, useState } from 'react'
import { fetchDefaults } from './api/robotArmApi'
import type { RobotArmParameters } from './types/robotArm'

// İskelet sayfa: yalnız sunucuya ulaşıldığını gösterir. Yerine gerçek sayfa gelecek (Hasan Ata).
export default function App() {
  const [defaults, setDefaults] = useState<RobotArmParameters | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    fetchDefaults().then(setDefaults, (e: unknown) => setError(String(e)))
  }, [])

  return (
    <main className="mx-auto max-w-3xl p-6">
      <h1 className="text-xl font-semibold">Robot Arm Virtual Lab</h1>
      {error !== null && <p className="mt-4 text-red-700">Sunucuya ulaşılamıyor: {error}</p>}
      {defaults !== null && (
        <>
          <p className="mt-4 text-green-700">Sunucuya bağlanıldı (sahte motor). Varsayılan parametreler:</p>
          <pre className="mt-2 rounded bg-gray-100 p-4 text-xs">{JSON.stringify(defaults, null, 2)}</pre>
        </>
      )}
    </main>
  )
}
