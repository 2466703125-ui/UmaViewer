"""Kyoto 10008. Rail tracing, clockwise traversals and maintenance vectors.

    py -B Tools/KyotoTrackSurvey.py D:/.../Kyoto-20261226 [--routes-only]

Survey/ is the local native export. Park/jumps.csv is only needed for the
final field. XY in plan is always Unity X,Z. Profiles and capture coordinates
are in Unity X,Y,Z. The shipped resource contains fields, no source faces.
"""
from __future__ import annotations
import argparse
import csv
import gzip
import json
from pathlib import Path
import re
import struct

import numpy as np
import shapely as sh
from scipy.spatial import cKDTree
from scipy.ndimage import map_coordinates

# Venue-independent triangle, field encoding and metric primitives. The
# default Tokyo turn direction, switches, branches and jumps do not apply.
from TokyoTrackSurvey import (Surface, Line, tri, norm, unit, local_field,
                              smooth, pack, quiet_seams, write_rows)

SPEC = {
    # JRA A course, lap, straight, elevation range, min/max width in metres.
    'turf-inner': (1782.8, 328.4, 3.1, 27., 38.),
    'turf-outer': (1894.3, 403.7, 4.3, 24., 38.),
    'dirt': (1607.6, 329.1, 3., 25., 25.),
}


class Clockwise(Line):
    def at(self, s):
        return super().at(-np.asarray(s))


def outside(t):
    return t[..., ::-1]*(-1., 1.)


def route(surface, name, ring, finish, fences, output, profiles):
    official, straight, rise, narrow, wide = SPEC[name]
    ref = Clockwise(ring, 1., finish)
    assert abs(ref.length-official) < 14., (name, ref.length, official)
    s, p = ref.sample(.5)
    h, err = surface.heights(p)
    # The model's sand sheet misses the reference by up to 49 mm in
    # one bend. Record it separately. The walk below may never leave it.
    assert err.max() < (.051 if name=='dirt' else .001), (name, p[err.argmax()], err.max())
    left, right = ref.at(s-12.)-p, ref.at(s+12.)-p
    cross = abs(left[:, 0]*right[:, 1]-left[:, 1]*right[:, 0])
    radius = norm(left)*norm(right)*norm(left-right)/np.maximum(1.e-8, 2.*cross)
    xyz = np.column_stack([p[:, 0], h, p[:, 1]])
    for k, (pos, t) in enumerate(zip(xyz, ref.heading(s))):
        profiles.append([name, round(s[k], 4), *pos.round(5), *t.round(7),
                         round(radius[k], 1) if radius[k]<4000 else '', round(err[k], 6)])

    # The gait controller follows explicit chords. Test the actual chords
    # including the final closure, not just a smooth interpolant.
    walk = Clockwise(ring, 1.10, finish)
    _, v = walk.sample(5.5)
    v = np.vstack([v, v[0]]).round(6)
    y, miss = surface.heights(v)
    path = sh.LineString(v)
    assert path.is_ring and not sh.is_ccw(path) and miss.max() < .001
    chords = sh.linestrings(np.stack([v[:-1], v[1:]], axis=1))
    steps = sh.length(chords)
    assert steps.max() < 6.
    near = fences.nearest(chords)
    clearance = sh.distance(chords, fences.geometries[near])
    assert clearance.min() > .66, (name, clearance.min(), v[clearance.argmin()])
    target = sh.get_coordinates(sh.segmentize(path, .1))
    ground, gap = surface.heights(target)
    assert gap.max() < .001, (name, gap.max(), target[gap.argmax()])
    output.extend(['lap-'+name, x, round(yy, 6), z] for (x,z), yy in zip(v, y))
    report = dict(jra_m=official, jra_straight_m=straight, jra_rise_m=rise,
                  jra_width_m=[narrow, wide], rail_axis_m=round(ring.length, 5),
                  reference_1m=round(ref.length, 5),
                  delta_m=round(ref.length-official, 5),
                  reference_miss_m=round(err.max(),6), off_surface_samples=int((err>.001).sum()),
                  reference_spatial_m=round(norm(np.diff(np.vstack([xyz,xyz[0]]),axis=0)).sum(), 5),
                  summit_to_finish_m=round(ref.length-s[h.argmax()], 2),
                  summit_xyz=xyz[h.argmax()].round(4).tolist(),
                  reference_height_range_m=round(np.ptp(h), 5),
                  approach_y=surface.heights(ref.at([-1000,-800,-600,-straight,-200,0]))[0].round(5).tolist(),
                  radius_24m_p05_m=round(np.percentile(radius, 5), 3),
                  walk_axis_m=round(walk.length, 5), legs=len(chords),
                  projected_m=round(path.length, 5), max_leg_m=round(steps.max(), 5),
                  min_fence_m=round(clearance.min(), 5), support_samples=len(ground),
                  height_range_m=round(np.ptp(ground), 5), max_surface_miss_m=round(gap.max(), 6),
                  max_rise_per_sample_m=round(np.abs(np.diff(ground)).max(), 5))
    return report, walk


