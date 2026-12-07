"""OpenMANIPULATOR-X parçalarını gerçek bileşenlerine ayırır (Robot parçaları bölümü için).

Kaynak: ROBOTIS open_manipulator STL'leri (Apache-2.0), depoda legacy/updated-interface/RobotArmLab.Forms/Assets/
OpenManipulatorX/*.stl. Her STL birbirine değmeyen gövdelerden oluşur (motor, braketler, çerçeve, yan plakalar,
vidalar). Bu betik gövdeleri ayırır, ölçülerine göre adlandırır, çok ayrıntılı olanları seyreltir (gövde başına en çok
MAX_TRIS üçgen) ve tek bir ikili dosya + açıklama yazar:

  public/models/omx-parts/omx-parts.bin   Float32 köşeler (m) ve Uint32 üçgen indisleri, art arda
  public/models/omx-parts/omx-parts.json  bağlantılar, bileşenler, ikili dosyadaki yerleri, ayrılma yönleri

Çalıştırmak (depo kökünden): pip install trimesh fast_simplification && python tools/mesh/omx_parts.py
Bileşen adları ölçüye göre verilir (ör. 28,5 × 46,5 mm'lik gövde = XM430 motoru); üreticinin parça numaraları değildir.
"""
import json
import os
import sys

import fast_simplification
import numpy as np
import trimesh

ROOT = sys.argv[1] if len(sys.argv) > 1 else '.'
SRC = os.path.join(ROOT, 'legacy/updated-interface/RobotArmLab.Forms/Assets/OpenManipulatorX')
OUT = os.path.join(ROOT, 'src/RobotArm.Web/public/models/omx-parts')
MAX_TRIS = 4000

# Sadeleştirilmiş modellerle aynı yerleşim (public/models/omx/parts.json).
LINKS = [
    dict(name='link1', frame=-1, offsetM=[-0.012, 0, 0], finger=0, motorId=11),
    dict(name='link2', frame=0, offsetM=[0, 0, 0.019], finger=0, motorId=12),
    dict(name='link3', frame=1, offsetM=[0, 0, 0], finger=0, motorId=13),
    dict(name='link4', frame=2, offsetM=[0, 0, 0], finger=0, motorId=14),
    dict(name='link5', frame=3, offsetM=[0, 0, 0], finger=0, motorId=15),
    dict(name='gripper_left_palm', frame=3, offsetM=[0.0817, 0.021, 0], finger=1),
    dict(name='gripper_right_palm', frame=3, offsetM=[0.0817, -0.021, 0], finger=-1),
]


def classify(body, link):
    """Gövdenin türü ve adı, ölçülerinden (mm)."""
    e = np.sort(body.extents)  # küçükten büyüğe
    n = len(body.faces)
    if link['name'].startswith('gripper'):
        return 'palm', 'Parmak'
    if n >= 3000 and abs(e[0] - 28.5) < 1.0 and abs(e[2] - 46.5) < 1.0:
        return 'motor', 'DYNAMIXEL XM430-W350-T'
    if n < 300:
        return 'screw', 'Vidalar ve miller'
    if abs(e[0] - 7.0) < 0.5:
        return 'plate', 'Yan plaka'
    if e[2] > 75:
        return 'frame', 'Uzun bağlantı çerçevesi'
    if 50 < e[2] < 60 and abs(e[0] - 21) < 1.5:
        return 'frame', 'Kısa bağlantı çerçevesi'
    if 60 < e[2] < 70 and 55 < e[1]:
        return 'rail', 'Ray braketi'
    return 'bracket', 'Bağlantı braketi'


def decimate(mesh):
    if len(mesh.faces) <= MAX_TRIS:
        return mesh.vertices, mesh.faces
    # Sıkışık ağlarda istenen orana ilk denemede inilemeyebilir: saldırganlık artırılarak yeniden denenir.
    v, f = mesh.vertices, mesh.faces
    for agg in (7, 9, 11):
        v, f = fast_simplification.simplify(mesh.vertices.astype(np.float32), mesh.faces.astype(np.int32),
                                            target_reduction=1 - MAX_TRIS / len(mesh.faces), agg=agg)
        if len(f) <= MAX_TRIS * 1.1:
            break
    return v, f


