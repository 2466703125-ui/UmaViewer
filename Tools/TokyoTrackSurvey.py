"""Tokyo 10006. Surface survey, closed traversals and metric maintenance atlas.

Run with the local Player CSV export. Paths are explicit to prevent accidentally
substituting Hanshin's mesh or overwriting a previous measurement.
    python -B Tools/TokyoTrackSurvey.py .../Survey .../Track
Python 3.10+, numpy, scipy, shapely 2.1+. All plan arrays use X,Z. Unity CSV
uses X,Y,Z in metres. The raw triangles never go into the generated asset.
"""
from __future__ import annotations
import csv
import gzip
import json
from pathlib import Path
import struct
import sys

import numpy as np
from scipy.ndimage import gaussian_filter1d, map_coordinates, distance_transform_edt
from scipy.spatial import cKDTree
import shapely as sh


def tri(raw: Path, name: str):
    a = np.loadtxt(raw / (name + '-triangles.csv'), delimiter=',', skiprows=1, ndmin=2)
    return a[:, 1:].reshape(-1, 3, 5)


def norm(a):
    return np.linalg.norm(a, axis=-1)


def unit(a):
    return a / np.maximum(norm(a)[..., None], 1e-12)


def outward(t):
    # On a positive (CCW) ring the outside is to the right of the tangent.
    return t[..., ::-1] * (1, -1)


def smooth(t, a, b):
    v = np.clip((t-a)/(b-a), 0., 1.)
    return v*v*(3.-2.*v)


def write_rows(path, headers, rows):
    with path.open('w', encoding='utf8', newline='') as file:
        writer = csv.writer(file)
        writer.writerow(headers.split(','))
        writer.writerows(rows)


class Surface:
    """Use the polygon union only to identify perimeters. For every support
    and height test go back to an individual, unrounded source triangle."""
    def __init__(self, raw, name):
        p = np.concatenate([tri(raw, name + '_lm0' + str(i)) for i in range(2)])
        a = p[:, :, [0, 2]]
        shapes = sh.polygons(a)
        use = sh.area(shapes) > 1.e-7
        self.y = p[use, :, 1]
        self.faces = a[use]
        self.polys = shapes[use]
        self.tree = sh.STRtree(self.polys)
        merged = sh.union_all(self.polys, grid_size=.001)
        # Heal mm-scale cracks between atlas parts *for tracing only*.
        merged = merged.buffer(.018, join_style=2).buffer(-.018, join_style=2)
        self.islands = sorted(sh.get_parts(merged), key=lambda poly: -poly.area)
        print(name, len(self.faces), 'plan faces', sh.total_bounds(self.polys))
        for i, polygon in enumerate(self.islands[:6]):
            print(' island', i, round(polygon.area, 2), np.round(polygon.bounds, 2),
                  'inner lengths', sorted([round(r.length, 2) for r in polygon.interiors], reverse=True)[:5])

    def heights(self, p):
        pts = sh.points(p)
        idx = self.tree.nearest(pts)
        miss = sh.distance(pts, self.polys[idx])
        a = self.faces[idx]
        basis = (a[:, 1:] - a[:, :1]).transpose((0, 2, 1))
        xy = np.linalg.solve(basis, (p-a[:, 0])[..., None])[..., 0]
        w = np.column_stack([1.-xy.sum(axis=1), xy])
        return (w*self.y[idx]).sum(axis=1), miss


class Line:
    """Lift an offset of an actual internal boundary, starting at the finish."""
    def __init__(self, inner, shift, finish):
        off = inner.buffer(shift, quad_segs=10)
        self.line = sh.orient_polygons(off).exterior
        self.length = self.line.length
        self.zero = self.line.project(sh.Point(finish))
        assert self.line.is_simple and self.line.is_ccw

    def at(self, stations):
        s = (self.zero + np.asarray(stations)) % self.length
        return sh.get_coordinates(sh.line_interpolate_point(self.line, s))

    def heading(self, s, half=6):
        return unit(self.at(np.asarray(s)+half)-self.at(np.asarray(s)-half))

    def sample(self, step):
        s = np.linspace(0, self.length, round(self.length/step), endpoint=False)
        return s, self.at(s)


