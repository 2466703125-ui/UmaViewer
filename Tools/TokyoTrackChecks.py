"""Independent plan checks for Tokyo 10006.

Run after TokyoTrackSurvey.py with the same Survey and Track directories.
This tests measured geometry and planned waypoints only. It neither starts
the Player nor makes assumptions about the steps taken by a loaded avatar.
"""
from pathlib import Path
import csv
import gzip
import json
import struct
import sys
import numpy as np
import shapely as sh
from scipy.interpolate import CubicSpline
from scipy.spatial import cKDTree
import TokyoTrackSurvey as survey
from TokyoTrackSurvey import Surface, Line, tri, norm, outward, write_rows

# The first point of each run is inside the chute, clear of the starting
# stalls (startPoint is a gate reference and not a walkable starting spot).
# Use the left-hand bend and the native gate heading in CourseGates.json.
STOW = {
    'turf2000': (5, 7),
    'turf1800': (1, 5),
    'turf1600': (5,),
    'dirt1600': (4, 6, 8),
}
def gate_controls():
    return {
      'turf2000': [( -465.5,123.),(-464.8,90.),(-463.8,50.),(-462.8,24.),(-462.,-14.),(-458.,-43.),(-450.,-68.),
                  (-438.,-93.),(-420.,-120.),(-401.,-139.),(-381.,-157.),(-357.,-169.),(-333.,-178.),(-310.,-183.),
                  (-287.,-184.),(-248.,-183.),(-185.,-182.),(-140.,-181.9),(-93.,-181.)],
      'turf1800':[(-431.,-48.),(-414.,-63.),(-399.,-75.),(-378.,-92.),(-355.,-110.),(-329.,-132.),
                  (-302.,-149.),(-275.,-158.),(-250.,-167.),(-218.,-176.),(-183.,-180.8),(-145.,-181.)],
      'turf1600':[(-269.,-183.),(-232.,-182.5),(-195.,-182.),(-155.,-181.8),(-113.,-181.)],
      'dirt1600':[(-368.,-154.3),(-333.,-154.),(-307.,-153.7),(-278.,-153.9),(-258.,-154.3),(-210.,-154.),(-168.,-153.),(-123.,-152.)],
    }


def branch_test(raw, qa, grounds):
    names = [f'fence0{i}' for i in range(1,9)] + survey.PERMANENT + survey.MOBILE
    names += [f'rachi_0{i}_001' for i in range(1,9)]
    walls = {}
    for name in names:
        q = tri(raw,name)[:,:,[0,2]]
        walls[name] = sh.STRtree(sh.linestrings(np.concatenate([q,q[:,:1]],axis=1)))
    runs, rows, details = [], [], {}
    for name, controls in gate_controls().items():
        p = np.array(controls)
        s = np.r_[0., np.cumsum(norm(np.diff(p, axis=0)))]
        curve = CubicSpline(s, p, bc_type='natural')
        route = curve(np.linspace(0,s[-1], 1+round(s[-1]/7.))).round(6)
        chords = sh.linestrings(np.stack([route[:-1],route[1:]],axis=1))
        low = np.inf
        for label, tree in walls.items():
            hit = tree.geometries[tree.nearest(chords)]
            d = sh.distance(chords, hit)
            segment = int(np.argmin(d))
            enabled = not any(label.startswith(f'rachi_0{i}_') for i in STOW[name])
            if enabled:
                low = min(low, float(d.min()))
            rows.append([name,label,int(enabled),segment+1,round(float(d.min()),5)])
        assert low>1.18, (name,low)
        samples = sh.get_coordinates(sh.segmentize(sh.LineString(route),.12))
        measures = [f.heights(samples) for f in grounds]
        heights, miss = (np.stack(col,axis=1) for col in zip(*measures))
        y = np.where(miss < 1.e-5,heights,-np.inf).max(1)
        assert np.isfinite(y).all() and np.abs(np.diff(y)).max()<.075, (name,y.min(),y.max())
        start_heights = []
        for x,z in route:
            i = int(norm(samples-[x,z]).argmin())
            assert norm(samples[i]-[x,z])<1.e-5
            start_heights.append(round(y[i],6))
        runs.extend([name, x, h, z] for (x,z),h in zip(route,start_heights))
        details[name] = dict(
            stowed=list(STOW[name]), legs=len(chords), length_m=round(sh.length(chords).sum(),3),
            max_height_step_m=round(abs(np.diff(y)).max(),5),
            min_active_clearance_m=round(low,4), support_samples=len(samples),
            base_only=int(((miss[:,0]>1.e-5)&(miss[:,1]>1.e-5)).sum())
        )
    write_rows(qa/'branches.csv','run,x,y,z',runs)
    write_rows(qa/'branch-clearance.csv','run,native_mesh,enabled,closest_leg,plan_clearance_m',rows)
    return details