def main():
    os.makedirs(OUT, exist_ok=True)
    blob = bytearray()
    desc = dict(
        source='ROBOTIS-GIT/open_manipulator, open_manipulator_description/meshes (Apache-2.0); gövdelere ayrıldı '
               '(tools/mesh/omx_parts.py). Değiştirilmiş dosyadır.',
        units='m', maxTrianglesPerBody=MAX_TRIS, links=[])
    total = 0
    for link in LINKS:
        mesh = trimesh.load(os.path.join(SRC, link['name'] + '.stl'))
        bodies = mesh.split(only_watertight=False)
        groups = {}
        for b in bodies:
            kind, label = classify(b, link)
            key = kind if kind in ('screw', 'palm') else f'{kind}{len(groups)}'
            groups.setdefault(key, (kind, label, []))[2].append(b)
        link_center = mesh.bounds.mean(0) / 1000
        comps = []
        for key, (kind, label, parts) in groups.items():
            m = trimesh.util.concatenate(parts)
            m.merge_vertices()
            v, f = decimate(m)
            v = np.asarray(v, dtype=np.float32) / 1000.0  # mm → m
            f = np.asarray(f, dtype=np.uint32)
            center = (v.min(0) + v.max(0)) / 2
            # Ayrılma yönü (parçanın kendi çerçevesinde, m): motor kameraya doğru (−y) dışarı kayar, yan plakalar ve
            # ray braketleri bulundukları yana, vidalar gövdenin merkezinden dışarı. Çerçeve ve braketler yerinde.
            if kind == 'motor' and link['name'] != 'link1':
                explode = [0, -0.065, 0]
            elif kind in ('plate', 'rail'):
                explode = [0, 0.04 * np.sign(center[1] or 1), 0]
            elif kind == 'screw':
                d = center - link_center
                d = d / (np.linalg.norm(d) or 1)
                explode = (d * 0.035 + np.array([0, 0, 0.02])).tolist()
            else:
                explode = [0, 0, 0]
            if len(blob) % 4:
                blob += b'\0' * (4 - len(blob) % 4)
            pos_off = len(blob)
            blob += v.tobytes()
            idx_off = len(blob)
            blob += f.tobytes()
            comps.append(dict(id=f"{link['name']}/{key}", kind=kind, label=label,
                              motorId=link.get('motorId') if kind == 'motor' else None,
                              explodeM=[round(float(x), 4) for x in explode],
                              centerM=[round(float(x), 5) for x in center],
                              positions=[pos_off, int(v.size)], indices=[idx_off, int(f.size)],
                              triangles=int(len(f)), sourceTriangles=int(len(m.faces))))
            total += len(f)
        # Büyükten küçüğe: listede önce motor ve çerçeve.
        order = {'motor': 0, 'frame': 1, 'bracket': 2, 'rail': 3, 'plate': 4, 'palm': 5, 'screw': 6}
        comps.sort(key=lambda c: (order[c['kind']], -c['triangles']))
        desc['links'].append(dict({k: link[k] for k in ('name', 'frame', 'offsetM', 'finger')}, components=comps))
        print(link['name'], [(c['kind'], c['triangles']) for c in comps])
    desc['totalTriangles'] = total
    with open(os.path.join(OUT, 'omx-parts.bin'), 'wb') as fh:
        fh.write(blob)
    with open(os.path.join(OUT, 'omx-parts.json'), 'w', encoding='utf-8') as fh:
        json.dump(desc, fh, ensure_ascii=False, indent=1)
    print('toplam üçgen', total, 'ikili dosya', len(blob), 'bayt')


if __name__ == '__main__':
    main()