def local_field(line, plane, extent):
    """Find the closest segment of a smooth reference in plan. Evaluate
    signed normal offset in metres and interpolate unit directions separately.
    The finish is an interior point of the periodic fit, including its slope."""
    s, p = line.sample(1.)
    p = gaussian_filter1d(p, 3.6, axis=0, mode='wrap')
    segments = np.roll(p, -1, axis=0)-p
    lengths = norm(segments)
    dirs = unit(segments)
    tangent = unit(np.roll(p, -1, axis=0)-np.roll(p, 1, axis=0))
    nearest = cKDTree(p).query(plane, distance_upper_bound=extent)[1]
    ok = nearest < len(p)
    k = np.column_stack([nearest[ok]-1, nearest[ok]])
    v = plane[ok, None, :]-p[k]
    along = np.clip((v*dirs[k]).sum(axis=2), 0., lengths[k])
    gap = v-dirs[k]*along[..., None]
    ix = np.arange(len(k)), np.argmin((gap*gap).sum(axis=2), axis=1)
    j = k[ix]
    frac = (along[ix]/lengths[j])[:, None]
    heading = np.zeros((len(plane), 2))
    heading[ok] = unit(tangent[j]+(tangent[(j+1) % len(p)]-tangent[j])*frac)
    distance = np.full(len(plane), -64.)
    distance[ok] = (gap[ix]*outward(dirs[j])).sum(axis=1)
    return distance, heading


def pack(distance, direction, amplitude):
    # RG is a two-channel linear fixed point distance, 1/1024 m. Tangent
    # magnitude carries coverage. Filtering must be linear and free of sRGB.
    q = np.rint(1024*(np.clip(distance, -8., 51.)+8.)).astype('i4')
    flow = 128 + np.rint(direction * amplitude[:, None] * 127)
    return np.column_stack((q >> 8, q & 255, flow)).astype('u1')


def quiet_seams(a):
    # Adjacent independent maintenance paths may carry unrelated distances.
    # Fade the tangent before crossing a discontinuity in the RG phase.
    d = a[:, :, 0].astype(float)*.25 + a[:, :, 1]/1024.
    seam = np.zeros_like(d, dtype=bool)
    for axis in (0, 1):
        jump = np.abs(d-np.roll(d, 1, axis=axis)) > 1.75
        seam |= jump | np.roll(jump, -1, axis=axis)
    scale = smooth(distance_transform_edt(~seam), 0., 1.64)
    a[:, :, 2:] = 128+np.rint((a[:, :, 2:].astype(float)-128.)*scale[..., None])


PERMANENT = [f'fence0{i}_H' for i in range(1, 9)]
MOBILE = [f'rachi_0{i}_H' for i in range(3, 9)]


def spans(raw):
    """Pair the two triangles of each top face by its exact shared diagonal.
    Green / ochre / ivory UV strips were sampled in Tokyo's base00 atlas.
    Traces require two standard 8 cm sections. Custom Y-junction mitres and
    special end caps still render but are poor sources for inner alignment."""
    selected = []
    for name in PERMANENT + MOBILE:
        pending = {}
        p = tri(raw, name)
        lo, hi = p[:, :, 4].min(1), p[:, :, 4].max(1)
        tags = np.where((abs(hi-.404297)<.001) & (abs(lo-.392578)<.001), 1,
               np.where((abs(hi-.451172)<.001) & (abs(lo-.44020)<.001), 2,
               np.where((abs(hi-.4982)<.001) & (abs(lo-.486328)<.001), 3, 0)))
        for tag, t in zip(tags[tags>0], p[tags>0]):
            d = norm(t[:, :3]-t[[1, 2, 0], :3])
            a = d.argmin()
            if not .069 < d[a] < .096 or max(d)<.35:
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
    return selected


