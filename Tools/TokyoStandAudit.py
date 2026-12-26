"""Check Tokyo stand collisions against rendered faces and walking paths.

blender -b --factory-startup --python-exit-code 2 -P Tools/TokyoStandAudit.py -- QA_DIR [TokyoFuchu.bytes]
Run after TokyoBlender.py. Reads the actual HNG2 buffers, no Unity session needed.
"""
from collections import Counter
import csv
import gzip
import math
from pathlib import Path
import struct
import sys

import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

PREFIXES = ('01 Tokyo | ', '02 Tokyo | ', '03 Tokyo | ')
EXPECTED = {
    'Fuji-W': (1, [937, 1094, 1016, 1038]),
    'Fuji-E': (1, [829, 1002, 1272, 1058]),
    'Fuji-A': (5, [1078, 884]),
    'Fuji-B': (5, [504, 576]),
    'Fuji-C': (5, [294, 348]),
    'Memorial-smart': (3, [426, 532]),
    'Memorial-S': (5, [426, 426]),
}


def read_rows(path):
    with path.open(encoding='utf-8-sig', newline='') as f:
        yield from csv.DictReader(f)


def write_table(path, headers, rows):
    with path.open('w', encoding='utf-8', newline='') as f:
        writer = csv.writer(f)
        writer.writerow(headers.split(','))
        writer.writerows(rows)


def check_seating(folder):
    inventory = Counter()
    for row in read_rows(folder / 'seating.csv'):
        inventory[row['stand'], int(row['floor'])] += int(row['seats'])
    expected = {(block, first + i): count for block, (first, counts) in EXPECTED.items()
                for i, count in enumerate(counts)}
    if inventory != expected:
        raise ValueError('Unexpected seat distribution', dict(inventory))
    print('STAND_SEATED', sum(inventory.values()), 'shells, excluding wheelchair bays and benches')


def face_keys(positions, indices):
    # Ordered 3 x float32 xyz, matched including winding. Both HNG2 streams
    # should use exactly the same positions, even along the edges of steps.
    return np.ascontiguousarray(positions[indices]).reshape(-1, 9).view('V36').reshape(-1)


