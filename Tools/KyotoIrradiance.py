"""Bake static diffuse transfer for the Kyoto racing surfaces and cut foliage.

A metric height field integrates the projected solid angle of the skyline
in sixteen azimuths. Only newly visible wedges contribute to the first
diffuse return. This is a 2.5D bake for the exposed landscape. Do not sample
it as an indoor lightmap at a different elevation.
"""
import gzip
import json
import struct
import sys
from pathlib import Path

import numpy as np
from numba import njit, prange
from scipy.ndimage import gaussian_filter

W, H, SCALE = 3072, 1536, 3/8
ORIGIN = np.array([-576., -224.])
N = 16
QA = Path(sys.argv[1])
OUT = Path(__file__).resolve().parents[1]/'Assets'/'Resources'


@njit
def splat(xyz, indices, colours, height, tint):
    for a,b,c in indices:
        x,h,y = xyz[a]
        u,h1,w = xyz[b]
        s,h2,t = xyz[c]
        lo=max(0,int(np.ceil(min(x,u,s))))
        hi=min(W-1,int(np.floor(max(x,u,s))))
        bot=max(0,int(np.ceil(min(y,w,t))))
        top=min(H-1,int(np.floor(max(y,w,t))))
        if top<bot or hi<lo:
            continue
        area = (u-x)*(t-y) - (s-x)*(w-y)
        if abs(area)<1.e-7:
            continue
        for j in range(bot,top+1):
            for i in range(lo,hi+1):
                p=((i-x)*(t-y)-(s-x)*(j-y))/area
                q=((u-x)*(j-y)-(i-x)*(w-y))/area
                if min(p,q,1.-p-q) < -1e-5:
                    continue
                z = h+(h1-h)*p+(h2-h)*q
                if height[j,i]<=z+.0001:
                    height[j,i]=z
                    for k in range(3):
                        tint[j,i,k]=colours[a,k]


def draw(vertices, indices, paint, heights, image):
    p = vertices[:,:3].copy()
    p[:,[0,2]] = (p[:,[0,2]]-ORIGIN)/SCALE-.5
    splat(p,indices,paint,heights,image)


def terrain():
    height=np.full((H,W),-7.,np.float32)
    colour=np.empty((H,W,3),np.uint8)
    colour[:]=[85,116,63]
    for series,paint in [('base',[96,122,62]),('dirt',[178,149,109]),('turf',[87,133,50])]:
        for postfix in ('00','01'):
            file=QA/'Survey'/f'{series}_lm{postfix}-triangles.csv'
            xyz=np.loadtxt(file,delimiter=',',skiprows=1,dtype=np.float32)[:,1:].reshape(-1,5)[:,:3]
            draw(xyz,np.arange(len(xyz),dtype=np.int32).reshape(-1,3),
                 np.tile(np.array(paint,np.uint8),(len(xyz),1)),height,colour)
    height[height<=-6.99]=0.
    ground=height.copy()
    soil=colour.copy()
    # Retained components only. Permanent rails are taken from the
    # neutral course survey. Movable rail variants must never leave a ghost.
    trim=json.loads((OUT/'KyotoBinding.json').read_text(encoding='utf8'))['trim']
    for section in trim:
        if section['mesh']=='alpha':
            continue
        xyz=np.loadtxt(QA/'Survey'/(section['mesh']+'-triangles.csv'),
                       delimiter=',',skiprows=1,dtype=np.float32)[:,1:].reshape(-1,3,5)
        keep=np.ones(len(xyz),bool)
        for start,end in np.array(section['spans']).reshape(-1,2):
            keep[start:end+1]=False
        xyz=xyz[keep,:,:3].reshape(-1,3)
        draw(xyz,np.arange(len(xyz),dtype=np.int32).reshape(-1,3),
             np.tile(np.array([137,142,132],np.uint8),(len(xyz),1)),height,colour)

    with gzip.open(OUT/'KyotoYodo.bytes','rb') as stream:
        head,n=struct.unpack('<4si',stream.read(8))
        assert head==b'HNG2'
        for _ in range(n):
            nl,limit,nv,ni,_=struct.unpack('<5i',stream.read(20))
            name=stream.read(nl).decode()
            buf=stream.read(nv*28)
            idx=np.frombuffer(stream.read(ni*4),'<i4').reshape(-1,3)
            for _ in range(2):
                nc,nj=struct.unpack('<2i',stream.read(8))
                stream.read(nc*12+nj*4)
            if limit or name.startswith(('03 Kyoto | Glass','09 Context')):
                continue
            data=np.frombuffer(buf,'<f4').reshape(-1,7)
            tint=np.frombuffer(buf,'u1').reshape(-1,28)[:,24:27]
            draw(data,idx,tint,height,colour)
        assert not stream.read()
    return ground,soil,height,colour


