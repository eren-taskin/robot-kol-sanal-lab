import type { ArmGeometry } from '../../types/robotArm'
import type { Kind } from './PartsView'

// "Robot parçaları" bölümünün yazıları. Değerler üreticinin belgelerinden (ROBOTIS e-Manual: OpenMANIPULATOR-X
// Specification, XM430-W350, OpenCR 1.0, OpenMANIPULATOR-X montaj kılavuzu) ya da sunucunun bildirdiği kol ölçülerinden
// (RunInfo.armGeometry) gelir; sayfa bir şey hesaplamaz, yalnız mm'ye çevirip yazar.

export interface PartInfo {
  /** 3B parçanın adı (parts.json) ya da temsili parçanın anahtarı. */
  key: string
  /** Etikette ve kartta başlık. */
  title: string
  /** Etiketin ikinci satırı (kısa). */
  tag: string
  /** Kartta parçanın görevi. */
  role: string
  /** Kartta ad–değer satırları. */
  facts: [string, string][]
  /** Bu parçada bir DYNAMIXEL var mı (kartta motorun içi de gösterilir). */
  motorId?: number
  /** Gerçek 3B modeli yok, temsili çizildi. */
  representative?: boolean
}

const mm = (m: number) => `${Math.round(m * 1000)} mm`

/** Parçaların bilgileri; kol ölçüleri sunucudan (yoksa o satırlar yazılmaz). */
export function partInfos(g: ArmGeometry | null): PartInfo[] {
  const len = (label: string, value: string | null): [string, string][] => (value ? [[label, value]] : [])
  return [
    {
      key: 'opencr', title: 'Kontrol kartı', tag: 'OpenCR 1.0 · temsili', representative: true,
      role: 'Bilgisayardan gelen komutları motorlara iletir, motorların konumunu ve akımını okur. Kartın yerine USB–TTL '
        + 'dönüştürücü U2D2 de kullanılabilir.',
      facts: [
        ['İşlemci', 'STM32F746 · ARM Cortex-M7 · 216 MHz'],
        ['Motorlarla bağlantı', 'TTL çok noktalı veri yolu'],
        ['Haberleşme hızı', '1 Mbps (OpenMANIPULATOR-X varsayılanı)'],
      ],
    },
    {
      key: 'psu', title: 'Güç kaynağı', tag: '12 V · temsili', representative: true,
      role: 'Motorların çalışma gerilimini sağlar. Kolun bütün motorları 12 V ile çalışır.',
      facts: [['Gerilim', '12 V'], ['Besledikleri', '5 × DYNAMIXEL XM430-W350-T']],
    },
    {
      key: 'link1', title: 'Taban', tag: 'Taban eklemi motoru · ID 11', motorId: 11,
      role: 'Kolun en alttaki motoru. Kolun geri kalanını dikey eksen etrafında döndürür (taban eklemi, q1); kol masaya '
        + 'bu motorun altından bağlanır.',
      facts: [['Eklem', 'q1 · dikey eksen etrafında dönme'], ['Motor', 'DYNAMIXEL XM430-W350-T · ID 11']],
    },
    {
      key: 'link2', title: 'Omuz', tag: 'Omuz eklemi motoru · ID 12', motorId: 12,
      role: 'Taban motoruyla birlikte döner. Üzerindeki motor üst kolu öne ve arkaya eğer (omuz eklemi, q2).',
      facts: [['Eklem', 'q2 · omuz'], ['Motor', 'DYNAMIXEL XM430-W350-T · ID 12']],
    },
    {
      key: 'link3', title: 'Üst kol', tag: 'Dirsek eklemi motoru · ID 13', motorId: 13,
      role: 'Omuzdan dirseğe uzanan uzun bağlantı. Ucundaki motor ön kolu kaldırıp indirir (dirsek eklemi, q3).',
      facts: [
        ['Eklem', 'q3 · dirsek'], ['Motor', 'DYNAMIXEL XM430-W350-T · ID 13'],
        ...len('Uzunluk (yukarı / öne)', g ? `${mm(g.a2zM)} / ${mm(g.a2xM)}` : null),
      ],
    },
    {
      key: 'link4', title: 'Ön kol', tag: 'Bilek eklemi motoru · ID 14', motorId: 14,
      role: 'Dirsekten bileğe uzanan kısa bağlantı. Ucundaki motor tutucuyu yukarı ve aşağı çevirir (bilek eklemi, q4).',
      facts: [
        ['Eklem', 'q4 · bilek'], ['Motor', 'DYNAMIXEL XM430-W350-T · ID 14'],
        ...len('Uzunluk', g ? mm(g.l3M) : null),
      ],
    },
    {
      key: 'link5', title: 'Tutucu gövdesi', tag: 'Tutucu motoru · ID 15', motorId: 15,
      role: 'Ray braketleri ve tutucu motoru. Motor dönünce krank kolu iki parmağı raylar üzerinde birbirine '
        + 'yaklaştırır ya da uzaklaştırır.',
      facts: [
        ['Motor', 'DYNAMIXEL XM430-W350-T · ID 15'], ['Tutucu açıklığı', '20–75 mm'],
        ...len('Bilekten parmak ucuna', g ? mm(g.l4M) : null),
      ],
    },
    {
      key: 'gripper_left_palm', title: 'Sol parmak', tag: 'Tutucu çenesi',
      role: 'Rayda doğrusal kayar; sağ parmakla birlikte nesneyi iki yandan kavrar.',
      facts: [['Hareket', 'doğrusal, tutucu motoruyla'], ['Tutucu açıklığı', '20–75 mm']],
    },
    {
      key: 'gripper_right_palm', title: 'Sağ parmak', tag: 'Tutucu çenesi',
      role: 'Rayda doğrusal kayar; sol parmakla birlikte nesneyi iki yandan kavrar.',
      facts: [['Hareket', 'doğrusal, tutucu motoruyla'], ['Tutucu açıklığı', '20–75 mm']],
    },
  ]
}

