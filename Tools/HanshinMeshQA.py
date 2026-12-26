"""Independent coplanar area and assignment audit of complex merged Blender sections.
Blender's contact test also counts touching edges. Here we measure positive
planar intersection areas using the runtime vertex stream. Not a visibility test.
"""
import numpy as np
import shapely as sh
import sys, struct, gzip, csv
from pathlib import Path
asset,report=map(Path,sys.argv[1:3])
section=int(sys.argv[3]) if len(sys.argv)>3 else None
stats={}
with report.open('w',newline='',encoding='utf8') as out,gzip.open(asset) as src:
    def get(n):return struct.unpack('<'+'i'*n,src.read(4*n))
    assert src.read(4)==b'HNG2'
    writer=csv.writer(out)
    writer.writerow(['section','a','b','x','height','z','m2_projected','mat_a','mat_b','same_paint'])
    for _ in range(get(1)[0]):
        ln,limit,n,ni,authored=get(5);label=src.read(ln).decode()
        vs=np.frombuffer(src.read(28*n),'u1').reshape(-1,28)
        tri=np.frombuffer(src.read(ni*4),'<i4').reshape(-1,3)
        for j in [1,2]:
            m,t=get(2);src.read(m*12+t*4)
        if (int(label[:2])>4 if section is None else int(label[:2])!=section):continue
        p=vs[:,:12].copy().view('<f4')[tri].astype(float)
        color=vs[tri[:,0],24:]
        norm=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])
        norm/=np.maximum(1.e-14,np.linalg.norm(norm,axis=1))[:,None]
        major=np.argmax(np.abs(norm),axis=1)
        # Each candidate pair is projected onto the ground or one of the elevation planes.
        count=diff=0
        for axis in range(3):
            ids=np.nonzero(major==axis)[0]
            shape=sh.polygons(np.delete(p[ids],axis,2))
            a,b=sh.STRtree(shape).query(shape)
            take=a<b;a,b=a[take],b[take]
            ia,ib=ids[a],ids[b]
            parallel=np.sum(norm[ia]*norm[ib],axis=1)>.999999
            a,b=a[parallel],b[parallel]
            ia,ib=ids[a],ids[b]
            dist=np.max(np.abs(np.sum(norm[ia,None,:]*(p[ib]-p[ia,0,None,:]),axis=2)),axis=1)
            a,b=a[dist<.00008],b[dist<.00008]
            areas=sh.area(sh.intersection(shape[a],shape[b]))
            for k in np.flatnonzero(areas>.00001):
                i,j=ids[a[k]],ids[b[k]]
                x=p[i].mean(0)
                same=bool((color[i]==color[j]).all())
                count+=1;diff+=not same
                writer.writerow([label,int(i),int(j),*x.round(4),round(areas[k],7),color[i].tobytes().hex(),color[j].tobytes().hex(),same])
        print(label,count,'same-side pairs with positive area;',diff,'different paints')
    assert not src.read(1)
