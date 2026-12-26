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
contact=np.zeros((6,640,4096),dtype='f')
# 20 cm grid for luminous surfaces and room partitions, independent per level.
# Red: direct irradiance at 0.85 m. Green: indirect. Blue: occlusion near
# vertical partitions. Alpha: filtered luminaire footprints for reflections.
fixtures=np.zeros((6,256,1600),dtype='f')
wall=np.zeros_like(fixtures)
@njit
def wall_slice(p,tri,mask):
    # Sample all three projected edges even on zero-area upright surfaces.
    for face in tri:
        for m in range(3):
            a,b=face[m],face[(m+1)%3]
            x,y=(p[a,0]+60)*1600/768,(p[a,2]+40)*.5
            dx,dy=(p[b,0]-p[a,0])*1600/768,(p[b,2]-p[a,2])*.5
            count=int(max(abs(dx),abs(dy))*1.5)+1
            for k in range(count+1):
                i,j=int(x+dx*k/count),int(y+dy*k/count)
                if 0<=i<1600 and 0<=j<256:mask[j,i]=1
def floor_contacts(verts,tri,tag,down):
    x,h,z=verts.T
    u=x*.95246-z*.30465;n=x*.30465+z*.95246
    pos=np.column_stack(((u-10)*768/320-60,h,(n-229)*512/51.2-40)).astype('f')
    for j,level in enumerate([0.,5.55,9.26,14.79,20.32,25.85]):
        if j==2:level=level-.952*np.clip((30-abs(u-237.05))/10,0,1)
        y=h-level
        lo=y[tri].min(1);hi=y[tri].max(1)
        # Head-height slice of the real partitions, including door returns.
        # A sample only shadows a lamp if it lies between the floor and source.
        walls=(hi>1.56)&(lo<1.24)&(tag!=9)
        lamps=(tag==9)&(down<-.84)&(lo>1.82)&(hi<4.85)
        if walls.any():wall_slice(pos,tri[walls],wall[j])
        if lamps.any():
            pos[:,1]=y
            raster(pos,tri[lamps],fixtures[j],0.,0.)
        rows=(lo>.018)&(hi<1.57)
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
        block=f.read(n*28)
        packed=np.frombuffer(block,'<f4').reshape(-1,7)
        v=packed[:,:3].copy()
        t=np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3)
        for k in [1,2]:
            m,mi=ints(2);f.read(m*12+mi*4)
        if int(name[:2])<6 and not limit:add(v,t)
        if name.startswith(('04 Public stand','03 Atrium','04 Concourse')):
            ids=t[:,0]
            floor_contacts(v,t,np.frombuffer(block,'u1')[27::28][ids],packed[ids,4])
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
@njit
def illuminate(source,barriers):
    energy=np.zeros_like(source)
    ny,nx=energy.shape
    ys,xs=np.where(source>0)
    for j,i in zip(ys,xs):
        # Lambertian rectangular emitter, integrated in 0.04 m2 elements.
        h2=(source[j,i]-.85)**2
        for y in range(max(0,j-31),min(ny,j+32)):
            for x in range(max(0,i-31),min(nx,i+32)):
                dx=x-i;dy=y-j;r2=(dx*dx+dy*dy)*.04
                if r2>38.44:continue
                count=max(abs(dx),abs(dy))
                vis=1.
                for k in range(2,count):
                    if barriers[j+round(dy*k/count),i+round(dx*k/count)]>.5:
                        vis=.08
                        break
                energy[y,x]+=.04*vis*h2/(h2+r2)**2*min(1.,(38.44-r2)*.09)
    return energy
from scipy.ndimage import distance_transform_edt
with gzip.GzipFile(str(assets/'HanshinInteriorLight.bytes'),'wb',mtime=0,compresslevel=5) as f:
    for index,(light,edges) in enumerate(zip(fixtures,wall),1):
        e=illuminate(light,edges)
        direct=1-np.exp(-5.1*gaussian_filter(e,1.16))
        bounce=1-np.exp(-5.6*gaussian_filter(e,15))
        penumbra=gaussian_filter(np.exp(-distance_transform_edt(edges)*.319),1.11)
        spec=gaussian_filter((light>0).astype('f'),1.18)
        pixel=np.stack((direct,bounce,penumbra,spec),axis=2)
        assert np.isfinite(pixel).all() and light.any()
        f.write(np.rint(255*np.clip(pixel,0,1)).astype('u1').tobytes())
        print('Floor',index,'lamp area',round(np.count_nonzero(light)*.04,2),'direct p95',round(np.percentile(direct,95),3))