def frame_list(loops):
    result = []
    for title, route_name, start, dx, lift, distance, tx, eye, fov in [
        ('kyoto-rail', 'turf-inner', -147., .12, 1.02, 2.8, -1.08, .84, 48),
        ('kyoto-turf-macro', 'turf-inner', -186., 1.12, .29, 1.8, .83, .10, 53),
        ('kyoto-dirt-macro', 'dirt', -212., 1.38, .43, 2.16, 1.79, .12, 54),
        ('kyoto-dirt-third', 'dirt', -645., 4., 1.47, 24., 2., .48, 59),
        ('kyoto-third-fork', 'turf-inner', -845., 17., 30., 108., 9., 0., 58),
        ('kyoto-outer-rise', 'turf-outer', -918., 5.4, 1.13, 77., 3., .77, 54),
        ('kyoto-outer-descent', 'turf-outer', -728., 5.1, 1.51, 51., 4., .56, 62),
        ('kyoto-inner-bend', 'turf-inner', -596., 4.4, 1.51, 26., 2.4, .49, 59),
        ('kyoto-fourth-merge', 'turf-outer', -492., 17., 32., 137., 5., 0., 63),
        ('kyoto-turf-straight', 'turf-inner', -304., 3.7, 1.44, 27., 3.4, .7, 56),
    ]:
        line, surface = loops[route_name]
        def at(station, lateral, height):
            p = line.at([station]) + lateral*outside(line.heading([station]))
            h, _ = surface.heights(p)
            return [round(p[0,0],5), round(h[0]+height,5), round(p[0,1],5)]
        result.append([title, *at(start,dx,lift), *at(start+distance,tx,eye), fov])
    return result


def spans(raw):
    """Measure top faces of permanent rail crowns. Only the ivory strip
    borders the inner side of each racing surface on the Yodo atlas."""
    for i in range(1,9):
        a = tri(raw,f'fence0{i}_H')
        b = a[:,:,:3]
        uv = a[:,:,4]
        n = unit(np.cross(b[:,1]-b[:,0], b[:,2]-b[:,0]))
        d = norm(b-b[:,[1,2,0]])
        use = (n[:,1]>.8) & (d.max(1)>.35) & (d.min(1)<.18) & (d.min(1)>.06)
        pending = {}
        for t in a[use]:
            p,q,r = np.roll(t,-norm(t[:,:3]-t[[1,2,0],:3]).argmin(),axis=0)
            if abs(q[4]-r[4])<.001:
                p,q = q,p
            key = tuple(sorted((tuple(q[:3]),tuple(r[:3]))))
            v = (q[:3]+p[:3])*.5
            if key in pending:
                yield i,round(t[:,4].max()*2048),pending.pop(key),v
            else:
                pending[key] = v


