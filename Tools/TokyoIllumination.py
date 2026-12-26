"""Bake public levels in local stand coordinates. No full-scene light objects at runtime.
Read actual authored floor/solid triangles and CSV lamp positions in Unity metres.
RGB = occluded lamp power, weighted warm component and local ambient occlusion.
A is exposure along the two glazed elevations. A second footprint covers both bridges.
"""
from pathlib import Path
import csv, gzip, struct
import numpy as np
from scipy.ndimage import gaussian_filter
from numba import njit
from math import floor, ceil, sqrt

W,D,H = 912,112,96
C,S = .9993908270190958,.034899496702501
def grid(v):
    x,y,z = v.T
    return np.stack(((x*C+z*S+322)/.60, (z*C-x*S-243)/.60, (y+4.8)/.4),axis=-1)

@njit
def voxelize(mask, v, faces):
    # Triangle projection on its dominant plane. This catches large slab tops,
    # tiny handrails and axis-aligned partitions without closing stair wells.
    sizes=(W,D,H)
    for i,j,k in faces:
        a,b,c=v[i],v[j],v[k]
        x,y,z=b[0]-a[0],b[1]-a[1],b[2]-a[2]
        p,q,r=c[0]-a[0],c[1]-a[1],c[2]-a[2]
        nx,ny,nz=abs(y*r-z*q),abs(z*p-x*r),abs(x*q-y*p)
        axis=2 if nz>=nx and nz>=ny else 1 if ny>nx else 0
        t=(axis+1)%3
        u=(axis+2)%3
        x,y=b[t]-a[t],b[u]-a[u]
        p,q=c[t]-a[t],c[u]-a[u]
        det=x*q-y*p
        if abs(det)<.12:continue
        for l in range(max(0,floor(min(a[t],b[t],c[t]))),min(sizes[t],ceil(max(a[t],b[t],c[t])))):
            for m in range(max(0,floor(min(a[u],b[u],c[u]))),min(sizes[u],ceil(max(a[u],b[u],c[u])))):
                s=(l+.5-a[t]);f=(m+.5-a[u])
                b1=(q*s-p*f)/det;b2=(x*f-y*s)/det
                if min(b1,b2,1-b1-b2)<-.0001:continue
                n=floor(a[axis]+b1*(b[axis]-a[axis])+b2*(c[axis]-a[axis]))
                if 0<=n<sizes[axis]:
                    if axis==0:mask[m,l,n]=1
                    elif axis==1:mask[l,n,m]=1
                    else:mask[n,m,l]=1

@njit
def illuminate(mask,power,warm,x,y,z,r,col,strength):
    z-=.95
    if not (0<x<W and 0<y<D and 0<z<H):return
    for k in range(max(0,int(z-r/.4)),min(H,int(z+5))):
        h=z-k-.5
        for j in range(max(0,int(y-r/.6)),min(D,ceil(y+r/.6))):
            b=y-j-.5
            for i in range(max(0,int(x-r/.6)),min(W,ceil(x+r/.6))):
                a=x-i-.5
                dist=(a*a+b*b)*.36+h*h*.16
                if dist>=r*r:continue
                # Sample towards the diffuser, allowing the last half metre
                # for the fixture's housing and the initial voxel for the receiver.
                num=ceil(max(abs(a),abs(b),abs(h)))
                visibility=1.
                for s in range(1,num-1):
                    t=s/num
                    if mask[int(k+.5+h*t),int(j+.5+b*t),int(i+.5+a*t)]:
                        visibility*=.20
                        if visibility<.03:break
                angle=.48+.52*max(-.45,h*.4/sqrt(dist+.25))
                energy=(1.-dist/(r*r))**2*strength*angle*(.14+.86*visibility)/(1+dist*.067)
                power[k,j,i]+=energy;warm[k,j,i]+=energy*col

