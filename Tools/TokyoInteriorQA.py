"""Audit continuous Tokyo Player samples against authored waypoints, DX11/DX12.
Usage: python Tools/TokyoInteriorQA.py WORKING_DIRECTORY first [second]
"""
import json
import sys
from pathlib import Path
import numpy as np
import pandas as pd


def audit(q, tag):
    d = q / tag
    def read(f):
        return pd.read_csv(d / (f+'.csv'))
    # The manifest comes from Blender and the station-to-station composer,
    # so an omitted run in the player cannot pass as zero incidents.
    layers = ['Interior', 'Basement', 'Access']
    plans = pd.concat([pd.read_csv(q / p / "routes.csv") for p in layers] +
                      [pd.read_csv(q / 'Connections.csv')], ignore_index=True)
    required = set(plans.run)
    assert {'visit-keio-b1-jr', 'visit-jr-b1-keio', 'shop-family', 'access-through',
            'hall-keio-entry'} <= required
    runs = read('routes')
    assert runs.run.is_unique and required <= set(runs.run), required - set(runs.run)
    assert runs.ok.all() and (runs.legs == runs.expected).all()
    assert not runs[['body', 'head', 'view']].to_numpy().any()
    stats = runs[runs.run.isin(required)].set_index('run')
    info = {'routes':len(stats), 'legs':int(stats.legs.sum()), 'metres':round(stats.distance.sum(), 3),
            'frames':int(stats.steps.sum()), 'maxStep':0., 'maxRise':0., 'maxOffset':0., 'byArea':{}}
    for group, subset in stats.groupby(stats.index.str.split('-').str[0]):
        info['byArea'][group] = [len(subset),int(subset.legs.sum()),round(subset.distance.sum(), 3)]
    # Verify continuity at every steering change too, using recorded world X,Z,Y.
    frames = read('avatar')
    assert set(frames.run)==set(runs.run)
    assert frames[['clear','supported','headClear','viewClear']].eq(True).all().all()
    assert not frames.isnull().any().any()
    for name, ts in frames.groupby('run', sort=False):
        if name not in required:
            continue
        row = stats.loc[name]
        points = plans[plans.run==name][['x','z','y']].to_numpy()
        assert len(ts)==row.steps and len(points)==row.legs+1, name
        assert (ts.frame==np.arange(1, len(ts)+1)).all(), name
        assert ts.leg.is_monotonic_increasing and ts.leg.nunique()==row.legs, name
        pos = ts[['u','n','height']].to_numpy()
        diff = np.diff(pos,axis=0)
        step = np.linalg.norm(diff[:,:2], axis=1)
        rise = np.abs(diff[:,2])
        assert step.max()<.22 and rise.max()<.245, (name,step.max(),rise.max())
        assert np.abs(step-np.diff(ts.distance)).max()<.00025, name
        assert abs(ts.distance.iloc[-1]-row.distance)<.002, name
        assert abs(step.sum()-row.distance)<.075, name
        ends = np.r_[0, np.flatnonzero(np.diff(ts.leg)>0), len(ts)-1]
        gap = np.linalg.norm(points-pos[ends],axis=1)
        assert gap.max()<.42, (name,gap.max())
        if name.startswith('visit-'):
            assert pos[:,2].min()<-2 and pos[:,2].max()>13 and row.distance>1500
        for key, arr in [('maxStep',step),('maxRise',rise),('maxOffset',gap)]:
            info[key] = max(info[key],round(float(arr.max()),5))
    elevators = read('elevators')
    assert len(elevators)==37 and not elevators.duplicated(['bank','from']).any()
    for bank in range(1,7):
        levels = {str(i)+'F' for i in range(1,7)}
        if bank==6:
            levels.add('B1')
        trips = elevators[elevators.bank==bank]
        assert levels==set(trips['from'])==set(trips.to) and (trips['from']!=trips.to).all()
    assert elevators[['entry','blocked','changed','exit','clear','head','view','support','ok']].eq(True).all().all()
    info.update(lifts=len(elevators),liftFrames=int(elevators.steps.sum()))
    stops = read('stops')
    assert len(stops)==27 and stops[['snap','head','body','view']].eq(True).all().all()
    assert stops.cover.iloc[18:].eq(True).all()
    info['stops'] = len(stops)
    if (d/'gallery-weather.csv').exists():
        weather = read('gallery-weather')
        assert len(weather)==24 and set(weather.weather)=={2,3}
        assert weather[['covered','head','view']].eq(True).all().all()
        assert (weather.gain>0).all()
        info['weather'] = len(weather)
        info['faceGain'] = [float(weather.gain.min()),float(weather.gain.max())]
    info['peakKmh'] = round(float(frames[frames.run.isin(required)].speed.max()) * 3.6, 2)
    if (d/'contacts.csv').exists():
        contacts = read('contacts')
        assert len(contacts)==28 and contacts.test.is_unique and contacts.ok.all()
        assert contacts[['body','support','head','view']].eq(True).all().all()
        assert contacts.error.abs().max()<.035 and contacts.slide.abs().max()<.06
        info['contacts'] = len(contacts)
        info['maxContactError'] = float(contacts.error.abs().max())
        # A body spans more than one horizontal ray. Account for the
        # service counter's stainless trim and the changing unit's door
        # panel as modelled in TokyoBasement.py. Keep the original logs.
        physical = contacts.copy()
        physical.loc[physical.test.str.startswith('food-'),'edge'] = 255.05-(253.776+.039/2)
        physical.loc[physical.test=='diaper-station','edge'] = 180.583-.038/2-179.44
        physical['surfaceClearance'] = physical.edge-physical.travel-physical.bodyRadius
        physical['surfaceResidual'] = physical.surfaceClearance-physical.skin
        assert physical.surfaceClearance.between(0,.03).all()
        assert physical.surfaceResidual.abs().max()<.008
        info['maxSurfaceError'] = round(float(physical.surfaceResidual.abs().max()),5)
        physical[['test','edge','travel','bodyRadius','skin','surfaceClearance','surfaceResidual']].to_csv(
            d/'surfaces.csv',index=False,float_format='%.5f')
    if (d/'faces.csv').exists():
        faces = read('faces')
        sheltered = faces[faces.location.isin([5,9,19,21,23,26])]
        assert len(sheltered)==24 and sheltered.covered.all()
        assert (sheltered.gain>.94).all() and (sheltered[sheltered.weather!=0].slots>0).all()
        assert np.allclose(faces[faces.location==0].gain,faces[faces.location==0].sky)
        info['faceShots'] = len(faces)
    timings = q / 'perf' / 'milliseconds.csv'
    if timings.is_file():
        perf = pd.read_csv(timings)
        if len(perf)==5760:
            samples=[]
            for k, group in perf.groupby('leg'):
                assert len(group)==480 and group.frame.is_unique
                samples.append(dict(spot=k,place=stops.stop.iloc[k],frames=len(group),
                                    meanFPS=1000/group.ms.mean(),p95MS=group.ms.quantile(.95),
                                    p99MS=group.ms.quantile(.99),maxMS=group.ms.max()))
            pd.DataFrame(samples).to_csv(timings.with_name('summary.csv'),index=False,float_format='%.3f')
    print(tag, info)
    (d/'review.json').write_text(json.dumps(info, indent=2)+'\n', encoding='utf-8')
    return stats.sort_index(),elevators


