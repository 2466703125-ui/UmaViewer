"""Check authored Kyoto grove triangles and Player traces without launching Unity.
    py -B Tools/KyotoTrackGroves.py QA_DIR [Plaza]
"""
import csv
import gzip
import json
from pathlib import Path
import struct
import sys

import numpy as np
import shapely as sh

from KyotoTrackSurvey import Surface, norm


def solids():
    asset = Path(__file__).resolve().parents[1]/'Assets/Resources/KyotoYodo.bytes'
    leaves, wood, count, peak = [], [], 0, 0
    with gzip.open(asset,'rb') as f:
        magic,n = struct.unpack('<4si',f.read(8))
        assert magic==b'HNG2'
        for _ in range(n):
            size,lod,nv,ni,_ = struct.unpack('<5i',f.read(20))
            name = f.read(size).decode()
            target = name.startswith(('05 Garden | Yodo outer ','05 Garden | Yodo leaves '))
            if target:
                buf = np.frombuffer(f.read(nv*28),dtype='<f4').reshape(nv,7)
                leaves.append(np.unique(buf[:,[0,2]],axis=0))
                peak=max(peak,nv*28)
                count+=ni//3
            else:
                f.seek(nv*28,1)
            f.seek(ni*4,1)
            for tag in (1,2):
                n,m = struct.unpack('<2i',f.read(8))
                if target and m:
                    assert tag==2 and lod==1150
                    verts = np.frombuffer(f.read(12*n),dtype='<f4').reshape(-1,3)
                    index = np.frombuffer(f.read(4*m),dtype='<i4').reshape(-1,3)
                    wood.append(verts[index][:,:,[0,2]])
                else:
                    f.seek(12*n+4*m,1)
    assert peak<45*1024*1024 and count<320000
    return np.vstack(leaves),np.vstack(wood),count,peak


def check(qa,player):
    raw = qa/'Survey'
    turf,dirt = Surface(raw,'turf'),Surface(raw,'dirt')
    cover = sh.union_all([sh.Polygon(s.islands[0].exterior) for s in (turf,dirt)])
    leaves,wood,n,peak = solids()
    x,z = leaves.T
    u,north = .98836151*x-.15212339*z,.15212339*x+.98836151*z
    assert not ((u>=-485)&(u<=100)&(north>146)).any()
    room = sh.distance(sh.points(leaves),cover)
    assert room.min()>=4.
    tree = sh.STRtree(sh.linestrings(np.concatenate([wood,wood[:,:1]],axis=1)))
    evidence = dict(triangles=n,solid_triangles=len(wood),peak_vertex_bytes=peak,
                    min_vertex_to_track_m=round(room.min(),5))
    if player:
        ground = Surface(raw,'base')
        runs = {}
        with (qa/player/'avatar.csv').open(encoding='utf-8-sig') as f:
            for r in csv.DictReader(f):
                if 'grove-' in r['run']:
                    runs.setdefault(r['run'],[]).append(r)
        expected = {}
        with (qa/'Track'/'groves.csv').open(encoding='utf-8-sig') as f:
            for row in csv.DictReader(f):
                expected.setdefault(row['run'],[]).append([float(row[k]) for k in ('x','z')])
        for name,points in list(expected.items()):
            expected['back-'+name]=points[::-1]
        if len(expected)!=6 or set(runs)!=set(expected):
            raise ValueError(f'Inconsistent grove runs in {player}: {set(runs)^set(expected)}')
        evidence['player']=player
        evidence['runs']={}
        for name,rows in runs.items():
            v=np.array([[float(r[k]) for k in ('u','n','height')] for r in rows])
            p=v[:,:2]
            h,miss=ground.heights(p)
            chords=sh.linestrings(np.stack([p[:-1],p[1:]],axis=1))
            clear=sh.distance(chords,tree.geometries[tree.nearest(chords)]).min()
            good=all(r[k]=='True' for r in rows for k in ('clear','supported','headClear','viewClear'))
            targets=expected[name]
            leg=np.array([int(r['leg']) for r in rows])
            frames=np.array([int(r['frame']) for r in rows])
            total=len(targets)-1
            assert np.array_equal(np.unique(leg),np.arange(1,total+1))
            assert np.all(np.diff(frames)==1) and np.all(np.diff(leg)>=0)
            guide=sh.LineString(targets)
            off=sh.distance(guide,sh.points(p)).max()
            end=norm(p[-1]-targets[-1])
            assert end<.10 and off<.15 and abs(float(rows[-1]['distance'])-guide.length)<.5
            evidence['runs'][name]=dict(samples=len(rows),clearance_m=round(clear,5),legs=total,
                max_lateral_m=round(off,5),end_gap_m=round(end,5),
                max_error_m=round(abs(h-v[:,2]).max(),6),max_miss_m=round(miss.max(),6),good=good)
            assert total==32 and good and clear>.55 and miss.max()<.001 and abs(h-v[:,2]).max()<.05
    print(evidence)
    label='groves-'+player+'.json' if player else 'groves-geometry.json'
    (qa/'Track'/label).write_text(json.dumps(evidence,indent=2),encoding='utf8')


if __name__=='__main__':
    check(Path(sys.argv[1]),sys.argv[2] if len(sys.argv)>2 else None)
