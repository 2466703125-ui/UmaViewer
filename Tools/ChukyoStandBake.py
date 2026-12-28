"""Second pass for ChukyoStand.py. CPU-only shelter, shadows and per-floor lamp coverage."""
from pathlib import Path
import csv, gzip, struct, json, sys, math, uuid
import numpy as np
from scipy.ndimage import gaussian_filter
from numba import njit
import TokyoIllumination as lighting

qa=Path(sys.argv[1])/'Stand'
dst=qa/'preview' if '--preview' in sys.argv else Path(__file__).resolve().parents[1]/'Assets'/'Resources'/'Chukyo'/'Stand'
layout=json.loads((qa/'layout.json').read_text(encoding='utf-8-sig'))
ox,oz,h0=layout['origin']
co=math.cos(math.radians(layout['angle']))
si=math.sin(math.radians(layout['angle']))
lighting.W,lighting.D,lighting.H=512,148,104

def grid(v):
    x,y,z=v.T
    u=(x-ox)*co+(z-oz)*si
    n=(z-oz)*co-(x-ox)*si
    return np.stack(((u+158)/.60,(n+14)/.60,(y-h0+5.6)/.40),axis=-1)

@njit
def project(out,v,ix):
    # Same four directions and 30 cm height encoding as HanshinCanopy.hlsl
    # when _FieldActive=2. Atlas texels represent their centre positions.
    for k in range(4):
        ax,az=((0.,0.),(-.28/.94,-.18/.94),(.92/.23,.32/.23),(-.96/.19,-.24/.19))[k]
        p=np.empty_like(v)
        for j in range(len(v)):
            x,h,z=v[j]
            p[j,0]=(x-h*ax+960)*4096/1536-.5;p[j,1]=(z-h*az+288)*2560/960-.5;p[j,2]=h
        for a,b,c in ix:
            x,y,h=p[a];u,w,h1=p[b];s,t,h2=p[c]
            lo=max(0,int(np.ceil(min(x,u,s))));hi=min(4095,int(np.floor(max(x,u,s))))
            bot=max(0,int(np.ceil(min(y,w,t))));top=min(2559,int(np.floor(max(y,w,t))))
            if top<bot or hi<lo:continue
            d=(u-x)*(t-y)-(s-x)*(w-y)
            if abs(d)<1e-8:continue
            for j in range(bot,top+1):
                for i in range(lo,hi+1):
                    r=((i-x)*(t-y)-(s-x)*(j-y))/d;z=((u-x)*(j-y)-(i-x)*(w-y))/d
                    if r>=-1e-5 and z>=-1e-5 and r+z<=1.00001:
                        q=min(255,round((7+h+(h1-h)*r+(h2-h)*z)/.3))
                        if q>out[j,i,k]:out[j,i,k]=q

def face_metrics(vertices,indices):
    p=vertices[indices].astype(np.float64)
    n=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])
    return n,np.linalg.norm(n,axis=1)

