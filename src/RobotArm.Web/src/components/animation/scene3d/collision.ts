// Çarpışma uyarısındaki adları (CollisionWarning.text, "parça ↔ katı"; çekirdeğin CollisionScene ve ArmBody adları)
// sahnedeki nesnelere ve kolun parçalarına eşler: ilgili nesne kırmızı çizilir. Aynı adı taşıyan birden çok nesne varsa
// (duvar, sandalye, müşteri) uyarının noktasına en yakını seçilir. Bu bir çizim kararıdır; çarpışmayı sunucu bulur.

import type { CollisionWarning, SceneObject } from '../../../types/robotArm'
import { dist } from './math3d'

/** Kolun parça adları (ArmBody) → 3B gövdenin parçaları (public/models/omx/parts.json). */
const ARM_PARTS: Record<string, string[]> = {
  'taban': ['link1', 'link2'],
  'omuz gövdesi': ['link2'],
  'üst kol': ['link3'],
  'ön kol': ['link4'],
  'bilek': ['link5'],
  'tutucu gövdesi': ['link5'],
  'sol parmak': ['gripper_left_palm'],
  'sağ parmak': ['gripper_right_palm'],
}

/** Bir katının adına uyan nesneler. */
function candidates(name: string, objects: SceneObject[]): SceneObject[] {
  const n = name.trim()
  const numbered = /^(\d+)\. (blok|kavanoz)$/.exec(n)
  if (numbered) return objects.filter(o => o.id === `${numbered[2] === 'blok' ? 'block' : 'jar'}${numbered[1]}`)
  const is = (pred: (o: SceneObject) => boolean) => objects.filter(pred)
  if (n === 'masa') return is(o => o.type === 17)
  if (n.includes('kavanoz')) return is(o => o.type === 4 && (!n.startsWith('taşınan') || o.carried))
  if (n.includes('blok')) return is(o => o.type === 0 && (!n.startsWith('taşınan') || o.carried))
  if (n === 'engel') return is(o => o.id === 'obstacle')
  if (n === 'kaide') return is(o => o.type === 14)
  if (n.startsWith('kutu')) return is(o => o.type === 2)
  if (n.startsWith('koli')) return is(o => o.type === 6)
  if (n === 'pota direği') return is(o => o.id === 'hoopPole')
  if (n === 'pano') return is(o => o.id === 'hoopBoard')
  if (n === 'çember') return is(o => o.type === 9)
  if (n === 'top') return is(o => o.type === 8)
  if (n.startsWith('kalem')) return is(o => o.type === 7)
  if (n === 'duvar') return is(o => o.id.startsWith('wall'))
  if (n === 'menteşe') return is(o => o.id === 'doorHinge')
  if (n === 'kapı takozu') return is(o => o.id === 'doorStop')
  if (n === 'müşteri') return is(o => o.type === 12)
  if (n === 'kapı kanadı' || n === 'tutamak') return is(o => o.type === 11)
  if (n === 'restoran masası') return is(o => o.id === 'diningTable')
  if (n === 'sandalye') return is(o => o.id.startsWith('chair'))
  if (n.startsWith('bant')) return is(o => o.type === 5)
  if (n === 'dolum makinesi') return is(o => o.id === 'filler')
  return []
}

/** Çarpışmada kırmızı çizilecek nesne kimlikleri ve kol parçaları. */
export function collisionHighlight(c: CollisionWarning | null, objects: SceneObject[]): { objects: Set<string>; arm: Set<string> } {
  const out = { objects: new Set<string>(), arm: new Set<string>() }
  if (!c) return out
  for (const name of c.text.split('↔')) {
    const key = name.trim()
    for (const part of ARM_PARTS[key] ?? []) out.arm.add(part)
    const list = candidates(key, objects)
    if (list.length === 0) continue
    let best = list[0]
    for (const o of list) if (dist(o.posM, c.posM) < dist(best.posM, c.posM)) best = o
    out.objects.add(best.id)
  }
  return out
}
