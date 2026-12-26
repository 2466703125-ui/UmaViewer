"""Compare actual Tokyo Player feet with surveyed surfaces and active rails.

Run after TokyoTrackChecks.py and the course checks have finished.
    python -B Tools/TokyoTrackRecorded.py .../Survey .../Track .../full3
The output file goes to Track only. The source Avatar/Player CSVs stay intact.
"""
from collections import defaultdict
from pathlib import Path
import csv
import json
import sys

import numpy as np
import shapely as sh
from TokyoTrackSurvey import Surface, norm, tri, PERMANENT, MOBILE
from TokyoTrackChecks import STOW

LAPS = ('lap-turf','lap-dirt','pace-turf','pace-dirt')
FLAGS = ('clear','supported','headClear','viewClear')


def records(path):
    with path.open(encoding='utf-8-sig',newline='') as stream:
        yield from csv.DictReader(stream)


def read_frames(player, names):
    rows = defaultdict(list)
    for r in records(player/'avatar.csv'):
        name = r['run']
        if name not in names:
            continue
        if int(r['frame']) != len(rows[name])+1:
            raise ValueError(f'{name} frame sequence breaks at {r["frame"]}')
        values = [float(r[k]) for k in ('u','n','height','leg','distance','speed')]
        rows[name].append(values+[r[k]=='True' for k in FLAGS])
    return {k:np.asarray(rows[k]) for k in names}


def edges(raw):
    labels = [f'fence0{i}' for i in range(1,9)]+PERMANENT+MOBILE
    labels += [f'rachi_0{i}_001' for i in range(1,9)]
    results = {}
    for name in labels:
        p = tri(raw,name)[:,:,[0,2]]
        results[name] = sh.linestrings(np.concatenate([p,p[:,:1]],axis=1))
    return results


def active_rails(walls, stowed):
    parts, labels = [], []
    for name, geometry in walls.items():
        if name.startswith('rachi_') and int(name[6:8]) in stowed:
            continue
        parts.append(geometry)
        labels.extend([name]*len(geometry))
    return sh.STRtree(np.concatenate(parts)),labels


def inspect(name, a, controls, row, ground, rails):
    if not len(a) or not np.isfinite(a).all() or len(a)!=int(row['steps']):
        raise ValueError(f'{name} invalid or incomplete trace')
    if not np.array_equal(np.unique(a[:,3]),np.arange(1,len(controls))):
        raise ValueError(f'{name} skipped one or more legs')
    p = a[:,:2]
    # Probe unrounded, individual triangles of the same running ground.
    # Only the mixed-surface mile may bridge on the native base paving.
    test = ['turf','dirt','base'] if name=='dirt1600' else ['turf' if 'turf' in name else 'dirt']
    samples = {}
    y = np.full(len(p),np.nan)
    for kind in test:
        idx = np.flatnonzero(np.isnan(y))
        if not len(idx):
            break
        h, miss = ground[kind].heights(p[idx])
        valid = miss<1.e-5
        y[idx[valid]] = h[valid]
        samples[kind] = int(valid.sum())
    if not np.isfinite(y).all():
        raise ValueError(f'{name} has {np.isnan(y).sum()} unsupported ground samples')
    # The distance is the minimum across every line between captured feet.
    # Include thin and vertical rail faces, but exclude decal shadow quads.
    tree, labels = rails
    steps = sh.linestrings(np.stack([p[:-1],p[1:]],axis=1))
    nearest = tree.nearest(steps)
    d = sh.distance(steps,tree.geometries[nearest])
    k = int(d.argmin())
    delta = sh.distance(sh.LineString(controls),sh.points(p))
    gap = float(norm(p[-1]-controls[-1]))
    rejected = {flag:int(len(a)-a[:,i].sum()) for i,flag in enumerate(FLAGS,6)}
    if row['ok']!='True' or any(rejected.values()) or d[k]<=0:
        raise ValueError(f'{name} obstruction or Player failure, {rejected}, rail separation {d[k]}')
    return dict(samples=len(p), source_floor=samples, legs=len(controls)-1,
                player_length_m=float(row['distance']), end_gap_xz_m=round(gap,5),
                peak_speed_mps=round(a[:,5].max(),6),
                max_xz_step_m=round(norm(np.diff(p,axis=0)).max(),6),
                max_ground_difference_mm=round(abs(a[:,2]-y).max()*1000,5),
                p95_target_path_distance_m=round(np.percentile(delta,95),5),
                max_target_path_distance_m=round(delta.max(),5),
                min_rail_plan_distance_m=round(d[k],5),
                nearest_rail=labels[nearest[k]], nearest_rail_step=k+1,
                failed_flags=rejected)


def main(raw,qa,player):
    waypoints = defaultdict(list)
    for file in ('routes.csv','branches.csv'):
        for row in records(qa/file):
            waypoints[row['run']].append([float(row[k]) for k in ('x','z')])
    summary = {r['run']:r for r in records(player/'routes.csv')}
    traces = read_frames(player,[*LAPS,*STOW])
    ground = {n:Surface(raw,n) for n in ('turf','dirt','base')}
    walls = edges(raw)
    lookup = {}
    results = {}
    for name,a in traces.items():
        stowed = STOW.get(name,(1,5))
        if stowed not in lookup:
            lookup[stowed] = active_rails(walls,stowed)
        controls = np.array(waypoints[name.replace('pace-','lap-')])
        check = inspect(name,a,controls,summary[name],ground,lookup[stowed])
        results[name] = check
        print(name,check['samples'],check['max_ground_difference_mm'],check['min_rail_plan_distance_m'])
    report = dict(player=player.name,total_samples=sum(v['samples'] for v in results.values()),runs=results)
    (qa/f'recorded-{player.name}.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print('Recorded support checks',report['total_samples'])


if __name__=='__main__':
    if len(sys.argv)!=4:
        sys.exit(__doc__)
    main(*(Path(p) for p in sys.argv[1:]))
