import type { RobotArmParameters } from '../../types/robotArm'

// YER TUTUCU (Hasan Ata). Bu klasörün sahibi Yavuz Selim'dir: parametre dosyası kaydet / yükle (README). Sayfa yalnız bu
// arayüzü kullanır: `parameters` o anki ayarlar, `onLoad` sunucunun denetiminden (POST /validate) geçmiş yeni ayarlar.

interface Props {
  parameters: RobotArmParameters | null
  onLoad: (parameters: RobotArmParameters) => void
  /** Koşu sürerken yükleme kapalıdır. */
  locked: boolean
}

export function FilePanel(_props: Props) {
  return (
    <div className="border-t border-slate-800 px-3 py-2" data-testid="file-panel">
      <div className="mb-1 text-[11px] font-semibold uppercase tracking-wider text-slate-500">Dosya</div>
      <div className="flex gap-1.5">
        <button type="button" disabled className="flex-1 rounded-md px-2 py-1 text-xs text-slate-400 ring-1 ring-slate-700 disabled:opacity-50">Kaydet</button>
        <button type="button" disabled className="flex-1 rounded-md px-2 py-1 text-xs text-slate-400 ring-1 ring-slate-700 disabled:opacity-50">Yükle</button>
      </div>
      <p className="pt-1 text-[11px] text-slate-500">Parametre dosyası (Yavuz Selim) bu alana gelecek.</p>
    </div>
  )
}
