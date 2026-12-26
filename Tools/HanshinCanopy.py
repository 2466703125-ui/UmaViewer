"""Bake top shelter and three orthographic solar depth channels in world metres.
Run after HanshinBlender using the same local refinement survey. No network."""
import gzip, struct, sys
from pathlib import Path
import numpy as np
from numba import njit

folder,assets=map(Path,sys.argv[1:3])
@njit
def raster(pts,ind,buf,dx,dz):
    ny,nx=buf.shape
    for a,b,c in ind:
        ah=pts[a,1];bh=pts[b,1];ch=pts[c,1]
        x=(pts[a,0]-dx*ah+60)*nx/768-.5;z=(pts[a,2]-dz*ah+40)*ny/512-.5
        X=(pts[b,0]-dx*bh+60)*nx/768-.5;Z=(pts[b,2]-dz*bh+40)*ny/512-.5
        u=(pts[c,0]-dx*ch+60)*nx/768-.5;v=(pts[c,2]-dz*ch+40)*ny/512-.5
        d=(X-x)*(v-z)-(Z-z)*(u-x)
        if abs(d)<1e-6:continue
        for j in range(max(0,int(min(z,Z,v))),min(ny,int(max(z,Z,v))+1)):
            for i in range(max(0,int(min(x,X,u))),min(nx,int(max(x,X,u))+1)):
                f=((i-x)*(v-z)-(j-z)*(u-x))/d
                g=((j-z)*(X-x)-(i-x)*(Z-z))/d
                if f>=-1e-6 and g>=-1e-6 and f+g<=1.000001:
                    buf[j,i]=max(buf[j,i],ah+f*(bh-ah)+g*(ch-ah))
# Six independent contact masks, 8 cm texels. An overhead depth map alone
# loses every floor except the roof. Reuse the triangle rasterizer with
# relative height and invert it so the closest low surface dominates.
contact=np.zeros((6,576,2048),dtype='f')
def floor_contacts(verts,tri):
    x,h,z=verts.T
    u=x*.95246-z*.30465;n=x*.30465+z*.95246
    pos=np.column_stack(((u-96)*768/164-60,h,(n-232)*512/48-40)).astype('f')
    for j,level in enumerate([0.,5.55,9.26,14.79,20.32,25.85]):
        if j==2:level=level-.952*np.clip((u-207.05)/10,0,1)
        y=h-level
        rows=(y[tri].min(1)>.018)&(y[tri].max(1)<1.57)
        if not rows.any():continue
        pos[:,1]=np.clip(1.05-.68*y,.1,1)
        raster(pos,tri[rows],contact[j],0.,0.)
layers=np.full((4,1024,2048),-7,dtype='f')
def add(v,t):
    for b,(dx,dz) in zip(layers,[(0.,0.),(-.28/.94,-.18/.94),(.92/.23,.32/.23),(-.96/.19,-.24/.19)]):
        raster(v,t,b,dx,dz)
with gzip.open(assets/'HanshinNigawa.bytes','rb') as f:
    def ints(n):return struct.unpack('<'+'i'*n,f.read(n*4))
    assert f.read(4)==b'HNG2'
    for _ in range(ints(1)[0]):
        nl,limit,n,ni,nv=ints(5);name=f.read(nl).decode()
        v=np.frombuffer(f.read(n*28),'<f4').reshape(-1,7)[:,:3].copy()
        t=np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3)
        for k in [1,2]:
            m,mi=ints(2);f.read(m*12+mi*4)
        if int(name[:2])<6 and not limit:add(v,t)
        if name.startswith('04 Public stand'):floor_contacts(v,t)
# Match HanshinSeamless.CompleteBuildingFloors' 4.8 m roof fill. The
# retained facade terminates earlier than the actual reconstructed deck.
def close_stand(pts):
    x,h,z=pts.T
    u=x*.95246-z*.30465;n=x*.30465+z*.95246
    v=np.column_stack([u,n,h]).reshape(-1,3,3)
    a=v.reshape(-1,3); b=np.roll(v,-1,axis=1).reshape(-1,3)
    def valid(q):
        return (np.abs(q[:,2]-33.34)<.09)&(q[:,1]>216)&(q[:,1]<258)
    mask=valid(a)&valid(b)&(np.abs(a[:,0]-b[:,0])>.15)
    a,b=a[mask],b[mask]
    def sample(s):
        mask=(s>=np.minimum(a[:,0],b[:,0])-.002)&(s<=np.maximum(a[:,0],b[:,0])+.002)
        if mask.any():
            p,q=a[mask],b[mask]
            return np.max(p[:,1]+(q[:,1]-p[:,1])*np.clip((s-p[:,0])/(q[:,0]-p[:,0]),0,1))
    def point(s,l,y):
        return [s*.95246+l*.30465,y,l*.95246-s*.30465]
    caps=[]
    for s in np.arange(12.05,326.65,4.8):
        t=min(s+4.8,326.65)
        x,y=sample(s),sample(t)
        if x is None or y is None:
            if s<30:x,y=x or 252,y or 252
            elif t>317:x,y=x or 249.6,y or 249.6
            else:continue
        if max(x,y)>258:continue
        caps.extend([point(s,x-.035,33.34),point(t,y-.035,33.34),point(t,258.1,33.36),point(s,258.1,33.36)])
    print('Rear roof spans',len(caps)//4)
    add(np.array(caps,dtype='f'),np.arange(len(caps),dtype='i').reshape(-1,4)[:,[0,1,2,0,2,3]].reshape(-1,3))
    # Narrow rear fascia also caps a small gap at the back of the roof.
    add(np.array([point(s,l,33.34) for s,l in [(11.25,253.9),(327.45,253.9),(327.45,258.9),(11.25,258.9)]],dtype='f'),np.array([[0,1,2],[0,2,3]],dtype='i'))
for name in ['base04','base02','base03']:
    p=np.loadtxt(folder/(name+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:].reshape(-1,5)[:,:3].astype('f')
    if name=='base04':close_stand(p)
    add(p,np.arange(len(p),dtype='i').reshape(-1,3))
with gzip.GzipFile(str(assets/'HanshinCanopy.bytes'),'wb',mtime=0) as f:
    out=np.rint(np.clip((layers+7)*5,0,255)).astype('u1')
    f.write(out.transpose(1,2,0).tobytes())
print('roof samples',np.count_nonzero(out[0]),'height range',layers.min(),layers.max())

# Independent kernels, no bleed from the next storey.
from scipy.ndimage import gaussian_filter
mask=np.zeros_like(contact,dtype='u1')
for j,channel in enumerate(contact):
    soft=.31*gaussian_filter(channel,1.25)+.27*gaussian_filter(channel,5.8)+.16*gaussian_filter(channel,11)
    mask[j]=np.rint(255*soft).astype('u1')
with gzip.GzipFile(str(assets/'HanshinStandOcclusion.bytes'),'wb',mtime=0) as f:
    f.write(mask.tobytes())
print('Contact samples by floor',np.count_nonzero(mask,axis=(1,2)).tolist())
