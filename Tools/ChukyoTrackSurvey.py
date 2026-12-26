"""Generate the Chukyo A-course metric map, geometric checks and Player inputs.
    python -B Tools/ChukyoTrackSurvey.py /path/to/Survey /path/to/Track
Python 3.10+, Shapely 2.1+, numpy, scipy. Reads the local Player survey only.
"""
from pathlib import Path
import gzip
import json
import re
import struct
import sys

import numpy as np
from scipy.spatial import cKDTree
from scipy.interpolate import CubicSpline
import shapely as sh

# Shared algorithms, not the Tokyo survey's surfaces, gates or rail groups.
from TokyoTrackSurvey import (
    Surface, Line, tri, write_rows, norm, unit, outward, smooth, local_field,
    pack, quiet_seams, verify_layer, spur_field
)

ROOT = Path(__file__).resolve().parents[1]
OFFICIAL = {'turf': 1705.9, 'dirt': 1530.0}
STRAIGHT = {'turf': 412.5, 'dirt': 410.7}
ORIGIN = (-448, -384)
W, H = 1024, 512


def course_gates():
    data = json.loads((ROOT / 'Assets/Resources/CourseGates.json').read_text(encoding='utf-8-sig'))
    gates = {}
    for race in data['items']:
        if race['track'] != '10007':
            continue
        for gate in race['routes']:
            name = ('dirt' if race['dirt'] else 'turf') + str(gate['distance'])
            p = gate['startPoint']
            radians = np.radians(gate['startYaw'])
            gates.setdefault(name, (np.array([p['x'], p['z']]), np.array([np.sin(radians), np.cos(radians)])))
    return gates


class Barriers:
    """Measure between the entire avatar path and all fence triangle edges.
    Vertical walls and rounded end posts still count when projected into XZ."""
    def __init__(self, raw):
        self.walls = {}
        for name in FENCES:
            points = tri(raw, name)[:, :, [0, 2]]
            edges = sh.linestrings(np.concatenate([points, points[:, :1]], axis=1))
            self.walls[name] = sh.STRtree(edges)
        self.rows = []

    def check(self, name, route, stowed):
        chords = sh.linestrings(np.stack([route[:-1], route[1:]], axis=1))
        limit = np.inf
        nearest = ''
        for label, tree in self.walls.items():
            gap = sh.distance(chords, tree.geometries[tree.nearest(chords)])
            leg = int(np.argmin(gap))
            active = not any(label.startswith(f'rachi_{n:02d}_') for n in stowed)
            if active and gap[leg] < limit:
                nearest, limit = label, gap[leg]
            self.rows.append((name, label, int(active), leg + 1, round(gap[leg], 5)))
        if limit < .62:
            raise ValueError((name, nearest, limit))
        return dict(legs=len(chords), projected_m=round(sh.length(chords).sum(), 6),
                    min_fence_m=round(limit, 5), nearest_fence=nearest, stowed=stowed)


