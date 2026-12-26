"""Independent checks on launch branches, closed loops and recorded Player feet.
    py -B Tools/KyotoTrackChecks.py D:/.../Kyoto-20261226 [StageRun]
"""
from __future__ import annotations
from collections import defaultdict
from pathlib import Path
import csv
import json
import sys
import numpy as np
import shapely as sh
from scipy.interpolate import CubicSpline

from KyotoTrackSurvey import Surface, norm, wall_parts, write_rows

# Chute tests start just in front of an open gate, away from the stalls.
# The aim is to cross the actual junction with the main track, not to
# replay a race recorded by any game.
GATES = {
 'turf1400': [(178.,-178.), (147.,-180.46), (116.,-182.52), (89.,-184.), (55.,-184.6)],
 'turf1600': [(311.,-173.4), (259.,-177.7), (187.,-183.1), (135.,-186.), (80.,-187.7)],
 'turf1800': [(490.,-157.), (415.,-163.), (320.,-171.), (245.,-177.3), (193.,-181.6), (139.,-186.), (72.,-188.3)],
 'turf2400': [(-495.,197.), (-455.,191.), (-407.,183.7), (-351.,175.), (-291.,166.), (-230.,156.53)],
 'dirt1400': [(310.,-145.5), (259.,-149.4), (218.,-152.5), (178.,-155.), (154.,-155.8), (130.,-157.), (87.,-158.2), (47.,-159.)],
}

def active(name):
    parts = [0]
    if name.endswith('-inner'):
        parts.append(1)
    if name.endswith('-outer'):
        parts.append(2)
    chute = name.startswith(('turf1400','turf1600','turf1800'))
    if not chute:
        parts.append(3)
    if '-' in name and not name.startswith(('turf2400','lap')):
        parts.append(4)
    if chute or name=='dirt1400':
        parts.append(5)
    parts.append(6 if name=='dirt1400' else 7)
    return set(parts) if not name.startswith('lap-') else {0,3,7}


def trees(raw):
    parts = defaultdict(list)
    for key,p in wall_parts(raw):
        parts[key].append(sh.linestrings(np.concatenate([p,p[:,:1]],axis=1)))
    assert set(parts)==set(range(8))
    return {i:sh.STRtree(np.concatenate(v)) for i,v in parts.items()}


def clearance(fences, name, v):
    walls = active(name)
    chords = sh.linestrings(np.stack([v[:-1],v[1:]],axis=1))
    result = {}
    for tag,tree in fences.items():
        d = sh.distance(chords,tree.geometries[tree.nearest(chords)])
        result[tag] = round(d.min(),5)
    return min(result[tag] for tag in walls), result


def measurements(name, surfaces, pts):
    h, miss = surfaces[0].heights(pts)
    base = np.zeros(len(pts),dtype=int)
    if name=='dirt1400':
        for i,f in enumerate(surfaces[1:],1):
            y,d = f.heights(pts)
            hit = d < miss
            h[hit], miss[hit], base[hit] = y[hit],d[hit],i
    return h,miss,base


def gates(qa, fences, surfaces):
    rows, audit = [], {}
    out = qa/'Track'
    for key,wp in GATES.items():
        p = np.array(wp)
        s = np.r_[0.,np.cumsum(norm(np.diff(p,axis=0)))]
        curve = CubicSpline(s,p,bc_type='natural')
        v = curve(np.linspace(0,s[-1],1+int(np.ceil(s[-1]/5.4)))).round(6)
        y,miss,_ = measurements(key,surfaces,v)
        assert miss.max()<.001
        path = sh.LineString(v)
        q = sh.get_coordinates(sh.segmentize(path,.1))
        h,g,b = measurements(key,surfaces,q)
        leg = norm(np.diff(v,axis=0))
        assert g.max()<.001 and np.abs(np.diff(h)).max()<.01 and leg.max()<6.
        if key in ('turf1400','turf1600'):
            variants = ('-inner','-outer')
        else:
            variants = ('-outer',) if key.startswith('turf') else ('',)
        for suffix in variants:
            name = key+suffix
            minimum,all_distances = clearance(fences,name,v)
            assert minimum>1.5, (name,minimum,all_distances)
            audit[name] = dict(min_fence=minimum, projected_m=round(path.length,4),
                               samples=len(h), max_miss=round(g.max(),7),
                               turf_dirt_base=np.bincount(b,minlength=3).tolist(),
                               max_leg=round(leg.max(),4), switch_on=sorted(active(name)-{0}),
                               distances=all_distances)
            print(name,'length',round(path.length,3),'clearance',minimum)
            rows.extend([name,x,round(yy,6),z] for (x,z),yy in zip(v,y))
    write_rows(out/'starts.csv','run,x,y,z',rows)
    (out/'starts.json').write_text(json.dumps(audit,indent=2),encoding='utf8')