/** Kolun bütün motorları aynıdır: DYNAMIXEL XM430-W350-T (ROBOTIS e-Manual). */
export const MOTOR_FACTS: [string, string][] = [
  ['Tutma torku', '4,1 N·m (12 V)'],
  ['Yüksüz hız', '46 dev/dk (12 V)'],
  ['Dişli', '353,5 : 1 · metal düz dişliler'],
  ['Konum algılayıcı', 'Temassız mutlak enkoder · 12 bit (4096 adım/tur)'],
  ['Motor', 'Çekirdeksiz (coreless) DC'],
  ['İşlemci', 'ARM Cortex-M3 · 72 MHz'],
  ['Kütle · boyut', '82 g · 28,5 × 46,5 × 34 mm'],
]

/** Motorun içi, dıştan içe (şematik sıralama; gerçek yerleşim değil). */
export const MOTOR_LAYERS: { name: string; text: string }[] = [
  { name: 'Ön kasa ve çıkış mili', text: 'Uzva bağlanan döner başlık (horn); kasanın önü ve ortası metal.' },
  { name: 'Dişli takımı', text: 'Motorun hızını 353,5 kat düşürüp torkunu artırır.' },
  { name: 'Çekirdeksiz DC motor', text: 'Hafif rotorlu motor: hızlı tepki, az titreşim.' },
  { name: 'Mutlak enkoder', text: 'Mıknatısla temassız ölçer; mili 4096 adıma böler.' },
  { name: 'Denetleyici kart', text: 'Cortex-M3: konum, hız ve akım denetimi, veri yolu.' },
  { name: 'Arka kapak ve kablo girişleri', text: 'İki TTL girişi: motorlar zincir gibi birbirine bağlanır.' },
]

/** Hiçbir parça seçili değilken kartta: kolun tamamı (OpenMANIPULATOR-X Specification). */
export const ROBOT_FACTS: [string, string][] = [
  ['Serbestlik derecesi', '5 (4 eklem + tutucu)'],
  ['Motorlar', '5 × DYNAMIXEL XM430-W350-T'],
  ['Taşıma kapasitesi', '500 g'],
  ['Erişim', '380 mm'],
  ['Kütle', '0,70 kg'],
  ['Tekrarlanabilirlik', '< 0,2 mm'],
  ['Besleme', '12 V'],
  ['Haberleşme', 'TTL çok noktalı veri yolu'],
]

/** Bir bileşen seçilince kartta görevi (ölçüsünden adlandırılmış gövdeler; üreticinin parça numaraları değil). */
export const COMPONENT_TEXT: Partial<Record<Kind, string>> = {
  frame: 'İki eklemi birbirine bağlayan taşıyıcı gövde: kolun bu bölümünün boyunu verir.',
  bracket: 'Motoru bir sonraki parçaya ya da çerçeveye bağlayan braket.',
  plate: 'Eklemi iki yandan saran plaka; eklem bu plakaların arasında döner.',
  rail: 'Parmakların üzerinde kaydığı ray braketi.',
  screw: 'Parçaları birbirine bağlayan vidalar ve parmak mekanizmasının milleri.',
}