@njit(parallel=True)
def integrate(height,albedo,ground,ground_albedo,steps):
    # Diffuse sky visibility is 1 - mean(sin(elevation)^2). A rise only
    # transfers its still visible solid angle. Light below the horizon is
    # estimated independently on the floor for side-facing foliage.
    out=np.zeros((H*2,W,4),np.float32)
    for j in prange(H):
        for i in range(W):
            y=height[j,i]+.042
            red=green=blue=occlusion=0.
            for k in range(N):
                horizon=0.
                for m in range(steps.shape[1]):
                    dx,dz=steps[k,m]
                    u=i+dx
                    v=j+dz
                    if u<0 or v<0 or u>=W or v>=H:
                        break
                    dh=height[v,u]-y
                    if dh<=0.:
                        continue
                    d2=(dx*dx+dz*dz)*SCALE*SCALE
                    solid=dh*dh/(dh*dh+d2)
                    if solid<=horizon:
                        continue
                    weight=(solid-horizon)/(1.+.0018*d2)
                    red+=weight*albedo[v,u,0]
                    green+=weight*albedo[v,u,1]
                    blue+=weight*albedo[v,u,2]
                    horizon=solid
                occlusion+=horizon
            out[j,i,0]=red/N
            out[j,i,1]=green/N
            out[j,i,2]=blue/N
            out[j,i,3]=occlusion/N
            out[H+j,i,3]=min(1.,max(0.,(ground[j,i]+2.)/8.))
            for k in range(3):
                out[H+j,i,k]=ground_albedo[j,i,k]*(1.-.72*occlusion/N)
    return out


def main():
    ground,soil,height,colour=terrain()
    angles=np.arange(N)*2*np.pi/N
    radii=np.array([1,2,3,4,5,7,10,14,19,26,35,47,63,84,112,150])
    steps=np.rint(np.stack([np.cos(angles),np.sin(angles)],1)[:,None,:]*radii[None,:,None]).astype('i4')
    refl=(np.arange(256,dtype='f4')/255.)**2.2
    light=integrate(height,refl[colour],ground,refl[soil],steps)
    assert np.isfinite(light).all() and light.min()>=0 and light.max()<=1.00001
    # Diffuse transport has low spatial frequency. Store square-root RGB,
    # retain linear visibility and the original local floor elevation.
    for k in range(4):
        light[:H,:,k]=gaussian_filter(light[:H,:,k],.77,mode='nearest')
        if k!=3:
            light[H:,:,k]=gaussian_filter(light[H:,:,k],1.6,mode='nearest')
    atlas=np.rint(255*light).astype('u1')
    atlas[:,:,:3]=np.rint(255*np.sqrt(light[:,:,:3])).astype('u1')
    assert atlas.shape==(3072,3072,4)
    dest=QA if '--probe' in sys.argv else OUT
    with gzip.GzipFile(str(dest/'KyotoBounce.bytes'),'wb',mtime=0,compresslevel=5) as f:
        f.write(atlas.tobytes())
    active=atlas[:H,:,3]>3
    stats={'directions':N,'radii':len(radii),'metresPerCell':SCALE,
           'measuredCells':int(H*W),'obstructedCells':int(active.sum()),
           'bouncePeak':light[:H,:,:3].max((0,1)).tolist(),
           'bounceMeanObstructed':light[:H,:,:3][active].mean(0,dtype=np.float64).tolist()}
    assert stats['obstructedCells']>10000
    (QA/'irradiance.json').write_text(json.dumps(stats,indent=2),encoding='utf8')
    print(stats)


if __name__=='__main__':
    main()
