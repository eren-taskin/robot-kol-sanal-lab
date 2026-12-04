// Müşteri figürü (WinForms Human3D, Human3D.Pose): bacaklar (uyluk, baldır, ayakkabı), kalça, gövde, kollar (üst kol, ön
// kol, el), boyun, baş ve saç. Yer, yön, boy ve oturup oturmadığı sunucudan gelir (customerN: posM, rotation, sizeM,
// dimsM.headRadiusM, stateText "oturdu"); uzuv oranları, renkler ve yürüyüşün adımı çizim süsüdür (sözleşme 2.4: "insan
// figürünün uzuv oranları çizim süsüdür"). Yürüyüş evresi figürün karelerdeki yer değişiminden ilerler (ayak kaymaz).

import { add, mul, pipe, rotXAt, rotZ, scaleAt, translate, type Mat, type Vec3 } from './math3d'
import { box, cone, sphere } from './meshes'
import { C, type Rgb } from './palette'
import type { Material, Renderer } from './renderer'

// Boy oranları (toplam boyun kesri; Human3D).
const AnkleF = 0.045, KneeF = 0.285, HipF = 0.53, ShoulderF = 0.815, ElbowF = 0.63, WristF = 0.47
const HipHalfWidthF = 0.055, ShoulderHalfWidthF = 0.115, NeckTopF = 0.875
const ThighF = 0.075, ShinF = 0.055, UpperArmF = 0.045, ForearmF = 0.037, HandF = 0.026, NeckF = 0.04
const TorsoHalfWidthF = 0.12, TorsoHalfDepthF = 0.07, PelvisHalfWidthF = 0.1
const ShoeLengthF = 0.15, ShoeWidthF = 0.055, ShoeHeightF = 0.04
const PelvisHalfHeightF = 0.06, ChestRaiseF = 0.02, ChestExtraF = 0.03
const ShoeForward = 0.25, HandScale = 1.4, HairScale = 1.05, HairLift = 0.32
const LongHairBack = 0.6, LongHairDown = 1.2, LongHairWidth = 0.9, LongHairDepth = 0.45, LongHairHeight = 1.3, HairCapFlat = 0.9

// Duruşlar (Human3D.Pose).
const StrideM = 0.13, LegSwingDeg = 24, ArmSwingDeg = 20, KneeBendDeg = 30, ElbowRestDeg = -10, BobF = 0.012
const SitHipDeg = -90, SitKneeDeg = 90, SitShoulderDeg = -35, SitElbowDeg = -55, MovedM = 1e-6

const HeightScale = [1.0, 0.95, 1.05, 0.97, 1.02]
const hex = (h: number): Rgb => [(h >> 16) & 255, (h >> 8) & 255, h & 255]
const Skin = [0xf1c27d, 0xc68642, 0xe0ac69, 0x8d5524, 0xffdbac].map(hex)
const Hair = [0x2b1d14, 0x0f0f0f, 0xb58a3c, 0x4a2c1a, 0x9a9a9a].map(hex)
const Trousers = [0x1e2a4a, 0x3b3b3b, 0x6b5b3e, 0x141418, 0x4a3a2c].map(hex)
const Shoes = [0x1a100a, 0x222222, 0x5a3a22].map(hex)

const DEG = Math.PI / 180

/** Bir figürün yürüyüş durumu (karelerden karelere). */
export interface Gait { x: number; y: number; phase: number }

export interface CustomerPose {
  /** Müşterinin sırası (0'dan; renkler ve boy buna göre). */
  index: number
  /** Ayakların ortası, m. */
  feet: Vec3
  /** Yüzün baktığı yön (x ekseninden), rad. */
  headingRad: number
  seated: boolean
  /** Sunucunun boyu (baş dahil) ve baş yarıçapı, m. */
  heightM: number
  headRadiusM: number
  /** Sandalyenin oturak yüksekliği, m (oturunca kalça buraya iner). */
  seatHeightM: number
  /** Çarpışmada kırmızı. */
  highlight: boolean
}

const RED: Material = { color: C.rim, shiny: true }

