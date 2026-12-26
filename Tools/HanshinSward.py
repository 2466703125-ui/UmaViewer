"""Bake Hanshin's local XZ mowing and harrow field. Needs numpy, scipy, shapely >=2.1.
    python Tools/HanshinSward.py path/to/Field.json path/to/Views/Refinement
Field.json is from HanshinSurvey.py: each clockwise profile is the local
native mesh inner boundary offset by +5 m, sampled about every 2 m. The
second input is the -hanshin-refine-survey triangle CSV directory.
The output is an appearance aid, never a replacement height or racing line.
"""
import gzip
import json
from pathlib import Path
import sys
import numpy as np
import shapely as sh
from scipy.spatial import cKDTree
from scipy.ndimage import gaussian_filter1d, map_coordinates, distance_transform_edt

W, H = 1024, 512
# Texture row zero is negative Z. Sample the centres of the 1 m texels.
Z, X = np.mgrid[:H, :W]
world = np.c_[X.ravel()+.5-W/2, Z.ravel()+.5-H/2]


def ramp(x, low, high):
    w = np.clip((x-low)/(high-low), 0., 1.)
    return w*w*(3.-2.*w)


def station(line):
    # Smooth the short facets of the source triangulation, not the surface.
    # Use the two adjacent segments, so the finish is just another point
    # on the ring. No angle discontinuity across +/-pi.
    p = gaussian_filter1d(line, 1.9, axis=0, mode='wrap')
    edges = np.roll(p, -1, axis=0)-p
    norms = np.linalg.norm(edges, axis=1)
    unit = edges/norms[:, None]
    j = cKDTree(p).query(world, distance_upper_bound=39)[1]
    mask = j < len(p)
    k = np.c_[j[mask]-1, j[mask]]
    v = world[mask, None, :]-p[k]
    along = np.clip((v*unit[k]).sum(axis=-1), 0., norms[k])
    d = v - unit[k]*along[:, :, None]
    which = (np.arange(len(k)), (d*d).sum(axis=2).argmin(axis=1))
    q = k[which]
    # Left of a clockwise tangent is the outward side in this XZ plane.
    lateral = np.full(len(j), -80.)
    lateral[mask] = 5 + (d[which]*unit[q, ::-1]*(-1, 1)).sum(axis=1)
    tangent = np.zeros((len(j), 2))
    t = np.roll(p, -1, axis=0) - np.roll(p, 1, axis=0)
    t /= np.linalg.norm(t, axis=1)[:, None]
    u = (along[which]/norms[q])[:, None]
    tn = t[q] + u*(t[(q+1) % len(t)] - t[q])
    tangent[mask] = tn/np.linalg.norm(tn, axis=1)[:, None]
    return lateral, tangent


def turf(inner, outer):
    a, v = inner
    b, w = outer
    # Favour the inner traffic band of each pass. At the diverging third and fourth
    # corners feather out *before* switching between incompatible offsets.
    # The common straight can be interpolated without attenuating the nap.
    # Once separated, centre each full-width pass so a distant branch
    # cannot suppress the opposite lane across the grass verge.
    pivot = 5.+np.clip((abs(a-b)-7.)*.46, 0., 8.)
    gap = np.sign(b-a)*((a+b)*.5-pivot)
    conflict = ramp(abs(a-b), 1.65, 3.5)
    weight = ramp(gap, -1.6, 1.6)
    strength = 1.-conflict*(1.-ramp(abs(gap), 1.5, 3.4))
    return a*weight+b*(1.-weight), v*weight[:, None]+w*(1.-weight[:, None]), strength


def encode(lateral, tangent, strength, width):
    # RG stores metres + 8 as an unsigned fixed-point value: 6 integer + 10 fractional
    # bits. Hardware bilinear filtering preserves the linear RG combination.
    # BA stores a unit tangent scaled by coverage, neutral is exactly 128.
    q = np.rint((np.clip(lateral, -8., 40.) + 8.) * 1024).astype(int)
    amplitude = strength*ramp(lateral, -.8, .85)*(1.-ramp(lateral, width-1., width+3.))
    ba = 128 + np.rint(tangent*amplitude[:, None]*127)
    return np.c_[q >> 8, q & 255, ba].astype('u1').reshape(H, W, 4)


def check(name, path, layer):
    assert abs(path).max(axis=0)[0] < W/2-32 and abs(path).max(axis=0)[1] < H/2-26
    coords = (path + (W/2-.5, H/2-.5))[:, ::-1].T
    sample = np.stack([map_coordinates(c.astype(float), coords, order=1)
                       for c in np.moveaxis(layer, 2, 0)], axis=1)
    lat = (sample[:, 0]*256+sample[:, 1])/1024-8
    tn = (sample[:, 2:]-128)/127
    t = np.roll(path, -2, axis=0) - np.roll(path, 2, axis=0)
    t /= np.linalg.norm(t, axis=1)[:, None]
    strength = np.linalg.norm(tn, axis=1)
    active = strength > .5
    cos = ((t*tn).sum(axis=1)/np.maximum(.001, strength))[active]
    errors = np.degrees(np.arccos(np.clip(cos, -1, 1)))
    print(name, 'active/total', active.sum(), len(path),
          'delta5m P50/P95/max', np.percentile(abs(lat[active]-5), [50,95,100]).round(3),
          'heading deg P95/max', np.percentile(errors, [95,100]).round(3))
    assert active.mean() > .90 and np.percentile(errors, 95) < 3
    triangles = faces('dirt' if name == 'dirt' else 'turf')
    points = sh.points(path)
    miss = sh.distance(points, triangles[sh.STRtree(triangles).nearest(points)])
    print(' native triangles', len(triangles), 'miss >5cm', (miss > .05).sum(),
          'maximum miss (m)', round(miss.max(), 3))
    assert np.percentile(miss, 95) < .05


