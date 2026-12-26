"""Validate a Kawasaki HNG2 export and bake vertical shelter and three light projections."""
import csv,sys,gzip,struct
import numpy as np
from pathlib import Path
from TokyoBake import project
qa=Path(sys.argv[1])
dst=Path(__file__).resolve().parents[1]/'Assets'/'Resources'
atlas=np.zeros((2560,4096,4),np.uint8)
summary=[]
with gzip.open(dst/'KawasakiGrounds.bytes','rb') as f:
    magic,count=struct.unpack('<4si',f.read(8))
    assert magic==b'HNG2' and 1<=count<=1024
    for i in range(count):
        nl,r,nv,ni,na=struct.unpack('<5i',f.read(20));name=f.read(nl).decode()
        assert nv*28<=48000000 and ni*4<=48000000 and ni%3==0,name
        vs=np.frombuffer(f.read(nv*28),'<f4').reshape(-1,7)[:,:3].copy()
        assert np.isfinite(vs).all(),name
        idx=np.frombuffer(f.read(ni*4),'<i4').reshape(-1,3)
        assert idx.min()>=0 and idx.max()<len(vs),name
        phys=[]
        for stream in range(2):
            nc,nj=struct.unpack('<2i',f.read(8))
            v=np.frombuffer(f.read(nc*12),'<f4').reshape(-1,3)
            k=np.frombuffer(f.read(nj*4),'<i4').reshape(-1,3)
            if len(k):
                assert k.min()>=0 and k.max()<nc and np.isfinite(v).all(),name
                a,b,c=v[k].transpose(1,0,2)
                n=np.cross(b-a,c-a)
                if stream==0:assert (n[:,1]>0).all(),('floor orientation',name,n[:,1].min())
                assert np.all(np.linalg.norm(n,axis=1)>1e-9),('collapsed collider',name)
            phys.append(nj//3)
        if not r and not name.startswith(('K03 | Glass','KCity |')):
            project(atlas,vs,idx)
        summary.append([name,r,nv,ni//3,*phys])
    assert not f.read()
with (qa/'HNG2.csv').open('w',encoding='utf8',newline='') as f:
    w=csv.writer(f);w.writerow(('group','LOD','verts','tri','floors','solids'));w.writerows(summary)
with gzip.GzipFile(str(dst/'KawasakiCanopy.bytes'),'wb',compresslevel=5,mtime=0) as f:f.write(atlas.tobytes())
print('KAWASAKI_COVER',len(summary),np.sum([r[3:] for r in summary],axis=0),np.count_nonzero(atlas[:,:,0]))