/** Figürü çizer; gait yürüyüş evresini taşır (çağıran tutar, figür başına bir tane). */
export function drawCustomer(r: Renderer, c: CustomerPose, gait: Gait) {
  const k = c.index
  const h = c.heightM * HeightScale[k % HeightScale.length]
  const mat = (col: Rgb): Material => (c.highlight ? RED : { color: col, shiny: true })
  const skin = mat(Skin[k % Skin.length]), cloth = mat(C.series[k % C.series.length])
  const pants = mat(Trousers[k % Trousers.length]), shoe = mat(Shoes[k % Shoes.length]), hair = mat(Hair[k % Hair.length])

  // Duruş: adım evresi alınan yoldan.
  const moved = Number.isNaN(gait.x) ? 0 : Math.hypot(c.feet[0] - gait.x, c.feet[1] - gait.y)
  gait.x = c.feet[0]
  gait.y = c.feet[1]
  const walking = !c.seated && moved > MovedM
  if (walking) gait.phase += (2 * Math.PI * moved) / StrideM
  let hip = [0, 0], knee = [0, 0], shoulder = [0, 0], elbow = ElbowRestDeg, lift = 0
  if (c.seated) {
    hip = [SitHipDeg, SitHipDeg]
    knee = [SitKneeDeg, SitKneeDeg]
    shoulder = [SitShoulderDeg, SitShoulderDeg]
    elbow = SitElbowDeg
    lift = c.seatHeightM - HipF * h
  } else if (walking) {
    const s = Math.sin(gait.phase)
    hip = [-LegSwingDeg * s, LegSwingDeg * s]
    knee = [KneeBendDeg * Math.max(0, -s), KneeBendDeg * Math.max(0, s)]
    shoulder = [ArmSwingDeg * s, -ArmSwingDeg * s]
    lift = -BobF * h * (1 - Math.abs(Math.cos(gait.phase)))
  }

  // Figür yerel çerçevede −y'ye bakar (x yana, z yukarı): önce Rz(yön + π/2), sonra ayakların yerine.
  const body = mul(translate(c.feet[0], c.feet[1], c.feet[2] + lift), rotZ(c.headingRad + Math.PI / 2))
  const limb = cone(8, 1, false)
  const ball = sphere(8, 6)
  const put = (local: Mat, m: Material, mesh = limb) => r.mesh(mesh, mul(body, local), m)
  const ellipsoid = (ctr: Vec3, rx: number, ry: number, rz: number, m: Material) => put(scaleAt(ctr[0], ctr[1], ctr[2], rx, ry, rz), m, ball)

  for (let s = 0; s < 2; s++) {
    const side = s === 0 ? -1 : 1
    // Bacak: kalçada dönen uyluk; dizde dönen baldır ve ayakkabı.
    const x = side * HipHalfWidthF * h, hipZ = HipF * h, kneeZ = KneeF * h, ankleZ = AnkleF * h
    const legM = rotXAt(hip[s] * DEG, [x, 0, hipZ])
    const shinM = mul(legM, rotXAt(knee[s] * DEG, [x, 0, kneeZ]))
    put(mul(legM, pipe([x, 0, hipZ], [x, 0, kneeZ], ThighF * h)), pants)
    put(mul(shinM, pipe([x, 0, kneeZ], [x, 0, ankleZ], ShinF * h)), pants)
    put(mul(shinM, scaleAt(x, -ShoeForward * ShoeLengthF * h, ankleZ / 2, ShoeWidthF * h, ShoeLengthF * h, ShoeHeightF * h)), shoe, box())
    // Kol: omuzda dönen üst kol (gömlek); dirsekte dönen ön kol ve el (ten).
    const ax = side * ShoulderHalfWidthF * h, sz = ShoulderF * h, ez = ElbowF * h, wz = WristF * h
    const armM = rotXAt(shoulder[s] * DEG, [ax, 0, sz])
    const foreM = mul(armM, rotXAt(elbow * DEG, [ax, 0, ez]))
    put(mul(armM, pipe([ax, 0, sz], [ax, 0, ez], UpperArmF * h)), cloth)
    put(mul(foreM, pipe([ax, 0, ez], [ax, 0, wz], ForearmF * h)), skin)
    const hr = (HandF * h / 2) * HandScale
    r.mesh(sphere(6, 4), mul(body, mul(foreM, scaleAt(ax, 0, wz - HandF * h / 2, hr, hr, hr))), skin)
  }
  // Gövde: kalça (pantolon), göğüs (gömlek) ve boyun.
  const hipZ = HipF * h, shZ = ShoulderF * h
  ellipsoid([0, 0, hipZ], PelvisHalfWidthF * h, TorsoHalfDepthF * h, PelvisHalfHeightF * h, pants)
  ellipsoid([0, 0, (hipZ + shZ) / 2 + ChestRaiseF * h], TorsoHalfWidthF * h, TorsoHalfDepthF * h, (shZ - hipZ) / 2 + ChestExtraF * h, cloth)
  put(pipe([0, 0, shZ], [0, 0, NeckTopF * h], NeckF * h), skin)
  // Baş ve saç: saç başın arkasına ve üstüne kayık; tek sıradakilerde omuza iner.
  const rad = (c.headRadiusM * h) / c.heightM
  const cz = h - rad
  ellipsoid([0, 0, cz], rad, rad, rad, skin)
  ellipsoid(add([0, HairLift * rad, cz], [0, 0, HairLift * rad]), HairScale * rad, HairScale * rad, HairCapFlat * HairScale * rad, hair)
  if (k % 2 === 1) ellipsoid([0, LongHairBack * rad, cz - LongHairDown * rad], LongHairWidth * rad, LongHairDepth * rad, LongHairHeight * rad, hair)
}