def grove_paths(qa, base):
    # Circumnavigate a mature deciduous tree near C3, an evergreen and a
    # deciduous tree at the opposite end. No teleport inside each test.
    grove = json.loads((qa/'Geodata'/'groves.json').read_text(encoding='utf8'))
    tips = np.array([r[:3] for r in grove])
    result = []
    for label,x,z in [('grove-rise',-327.17,-225.01),('grove-east',445.83,-73.87),
                      ('grove-cedar',338.08,-70.73)]:
        point = tips[norm(tips[:,:2]-[x,z]).argmin()]
        assert norm(point[:2]-[x,z])<.1
        phi = np.linspace(0.,2.*np.pi,33)
        radius = 2.21+.57*np.cos(2.*phi)+.285*np.sin(phi)
        path = point[:2]+radius[:,None]*np.column_stack([np.cos(phi),np.sin(phi)])
        dense = sh.get_coordinates(sh.segmentize(sh.LineString(path),.08))
        assert norm(dense[:,None,:]-tips[None,:,:2]).min()>1.25
        h,miss = base.heights(dense)
        assert miss.max()<.001 and np.ptp(h)<.18
        y,_ = base.heights(path)
        result.extend([label,round(u,6),round(yy,6),round(n,6)] for (u,n),yy in zip(path,y))
    write_rows(qa/'Track'/'groves.csv','run,x,y,z',result)

def rows(path):
    with path.open(encoding='utf-8-sig',newline='') as file:
        yield from csv.DictReader(file)


def recorded(qa, run, fences, surfaces):
    out = qa/'Track'
    controls = defaultdict(list)
    for file in ('routes.csv','starts.csv','official.csv'):
        if not (out/file).exists():
            continue
        for row in rows(out/file):
            controls[row['run']].append([float(row[k]) for k in ('x','z')])
    summary = {r['run']:r for r in rows(run/'routes.csv')}
    player = defaultdict(list)
    flags = ('clear','supported','headClear','viewClear')
    for r in rows(run/'avatar.csv'):
        name = r['run']
        if name.replace('pace-','lap-') not in controls:
            continue
        if int(r['frame']) != len(player[name])+1:
            raise ValueError(f'{name}: missing frame {r["frame"]}')
        values = [float(r[k]) for k in ('u','n','height','leg','distance','speed')]
        player[name].append(values+[r[k]=='True' for k in flags])
    summary_out = {}
    errors = []
    for name,frames in player.items():
        key = name.replace('pace-','lap-')
        points = np.array(controls[key])
        a = np.asarray(frames)
        assert np.isfinite(a).all() and len(a)>1
        p = a[:,:2]
        if key in ('lap-dirt','measure-dirt'):
            h,miss = surfaces[1].heights(p)
            below = np.ones(len(p),dtype=int)
        else:
            h,miss,below = measurements(key,surfaces,p)
        clear,rail = clearance(fences,key.replace('measure-','lap-'),p)
        shift = sh.distance(sh.LineString(points),sh.points(p))
        bad = {flag:int(len(a)-a[:,i].sum()) for i,flag in enumerate(flags,6)}
        record = summary.get(name,{})
        legs = np.array_equal(np.unique(a[:,3]),np.arange(1,len(points)))
        complete = record.get('ok')=='True' and int(record['steps'])==len(a) and legs
        ok = (complete and not any(bad.values()) and clear>.35 and miss.max()<.001 and
              abs(a[:,2]-h).max()<.09)
        item = dict(ok=bool(ok), samples=len(a), legs=len(np.unique(a[:,3])), expected=len(points)-1,
                    player_distance_m=round(a[-1,4],4), peak_speed_mps=round(a[:,5].max(),4),
                    peak_step_m=round(norm(np.diff(p,axis=0)).max(),5),
                    turf_dirt_base=np.bincount(below,minlength=3).tolist(), failed_flags=bad,
                    max_miss_m=round(miss.max(),6), max_height_error_mm=round(1000*abs(a[:,2]-h).max(),4),
                    max_deviation_m=round(shift.max(),5), end_gap_m=round(float(norm(p[-1]-points[-1])),5),
                    min_fence_m=clear, all_fence_m=rail)
        summary_out[name] = item
        print(name,ok,len(a),item['max_miss_m'],item['max_height_error_mm'],clear)
        if not ok:
            errors.append(name)
    if not summary_out:
        raise ValueError('No matching track records in this Player export')
    result = dict(player=run.name,total_samples=sum(x['samples'] for x in summary_out.values()),
                  errors=errors, runs=summary_out)
    (out/f'recorded-{run.name}.json').write_text(json.dumps(result,indent=2),encoding='utf8')
    if errors:
        raise ValueError('Investigate the Player trace for '+', '.join(errors))

if __name__=='__main__':
    qa = Path(sys.argv[1])
    raw = qa/'Survey'
    walls = trees(raw)
    grounds = [Surface(raw,name) for name in ('turf','dirt','base')]
    if sys.argv[2:]==['--groves']:
        grove_paths(qa,grounds[2])
    elif len(sys.argv)>2:
        recorded(qa,qa/sys.argv[2],walls,grounds)
    else:
        gates(qa,walls,grounds)