def profile(surface, kind, rail, edge, gaps, finish, barriers, rows, sections):
    reference = Line(rail, 1., finish)
    walk = Line(rail, 1.05, finish)
    s, xy = walk.sample(9.)
    xy = np.vstack([xy, xy[0]]).round(6)
    y, miss = surface.heights(xy)
    if miss.max() > .0001:
        raise ValueError(f'{kind} waypoint off surface {xy[miss.argmax()]}')
    run = 'lap-' + kind
    rows.extend([run, x, h, z] for (x, z), h in zip(xy, y.round(6)))
    stats = barriers.check(run, xy, DEFAULT)
    samples = sh.get_coordinates(sh.segmentize(sh.LineString(xy), .15))
    h, miss = surface.heights(samples)
    if miss.max() > .0001:
        raise ValueError(f'{kind} chord off surface {samples[miss.argmax()]}')
    stats.update(support_samples=len(samples), max_surface_miss_m=round(miss.max(), 6),
                 height_range_m=round(np.ptp(h), 6), mesh_inner_m=round(edge.length, 5),
                 rail_axis_m=round(rail.length, 5), gap_m=gaps.round(4).tolist(),
                 offset_105cm_m=round(walk.length, 5))

    s, xy = reference.sample(.6)
    h, miss = surface.heights(xy)
    assert miss.max() < .0001
    xyz = np.column_stack([xy, h])
    spatial = norm(xyz - np.roll(xyz, -1, axis=0)).sum()
    tangent = reference.heading(s)
    # A 24 m base suppresses tessellation noise in the curvature estimate.
    a, b = reference.at(s-12.) - xy, reference.at(s+12.) - xy
    area2 = abs(a[:, 0]*b[:, 1] - a[:, 1]*b[:, 0])
    radius = norm(a)*norm(b)*norm(a-b)/np.maximum(2.*area2, 1.e-7)
    slope = (np.roll(h, -8) - np.roll(h, 8))*100/(16*s[1])
    for i, (x, z) in enumerate(xy):
        sections.append((kind, round(s[i], 3), round(x, 5), round(h[i], 5), round(z, 5),
                         *tangent[i].round(7), round(slope[i], 4),
                         round(radius[i], 1) if radius[i] < 4000 else ''))
    stations = np.array([-STRAIGHT[kind], -380., -340., -240., -200., 0.])
    grades = surface.heights(reference.at(stations))[0]
    stats.update(reference_1m=round(reference.length, 5), reference_spatial_m=round(spatial, 5),
                 reference_minus_official_m=round(reference.length - OFFICIAL[kind], 5),
                 reference_high_s_m=round(s[h.argmax()], 3), reference_low_s_m=round(s[h.argmin()], 3),
                 reference_max_grade_pct=round(slope.max(), 4),
                 y_at_m_to_finish=dict(zip(map(str, abs(stations)), grades.round(5))))
    return stats, walk


def branch_tests(surfaces, walls):
    rows, results = [], {}
    gates = course_gates()
    assert gates.keys() == CONTROLS.keys()
    for name, controls in CONTROLS.items():
        anchor, forward = gates[name]
        p = np.array(controls)
        assert (p[0]-anchor) @ forward > 3. and unit(p[1]-p[0]) @ forward > .97
        s = np.r_[0., np.cumsum(norm(np.diff(p, axis=0)))]
        curve = CubicSpline(s, p, bc_type='natural')
        route = curve(np.linspace(0, s[-1], 1+round(s[-1]/7.))).round(6)
        info = walls.check(name, route, STOW.get(name, DEFAULT))
        samples = sh.get_coordinates(sh.segmentize(sh.LineString(route), .12))
        heights, misses = (np.stack(col, axis=1) for col in zip(*(f.heights(samples) for f in surfaces.values())))
        y = np.where(misses < 1.e-5, heights, -np.inf).max(axis=1)
        if not np.isfinite(y).all() or np.abs(np.diff(y)).max() > .075:
            raise ValueError((name, 'ground seam', samples[np.argmax(np.abs(np.diff(y)))]))
        miss, stations = cKDTree(samples).query(route)
        assert miss.max() < 1.e-5
        rows.extend((name, x, h, z) for (x, z), h in zip(route, y[stations].round(6)))
        info.update(support_samples=len(samples), max_step_m=round(abs(np.diff(y)).max(), 6),
                    base_only=int(((misses[:, 0] > 1.e-5) & (misses[:, 1] > 1.e-5)).sum()))
        results[name] = info
    return rows, results


def lap_config(report):
    selected = {}
    for kind, length in OFFICIAL.items():
        stats = report[kind]
        projected = stats['projected_m']
        for prefix in ('lap-', 'pace-'):
            selected[prefix+kind] = dict(legs=stats['legs'], min_m=round(projected-1., 3),
                                         max_m=round(projected+1., 3), official_m=length)
    return dict(hz=60, max_step_m=.21, height_step_m=.03, closure_m=.2,
                rounding_m=.0001, origin='initial', routes=selected)

FINISH = (-91.5030, 16.6500)
SAND = (-86.6352, -10.6095)
DEFAULT = (1, 2, 5)
STOW = {'turf1600': (1, 5), 'turf1400': (2, 5), 'dirt1400': (2, 4)}

