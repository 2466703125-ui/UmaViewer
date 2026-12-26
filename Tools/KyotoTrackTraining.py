"""Separate training lines calibrated to JRA flat-race planar lengths.

    py -B Tools/KyotoTrackTraining.py D:/.../Kyoto-20261226

Track/official.csv is an input to the local training harness only. These
lines are NOT official survey lines. Never substitute them for survey.json,
the 1 m measurements, model geometry, or the player's own distance counter.
"""
from pathlib import Path
import json
import sys
import numpy as np
from scipy.optimize import brentq
import shapely as sh

from KyotoTrackSurvey import SPEC, Surface, Clockwise, axes, norm, write_rows
from KyotoTrackChecks import trees, clearance


def fit(name, ring, finish, ground, walls):
    target = SPEC[name][0]
    legs = int(np.ceil(target/5.5))
    # Constant offset around every bend, including C3 and its return to
    # the straight. A fixed leg count keeps arc-to-chord error continuous
    # as we vary the normal offset. No per-corner changes to the terrain.
    def waypoints(offset):
        line = Clockwise(ring,offset,finish)
        p = line.at(np.linspace(0.,line.length,legs,endpoint=False))
        return np.vstack([p,p[0]])
    def residual(offset):
        v = waypoints(offset)
        return norm(np.diff(v,axis=0)).sum()-target
    delta = brentq(residual,.9,3.,xtol=1.e-10)
    p = waypoints(delta).round(6)
    journey = sh.LineString(p)
    assert journey.is_ring and not sh.is_ccw(journey)
    assert abs(journey.length-target)<.001
    assert norm(np.diff(p,axis=0)).max()<6.
    h,miss = ground.heights(p)
    test = sh.get_coordinates(sh.segmentize(journey,.08))
    y,err = ground.heights(test)
    assert max(miss.max(),err.max())<.0001
    separation,all_beams = clearance(walls,'lap-'+name,p)
    assert separation>.75, (name,separation)
    projected = norm(np.diff(p,axis=0))
    spatial = np.hypot(projected,np.diff(h)).sum()
    assert np.abs(np.diff(y)).max()<.006
    label = 'measure-'+name
    rows = [[label,x,round(yy,6),z] for (x,z),yy in zip(p,h)]
    stats = dict(target_m=target, offset_from_model_axis_m=round(delta,6),
                 planned_horizontal_m=round(journey.length,6),
                 planned_spatial_m=round(spatial,6), legs=legs,
                 length_delta_mm=round(1000*(journey.length-target),4),
                 max_leg_m=round(projected.max(),5), min_rail_m=separation,
                 terrain_samples=len(test), max_surface_miss_m=round(err.max(),6),
                 height_range_m=round(np.ptp(y),5), rail_distances_m=all_beams)
    return rows,stats


def main(qa):
    raw = qa/'Survey'
    out = qa/'Track'
    marker = (raw/'markers.txt').read_text(encoding='utf-8-sig')
    if not marker.startswith('goal=(24.25700, 0.00000, 102.40900)'):
        raise ValueError('Training lines require the exact Kyoto survey')
    finish = np.array([24.257,102.409])
    turf,dirt = Surface(raw,'turf'),Surface(raw,'dirt')
    rings = axes(raw,turf,dirt,finish)
    walls = trees(raw)
    training,report = [],{}
    for name,ring in rings.items():
        route,stats = fit(name,ring,finish,dirt if name=='dirt' else turf,walls)
        training.extend(route)
        report['measure-'+name] = stats
        print(name,stats['offset_from_model_axis_m'],stats['planned_horizontal_m'],stats['min_rail_m'])
    write_rows(out/'official.csv','run,x,y,z',training)
    (out/'training.json').write_text(json.dumps(report,indent=2),encoding='utf8')


if __name__ == '__main__':
    main(Path(sys.argv[1]))