def inner_beam(surface, kind, segments, finish):
    hole = sh.Polygon(max(surface.islands[0].interiors, key=lambda x: x.length))
    edge = Line(hole, 0., finish)
    s, xy = edge.sample(.4)
    heading = edge.heading(s)
    tag = np.array([r[1] for r in segments])
    ends = np.array([r[2:4] for r in segments])[:, :, [0, 2]]
    centres = ends.mean(axis=1)
    nearest = cKDTree(xy).query(centres)[1]
    offset = ((centres-xy[nearest])*outward(heading[nearest])).sum(1)
    keep = (tag == (3 if kind=='turf' else 2)) & (abs(offset)<2.5)
    oriented = ends[keep]
    reverse = ((oriented[:, 1]-oriented[:, 0])*heading[nearest[keep]]).sum(1)<0
    oriented[reverse] = oriented[reverse, ::-1]
    oriented = oriented[s[nearest[keep]].argsort()]
    mid = oriented.mean(axis=1)
    unique = oriented[norm(mid-np.roll(mid, 1, axis=0))>.04]
    join = norm(unique[:, 1]-np.roll(unique[:, 0], -1, axis=0))
    # Connect only in the virtual distance reference, e.g. over the goal
    # opening. Never send a made-up bridge to the mesh or collision layers.
    if max(join)>6.0:
        raise ValueError(f'Unexpected break in {kind} inner rail, {max(join):.2f} m')
    contour = sh.Polygon(unique.reshape((-1, 2)))
    assert contour.is_valid and 1800 < contour.length < 2150
    return hole, contour, join[join>.04]


def default_fences(raw):
    names = [f'fence0{i}' for i in range(1, 9)] + PERMANENT
    for i in (2, 3, 4, 6, 7, 8):
        names.append(f'rachi_0{i}_001')
        if i>=3:
            names.append(f'rachi_0{i}_H')
    points = np.vstack([tri(raw, n)[:, :, [0, 2]] for n in names])
    # Even vertical and thin faces count. Test every edge of each triangle.
    return sh.STRtree(sh.linestrings(np.concatenate([points, points[:, :1]], axis=1)))


def chord_check(surface, fences, route):
    chords = sh.linestrings(np.stack([route[:-1], route[1:]], axis=1))
    inds = fences.nearest(chords)
    distances = sh.distance(chords, fences.geometries[inds])
    samples = sh.get_coordinates(sh.segmentize(sh.LineString(route), .15))
    h, miss = surface.heights(samples)
    assert miss.max()<.0001 and distances.min()>.62, (miss.max(), distances.min())
    return dict(legs=len(chords), projected_m=round(sh.length(chords).sum(), 6),
                support_samples=len(samples), max_surface_miss_m=round(miss.max(), 6),
                height_range_m=round(np.ptp(h), 6), min_fence_m=round(distances.min(), 6))


def course_data(surface, name, rail, edge, gaps, finish, fences, routes, profiles):
    reference = Line(rail, 1., finish)
    # Radius ~40 mm plus about 1 m from the track-facing edge of the
    # handrail. The official distance is independent of our avatar path.
    walk = Line(rail, 1.05, finish)
    _, p = walk.sample(9.)
    p = np.vstack([p, p[0]]).round(6)
    y, err = surface.heights(p)
    assert max(err) < .0001
    routes.extend(['lap-'+name, x, round(yy, 6), z] for (x,z), yy in zip(p, y))
    stats = chord_check(surface, fences, p)
    s, samples = reference.sample(.6)
    h, miss = surface.heights(samples)
    assert max(miss) < .0001
    left = reference.at(s-12.)-samples
    right = reference.at(s+12.)-samples
    radius = norm(left)*norm(right)*norm(left-right)/np.maximum(1.e-7, 2.*abs(np.cross(left, right)))
    tangents = reference.heading(s)
    for i, (x, z) in enumerate(samples):
        profiles.append([name, round(s[i], 3), round(x, 5), round(h[i], 5), round(z, 5),
                         *tangents[i].round(7), round(radius[i], 1) if radius[i]<4000 else '',
                         round(miss[i], 6)])
    path = np.column_stack([samples, h])
    spatial = norm(path-np.roll(path, -1, axis=0)).sum()
    reference_heights = surface.heights(reference.at([-525.9,-460.,-300.,0.]))[0]
    stats.update(mesh_inner_m=round(edge.length, 5), rail_axis_m=round(rail.length, 5),
                 reference_1m=round(reference.length, 5), reference_spatial_m=round(spatial, 5),
                 reference_to_goal_y=reference_heights.round(5).tolist(),
                 interpolated_rail_breaks_m=gaps.round(5).tolist(), offset_105cm_m=round(walk.length, 5))
    return stats, walk