# Waypoints begin ahead of the real start doors. Distances identify
# selector options, not the length of the merge under test.
CONTROLS = {
    'turf1200': [(28.,-251.),(68.,-251.),(112.,-251.),(152.,-251.),(197.,-251.)],
    'turf1400': [(-209.,-251.),(-182.,-251.),(-148.,-251.),(-115.,-251.),(-65.,-251.),(-15.,-251.)],
    'turf1600': [(-332.,-62.),(-308.,-88.),(-280.,-119.),(-251.,-151.),(-222.,-183.),
                 (-193.,-213.),(-170.,-231.),(-149.,-241.),(-124.,-248.),(-97.,-251.),(-67.,-251.),(-20.,-251.)],
    'turf2000': [(205.,50.),(156.,45.6),(110.,41.5),(53.,36.4),(-7.,31.1),(-62.,26.2),(-96.,22.6)],
    'turf2200': [(415.,69.),(393.,66.5),(356.,63.),(304.,58.6),(272.,56.),(223.,51.6),(172.,47.)],
    'dirt1400': [(-313.,-224.),(-269.,-224.),(-221.,-224.),(-182.,-224.),(-149.,-224.),
                 (-119.,-224.),(-76.,-223.6),(-33.,-223.3),(15.,-223.)],
    'dirt1800': [(169.,19.4),(111.,14.2),(49.,8.7),(-7.,3.7),(-50.,-.1),(-88.,-3.8)]
}

FENCES = [f'fence0{i}{s}' for i in range(1,9) for s in ('','_H')]
FENCES += [f'rachi_0{i}_rachi_' + ('stringA' if i<=3 else 'moveA') + s for i in range(1,6) for s in ('','_H')]

def beams(raw):
    selected = []
    # Native 10007 has separate top UV strips even on the two sides of a
    # single racing surface. String guides have no full-width running rail.
    for name in FENCES:
        if not name.endswith('_H') or 'string' in name:
            continue
        pending = {}
        p = tri(raw, name)
        lo, hi = p[:, :, 4].min(1), p[:, :, 4].max(1)
        for tag, v0, v1 in [('ti', .36730,.37654), ('to', .41838,.42900),
                            ('di', .47230,.48140), ('do', .41800,.42790)]:
            valid = (abs(lo-v0)<.00056) & (abs(hi-v1)<.00056)
            for t in p[valid]:
                lengths = norm(t[:, :3]-t[[1, 2, 0], :3])
                a = int(lengths.argmin())
                if not .045<lengths[a]<.18 or max(lengths)<.35:
                    continue
                b, c = (a+1) % 3, (a+2) % 3
                if abs(t[b, 4]-t[c, 4]) < .001:
                    a, b = b, a
                mid = (t[a, :3]+t[b, :3])*.5
                key = tuple(sorted([tuple(t[b, :3]), tuple(t[c, :3])]))
                if key in pending:
                    selected.append((name, tag, pending.pop(key), mid))
                else:
                    pending[key] = mid
        if pending:
            raise ValueError((name,len(pending),'unmatched top faces'))
    return selected

def inner_beam(surface, kind, segments, finish):
    hole = sh.Polygon(max(surface.islands[0].interiors, key=lambda r:r.length))
    edge = Line(hole, 0., finish)
    s, xy = edge.sample(.4)
    heading = edge.heading(s)
    grouped = [q for n,t,*q in segments if t==kind[0]+'i' and not any(n.startswith(f'rachi_{i:02d}_') for i in DEFAULT)]
    parts = np.array(grouped)[:, :, [0,2]]
    near = cKDTree(xy).query(parts.mean(axis=1))[1]
    delta = ((parts.mean(1)-xy[near])*outward(heading[near])).sum(1)
    use = abs(delta)<2.75
    parts, near = parts[use], near[use]
    reverse = ((parts[:, 1]-parts[:, 0]) * heading[near]).sum(1)<0
    parts[reverse] = parts[reverse, ::-1]
    parts = parts[s[near].argsort()]
    gaps = norm(parts[:, 1] - np.roll(parts[:, 0], -1, axis=0))
    if gaps.max()>4.:
        raise ValueError(f'{kind} unexpected opening {gaps.max():.3f} m')
    rail = sh.Polygon(parts.reshape(-1, 2))
    assert rail.is_valid and abs(rail.length-OFFICIAL[kind]) < 65.
    return hole, rail, gaps[gaps>.04]

