"""Sample the finished ramp against the existing walking terrain in metres."""
import numpy as np, gzip, struct, sys, csv
from pathlib import Path
asset, ground, report=map(Path,sys.argv[1:])
with gzip.open(asset) as f:
    def ints(n):return struct.unpack('<'+'i'*n,f.read(n*4))
    assert f.read(4)==b'HNG2'
    for _ in range(ints(1)[0]):
        nl,_,n,ni,nv=ints(5);label=f.read(nl).decode()
        v=np.frombuffer(f.read(n*28),'<f').reshape(-1,7)[:,:3]
        t=np.frombuffer(f.read(ni*4),'<i').reshape(-1,3)
        for k in [1,2]:
            m,mi=ints(2);f.read(m*12+mi*4)
            if 'sloped paving' in label:assert m+mi==0
        if 'sloped paving' in label:break
    assert 'sloped paving' in label
    g=v[t].astype(float)
p=np.loadtxt(ground/'base_lm00-triangles.csv',delimiter=',',skiprows=1)[:,1:].reshape(-1,3,5)[:,:,:3]
assert len(t)==13160
with report.open('w',newline='',encoding='utf8') as rec:
    out=csv.writer(rec)
    out.writerow(['zone','samples','outside','low_mm','median_mm','high_mm','under'])
    for name,source,src in zip(['east-service','east-public','main-service','west-public','west-service'],
                              [range(1621,1625),range(1642,1646),range(1628,1636),range(1588,1592),range(1648,1652)],
                              np.split(g,5)):
        sample=np.vstack([src.reshape(-1,3),src.mean(1),(src+np.roll(src,1,axis=1)).reshape(-1,3)*.5])
        dz=np.full(len(sample),np.nan)
        for i in source:
            a,b,c=p[i]
            m=np.column_stack([b-a,c-a])[::2]
            s,r=np.linalg.solve(m,(sample[:,::2]-a[::2]).T)
            ok=(s>-.001)&(r>-.001)&(r+s<1.001)
            dz[ok]=1000*(sample[:,1]-a[1]-s*(b[1]-a[1])-r*(c[1]-a[1]))[ok]
        vals=[name,len(sample),np.isnan(dz).sum(),*np.nanpercentile(dz,[0,50,100]).round(3),np.sum(dz<0)]
        print(*vals);out.writerow(vals)
        assert not np.isnan(dz).any() and dz.min()>0 and dz.max()<18,vals
