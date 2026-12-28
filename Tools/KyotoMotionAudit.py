"""Re-project the same physical floor points between adjacent player frames.
Only static, flat parts of the deck and level sand are measured. Moving blades,
glass, trim, weather and other non-planar details are deliberately not scored.
Pixel differences include quantisation and JPEG errors, not just shimmer.
"""
from pathlib import Path
import argparse
import csv
import json

import numpy as np
from PIL import Image
from scipy.ndimage import map_coordinates


def unit(v):
    return v / np.linalg.norm(v)


def camera(data):
    eye = np.array(data[:3])
    forward = unit(np.array(data[3:6]) - eye)
    side = unit(np.cross([0., 1., 0.], forward))
    down = np.cross(side, forward)
    focal = 720. / np.tan(np.radians(data[6]) * .5)
    return eye, np.stack([side, down, forward]), focal


def measure(root, name, seq, y):
    uv = np.mgrid[980:1270:2, 930:1640:2][::-1].reshape(2,-1).T
    center = np.array([1279.5, 719.5])
    residuals = []
    last = None
    for key, pose in seq:
        with Image.open(root/(key+'.jpg')) as image:
            assert image.size == (2560,1440)
            luma = np.array(image.convert('L'), dtype='f4')
        origin, basis, focal = camera(pose)
        rays = np.c_[(uv-center)/focal, np.ones(len(uv))] @ basis
        world = origin + ((y-origin[1])/rays[:,1])[:,None]*rays
        if last is not None:
            a, axes, fx, old = last
            p = (world - a) @ axes.T
            xy = center + fx * p[:,:2] / p[:,2,None]
            assert np.all((xy>1) & (xy<[2558,1438]))
            value = map_coordinates(old,xy[:,::-1].T,order=1)
            residuals.append(np.abs(luma[uv[:,1], uv[:,0]]-value))
        last = origin,basis,focal,luma
    diffs = np.stack(residuals)
    return dict(pairs=len(diffs),points=int(diffs.size),mean=round(float(np.mean(diffs)),4),
                p95=round(float(np.percentile(diffs,95)),4),
                above12Pct=round(float((diffs>12).mean()*100),5))


def run(qa, tag):
    with (qa/'Ground'/'shots.csv').open(encoding='utf-8-sig') as f:
        shots = list(csv.reader(f))[1:]
    result = {}
    for name, level in [('deck',4.94), ('sand',0.)]:
        seq=[(row[0], [float(k) for k in row[1:]]) for row in shots
             if row[0].startswith('Surface-move-'+name+'-')]
        assert len(seq)==14
        result[name]={'before':measure(qa/'BeforeSurface',name,seq,level),
                      'after':measure(qa/tag,name,seq,level)}
    (qa/tag/'motion.json').write_text(json.dumps(result,indent=2),encoding='utf8')
    print(json.dumps(result))


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('qa',type=Path)
    p.add_argument('tag')
    run(**vars(p.parse_args()))