# Direction guides for mowing on approach tracks, away from the loop.
# The sand start spur is partly turf and the blade layer needs this guide too.
SAND_START = ([(-343., -217.7),(-284., -217.7),(-235., -217.6),(-173., -217.3),(-118., -217.1),(-57., -217.1)], 25.)
STRIPS = {
    'turf': [
        ([(-341., -42.),(-304., -82.),(-259., -130.),(-219., -174.),(-192., -205.),
          (-166., -225.),(-140., -238.),(-112., -245.),(-84., -246.),(-24., -246.)], 31.),
        ([(-346., -246.),(-297., -246.),(-222., -246.),(-166., -245.),(-113., -245.),(-55., -246.)], 31.),
        ([(449., 66.),(422., 63.5),(383., 59.8),(340., 56.3),(298., 52.6),(253.,48.6)], 31.),
        SAND_START
    ],
    'dirt': [SAND_START]
}


def cross_sections(kind, axis, spans, widths):
    s, p = axis.sample(1.)
    normal = outward(axis.heading(s))
    seg = np.array([q for _, t, *q in spans if t==kind[0]+'o'])[:, :, [0, 2]]
    section = sh.linestrings(np.stack([p+normal*12, p+normal*55], axis=1))
    rails = sh.linestrings(seg)
    a,b = sh.STRtree(rails).query(section, predicate='intersects')
    hit = sh.intersection(section[a], rails[b])
    width = np.full(len(s), np.inf)
    np.minimum.at(width, a, sh.distance(hit, sh.points(p[a])))
    finite = width[np.isfinite(width)]
    stats = dict(samples=len(s), hits=len(finite), finish_m=round(width[0],4),
                 p05_median_p95_m=np.percentile(finite,[5,50,95]).round(4).tolist())
    widths.extend((kind, round(st,4), *point.round(4), *n.round(7), round(w,4) if np.isfinite(w) else '')
                  for st,point,n,w in zip(s,p,normal,width))
    return stats

def texture_field(kind, axis, walk):
    # Metre field. RG holds signed normal distance at 1/1024 m. BA carries
    # the tangent scaled by confidence. No dedicated steeplechase mask.
    z, x = np.mgrid[:H, :W]
    plane = np.column_stack([x.ravel(), z.ravel()]) + .5 + ORIGIN
    maximum = 31. if kind == 'turf' else 26.
    d, heading = local_field(axis, plane, 46.)
    amount = smooth(d, -1.4, .41) * (1.-smooth(d, maximum-1.4, maximum+2.))
    outer = (d < -3.5) | (d > maximum-2.)
    for guide, extent in STRIPS[kind]:
        idx, offset, direction, weight = spur_field(guide, plane, extent)
        use = outer[idx] & (weight > amount[idx]+.02) & (weight > .02)
        j = idx[use]
        d[j], heading[j], amount[j] = offset[use], direction[use], weight[use]
    field = pack(d, heading, amount).reshape(H, W, 4)
    quiet_seams(field)
    return field.tobytes(), verify_layer(field, walk, ORIGIN)


def shots(loops):
    rows = []
    for tag, kind, s, x, y, ahead, tx, ty, fov in [
        ('home', 'turf', -140., 6., 1.5, 25., 3., 1., 54),
        ('climb', 'turf', -395., 3., 1.0, 88., 3., 1.3, 40),
        ('bank', 'turf', -661., 8., 12., 94., 3., .55, 62),
        ('grass', 'turf', -290., 1.7, .32, 1.84, 1.5, .12, 51),
        ('rail', 'turf', -203., .12, 1.13, 2.5, -1.05, .94, 55),
        ('turf-curve', 'turf', 183., 3.2, 1.4, 28., 2., .52, 57),
        ('dirt-near', 'dirt', -278., 1.6, .36, 2.1, 1.9, .12, 49),
        ('dirt-curve', 'dirt', -514., 6., 1.73, 31., 2., .6, 60),
    ]:
        axis, surface = loops[kind]

        def at(pos, side, height):
            p = axis.at([pos]) + side*outward(axis.heading([pos]))
            y0, miss = surface.heights(p)
            assert miss[0] < .5
            return [round(p[0, 0], 5), round(y0[0]+height, 5), round(p[0, 1], 5)]

        rows.append(('track-'+tag, *at(s, x, y), *at(s+ahead, tx, ty), fov))
    return rows


