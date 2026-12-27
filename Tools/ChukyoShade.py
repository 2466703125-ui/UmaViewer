"""Bake distances in metres to real hedge and building footprints on the ground.
Requires the 10007 Player's local measurement tables. No atlas images are copied.
"""
from pathlib import Path
import sys
import cv2
import numpy as np
import gzip

source=Path(__file__).resolve().parents[1]
survey=Path(sys.argv[1]) if len(sys.argv)>1 else source.parent/'Course-Test'/'Chukyo'/'Survey'
target=source/'Assets/Resources/Chukyo/Paving/Shade.bytes'
# 25 cm per texel. Channels store the two independent footprint fields.
bushes=np.zeros((2048,4096),np.uint8)
built=np.zeros_like(bushes)
def surface(name):
    return np.loadtxt(survey/(name+'-triangles.csv'),skiprows=1,delimiter=',')[:,1:].reshape(-1,3,5)
def stamp(a,p):
    xy=np.rint(((p+[448,320])*4-.5)*16).astype(np.int32)
    cv2.fillConvexPoly(a,xy,255,shift=4)
def house(x,z,deg,w,d):
    c,s=np.cos(np.deg2rad(deg)),np.sin(np.deg2rad(deg))
    stamp(built,np.array([[-w,-d],[w,-d],[w,d],[-w,d]])*.5@np.array([[c,s],[-s,c]])+[x,z])
def local(x,z,w,d,angle=5):
    c,s=np.cos(np.deg2rad(5)),np.sin(np.deg2rad(5))
    house(x*c-z*s,z*c+x*s,angle,w,d)
for name in ['base01','base02','base03','base04']:
    triangles=surface(name)
    xyz=triangles[:,:,:3]
    avg=xyz.mean(1)
    uv=triangles[:,:,3:].mean(1)*[2048,-2048]+[0,2048]
    u,v=uv.T
    hedge=((u<543)&(v>1407)&(v<1536))|((u<280)&(v>=1536))|((u>1243)&(u<1386)&(v>1805)&(v<1936))
    n=np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0])
    valid=(abs(n[:,1])>.015)&(avg[:,1]>.34)
    for i in np.nonzero(valid&hedge)[0]:
        stamp(bushes,xyz[i][:,[0,2]])
    # Avoid bringing back the shape of the removed stand or original station.
    valid&=(~hedge)&(avg[:,1]>1.5)&(avg[:,1]<15)&(abs(n[:,1])>.32)
    x,z=avg[:,0],avg[:,2]
    valid&=~((x>-247)&(x<165)&(z>34)&(z<211))
    if name=='base02':valid[1179:1393]=False;valid[1495:1527]=False
    if name=='base03':valid[22197:22439]=False
    for i in np.nonzero(valid)[0]:stamp(built,xyz[i][:,[0,2]])
local(124.501,-65.7695,21.755,9.588,3)
for x0,x1,z0,z1 in [(230.864,247.901,-142.147,-113.007),(236.543,242.222,-113.007,-110.892),
                     (233.718,246.323,-81.813,-64.4),(246.323,289.14,-83.927,-62.285),
                     (306.265,319.556,-82.702,-74.737)]:
    local((x0+x1)/2,(z0+z1)/2,x1-x0,z1-z0)
for u in [300.61,321.01,331.85]:
    for n in [-82.15,-75.37]:local(u,n,.5,.5)
house(-339.73235,-161.14835,14,31.8,71.1)
house(-84.77269,-92.07495,0,22.49,14.505)
house(-155.04995,-119.26265,45,4.957,8.067)
def mask(a):
    dist=cv2.distanceTransform(255-a,cv2.DIST_L2,5)*.25
    return np.uint8(np.rint(255*np.exp(-1.7*dist)))
# Plant footings stay on the ground. Do not project the whole structure
# as an opaque roof. Stamp only the anchors and near-ground play equipment.
anchors=np.zeros_like(bushes)
court=surface('base03')[:,:,:3]
for i,j in [(3554,9775),(17512,19614)]:
    tri=court[i:j+1]
    for p in tri[(tri[:,:,1].min(axis=1)<.055)&(tri[:,:,1].max(axis=1)<.5)]:
        if np.ptp(p,axis=0).max()<1.6: stamp(anchors,p[:,[0,2]])
for i,pivot in [(3554,[134.263,-88.947]),(6606,[143.111,-89.109])]:
    tail=court[i+14:i+16].reshape(-1,3)
    delta=np.unique(tail[tail[:,1]<.001],axis=0)[:,[0,2]].mean(0)-pivot
    for j in range(5):
        foot=pivot+delta if j<4 else np.array(pivot)
        cv2.circle(anchors,tuple(np.rint((foot+[448,320])*4-.5).astype(int)),0,255,-1)
        delta=np.array([delta[1],-delta[0]])
d=cv2.distanceTransform(255-anchors,cv2.DIST_L2,5)*.25
shadow=np.uint8(np.rint(255*np.exp(-4.5*d)))
raw=np.stack([np.maximum(mask(bushes),shadow),mask(built)],axis=-1)
target.parent.mkdir(parents=True,exist_ok=True)
target.write_bytes(gzip.compress(raw.tobytes(),compresslevel=8,mtime=0))
print('Shade',target.stat().st_size,'bytes, cells',np.count_nonzero(bushes),np.count_nonzero(built))

# Positive inside turf. Exclude paving overlays above the native lawn.
turf=np.zeros_like(bushes)
decks=np.zeros_like(bushes)
for name in ['base_lm00','base_lm01']:
    triangles=surface(name)
    xyz=triangles[:,:,:3]
    u,v=(triangles[:,:,3:].mean(1)*[2048,-2048]+[0,2048]).T
    green=(u>285)&(u<407)&(v>1784)&(v<1905)
    n=np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0])
    for i in np.where(n[:,1]>.0005)[0]:
        stamp(turf if green[i] else decks,xyz[i][:,[0,2]])
turf[decks>0]=0
dist=cv2.distanceTransform(turf,cv2.DIST_L2,5)-cv2.distanceTransform(255-turf,cv2.DIST_L2,5)
dist=cv2.GaussianBlur(dist,(5,5),.90)
rim=np.uint8(np.clip(127.5+dist*12.75,0,255))
target.with_name('MeadowRim.bytes').write_bytes(gzip.compress(rim.tobytes(),compresslevel=8,mtime=0))