def spur_field(controls, plane, extent):
    """Open start tracks only. Interpolate the flared entries with a cubic.
    Use locally measured posts and end points, not a second full loop."""
    from scipy.interpolate import CubicSpline
    controls = np.array(controls)
    s = np.r_[0, np.cumsum(norm(np.diff(controls, axis=0)))]
    curve = CubicSpline(s, controls, bc_type='natural')
    v = np.linspace(0., s[-1], round(s[-1]))
    p = curve(v)
    nearest = cKDTree(p).query(plane, distance_upper_bound=extent+5.)[1]
    valid = nearest < len(p)
    i = np.flatnonzero(valid)
    j = nearest[i]
    delta = plane[i]-p[j]
    t = unit(curve(v[j], 1))
    local = v[j] + (delta*t).sum(axis=1)
    tangent = unit(curve(np.clip(local, 0., s[-1]), 1))
    distance = ((plane[i]-curve(np.clip(local, 0., s[-1])))*outward(tangent)).sum(1)
    strength = smooth(local, 0., 4.)*(1.-smooth(local, s[-1]-16., s[-1]))
    strength *= smooth(distance, -1.3, .65)*(1.-smooth(distance, extent-2., extent+2.))
    return i, distance, tangent, strength


def surface_layer(surface, name, line, plane, height, width):
    grass = name=='turf'
    dist, tangent = local_field(line, plane, 56. if grass else 34.)
    maximum = 43. if grass else 26.
    amp = smooth(dist, -1.4, .41)*(1.-smooth(dist, maximum-1.4, maximum+2.))
    if grass:
        # The outer 2,000 m chute joins the turn beyond rachi_03 then
        # follows rachi_08 and _04. The 1,800 m start cuts in obliquely.
        # The sprint launch and dirt mile lead-in have parallel guides.
        # The tangent is local to each strip, carried by the same atlas as
        # the curved racing line. Suppress seams instead of stretching stripes.
        branches = [
            ([(-462., 139.),(-460., 82.),(-456., 12.),(-454.9,-21.5),(-440.6,-77.7),
              (-403.8,-132.2),(-383.1,-150.9),(-351.6,-168.1),(-323.8,-178.1),
              (-297.1,-180.8),(-240.,-179.7),(-165.,-178.7)], 35.),
            ([(-455.5,-17.3),(-433.1,-39.2),(-397.6,-72.1),(-356.,-111.),
              (-328.,-137.5),(-306.,-149.3)], 32.),
            ([(-396.,-178.5),(-323.,-178.1),(-296.,-180.9),(-252.,-180.),(-171.,-179.)], 34.),
            ([(-388.,-150.2),(-340.,-149.8),(-285.,-150.3),(-194.,-149.7)], 27.)
        ]
        outside = (dist < -3.5) | (dist > 39.)
        for nodes, extent in branches:
            i, d, v, a = spur_field(nodes, plane, extent)
            win = outside[i] & (a > amp[i]+.02) & (a > .02)
            j = i[win]
            tangent[j] = v[win]
            dist[j], amp[j] = d[win], a[win]
    layer = pack(dist, tangent, amp).reshape(height, width, 4)
    quiet_seams(layer)
    if grass:
        jumps = surface.islands[1]
        assert 45000 < jumps.area < 46200 and jumps.contains(sh.Point(182.142,142.394))
        mask = sh.contains_xy(jumps.buffer(1.55), plane[:,0], plane[:,1])
        assert not sh.intersects(jumps.buffer(1.55), surface.islands[0].buffer(1.55))
        layer[mask.reshape(height, width)] = (255, 255, 128, 128)
    return layer


def verify_layer(layer, line, origin):
    s, p = line.sample(.5)
    uv = (p-origin-.5)[:, ::-1].T
    rgba = np.stack([map_coordinates(channel.astype(float), uv, order=1)
                     for channel in np.moveaxis(layer, 2, 0)], axis=1)
    d = (rgba[:, 0]*256.+rgba[:, 1])/1024.-8.
    heading = (rgba[:, 2:]-128.)/127.
    live = norm(heading)>.5
    t = line.heading(s)
    delta = np.degrees(np.arccos(np.clip((t*unit(heading)).sum(1), -1., 1.)))
    assert live.mean()>.99 and np.percentile(delta[live], 95)<1.7
    return dict(samples=len(s), live=int(np.count_nonzero(live)),
                offset_error_p95_m=round(np.percentile(abs(d[live]-1.05),95),5),
                heading_p95_deg=round(np.percentile(delta[live],95),5))