def load_hng2(binary, folder):
    geometry, totals = [], []
    with gzip.open(binary, 'rb') as f:
        def ints(n):
            return struct.unpack('<' + 'i' * n, f.read(4 * n))

        if f.read(4) != b'HNG2':
            raise ValueError('Wrong mesh signature')
        for _ in range(ints(1)[0]):
            size, lod, nv, ni, raw = ints(5)
            name = f.read(size).decode('utf-8')
            selected = name.startswith(PREFIXES)
            if selected:
                stream = np.frombuffer(f.read(28 * nv), '<f4').reshape(-1, 7)
                pos = stream[:, :3]
                idx = np.frombuffer(f.read(4 * ni), '<i4').reshape(-1, 3)
                if not np.isfinite(stream[:, :6]).all() or idx.min() < 0 or idx.max() >= nv:
                    raise ValueError(name, 'invalid visual vertex or index')
                keys = face_keys(pos, idx)
                counts = []
            else:
                f.seek(28 * nv + 4 * ni, 1)
            for surface in (1, 2):
                n, m = ints(2)
                if not selected:
                    f.seek(12 * n + 4 * m, 1)
                    continue
                counts.append(m // 3)
                verts = np.frombuffer(f.read(12 * n), '<f4').reshape(-1, 3)
                faces = np.frombuffer(f.read(4 * m), '<i4').reshape(-1, 3)
                if not m:
                    continue
                if faces.min() < 0 or faces.max() >= n:
                    raise ValueError(name, 'invalid collision index')
                if not np.isin(face_keys(verts, faces), keys).all():
                    raise ValueError(name, 'collision lacks visible counterpart', surface)
                # Input is Unity xyz. Blender z-up also reverses face winding.
                points = verts[:, [0, 2, 1]]
                tree = BVHTree.FromPolygons(points.tolist(), faces[:, [0, 2, 1]].tolist(),
                                            all_triangles=True)
                geometry.append((surface, name, tree, points.min(axis=0), points.max(axis=0)))
            if selected:
                totals.append((name, lod, raw, nv, ni // 3, *counts))
        if f.read(1):
            raise ValueError('Unexpected HNG2 trailer')
    write_table(folder / 'stand-export-mesh.csv', 'part,lod,raw,vertices,triangles,floor,solid', totals)
    if not totals or not geometry:
        raise ValueError('Missing stand meshes')
    print('STAND_HNG2', len(totals), 'groups', sum(r[4] for r in totals), 'triangles',
          sum(r[5] for r in totals), 'walkable', sum(r[6] for r in totals), 'solid')
    return geometry


def walk(geometry, folder):
    routes = {}
    for row in read_rows(folder / 'routes.csv'):
        pt = Vector(tuple(float(row[k]) for k in 'xzy'))
        routes.setdefault(row['run'], []).append(pt)
    if len(routes) != 12:
        raise ValueError('Expected all 12 paths', list(routes))
    summary, faults = [], []
    for route, pts in routes.items():
        count, maxstep, length = 0, 0, 0
        first_error = len(faults)
        previous = pts[0].z
        for seg, (a, b) in enumerate(zip(pts, pts[1:]), 1):
            distance = math.hypot(b.x - a.x, b.y - a.y)
            length += distance
            lo = np.minimum(a, b) - (.42, .42, 1.1)
            hi = np.maximum(a, b) + (.42, .42, 3.2)
            near = [g for g in geometry if all(g[3] < hi) and all(g[4] > lo)]
            steps = max(1, math.ceil(distance / .107))
            for j in range(steps + 1):
                p = a.lerp(b, j / steps)
                floors = []
                for surface, name, tree, low, high in near:
                    if surface != 1:
                        continue
                    top, normal, _, _ = tree.ray_cast((p.x, p.y, previous + .277), (0, 0, -1), .85)
                    if top is not None and normal.z > .8:
                        floors.append(top.z)
                count += 1
                if not floors or abs(max(floors) - p.z) > .8:
                    faults.append((route, seg, 'missing', *p, previous))
                    previous = p.z
                    continue
                p.z = max(floors)
                rise = abs(previous - p.z)
                maxstep = max(rise, maxstep)
                if rise > .2401:
                    faults.append((route, seg, 'step', *p, previous))
                previous = p.z
                for surface, name, tree, low, high in near:
                    if surface != 2 or p.z + 1.99 < low[2] or p.z + .19 > high[2]:
                        continue
                    for height in (.52, .83, 1.14, 1.45, 1.67):
                        hit = tree.find_nearest((p.x, p.y, p.z + height), .318)[0]
                        if hit is not None:
                            faults.append((route, seg, name, *p, *hit))
                            break
            if abs(previous - b.z) > .24:
                faults.append((route, seg, 'endpoint', *b, previous))
        row = [route, len(pts) - 1, round(length, 3), count,
               round(maxstep, 4), len(faults) - first_error]
        print('STAND_WALK', row)
        summary.append(row)
    write_table(folder / 'stand-export-routes.csv', 'run,legs,length,samples,maxstep,errors', summary)
    write_table(folder / 'stand-export-faults.csv',
                'run,leg,failure,x,z,y,hitx_or_previous_height,hitz,hity', faults)
    if faults:
        raise ValueError('Stand path check failed', faults[:3])


if __name__ == '__main__':
    args = sys.argv[sys.argv.index('--') + 1:]
    stand = Path(args[0]) / 'Stand'
    asset = Path(__file__).resolve().parents[1] / 'Assets' / 'Resources' / 'TokyoFuchu.bytes'
    check_seating(stand)
    walk(load_hng2(Path(args[1]) if len(args) > 1 else asset, stand), stand)