def widths(surface, name, finish, spans):
    _, rail, _ = survey.inner_beam(surface,name,spans,finish)
    line = Line(rail,0.,finish)
    s, p = line.sample(1.)
    normal = outward(line.heading(s))
    # The outside edge is the first same-class top rail in a plausible
    # neighbourhood. Do not silently assume an outer rail through a gap.
    seg = np.array([r[2:] for r in spans if r[0]!='rachi_05_H' and
                    r[1]==(3 if name=='turf' else 2)])[:,:,[0,2]]
    view = sh.linestrings(np.stack([p+normal*12,p+normal*60],axis=1))
    rails = sh.linestrings(seg)
    a,b = sh.STRtree(rails).query(view,predicate='intersects')
    hit = sh.intersection(view[a],rails[b])
    d = sh.distance(hit,sh.points(p[a]))
    width = np.full(len(s),np.inf)
    np.minimum.at(width,a,d)
    finite = width[np.isfinite(width)]
    stats = dict(samples=len(s), hits=len(finite), finish_m=round(width[0],4),
                 p05_median_p95_m=np.percentile(finite,[5,50,95]).round(4).tolist())
    rows = [[name,round(st,4),*point.round(4),*n.round(7),round(w,4) if np.isfinite(w) else '']
            for st,point,n,w in zip(s,p,normal,width)]
    return stats, rows