def trace(inner, plan, finish, eps):
    ring = Line(sh.Polygon(inner),0.,finish)
    s,x = ring.sample(.2)
    j = cKDTree(x).query(plan.mean(1))[1]
    h = ring.heading(s)
    dist = ((plan.mean(1)-x[j])*outside(h[j])).sum(1)
    keep = abs(dist)<eps
    q = plan[keep]
    rev = ((q[:,1]-q[:,0])*h[j[keep]]).sum(1)<0
    q[rev] = q[rev,::-1]
    q = q[np.argsort(s[j[keep]])]
    return q[norm(q.mean(1)-np.roll(q.mean(1),1,axis=0))>.04]


def axes(raw, turf, dirt, finish):
    plan = np.array([pair for _,row,*pair in spans(raw) if row==648])[:,:,[0,2]]
    main, median = sorted(turf.islands[0].interiors, key=lambda h:-h.length)[:2]
    a = trace(main,plan,finish,3.2)
    b = trace(median,plan,finish,4.4)
    c = trace(max(dirt.islands[0].interiors,key=lambda h:h.length),plan,finish,3.2)
    def node(line, px, pz):
        d = norm(line[:,0]-[px,pz])
        assert d.min()<.05
        return int(d.argmin())
    # Traces follow the positive boundary winding. Route generation reverses
    # the resulting completed rings. Never fill these openings in collision.
    cut = node(a,174.91,-139.59)
    switch = tri(raw.parent/'Switches','rachi_07_rachi_stringA_H')[:,:,:3]
    row = np.unique(switch.reshape(-1,3),axis=0)
    # 07 comprises two independent ropes; keep the one facing the turf.
    row = row[abs(row[:,1]-.82213)<.0001]
    assert len(row)==40 and row[:,2].max() < -140
    back = tri(raw.parent/'Switches','rachi_02_rachi_stringA_H')[:,:,:3]
    y = np.unique(back.reshape(-1,3),axis=0)
    def fit(v, count):
        return np.array([k.mean(0) for k in np.array_split(v[:,[0,2]],count)])
    second = fit(row,20)
    third = fit(y,26)
    tail = np.vstack([second,a[cut:].reshape(-1,2)])
    inner = np.vstack([a[:cut].reshape(-1,2),tail])
    # Short missing outer approach between the two actual ends at C4.
    # Use the ground survey and the tangents of both branches.
    approach = node(a,-315.28,156.18)
    fork = node(b,-439.18,164.25)
    merge = node(b,-444.95,-172.86)
    exit = node(a,-329.01,-181.25)
    control = np.array([[-344.,160.15],[-376.,164.6],[-404.,168.2],[-420.,168.6],[-430.,167.2]])
    outer = np.vstack([a[:approach].reshape(-1,2),control,b[fork:merge].reshape(-1,2),
                       third,a[exit:cut].reshape(-1,2),tail])
    return {'turf-inner':sh.Polygon(inner),'turf-outer':sh.Polygon(outer),
            'dirt':sh.Polygon(c.reshape(-1,2))}


def wall_parts(raw):
    for i in range(1,9):
        for suffix in ('','_H'):
            yield 0,tri(raw,f'fence0{i}{suffix}')[:,:,[0,2]]
    for name in sorted((raw.parent/'Switches').glob('rachi_0*-triangles.csv')):
        if 'shadow' not in name.stem:
            yield int(name.name[6:8]),tri(name.parent,name.name[:-14])[:,:,[0,2]]