def bake():
    mask=np.zeros((lighting.H,lighting.D,lighting.W),dtype=np.uint8)
    atlas=np.zeros((2560,4096,4),dtype=np.uint8)
    with gzip.open(dst/'District.bytes','rb') as file:
        head,n=struct.unpack('<4si',file.read(8))
        assert head==b'HNG2'
        log=[]
        for section in range(n):
            nl,r,nv,ni,na=struct.unpack('<5i',file.read(20));name=file.read(nl).decode()
            buf=file.read(nv*28);vs=np.frombuffer(buf,'<f4').reshape(-1,7)[:,:3].copy()
            idx=np.frombuffer(file.read(ni*4),'<i4').reshape(-1,3)
            assert len(buf)<48000000 and np.isfinite(vs).all() and idx.min()>=0 and idx.max()<len(vs),name
            # Check the Blender to Unity handedness change against the stored
            # split normals and reject collapsed triangles before baking.
            normal,area=face_metrics(vs,idx)
            packed=np.frombuffer(buf,'<f4').reshape(-1,7)[idx[:,0],3:6]
            assert np.all(area>1e-8) and np.all((normal*packed).sum(1)>0),name
            assert np.all(np.abs(np.linalg.norm(packed,axis=1)-1)<.01),name
            phys=[]
            for k in range(2):
                nc,nj=struct.unpack('<2i',file.read(8))
                v=np.frombuffer(file.read(nc*12),'<f4').reshape(-1,3)
                faces=np.frombuffer(file.read(nj*4),'<i4').reshape(-1,3)
                phys.append(nj//3)
                if nj:
                    assert np.isfinite(v).all() and 0<=faces.min()<=faces.max()<len(v)
                    normal,area=face_metrics(v,faces)
                    assert np.all(area>1e-10),name
                    if k==0:assert np.all(normal[:,1]>=area*.8),name
                    if not name.startswith('03 Tokyo | Glass'):
                        lighting.voxelize(mask,grid(v),faces)
            if not r and not name.startswith('03 Tokyo | Glass'):
                project(atlas,vs,idx)
            log.append((name,r,nv,ni//3,*phys))
        assert not file.read()
    # Retained local station roofs supply only the four depth projections.
    # The original mesh and materials remain in the native resource profile.
    stock=np.loadtxt(qa.parent/'Survey'/'base04-triangles.csv',delimiter=',',skiprows=1)
    assert len(stock)==9689
    v=stock[np.r_[1648:1938,1984:2052,2184:2268],1:].reshape(-1,5)[:,:3].astype('f')
    project(atlas,v,np.arange(len(v),dtype='i').reshape(-1,3))
    with (qa/'HNG2.csv').open('w',encoding='utf8',newline='') as f:
        w=csv.writer(f);w.writerow(('group','LOD','verts','tri','floors','solids'));w.writerows(log)
    with gzip.GzipFile(str(dst/'Cover.bytes'),'wb',compresslevel=5,mtime=0) as f:f.write(atlas.tobytes())
    power=np.zeros_like(mask,dtype='f')
    warm=np.zeros_like(power)
    with (qa/'lights.csv').open(encoding='utf-8-sig') as f:
        lamps=list(csv.DictReader(f))
        for lamp in lamps:
            x,y,z,r,c,e=map(float,(lamp[k] for k in ('x','y','z','r','warm','power')))
            a,b,h=grid(np.array([[x,y,z]],np.float32))[0]
            lighting.illuminate(mask,power,warm,float(a),float(b),float(h),r,c,e)
    elev=np.empty(mask.shape+(4,),np.uint8)
    energy=gaussian_filter(power,.59)
    elev[...,0]=255*(1-np.exp(-1.75*energy))
    elev[...,1]=255*np.clip(gaussian_filter(warm,.59)/(.015+energy),0,1)
    elev[...,2]=255*np.clip(gaussian_filter(mask.astype('f'),(.88,1.03,1.03))*1.7,0,1)
    elev[...,3]=255*gaussian_filter(lighting.sky(mask),(.8,2.3,2.3))
    with gzip.GzipFile(str(dst/'Lights.bytes'),'wb',compresslevel=5,mtime=0) as f:
        f.write(struct.pack('<4s5f',b'CHK1',ox,h0,oz,co,si));f.write(elev.tobytes())
    print('CHUKYO_LIGHT',len(lamps),'lights',np.count_nonzero(atlas[:,:,0]),'covered cells',
          'mean peak',float(elev[...,0].mean()),elev[...,0].max(),flush=True)
    # Preserve existing Unity IDs even when regenerating the binaries.
    for path in [dst,*dst.glob('*')]:
        meta=Path(str(path)+'.meta')
        if path.suffix=='.meta' or meta.exists():continue
        ident=uuid.uuid5(uuid.NAMESPACE_DNS,'chukyo.stand.'+path.name).hex
        tag='folderAsset: yes\nDefaultImporter' if path.is_dir() else 'TextScriptImporter'
        meta.write_text(f'fileFormatVersion: 2\nguid: {ident}\n{tag}:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n',encoding='utf8')
if __name__=='__main__':bake()
