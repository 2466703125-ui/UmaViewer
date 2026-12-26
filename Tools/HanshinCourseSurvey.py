"""Fit the nine base beams to the local survey, then select interior plantings.
Usage: HanshinCourseSurvey.py <Refinement directory> <QA directory>
No triangles or original textures go into the output.
"""
from pathlib import Path
import numpy as np
import sys, csv, json
from scipy.spatial import cKDTree
import shapely as sh
raw,qa=map(Path,sys.argv[1:3])
def tri(name):
    return np.loadtxt(raw/(name+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:].reshape((-1,3,5))
B=np.array([[.95246,.30465],[-.30465,.95246]])
def loadg(*names):
    a=np.concatenate([tri(n) for n in names])[:,:,[0,2,1,3,4]]
    a[:,:,:2]=a[:,:,:2]@B
    return a
g=loadg('base_lm00','base_lm01')
b=loadg('base01','base02','base03','base04')
from scipy.sparse.csgraph import connected_components
from scipy.sparse import coo_matrix
def groups(c,dec=2):
    p=c[:,:,:3].reshape(-1,3)
    v,idx=np.unique(np.round(p,dec),axis=0,return_inverse=True)
    idx=idx.reshape(-1,3)
    n,labels=connected_components(coo_matrix((np.ones(idx.size),(idx.ravel(),idx[:,[1,2,0]].ravel())),shape=(len(v),len(v))),directed=False)
    ids=labels[idx[:,0]]
    freq=np.bincount(ids)
    for i in np.flatnonzero((freq>=72)&(freq<=80)):
        pts=c[ids==i].reshape(-1,5)
        lo,hi=pts.min(0),pts.max(0)
        yield i,pts,(lo+hi)/2,hi-lo
jumps=np.array([[-46,109],[62,110],[186,112],[284,-67],[110,-60],[163,12],[120,-126],[-130,-118],[-159,54]])

def centers():
    points=[]
    for i,p,ctr,s in groups(b):
        if .395<s[2]<.405 and 72<len(p)//3<=80:
            d=np.linalg.norm(jumps-ctr[:2],axis=1)
            if min(d)>5:continue
            _,_,v=np.linalg.svd(p[:,:2]-ctr[:2], full_matrices=False)
            axis=np.array([v[0,1],-v[0,0]])
            points.append([int(np.argmin(d))+1,ctr[:3],axis])
    return sorted(points)

def samplers(arr):
    return sh.STRtree(sh.polygons(arr[:,:,:2]))
def height(arr,idx,p):
    for i in idx.query(sh.Point(p),predicate='intersects'):
        t=arr[i]
        try:r=np.linalg.solve(np.vstack([t[:,:2].T,np.ones(3)]),[*p,1])
        except np.linalg.LinAlgError:continue
        if min(r)>=-1.e-6:return float(r@t[:,2])
    return None
grass=loadg('turf_lm00','turf_lm01')
race=samplers(np.concatenate([grass,loadg('dirt_lm00','dirt_lm01')]))
track=samplers(grass)
# Order of the fixed beams on the native model vs the JRA jump numbering.
numbers=[3,2,1,7,5,6,8,4,9]
# Overall height, depth (including water), hedge or bamboo pack depth.
specs=[(1.4,2.30,1.30),(1.2,4.,.70),(1.4,2.30,1.30),(1.45,2.4,1.40),
       (1.25,1.35,.70),(1.4,1.60,.95),(1.4,1.90,.90),(1.45,2.4,1.40),(1.2,1.7,1.2)]
result=[]
for j,c,d in centers():
    n=numbers[j-1]
    if (d[0]>0)==(n<=3):d=-d
    side=np.array([-d[1],d[0]])
    # Keep the original 17.66 m opening between wing boards.
    points=np.array([[u,v,1.] for u in ([0,.5,2,3.5] if n==2 else [-1.,0.,1.]) for v in np.linspace(-8.79,8.79,17)])
    y=np.array([height(grass,track,c[:2]+d*u+side*v) for u,v,_ in points])
    if y.dtype==object:
        ok=np.array([v is not None for v in y])
        if ok.mean()<.80:raise ValueError((n,points[~ok]))
        points,y=points[ok],y[ok].astype(float)
    fit=np.linalg.lstsq(points,y,rcond=None)[0]
    err=max(abs(points@fit-y))
    assert err<.045,(n,err)
    result.append([n,*(c[:2]@B.T).round(6),*(d@B.T).round(8),*fit.round(6),*specs[n-1]])
    print('%d centre (%.3f,%.3f) max ground fit error %.2f mm'%(n,*c[:2],err*1000))
assert sorted(t[0] for t in result)==list(range(1,10))
soil,civil=samplers(g),samplers(b)
existing=cKDTree(np.array([[float(s[k]) for k in ('centerx','centerz')]
    for s in csv.DictReader(open(raw/'mesh-inventory.csv',encoding='utf8'))
    if s['name'].strip('_').startswith('tree')])@B)
# Small belts in pockets flanking the horse exercise paths, the jump run-in
# and the backstretch. Never populate the centre of the sight corridor.
groves=[(-118,-11,24,14,7),(-103,-56,19,14,5),(-71,28,15,19,4),
        (-112,68,20,10,5),(-22,-34,22,9,4),(41,-72,16,21,4),
        (80,-22,21,10,4),(106,44,17,14,3),(29,53,20,8,4),
        (223,-36,30,11,6),(311,21,19,23,7),(215,18,22,17,5),
        (281,48,19,10,3),(-276,-72,17,16,3),(-317,9,12,18,2),
        (296,28,23,19,8),(253,24,19,14,6),(271,63,17,7,3),(322,-6,14,9,3)]
# Retain the access lanes from the diagonal course to the central yard.
lanes=sh.union_all([sh.LineString(p).buffer(w) for p,w in [
    ([(-59,-80),(-90,2),(-90,91)],8),([(-135,-45),(-119,70)],7),
    ([(-74,-8),(129,0),(162,34)],13),([(295,-59),(275,-16),(229,-30)],8),
    ([(34,72),(187,69)],9), ([(45,-131),(118,-43),(228,103)],17),
    ([(172,50),(100,28),(35,25)],4),([(-76,70),(114,70)],3)]])
trees=[]
used=[]
rng=np.random.default_rng(221226)
for k,(x,z,width,depth,count) in enumerate(groves):
    found=0
    for _ in range(540):
        a=rng.uniform(0,6.2832);r=rng.uniform()**.5
        p=np.array([x+width*np.cos(a)*r,z+depth*np.sin(a)*r])
        if existing.query(p)[0]<6.2 or any(np.linalg.norm(p-q)<6.75 for q in used):continue
        disk=sh.Point(p)
        if lanes.intersects(disk) or len(race.query(disk,predicate='dwithin',distance=7.)):
            continue
        if len(civil.query(disk,predicate='dwithin',distance=4.1)):continue
        h=height(g,soil,p)
        if h is None or h< -2.1:continue
        if any((y:=height(g,soil,p+v)) is None or abs(y-h)>.12 for v in [[2,0],[-2,0],[0,-2],[0,2]]):continue
        # Avoid service roads: only the grassy patch of the base atlas.
        uv=g[soil.query(disk,predicate='intersects')[0],:,3:].mean(0)
        if uv[1]>.095 or uv[0]<.50:continue
        form=1 if k in (2,4,6,9,14) and found%4!=2 else 0
        size=round(rng.uniform(6.9,10.6) if k not in (2,7,8) else rng.uniform(6.7,8.1),2)
        trees.append([k,*((p@B.T).round(5)),round(h,5),size,form])
        used.append(p)
        found+=1
        if found==count:break
print(len(trees),'trees')
(qa/'Infield.json').write_text(json.dumps(dict(fences=sorted(result),grove=trees),indent=1))

# The existing gate test also reads this file. The final two rows of each
# obstacle encode the tangent and profile as extra vectors for the test only.
with (qa/'Steeple.csv').open('w',newline='') as f:
    rows=csv.writer(f)
    for n,x,z,dx,dz,du,dv,y,h,d,pack in sorted(result):
        rows.writerow(['obstacle'+str(n),x,y,z])
        rows.writerow(['obstacle'+str(n),dx,0,dz])
        rows.writerow(['obstacle'+str(n),h,d,pack])
    for k,x,z,y,h,form in trees: rows.writerow(['tree',x,y,z])