def mowing_field(rings, finish, plane, dirt):
    # Extract a signed lateral offset and a continuous unit direction from
    # each rail independently. The solver assumes positive winding so only
    # the tangent, not the offset, is reversed for a right-handed circuit.
    def solve(name):
        offset, tangent = local_field(Line(rings[name], 0., finish), plane, 57.)
        return offset, -tangent
    if dirt:
        d, tangent = solve('dirt')
        coverage = smooth(d, -1.4, .43)*(1.-smooth(d, 24.1, 27.2))
    else:
        a, v = solve('turf-inner')
        b, w = solve('turf-outer')
        # Near the common straight interpolate both measurements. On
        # separate bends prefer the branch containing each point. Suppress
        # incoherent phases on the planted median between C3 and C4.
        separation = abs(a-b)
        transition = 1.07 + np.clip((separation-7.)*.51, 0., 12.8)
        gap = np.sign(b-a)*((a+b)*.5-transition)
        choose = smooth(gap,-1.3,1.3)
        d = b+(a-b)*choose
        tangent = w+(v-w)*choose[:,None]
        fade = 1.-smooth(separation, 2.1, 3.8)*(1.-smooth(abs(gap),.54,1.75))
        coverage = fade*smooth(d,-1.4,.43)*(1.-smooth(d,37.8,40.6))
    return d, tangent, coverage


def verify_field(data, line, origin):
    s, p = line.sample(.5)
    coords = (p-origin-.5)[:, ::-1].T
    rgba = np.stack([map_coordinates(c.astype(float),coords,order=1)
                     for c in np.moveaxis(data,2,0)],axis=1)
    d = (rgba[:,0]*256.+rgba[:,1])/1024.-8.
    heading = (rgba[:,2:]-128.)/127.
    live = norm(heading)>.5
    delta = np.degrees(np.arccos(np.clip((line.heading(s)*unit(heading)).sum(1), -1., 1.)))
    assert live.mean()>.96 and np.percentile(delta[live],95)<2.
    return dict(samples=len(s), live=int(np.count_nonzero(live)),
                offset_error_p95_m=round(np.percentile(abs(d[live]-1.10),95),5),
                heading_p95_deg=round(np.percentile(delta[live],95),5))


def jump_masks(path):
    # Kyoto no. 2, not no. 1, has water. No. 9 is a bank, no. 10 is
    # temporary and must not mark the permanent, flat sprint lane.
    with path.open(encoding='utf-8-sig', newline='') as stream:
        rows = {int(row['id']): row for row in csv.DictReader(stream)}
    def values(i, fields):
        return np.array([float(rows[i][k]) for k in fields.split()])
    jumps = np.array([values(i,'x z dx dz') for i in (2,1,3,4,5,6,7,8)])
    assert np.allclose(norm(jumps[:,2:]),1.,atol=.0005)
    corners = []
    for i in (2,9):
        x, z, dx, dz = values(i,'x z dx dz')
        width, height, depth, h = values(i,'width height depth y')
        assert width>3. and depth>2.
        lo, hi = (.43,3.27) if i==2 else (-.5*depth-.045,.5*depth+.045)
        half = width*.5+.025
        for u,v in ((lo,-half),(lo,half),(hi,half),(hi,-half)):
            corners.append([x+u*dx-v*dz, h+height+.5, z+u*dz+v*dx])
    return jumps.astype('<f4').tobytes()+np.array(corners,dtype='<f4').tobytes()


def export_field(qa, rings, finish, loops, report):
    width, height = 1152, 512
    origin = np.array([-576,-256])
    z, x = np.mgrid[:height,:width]
    plane = np.column_stack([x.ravel(),z.ravel()])+.5+origin
    payload = [struct.pack('<4sIIii',b'KYT1',width,height,*origin),
               jump_masks(qa/'Park'/'jumps.csv')]
    for dirt in (False,True):
        surface = loops['dirt' if dirt else 'turf-inner'][1]
        bounds = np.asarray(sh.total_bounds(surface.polys)).reshape(2,2)
        assert (bounds[0] > origin).all() and (bounds[1] < origin+[width,height]).all()
        d, v, coverage = mowing_field(rings,finish,plane,dirt)
        starts(d,v,coverage,plane,dirt)
        layer = pack(d,v,coverage).reshape(height,width,4)
        quiet_seams(layer)
        if not dirt:
            jumps = sh.union_all(surface.islands[1:3])
            assert not sh.intersects(jumps.buffer(1.55),surface.islands[0].buffer(1.55))
            mask = sh.contains_xy(jumps.buffer(1.55), plane[:,0], plane[:,1])
            layer[mask.reshape(height,width)] = (255,255,128,128)
        payload.append(layer.tobytes())
        for name,(walk,base) in loops.items():
            if base==surface:
                report[name]['field'] = verify_field(layer,walk,origin)
    blob = gzip.compress(b''.join(payload),compresslevel=7,mtime=0)
    dest = Path(__file__).resolve().parents[1]/'Assets/Resources/KyotoTrackPlan.bytes'
    dest.write_bytes(blob)
    print(dest,len(blob),'bytes')


