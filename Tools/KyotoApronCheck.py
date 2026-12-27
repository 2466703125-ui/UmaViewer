"""Check both 1F apron strip intersections on the exported Kyoto HNG2.

python Tools/KyotoApronCheck.py QA Assets/Resources/KyotoYodo.bytes --run Final2K
Use --baseline only to measure the two known steps on the old export.
"""
import argparse
import csv
import gzip
import json
import struct
from pathlib import Path

import numpy as np
import shapely as sh


def apron_floor(path):
    """Read the exported support triangles and match them to drawing faces."""
    with gzip.open(path, 'rb') as f:
        def ints(n):
            return struct.unpack('<'+'i'*n, f.read(4*n))

        if f.read(4) != b'HNG2':
            raise ValueError('Expected HNG2')
        for _ in range(ints(1)[0]):
            size, _, nv, ni, _ = ints(5)
            name = f.read(size).decode()
            if name != '02 Kyoto | Apron graded paving and thresholds':
                f.seek(nv*28+ni*4, 1)
                for _ in range(2):
                    n, m = ints(2)
                    f.seek(n*12+m*4, 1)
                continue
            draw = np.frombuffer(f.read(28*nv), '<f4').reshape(-1, 7)
            tri = np.frombuffer(f.read(4*ni), '<i4').reshape(-1, 3)
            visible = {t.tobytes() for t in draw[tri, :3]}
            n, m = ints(2)
            xyz = np.frombuffer(f.read(n*12), '<f4').reshape(-1, 3)
            idx = np.frombuffer(f.read(m*4), '<i4').reshape(-1, 3)
            support = xyz[idx]
            if not len(support) or any(t.tobytes() not in visible for t in support):
                raise ValueError('Missing visible twin for a support triangle')
            return support.astype(float)
    raise ValueError('Apron group missing')


def check(qa, source, run=None, baseline=False):
    # XZ in the Unity world, Y in metres above the turf datum.
    native = np.loadtxt(qa/'Survey'/'base_lm01-triangles.csv', delimiter=',',
                        skiprows=1)[:, 1:].reshape(-1, 3, 5)[:, :, :3]
    apron = apron_floor(source)
    planar = apron[:, :, [0, 2]]
    polygons = sh.polygons(planar)
    if (sh.area(polygons) < 1e-8).any():
        raise ValueError('Degenerate apron support')
    planes = np.linalg.solve(np.dstack((planar, np.ones(planar.shape[:2]))),
                             apron[:, :, 1, None])[:, :, 0]
    result = {}
    strips = []
    for label, first, level, old in [('front', 754, .050, 18.), ('station', 768, .100, 25.)]:
        pair = native[first:first+2]
        if not np.allclose(pair[:, :, 1], level, atol=1e-5):
            raise ValueError(f'Changed survey datum at {label}')
        strip = sh.union_all(sh.polygons(pair[:, :, [0, 2]]))
        strips.append((strip, level))
        overlap = sh.intersection(polygons, strip)
        cut = sh.area(overlap) > 1.e-8
        if not cut.any():
            raise ValueError(f'Missing intersection at {label}')
        # Both surfaces are planar on each clipped triangle, so all extrema
        # occur at clip vertices, including those introduced by crossing edges.
        coords, which = sh.get_coordinates(overlap[cut], return_index=True)
        p = planes[cut][which]
        delta = 1000*(level - np.sum(p[:, :2]*coords, axis=1) - p[:, 2])
        # The rim is the outermost edge of the support union. Check the
        # entire joint at the native strip, including both margins.
        boundary = sh.union_all(polygons).exterior.intersection(strip)
        if not .60 < boundary.length < .70:
            raise ValueError(f'Unexpected joint width at {label}: {boundary.length}')
        joint = sh.get_coordinates(boundary)
        errors = []
        for point in joint:
            adjacent = sh.distance(polygons, sh.Point(point)) < 1.e-6
            errors.extend(1000*np.abs(planes[adjacent] @ np.r_[point, 1.] - level))
        report = dict(jointWidthM=round(boundary.length, 6),
                      maxProtrusionMm=round(max(0., float(delta.max())), 6),
                      maxJointErrorMm=round(float(max(errors)), 6))
        result[label] = report
        expected = old if baseline else 0.
        if any(abs(report[k]-expected) > .05 for k in ('maxProtrusionMm', 'maxJointErrorMm')):
            raise ValueError((label, report))
    if run:
        routes = {}
        for label in result:
            for axis in ('strip', 'across'):
                for prefix in ('', 'back-'):
                    routes[f'{prefix}Apron-{label}-{axis}'] = []
        with (qa/run/'avatar.csv').open(encoding='utf-8-sig') as f:
            for row in csv.DictReader(f):
                if row['run'] not in routes:
                    continue
                if any(row[k] != 'True' for k in ('supported', 'clear', 'headClear', 'viewClear')):
                    raise ValueError(row)
                routes[row['run']].append([float(row[k]) for k in ('u', 'n', 'height')])
        result['runs'] = {}
        for name, frames in routes.items():
            if len(frames) < 3:
                raise ValueError(f'Missing run {name}')
            vertices = np.asarray(frames)
            xy = vertices[:, :2]
            points = sh.points(xy)
            inside = sh.intersects(polygons[:, None], points[None, :])
            heights = planes @ np.c_[xy, np.ones(len(xy))].T
            ground = np.where(inside, heights, -np.inf).max(axis=0)
            for strip, level in strips:
                ground = np.where(sh.intersects(strip, points), np.maximum(ground, level), ground)
            error = np.abs(ground-vertices[:, 2]).max()*1000
            step = np.abs(np.diff(vertices[:, 2])).max()*1000
            if not np.isfinite(error) or error > .5 or (not baseline and step > 5.):
                raise ValueError((name, error, step))
            result['runs'][name] = dict(samples=len(frames), maxSupportErrorMm=round(float(error), 4),
                                        maxStepMm=round(float(step), 4))
    return result


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('qa', type=Path)
    parser.add_argument('source', type=Path)
    parser.add_argument('--run')
    parser.add_argument('--baseline', action='store_true')
    print(json.dumps(check(**vars(parser.parse_args())), indent=2))