@njit
def sky(mask):
    fog=np.zeros(mask.shape,dtype=np.float32)
    for k in range(H):
        for x in range(W):
            for side in range(2):
                light=1. if k>=12 else .025
                for i in range(D):
                    y=i if side==0 else D-1-i
                    fog[k,y,x]=max(fog[k,y,x],light)
                    light*=.45 if mask[k,y,x] else .976
    return fog

def bake_lamps(qa,dst):
    mask=np.zeros((H,D,W),dtype=np.uint8)
    with gzip.open(dst/'TokyoFuchu.bytes','rb') as f:
        magic,n=struct.unpack('<4si',f.read(8))
        assert magic==b'HNG2'
        for _ in range(n):
            nl,lod,nv,ni,_=struct.unpack('<5i',f.read(20))
            name=f.read(nl).decode()
            f.read(nv*28+ni*4)
            for kind in range(2):
                nc,nj=struct.unpack('<2i',f.read(8))
                v=np.frombuffer(f.read(nc*12),'<f4').reshape(-1,3)
                faces=np.frombuffer(f.read(nj*4),'<i4').reshape(-1,3)
                if name[:2] in ('01','02','10','11') and len(faces):
                    voxelize(mask,grid(v),faces)
    light=np.zeros(mask.shape,np.float32)
    warm=np.zeros_like(light)
    bridges=np.zeros((960,1536,2),np.float32)
    lamps=[]
    for layer in ['Interior','Basement','Access']:
        path=qa/layer/'lights.csv'
        if not path.exists():continue
        with path.open(encoding='utf-8-sig') as f:
            for l in csv.DictReader(f):
                x,y,z,r,col,e=[float(l[k]) for k in ('x','y','z','r','warm','power')]
                lamps.append([x,y,z,r,col,e])
                if layer=='Access':
                    u,v=x+960,z+288
                    xs=slice(max(0,int(u-r)),min(1536,ceil(u+r)))
                    ys=slice(max(0,int(v-r)),min(960,ceil(v+r)))
                    yy,xx=np.mgrid[ys,xs]
                    intensity=e*np.maximum(0,1-((xx+.5-u)**2+(yy+.5-v)**2)/(r*r))**2
                    bridges[ys,xs,0]+=intensity
                    bridges[ys,xs,1]+=intensity*col
                else:
                    a,b,h=grid(np.array([[x,y,z]],np.float32))[0]
                    illuminate(mask,light,warm,float(a),float(b),float(h),r,col,e)
    assert len(lamps)>0
    ao=gaussian_filter(mask.astype(np.float32),(.88,1.03,1.03))
    shade=gaussian_filter(sky(mask),(.8,2.3,2.3))
    flux=gaussian_filter(light,.59)
    warmth=gaussian_filter(warm,.59)
    atlas=np.empty(mask.shape+(4,),np.uint8)
    atlas[...,0]=255*(1-np.exp(-1.75*flux))
    atlas[...,1]=255*np.clip(warmth/(.015+flux),0,1)
    atlas[...,2]=255*np.clip(ao*1.7,0,1)
    atlas[...,3]=255*shade
    deck=np.empty(bridges.shape,np.uint8)
    deck[...,0]=255*(1-np.exp(-bridges[...,0]))
    deck[...,1]=255*np.clip(bridges[...,1]/(.001+bridges[...,0]),0,1)
    print('Tokyo lamps',len(lamps),'voxel coverage',np.count_nonzero(mask),
          'mean/peak power',float(atlas[...,0].mean()),atlas[...,0].max(),flush=True)
    with gzip.GzipFile(str(dst/'TokyoLamps.bytes'),'wb',compresslevel=4,mtime=0) as f:
        f.write(struct.pack('<4s3i',b'TKL1',W,D,H))
        f.write(atlas.tobytes())
        f.write(deck.tobytes())

if __name__=='__main__':
    import sys
    bake_lamps(Path(sys.argv[1]),Path(__file__).resolve().parents[1]/'Assets/Resources')