def main(raw, qa):
    marker = (raw/'markers.txt').read_text(encoding='utf-8-sig').split(')')[0]
    finish = np.array([float(v) for v in re.findall(r'[-+]?[0-9.]+', marker)])[[0, 2]]
    if norm(finish-FINISH) > .12:
        raise ValueError('Expected a Chukyo 10007 flat-course export')
    qa.mkdir(parents=True, exist_ok=True)
    surfaces = {k: Surface(raw, k) for k in ('turf', 'dirt', 'base')}
    segments = beams(raw)
    barriers = Barriers(raw)
    routes, sections, widths, layers, loops, report = [], [], [], [], {}, {}
    axes = []
    for name in OFFICIAL:
        if name=='dirt':
            finish = SAND
        face = surfaces[name]
        edge, rail, gaps = inner_beam(face, name, segments, finish)
        stats, walk = profile(face, name, rail, edge, gaps, finish, barriers, routes, sections)
        assert walk.heading([0])[0, 0] < -.97
        axis = Line(rail, 0., finish)
        s, points = axis.sample(.5)
        axes.extend([name,*row] for row in np.column_stack([s,points,axis.heading(s)]).round(7))
        stats['width'] = cross_sections(name, axis, segments, widths)
        data, stats['field'] = texture_field(name, axis, walk)
        layers.append(data)
        loops[name] = (walk, face)
        report[name] = stats
    branches, report['branches'] = branch_tests(surfaces, barriers)
    report['fixed_beams'] = sum(1 for n, *_ in segments if n.startswith('fence'))
    write_rows(qa/'axes.csv', 'kind,s,x,z,dx,dz', axes)
    write_rows(qa/'routes.csv', 'run,x,y,z', routes)
    write_rows(qa/'branches.csv', 'run,x,y,z', branches)
    write_rows(qa/'profiles.csv', 'surface,s_axis_plus_1m,x,y,z,dx,dz,slope_pct,radius_24m', sections)
    write_rows(qa/'widths.csv', 'surface,s,x,z,outer_dx,outer_dz,beam_width_m', widths)
    write_rows(qa/'clearance.csv', 'run,native_mesh,enabled,closest_leg,plan_clearance_m', barriers.rows)
    write_rows(qa/'shots.csv', 'name,x,y,z,tx,ty,tz,fov', shots(loops))
    (qa/'lap-profile.json').write_text(json.dumps(lap_config(report), indent=2), encoding='utf8')
    print(json.dumps(report, indent=2))
    (qa/'survey.json').write_text(json.dumps(report, indent=2), encoding='utf8')

    # Keep Player switch masks and offline checks on a single source of truth.
    masks = {0: DEFAULT}
    for name, off in STOW.items():
        masks[int(name[4:]) * (-1 if name.startswith('dirt') else 1)] = off
    header = struct.pack('<4s4iB', b'CKT1', W, H, *ORIGIN, len(masks))
    for distance, ids in masks.items():
        header += struct.pack('<ii', distance, sum(1 << i for i in ids))
    data = gzip.compress(header+b''.join(layers), compresslevel=7, mtime=0)
    dest = ROOT/'Assets/Resources/Chukyo/Track/Field.bytes'
    dest.parent.mkdir(parents=True, exist_ok=True)
    dest.write_bytes(data)
    print(dest, len(data), 'bytes')


if __name__ == '__main__':
    if len(sys.argv)!=3:
        sys.exit(__doc__)
    main(*(Path(p) for p in sys.argv[1:]))
