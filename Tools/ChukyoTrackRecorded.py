"""Check each actual Player foot point against the Chukyo survey.
Usage: python -B Tools/ChukyoTrackRecorded.py .../Chukyo/Survey .../Chukyo/Track .../Chukyo/Tracks1
Runs on a complete suite (4 laps + 7 gate runs). Logs remain untouched.
"""
from collections import defaultdict
import json
from pathlib import Path
import sys
import numpy as np
import shapely as sh
from ChukyoTrackSurvey import Surface, FENCES, DEFAULT, STOW, CONTROLS, norm, tri
from TokyoTrackRecorded import LAPS, FLAGS, records, read_frames, active_rails


def check(name, log, route, summary, ground, barriers):
    if len(log) != int(summary['steps']) or not len(log) or summary['ok']!='True':
        raise ValueError(name+' Player reported a failed or missing run')
    if not np.isfinite(log).all() or not np.all(log[:,6:]):
        raise ValueError((name, 'invalid numbers or flags', FLAGS))
    if not np.array_equal(np.unique(log[:,3]),np.arange(1,len(route))) or (np.diff(log[:,3])<0).any():
        raise ValueError(name+' skipped or reversed a leg')
    if not np.all(log[0,4:6]==0):
        raise ValueError(name+' lacks the stationary initial record')
    p=log[:,:2]
    legs=log[:,3].astype(int)
    ends=np.r_[np.flatnonzero(np.diff(legs)>0),len(legs)-1]
    corners=norm(p[ends]-route[1:])
    if norm(p[0]-route[0])>.01 or corners.max()>.25 or corners[-1]>.20:
        raise ValueError((name,'waypoint mismatch',corners.max()))
    steps=norm(np.diff(p,axis=0))
    meter=np.diff(log[:,4])
    if steps.max()>.21 or abs(steps-meter).max()>.0001 or abs(meter-log[1:,5]/60).max()>.0001:
        raise ValueError((name,'odometer drift or discontinuity',steps.max()))
    y=np.full(len(p),np.nan)
    support={}
    surfaces=('turf','dirt','base') if name=='dirt1400' else ('turf' if 'turf' in name else 'dirt',)
    for kind in surfaces:
        idx=np.flatnonzero(np.isnan(y))
        if not len(idx): break
        h,miss=ground[kind].heights(p[idx])
        use=miss<.00015
        y[idx[use]]=h[use]
        support[kind]=int(use.sum())
    if not np.isfinite(y).all() or abs(log[:,2]-y).max()>.002:
        raise ValueError((name,'floor mismatch',np.isnan(y).sum(),abs(log[:,2]-y).max()))
    tree,labels=barriers
    path=sh.linestrings(np.stack([p[:-1],p[1:]],axis=1))
    nearest=tree.nearest(path)
    clearance=sh.distance(path,tree.geometries[nearest])
    i=int(clearance.argmin())
    if clearance[i] <= .35:
        raise ValueError((name,'rail within body envelope',i+1,labels[nearest[i]],clearance[i]))
    return dict(records=len(p),legs=int(legs[-1]),floor_samples=support,
                distance_m=round(log[-1,4],6),end_gap_m=round(corners[-1],5),
                largest_step_m=round(steps.max(),6),largest_corner_error_m=round(corners.max(),5),
                maximum_floor_residual_mm=round(abs(log[:,2]-y).max()*1000,5),
                min_rail_distance_m=round(clearance[i],5),rail=labels[nearest[i]],frame=i+1)


def main(raw,plan,player):
    route=defaultdict(list)
    for filename in ('routes.csv','branches.csv'):
        for row in records(plan/filename):
            route[row['run']].append((float(row['x']),float(row['z'])))
    summary={r['run']:r for r in records(player/'routes.csv')}
    logs=read_frames(player,[*LAPS,*CONTROLS])
    ground={kind:Surface(raw,kind) for kind in ('turf','dirt','base')}
    walls={}
    for mesh in FENCES:
        xy=tri(raw,mesh)[:,:,[0,2]]
        walls[mesh]=sh.linestrings(np.concatenate([xy,xy[:,:1]],axis=1))
    results={}
    current=None
    for name,log in logs.items():
        off=STOW.get(name,DEFAULT)
        if current!=off:
            barriers=active_rails(walls,off)
            current=off
        p=np.asarray(route[name.replace('pace-','lap-')])
        results[name]=check(name,log,p,summary[name],ground,barriers)
        print(name,results[name],flush=True)
    report=dict(player=player.name,records=sum(r['records'] for r in results.values()),runs=results)
    (plan/f'recorded-{player.name}.json').write_text(json.dumps(report,indent=2),encoding='utf8')
    print('Checked',report['records'],'actual Player records')


if __name__=='__main__':
    if len(sys.argv)!=4:
        sys.exit(__doc__)
    main(*(Path(p) for p in sys.argv[1:]))
