"""Look for directly overlapping visible faces in Kyoto's public floors
and front glazing, in their local (8.75 degree) storey coordinates."""
from collections import Counter, defaultdict
import argparse
import gzip
import json
from pathlib import Path
import struct

import numpy as np
import shapely as sh


def audit(path):
    slices=defaultdict(list)
    levels=np.array([0,4.8,9.6,15.84,21.30,26.76,32.22,37.78])
    with gzip.open(path,'rb') as f:
        tag,count=struct.unpack('<4si',f.read(8))
        assert tag==b'HNG2'
        for _ in range(count):
            nl,_,nv,ni,_=struct.unpack('<5i',f.read(20))
            name=f.read(nl).decode()
            data=np.frombuffer(f.read(nv*28),'<f4').reshape(-1,7)
            ix=np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3)
            for _ in range(2):
                n,m=struct.unpack('<ii',f.read(8))
                f.seek(n*12+m*4,1)
            if not name.startswith(('01 Kyoto |','03 Kyoto | Glass')):
                continue
            x,y,z=data[:,:3].astype(np.float64).T
            p=np.stack([x*.98836151-z*.15212339+153.,z*.98836151+x*.15212339-171.,y-.14],1)
            glass=name.startswith('03')
            for axis in ([1,2] if glass else [2]):
                # Exported normals use viewer (up Y) space.
                normals=data[ix[:,0],4] if axis==2 else data[ix[:,0],3]*.15212339+data[ix[:,0],5]*.98836151
                planar=p[ix,axis]
                mask=(np.ptp(planar,axis=1)<.0001)&(normals>.999)
                if axis==2:
                    mask &= np.min(np.abs(planar[:,0,None]-levels[None,:]),axis=1)<.0002
                for t in ix[mask]:
                    tri=p[t]
                    s=tri[:,[0,1] if axis==2 else [0,2]]
                    slices[axis,round(tri[0,axis],3)].append((name[11:],s))
    sums=Counter()
    detail=Counter()
    interior=Counter()
    for (axis,z),records in slices.items():
        labels,tri=zip(*records)
        polygons=sh.polygons(np.array(tri))
        i,j=sh.STRtree(polygons).query(polygons)
        mask=i<j
        i,j=i[mask],j[mask]
        sections=sh.intersection(polygons[i],polygons[j])
        areas=sh.area(sections)
        # Keep the raw overlap in square metres. Separately report features
        # wide enough to contain a disk of radius 0.05 mm. Transforming the
        # long edges to Unity's float coordinates can leave thin slivers.
        material=areas>=.00008
        core=sh.area(sh.buffer(sections[material],-.00005))
        for a,b,area,inner in zip(i[material],j[material],areas[material],core):
            pair=labels[a],labels[b]
            if axis==1:
                code='window'
            elif any(' circulation' in s for s in pair):
                code='walk'
            elif z==32.22 and any('sunshades' in s for s in pair):
                code='roof'
            else:
                code='other'
            sums[code]+=area
            if inner>0:
                interior[code]+=1
            detail[f'{code} {z}: {pair[0]} / {pair[1]}']+=area
    result={key:round(sums[key],6) for key in ('walk','window','roof','other')}
    result['interiorPairs']={k:interior[k] for k in result}
    result['pairs']={k:round(v,6) for k,v in detail.most_common()}
    return result


if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument('mesh',type=Path)
    parser.add_argument('output',type=Path)
    args=parser.parse_args()
    result=audit(args.mesh)
    args.output.write_text(json.dumps(result,indent=2),encoding='utf8')
    print({k:v for k,v in result.items() if k!='pairs'})