def starts(d,v,coverage,plane,dirt):
    # The northern grass extension follows the 1600/1800 starts, the
    # southern extension serves 2400. One separate turf start bends toward
    # the dirt 1400 chute. All alignments are local to Yodo.
    from TokyoTrackSurvey import spur_field
    chutes = [
        ([(505.,-154.),(327.,-168.),(240.,-174.),(126.,-179.),(43.,-180.)],35.),
        ([(-522.,182.),(-478.,175.),(-436.,169.),(-394.,165.),(-332.,159.),(-299.,154.)],35.),
        ([(323.,-138.),(245.,-144.),(162.,-151.),(112.,-149.),(76.,-148.)],26.),
    ]
    for controls,width in (chutes[2:] if dirt else chutes):
        # Reversed controls provide the positive offset convention.
        ix, delta, heading, amp = spur_field(controls[::-1],plane,width)
        prefer = ((d[ix]<-3.) | (d[ix]>(26. if dirt else 39.))) & (amp>coverage[ix]+.02) & (amp>.02)
        at = ix[prefer]
        d[at],v[at],coverage[at] = delta[prefer],-heading[prefer],amp[prefer]


def main(qa, routes_only):
    raw = qa/'Survey'
    marker = (raw/'markers.txt').read_text(encoding='utf-8-sig').split(')')[0]
    finish = np.array([float(v) for v in re.findall(r'[-+]?[0-9.]+', marker)])[[0,2]]
    if norm(finish-(24.257,102.409))>.05:
        raise ValueError('Use the 10008 native survey, not another track')
    out = qa/'Track'
    out.mkdir(exist_ok=True,parents=True)
    turf,dirt = Surface(raw,'turf'),Surface(raw,'dirt')
    rings = axes(raw,turf,dirt,finish)
    walls = list(wall_parts(raw))
    rails = np.vstack([p for k,p in walls if k in (0,3,7)])
    fences = sh.STRtree(sh.linestrings(np.concatenate([rails,rails[:,:1]],axis=1)))
    routes, profiles, loops, report = [], [], {}, {}
    for name,ring in rings.items():
        assert ring.is_valid
        surface = dirt if name=='dirt' else turf
        stats, walk = route(surface,name,ring,finish,fences,routes,profiles)
        assert walk.heading([0])[0,0]>.95
        report[name] = stats
        loops[name] = walk,surface
        print(name,stats['reference_1m'],stats['height_range_m'],stats['min_fence_m'])
    write_rows(out/'routes.csv','run,x,y,z',routes)
    write_rows(out/'profiles.csv','run,s_axis_plus_1m,x,y,z,dx,dz,radius_24m,miss_m',profiles)
    write_rows(out/'shots.csv','name,ex,ey,ez,tx,ty,tz,fov',frame_list(loops))
    if not routes_only:
        export_field(qa,rings,finish,loops,report)
    (out/('routes-only.json' if routes_only else 'survey.json')).write_text(
        json.dumps(report,indent=2),encoding='utf8')


if __name__ == '__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('qa', type=Path)
    cli.add_argument('--routes-only',action='store_true')
    args = cli.parse_args()
    main(args.qa,args.routes_only)