def assemblies(raw,qa):
    # Recompute all 3D beam centre pairs, including the custom mitres
    # excluded from the running-line proxy. Identify physical duplicates
    # before checking sleeve continuity and residual open ends.
    rows, unmatched = [], 0
    for name in survey.PERMANENT:
        p = tri(raw,name)
        low,high = p[:,:,4].min(1), p[:,:,4].max(1)
        kind = np.where((abs(high-.404297)<.001)&(abs(low-.392578)<.001),1,
               np.where((abs(high-.451172)<.001)&(abs(low-.4400)<.00135),2,
               np.where((abs(high-.4982)<.001)&(abs(low-.486328)<.001),3,0)))
        halves = {}
        for i in np.flatnonzero(kind>0):
            t = p[i]
            lengths = norm(t[:,:3]-t[[1,2,0],:3])
            a = int(lengths.argmin())
            b,c = (a+1)%3, (a+2)%3
            if not .044<=lengths[a]<=.205 or max(lengths)<.35:
                continue
            if abs(t[b,4]-t[c,4]) < .001:
                a,b=b,a
            key=tuple(sorted([tuple(t[b,:3]),tuple(t[c,:3])]))
            centre=(t[a,:3]+t[b,:3])*.5
            if key not in halves:
                halves[key]=(centre,lengths[a])
                continue
            start,width=halves.pop(key)
            if .35<=norm(start-centre)<=12:
                rows.append((name,kind[i],start,centre,width,lengths[a]))
        unmatched+=len(halves)
    assert not unmatched, f'{unmatched} top halves unmatched'
    p = np.array([r[2:4] for r in rows])
    t = np.array([r[1] for r in rows])
    discard = set()
    for a,b in sorted(cKDTree(p.mean(1)).query_pairs(.03)):
        if t[a]!=t[b] or a in discard:
            continue
        aligned = min(max(norm(p[a]-p[b])),max(norm(p[a]-p[b,::-1])))
        if aligned<.03:
            discard.add(b)
    kept = np.array([i not in discard for i in range(len(t))])
    write_rows(qa/'beams.csv','source,type,ax,ay,az,bx,by,bz,width_a,width_b,kept',
               [[name,kind,*a.round(6),*b.round(6),round(u,5),round(v,5),int(ok)]
                for (name,kind,a,b,u,v),ok in zip(rows,kept)])
    t, p = t[kept], p[kept]
    ends = p.reshape(-1,3)
    directions = survey.unit((p[:,::-1]-p).reshape(-1,3))
    mate = {}
    for i,j in sorted(cKDTree(ends).query_pairs(.025)):
        if t[i//2]!=t[j//2] or abs(ends[i,1]-ends[j,1])>.009 or directions[i]@directions[j]>-.965:
            continue
        for first,other in [(i,j),(j,i)]:
            if first not in mate or norm(ends[first]-ends[other]) < norm(ends[first]-ends[mate[first]]):
                mate[first]=other
    pairs = [(i,j) for i,j in mate.items() if i<j and mate.get(j)==i]
    return dict(inspected=len(rows), duplicate=len(discard), physical=len(t),
                by_kind=np.bincount(t)[1:].tolist(), paired_joints=len(pairs),
                bends=sum(int(directions[i]@directions[j]>-.99996) for i,j in pairs),
                free_ends=len(ends)-2*len(pairs),
                largest_join_mm=round(1000*max(norm(ends[i]-ends[j]) for i,j in pairs),3))


def plan_check(qa, turf):
    data = gzip.decompress((Path(__file__).resolve().parents[1]/'Assets/Resources/TokyoTrackPlan.bytes').read_bytes())
    magic,w,h,x0,z0 = struct.unpack_from('<4sIIff',data)
    assert magic==b'TKS2' and len(data)==148+w*h*8
    pixels = np.frombuffer(data,dtype='u1',offset=148).reshape(2,h,w,4)
    jumps = np.frombuffer(data,dtype='<f4',offset=20,count=32).reshape(-1,4)
    assert np.max(abs(norm(jumps[:,2:])-1.))<.00001
    # Dense plan samples on the actual grass, including the separate
    # steeplechase. Check the CPU species classification and water buffer.
    check = []
    for i, polygon in enumerate(turf.islands[:2]):
        xa,za,xb,zb = polygon.bounds
        x,z = np.meshgrid(np.arange(xa,xb,.5),np.arange(za,zb,.5))
        mask = sh.contains_xy(polygon,x,z)
        p = np.c_[x[mask],z[mask]]
        ix = (p-[x0,z0]).astype(int)
        c = pixels[0,ix[:,1],ix[:,0]]
        marker = (c[:,:2]==255).all(axis=1)
        assert (marker==i).all()
        check.append(len(p))
    axis = jumps[0,2:]
    across = np.array([-axis[1],axis[0]])
    s, t = np.meshgrid(np.linspace(.65,3.35,29),np.linspace(-8.785,8.785,178))
    water = jumps[0,:2]+s.ravel()[:,None]*axis+t.ravel()[:,None]*across
    q = water-jumps[0,:2]
    along = q@axis
    assert ((along>.59)&(along<3.41)&(np.abs(q@across)<8.82)).all()
    return dict(turf_samples=check[0],jump_samples=check[1],
                water_exclusion_samples=len(water), field_bytes=pixels.nbytes)


def main(raw,qa):
    grounds = [Surface(raw,n) for n in ('turf','dirt','base')]
    finish = (-217.2498,178.6262)
    spans = survey.spans(raw)
    report = dict(branches=branch_test(raw,qa,grounds), beams=assemblies(raw,qa),
                  plan=plan_check(qa,grounds[0]))
    cross = []
    for f,name in zip(grounds,('turf','dirt')):
        stats,data = widths(f,name,finish,spans)
        cross.extend(data)
        report[name]=stats
    write_rows(qa/'widths.csv','surface,s,x,z,outer_dx,outer_dz,beam_width_m',cross)
    result = json.dumps(report,indent=2)
    print(result)
    (qa/'checks.json').write_text(result,encoding='utf8')


if __name__ == '__main__':
    if len(sys.argv)!=3:
        sys.exit(__doc__)
    main(*(Path(p) for p in sys.argv[1:]))
