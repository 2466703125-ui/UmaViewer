"""Rebuild Kyoto transfer data from the Kyoto survey and authored HNG2 file."""
from pathlib import Path
import numpy as np, sys, csv, gzip, struct, json, collections
from numba import njit
qa=Path(sys.argv[1])
dst=qa if '--stage' in sys.argv else Path(__file__).resolve().parents[1]/'Assets'/'Resources'
def records(file):
    with file.open(encoding='utf-8-sig',newline='') as f:return list(csv.DictReader(f))
retained=[]
def rebuild_binding():
    places=[]
    def mark(zh,en,x,y,z,heading):
        places.append(dict(zh=zh,en=en,x=float(x),y=float(y),z=float(z),heading=float(heading)))
    tracks=records(qa/'Track'/'routes.csv')

    audit=dict(hz=60,max_step_m=.46,height_step_m=.095,closure_m=.46,rounding_m=.003,origin='initial',routes={})
    for code,cn,en,official in [('turf-inner','草地内圈','Inner',1782.8),('turf-outer','草地外圈','Outer',1894.3),('dirt','砂地终点','Sand',1607.6)]:
        name='lap-'+code
        pts=np.array([[float(r[k]) for k in ('x','y','z')] for r in tracks if r['run']==name])
        def place(i,label,english):
            x,y,z=pts[i];dx,_,dz=pts[i+1]-pts[i]
            mark(label,english,x,y,z,np.rad2deg(np.arctan2(dx,dz)))
        place(len(pts)*3//5 if code=='turf-outer' else 0,cn,en)
        if code=='turf-outer':
            place(len(pts)//4,'一二弯','Turn 2')
            place(np.argmax(pts[:,1]),'淀之坂','Yodo hill')
        length=float(np.linalg.norm(np.diff(pts[:,[0,2]],axis=0),axis=1).sum())
        for tag in (name,'pace-'+code):
            audit['routes'][tag]=dict(legs=len(pts)-1,official_m=official,min_m=length-1.5,max_m=length+1.5)
    training=records(qa/'Track'/'official.csv')
    with (dst/'KyotoTraining.bytes').open('wb') as f:
        f.write(b'KRG1')
        for key,target in [('turf-inner',1782.8),('turf-outer',1894.3),('dirt',1607.6)]:
            name='measure-'+key
            pts=np.array([[float(r[k]) for k in ('x','y','z')] for r in training if r['run']==name],dtype='<f4')
            assert len(pts)>128 and np.linalg.norm(pts[-1]-pts[0])<.1
            f.write(struct.pack('<i',len(pts)));f.write(pts.tobytes())
            audit['routes'][name]=dict(legs=len(pts)-1,official_m=target,min_m=target-.65,max_m=target+.65)
    (qa/'profile.json').write_text(json.dumps(audit,indent=2),encoding='utf8')
    for region in ('Stand','Gate','Park','Horse','Plaza'):
        source=qa/region/'spots.csv'
        if source.exists() and not '--track-only' in sys.argv:
            for r in records(source):mark(**r)
    trim=[]
    rails=[]
    for name in ('base01','base02','base03','base04','alpha'):
        a=np.loadtxt(qa/'Survey'/(name+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:].reshape(-1,3,5)[:,:,:3]
        x,y,z=a.transpose(2,0,1)
        u=x*.98836151-z*.15212339;n=z*.98836151+x*.15212339
        U=u.mean(1);N=n.mean(1)
        # Two original casings, their billboard digits, entrances and rear cabinets.
        remove=(((U>-127.8)&(U<-51.7)&(N>29)&(N<38))|((U>-290)&(U<-264)&(N>25)&(N<34.25)))&(y.max(1)>.17)
        if '--track-only' not in sys.argv:
            # Remove whole components from the superseded stands. Leave the flat
            # paved surfaces below the new podium and the turf parade apron.
            contact=(U>-357)&(U<87)&(N>167.9)&(y.max(1)>.121)
            for ids in groups(np.stack([u,n,y],axis=2)):
                if np.any(contact[ids]):remove[ids]=True
            # The parade rail bends back through the old stand selection.
            # Restore only surveyed spans. Explicit removals still take priority.
            white=np.zeros(len(a),dtype=bool)
            for r in records(qa/'Rails'/'keep.csv'):
                if r['mesh']==name:
                    start,end=int(r['from']),int(r['inclusiveEnd'])
                    assert 0<=start<=end<len(a)
                    white[start:end+1]=True
            remove[white]=False
            for layer in ('Park','Horse','Hedges','Apron','Rails'):
                if layer=='Rails' and not (qa/layer/'old-beams.csv').exists(): continue
                for r in records(qa/layer/'old-beams.csv'):
                    if r['mesh']==name:remove[int(r['from']):int(r['inclusiveEnd'])+1]=True
            if white.any():
                flags=white[~remove]
                spans=np.flatnonzero(np.diff(np.r_[False,flags,False])).reshape(-1,2)
                spans[:,1]-=1
                rails.append(dict(mesh=name,spans=spans.flatten().tolist(),count=len(flags)))
        if name!='alpha':
            # Only retained raised meshes can occlude the revised ground.
            # The racecourse shell and its pre-renovation UV2 are never baked.
            props=a[~remove & (y.max(1)>.24)]
            retained.append(props.reshape(-1,3).astype('<f4'))
        if remove.any():
            spans=np.flatnonzero(np.diff(np.r_[False,remove,False])).reshape(-1,2)
            anchors=a[spans[:,0],0].round(4)
            spans[:,1]-=1
            trim.append(dict(mesh=name,spans=spans.flatten().tolist(),count=len(a),anchor=anchors.flatten().tolist()))
            print('TRIM',name,remove.sum(),len(spans))
    (dst/'KyotoBinding.json').write_text(json.dumps(dict(places=places,trim=trim,rails=rails),ensure_ascii=False,indent=1),encoding='utf8')
    print('YODO_BIND',len(places),flush=True)
def groups(x):
    coord={}
    par=np.arange(len(x))
    def find(i):
        while par[i]!=i:
            par[i]=par[par[i]];i=par[i]
        return i
    for i,tri in enumerate((x*100).round().astype('i4')):
        for p in tri:
            j=coord.setdefault(tuple(p),i)
            if i!=j:par[find(i)]=find(j)
    ids=np.array([find(i) for i in range(len(x))]);gg={}
    for i,k in enumerate(ids):gg.setdefault(k,[]).append(i)
    return sorted([np.array(v) for v in gg.values()],key=lambda x:x[0])
@njit
def project(out,v,ix):
    for k in range(4):
        ax,az=((0.,0.),(-.28/.94,-.18/.94),(.92/.23,.32/.23),(-.96/.19,-.24/.19))[k]
        p=np.empty_like(v)
        for j in range(len(v)):
            x,h,z=v[j]
            p[j,0]=(x-h*ax+768)*4096/1536-.5;p[j,1]=(z-h*az+360)*2560/960-.5;p[j,2]=h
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
    for v in retained:
        project(atlas,v,np.arange(len(v),dtype=np.int32).reshape(-1,3))
    with gzip.open(dst/'KyotoYodo.bytes','rb') as file:
        head,n=struct.unpack('<4si',file.read(8))
        assert head==b'HNG2' and 0<n<=1024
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
            if not r and not name.startswith(('03 Kyoto | Glass','09 Context')):
                project(atlas,vs,idx)
            log.append((name,r,nv,ni//3,*phys))
        assert not file.read()
    with (qa/'HNG2.csv').open('w',encoding='utf8',newline='') as f:
        w=csv.writer(f);w.writerow(('group','LOD','verts','tri','floors','solids'));w.writerows(log)
    with gzip.GzipFile(str(dst/'KyotoCover.bytes'),'wb',compresslevel=5,mtime=0) as f:f.write(atlas.tobytes())
    print('YODO_COVER',atlas.shape,np.count_nonzero(atlas[:,:,0]),flush=True)
rebuild_binding()
if '--binding' not in sys.argv:
    bake()
