"""Rebuild Fuchu transfer data from the Tokyo survey and authored HNG2 file."""
from pathlib import Path
import numpy as np, sys, csv, gzip, struct, json, collections
from numba import njit
qa=Path(sys.argv[1]) if __name__=="__main__" else None
dst=Path(__file__).resolve().parents[1]/'Assets'/'Resources'
def records(file):
    with file.open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
def rebuild_binding():
    places=[]
    def mark(zh,en,x,y,z,heading):
        places.append(dict(zh=zh,en=en,x=float(x),y=float(y),z=float(z),heading=float(heading)))
    tracks=records(qa/'Track'/'routes.csv')
    for name,cn,en in [('lap-turf','草地终点','Turf'),('lap-dirt','砂地终点','Dirt')]:
        pts=[s for s in tracks if s['run']==name]
        start=pts[0];mark(cn,en,float(start['x'])-.22,start['y'],float(start['z'])+6,268)
    for idx,cn,en in [(42,'一二弯','Turn 2'),(98,'对面直路','Backstretch'),(152,'大榉弯道','Turn 4')]:
        a,b=[tracks[j] for j in (idx,idx+1)]
        dx=float(b['x'])-float(a['x']);dz=float(b['z'])-float(a['z'])
        l=np.hypot(dx,dz)
        mark(cn,en,float(a['x'])+5*dz/l,a['y'],float(a['z'])-5*dx/l,np.rad2deg(np.arctan2(dx,dz)))
    mark('看台地道','Subway',-7.252,-5.495,163.6,181)
    for folder in ['Stand','Park']:
        for a in records(qa/folder/'spots.csv'):mark(**a)
    for folder in ('Interior','Basement','Access'):
        for a in records(qa/folder/'spots.csv'):mark(**a)
    assert len(places)<=48
    trim={'base01':[22,115,0,4900,7350,1,10243,10345,1,15732,15742,1],'base02':[],'base03':[],
          'base04':[151,200,0,5500,6722,1],'base_lm00':[244,249,0,301,301,0,310,312,0,315,318,0,357,365,0,385,387,0,400,402,0],'base_lm01':[3276,3277,0]}
    for a in records(qa/'Park'/'old-beams.csv'):
        trim[a['mesh']]+=[int(a['from']),int(a['inclusiveEnd']),0]
    binding={'places':places,'trim':[]}
    for name,spans in trim.items():
        count=sum(1 for _ in open(qa/'Survey'/(name+'-triangles.csv')))-1
        assert count==dict(base01=19919,base02=8976,base03=12726,base04=11552,base_lm00=3683,base_lm01=5180)[name]
        binding['trim'].append(dict(mesh=name,spans=spans,count=count))
    (dst/'TokyoBinding.json').write_text(json.dumps(binding,ensure_ascii=False,indent=2),encoding='utf8')
    routes={k:[r for r in tracks if r['run']==k] for k in ['lap-turf','lap-dirt']}
    audit=dict(hz=60,max_step_m=.46,height_step_m=.095,closure_m=.46,rounding_m=.003,origin='initial',routes={})
    for name,points in routes.items():
        turf=name.endswith('turf')
        for tag in (name,name.replace('lap-','pace-')):
            audit['routes'][tag]=dict(legs=len(points)-1,official_m=2083.1 if turf else 1899,
                            min_m=2082 if turf else 1900,max_m=2090 if turf else 1909)
    (qa/'profile.json').write_text(json.dumps(audit,indent=2),encoding='utf8')
    print('FUCHU_BIND',len(places),flush=True)
@njit
def project(out,v,ix):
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
def bake():
    atlas=np.zeros((2560,4096,4),dtype=np.uint8)
    with gzip.open(dst/'TokyoFuchu.bytes','rb') as file:
        head,n=struct.unpack('<4si',file.read(8))
        assert head==b'HNG2'
        log=[]
        for section in range(n):
            nl,r,nv,ni,na=struct.unpack('<5i',file.read(20));name=file.read(nl).decode()
            buf=file.read(nv*28);vs=np.frombuffer(buf,'<f4').reshape(-1,7)[:,:3].copy()
            idx=np.frombuffer(file.read(ni*4),'<i4').reshape(-1,3)
            assert len(buf)<48000000 and np.isfinite(vs).all() and idx.min()>=0 and idx.max()<len(vs),name
            phys=[]
            for k in range(2):
                nc,nj=struct.unpack('<2i',file.read(8));file.read(nc*12+nj*4)
                phys.append(nj//3)
            if not r and not name.startswith(('03 Tokyo | Glass','09 Context')):
                project(atlas,vs,idx)
            log.append((name,r,nv,ni//3,*phys))
        assert not file.read()
    with (qa/'HNG2.csv').open('w',encoding='utf8',newline='') as f:
        w=csv.writer(f);w.writerow(('group','LOD','verts','tri','floors','solids'));w.writerows(log)
    with gzip.GzipFile(str(dst/'TokyoCover.bytes'),'wb',compresslevel=5,mtime=0) as f:f.write(atlas.tobytes())
    print('FUCHU_COVER',atlas.shape,np.count_nonzero(atlas[:,:,0]),flush=True)
if __name__=="__main__":
    rebuild_binding()
    if '--binding' not in sys.argv:
        bake()
        from TokyoIllumination import bake_lamps
        bake_lamps(qa,dst)