def faces(mesh):
    source = np.vstack([np.loadtxt(Path(sys.argv[2]) / (mesh+'_lm0'+str(i)+'-triangles.csv'),
                       delimiter=',', skiprows=1) for i in range(2)])
    return sh.polygons(source[:,1:].reshape(-1,3,5)[:,:,[0,2]].round(3))


def chutes(layer):
    # Short turf starts are open spurs, not loops. End points come from
    # the measured turf island (including the turf lead-in beside the
    # sand). Interpolate the maintenance line across each splayed end,
    # keeping priority on the continuous running lanes at the joins.
    # (start inside edge, end inside edge, working width)
    spurs = [
        ((421.6, -184.0), (304., -188.3), 24.6),
        ((505.2, -146.5), (373., -161.1), 31.5),
        ((-254.7, 235.9), (-164., 208.9), 24.5),
        ((-216.9, 185.3), (-136., 172.6), 25.0),
    ]
    old = layer.reshape(-1, 4)
    for a, b, width in spurs:
        t = np.subtract(b, a)
        length = np.linalg.norm(t)
        t /= length
        d = world - a
        u = d[:,0]*t[0]+d[:,1]*t[1]
        v = d[:,1]*t[0]-d[:,0]*t[1]
        active = (u > -5) & (u < length) & (v > -3.) & (v < width+3.)
        ix = np.nonzero(active)[0]
        previous = old[ix].astype(float)
        q = v[ix]
        strength = np.linalg.norm((previous[:,2:]-128)/127, axis=1)
        gate = ramp(q,-2.,.35)*(1.-ramp(q,width-1.,width+2.))*(1.-ramp(u[ix],length-11.,length))
        # Keep a feather at the tangent change. The data is only sampled
        # on the matching turf triangles, so these bands cannot cover any
        # paved area, a sand track, or an infield crossing.
        chosen = (strength < .45) & (gate > .18)
        amp = gate[chosen]*(1-ramp(strength[chosen],.03,.48))
        # The outermost 3 m of the southern apron run off the atlas.
        # Fade the pass there instead of smearing a clamped edge texel.
        amp *= 1-ramp(world[ix[chosen],1], 251., 255.)
        lane = np.rint((q[chosen]+8.)*1024).astype(int)
        old[ix[chosen],:2] = np.c_[lane>>8,lane&255]
        old[ix[chosen],2:] = 128 + np.rint(amp[:,None]*127*t)


def feather(layer):
    # Where a chute meets a bend, bilinear interpolation must never race
    # through several stripes inside one texel. Suppress both sides of
    # discontinuous pairs, with a short fade along the seam.
    d = layer[:,:,0].astype(float)*.25 + layer[:,:,1]/1024 - 8.
    seam = np.zeros_like(d, dtype=bool)
    for axis in [0,1]:
        jump = abs(d-np.roll(d,1,axis=axis))>2.45
        seam |= jump | np.roll(jump,-1,axis=axis)
    scale = ramp(distance_transform_edt(~seam), 0., 1.75)
    layer[:,:,2:] = 128 + np.rint((layer[:,:,2:].astype(float)-128)*scale[:,:,None])


def steeple(layer):
    # Spring 2025 A-course: noshiba alone on the jumps island. The second
    # connected turf polygon includes the banking, spurs and both crossovers.
    raw = faces('turf')
    shape = sh.union_all(raw[sh.area(raw)>.000001], grid_size=.001)
    shape = shape.buffer(.022, join_style=2).buffer(-.022, join_style=2)
    islands = sorted(sh.get_parts(shape), key=lambda p: -p.area)
    ring, jumps = islands[:2]
    assert 37000 < jumps.area < 40000 and jumps.contains(sh.Point(92.5109,85.28572))
    # Cover the complete filter footprint all the way to the island edge.
    # Table entries do not create geometry: the authored triangle test in
    # HanshinNature still decides whether and where to place each root.
    padded = jumps.buffer(1.55)
    assert padded.disjoint(ring.buffer(1.55))
    mask = sh.contains_xy(padded, world[:,0], world[:,1]).reshape(H,W)
    layer[mask] = (255,255,128,128)
    print('steeple turf area (m2)', round(jumps.area,2), 'padded texels', mask.sum())



def main():
    if len(sys.argv) != 3:
        sys.exit(__doc__)
    profiles = json.loads(Path(sys.argv[1]).read_text(encoding='utf-8'))['profiles']
    paths = {key: np.array(v)[:, :2] for key, v in profiles.items()}
    fields = {key: station(path) for key, path in paths.items()}
    grass = encode(*turf(fields['inner'], fields['outer']), 29.)
    chutes(grass)
    feather(grass)
    steeple(grass)
    sand = encode(*fields['dirt'], 1., 25.)
    for name, path in paths.items():
        check(name, path, sand if name == 'dirt' else grass)
    dest = Path(__file__).resolve().parents[1]/'Assets/Resources/HanshinSward.bytes'
    blob = gzip.compress(b'HSW1'+grass.tobytes()+sand.tobytes(), compresslevel=7, mtime=0)
    print('compressed bytes', len(blob), 'texture bytes', grass.nbytes+sand.nbytes)
    dest.write_bytes(blob)


if __name__ == '__main__':
    main()