if __name__=='__main__':
    qa = Path(sys.argv[1])
    a,b = audit(qa,sys.argv[2])
    for label in sys.argv[3:]:
        c,d = audit(qa,label)
        pd.testing.assert_frame_equal(a,c,rtol=0,atol=.001)
        pd.testing.assert_frame_equal(b,d)
        for f in ['contacts.csv','stops.csv','surfaces.csv']:
            assert (qa/sys.argv[2]/f).read_bytes()==(qa/label/f).read_bytes(),f
        def selected(tag):
            df=pd.read_csv(qa/tag/'avatar.csv')
            return df[df.run.isin(a.index)].reset_index(drop=True)
        # Different preceding routes can change an animated bone independently
        # of the support point. Keep both head clearance flags exact and publish
        # the separate pose comparison, including exact-match status.
        ref, peer = selected(sys.argv[2]), selected(label)
        head = (ref.pop('headY') - peer.pop('headY')).abs()
        pd.testing.assert_frame_equal(ref,peer,check_exact=True)
        delta = dict(reference=sys.argv[2], peer=label, rows=len(ref), exact=list(ref),
                     headYExact=bool((head==0).all()),headYMeanMM=round(1000*head.mean(),4),
                     headYMaxMM=round(1000*head.max(),4),differentHeadSamples=int((head!=0).sum()))
        (qa/label/'comparison.json').write_text(json.dumps(delta,indent=2)+'\n',encoding='utf-8')
        print('Matched motion, clearances, stops, contacts and lift results:', delta)