def shot_list(loops):
    rows = []
    for title, typ, station, side, high, forward, target, lift, fov in [
        ('track-turf-straight','turf',-280., 3.3,1.48,19.,3.,.60,57),
        ('track-turf-bend','turf', 249., 4.5,1.51,25.,2.5,.51,60),
        ('track-turf-close','turf',-183.,1.3,.33,1.44,1.13,.11,53),
        ('track-dirt-close','dirt',-221.,1.8,.48,2.34,1.63,.09,55),
        ('track-dirt-bend','dirt', 219.,4.,1.42,25.,1.8,.60,60),
        ('track-rail','turf',-149., .11,1.04,2.,-1.04,.75,48),
        ('track-fork','turf', 414.,25.,19.,63.,6.,0.,65),
        ('track-rise','turf',-475.,8.,1.09,73.,5.,1.06,44),
        ('track-fourth','turf',-680.,18.,28.,119.,7.,0.,55)
    ]:
        line, surface = loops[typ]
        def at(s, x, y):
            p = line.at([s]) + x*outward(line.heading([s]))
            h, miss = surface.heights(p)
            return [round(p[0,0],5), round(h[0]+y,5), round(p[0,1],5)]
        rows.append([title, *at(station,side,high), *at(station+forward,target,lift), fov])
    return rows


def main(raw, qa):
    import re
    marker = (raw/'markers.txt').read_text(encoding='utf-8-sig').split(')')[0]
    finish = np.array([float(v) for v in re.findall(r'[-+]?[0-9.]+', marker)])[[0, 2]]
    if norm(finish-(-217.2498,178.6262))>.12:
        raise ValueError('Only use the Tokyo 10006 native export')
    qa.mkdir(exist_ok=True, parents=True)
    segments = spans(raw)
    fences = default_fences(raw)
    width, height = 1024, 512
    origin = np.array([-512.,-256.])
    z, x = np.mgrid[:height,:width]
    plane = np.column_stack([x.ravel(),z.ravel()])+.5+origin
    jumps = list(csv.DictReader((qa.parent/'Park'/'jumps.csv').open(encoding='utf-8-sig')))
    assert [int(row['id']) for row in jumps]==list(range(1,9))
    header = struct.pack('<4sIIff',b'TKS2',width,height,*origin)
    header += b''.join(struct.pack('<4f',*(float(r[k]) for k in ['x','z','dx','dz'])) for r in jumps)
    layers, routes, profiles, loops, report = [], [], [], {}, {}
    for name in ('turf','dirt'):
        f = Surface(raw, name)
        edge, rail, gaps = inner_beam(f, name, segments, finish)
        stats, walk = course_data(f, name, rail, edge, gaps, finish, fences, routes, profiles)
        assert walk.heading([0])[0,0]<-.99  # native 2,400 m gate faces -X
        layer = surface_layer(f, name, Line(rail, 0., finish), plane, height, width)
        stats['field'] = verify_layer(layer, walk, origin)
        layers.append(layer.tobytes())
        loops[name] = (walk, f)
        report[name] = stats
        print(name, stats)
    blob = gzip.compress(header+b''.join(layers), compresslevel=7, mtime=0)
    dest = Path(__file__).resolve().parents[1]/'Assets/Resources/TokyoTrackPlan.bytes'
    dest.write_bytes(blob)
    print(dest, len(blob), 'bytes')
    write_rows(qa/'routes.csv','run,x,y,z',routes)
    write_rows(qa/'profiles.csv','run,s_axis_plus_1m,x,y,z,dx,dz,radius_24m,miss_m',profiles)
    write_rows(qa/'shots.csv','name,ex,ey,ez,tx,ty,tz,fov',shot_list(loops))
    (qa/'survey.json').write_text(json.dumps(report, indent=2), encoding='utf8')


if __name__ == '__main__':
    if len(sys.argv)!=3:
        sys.exit(__doc__)
    main(*(Path(p) for p in sys.argv[1:]))
