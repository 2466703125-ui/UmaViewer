"""Select planting pockets on the native ground. No city edits.
Run after HanshinSurvey.py with the same Field.json and refinement survey.
Also emit test lines in the local QA folder, never embedded in the player.
"""
from pathlib import Path
import sys, json, csv, math
import numpy as np
import shapely as sh
from scipy.spatial import cKDTree

data, R, out = map(Path,sys.argv[1:4])
profiles={k:np.array(v) for k,v in json.loads(data.read_text())['profiles'].items()}
P=profiles['outer']
N=(np.roll(P,-1,axis=0)-np.roll(P,1,axis=0))[:,[1,0]]*[-1.,1.]
N/=np.linalg.norm(N,axis=1,keepdims=True)
def triangles(stem):
 return np.concatenate([np.loadtxt(R/(name+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:].reshape(-1,3,5)[:,:,:3] for name in stem])
base=triangles(['base_lm00','base_lm01'])
street=triangles(['base01','base02','base03','base04'])
surface=triangles(['turf_lm00','turf_lm01','dirt_lm00','dirt_lm01'])
mask=[s for s in csv.DictReader(open(R/'mesh-inventory.csv',encoding='utf8')) if s['name'].strip('_').startswith('tree')]
ar=np.array([[float(s[v])for v in ['centerx','centerz','centery','sizey']] for s in mask])
existing=cKDTree(ar[:,:2])
def spatial(rows):
    pts=rows[:,:,[0,2]]
    return sh.STRtree(sh.polygons(pts))
soil,civil,race=map(spatial,[base,street,surface])
def elevation(pt):
    for index in soil.query(sh.Point(pt),predicate='intersects'):
        t=base[index]
        try:r=np.linalg.solve(np.vstack([t[:,[0,2]].T,np.ones(3)]),[*pt,1])
        except np.linalg.LinAlgError:continue
        if min(r)>=-1.e-6:return float(r@t[:,1])

grove=[]
rng=np.random.default_rng(10009)
for i in range(37,847,4):
    # Do not bridge any spur, treeline or structure. Keep several metres
    # outside race surfaces even for the closest branches.
    for d in rng.permutation([28,30,32,34,36,38,40]):
        # Two first-turn pockets adjoin an original fence. Shift inward
        # on the planted verge, then apply the same clearance checks.
        pt=P[i,:2]+N[i]*(d+rng.normal(0,.65)-(3.55 if i in (85,97) else 0))
        if existing.query(pt)[0]<5.2:continue
        check=sh.Point(pt)
        if len(race.query(check,predicate='dwithin',distance=6.4)):continue
        if len(civil.query(check,predicate='dwithin',distance=3.5)):continue
        if any(math.dist(pt,g[1:3])<6.55 for g in grove):continue
        y=elevation(pt)
        if y is None:continue
        if any((h:=elevation(pt+delta)) is None or abs(h-y)>.13 for delta in [[1,0],[-1,0],[0,1],[0,-1]]):continue
        # Keep the verified east verge position even if the preceding
        # rejection count changes. At the nearer sample a rail cuts the
        # 1.5 m approach disc. This position has four measured approaches.
        if i==101:
            pt=np.array([444.7862,-77.6135])
            y=elevation(pt)
            assert y is not None and existing.query(pt)[0]>=5.2
            assert all(math.dist(pt,g[1:3])>=6.55 for g in grove)
            assert sh.distance(sh.Point(pt),race.geometries[race.nearest(sh.Point(pt))])>6.4
            assert sh.distance(sh.Point(pt),civil.geometries[civil.nearest(sh.Point(pt))])>3.5
        grove.append([i,*pt.round(4),round(y,4),round(rng.uniform(7.2,13.8),2)])
        break
print('on-course, rooted clusters',len(grove))
assert len(grove)>65
(out/'Grove.json').write_text(json.dumps(grove,indent=1))
with (out/'Circuit.csv').open('w',newline='') as stream:
    writer=csv.writer(stream)
    for name,line in profiles.items():
        for x,z,y in line:writer.writerow([name,x,y,z])
    for i,x,z,y,h in grove:writer.writerow(['tree',x,y,z])

# Directional ground attenuation on native turf beyond the station's
# 768 x 512 m atlas. Match the three HanshinClimate daylight sun vectors.
# A separate contact channel stays at the trunks and cannot suppress rain.
import gzip
visibility=np.zeros((1024,2048,4),dtype=np.float32)
def blot(x,z,rx,rz,ch,amount):
    cx=(x+512)*2-.5;cz=(z+256)*2-.5
    i,k=max(0,int(cx-2*rx)),min(2048,int(cx+2*rx+2))
    j,l=max(0,int(cz-2*rz)),min(1024,int(cz+2*rz+2))
    if k<=i or l<=j:return
    r=((np.arange(i,k)-cx)/(2*rx))**2+((np.arange(j,l)[:,None]-cz)/(2*rz))**2
    v=visibility[j:l,i:k,ch]
    v[:]=np.maximum(v,amount*np.clip((1-r)*1.5,0,1))
for index,x,z,y,h in grove:
    blot(x,z,.98,.98,3,.88)
    reach=h*(.32 if 677<index<824 and index%12!=1 else .165 if index//4%5<2 else .253)
    for chan,(a,b) in enumerate([(.28/.94,.18/.94),(-.92/.23,-.32/.23),(.96/.19,.24/.19)]):
        for u in np.arange(.38,.96,.035):
            w=reach*(1.0-abs(u-.62)*1.7)
            blot(x+a*h*u,z+b*h*u,w*1.16,w,chan,.72)
        if chan:
            for u in np.arange(0,.45,.01):
                blot(x+a*h*u,z+b*h*u,.51,.46,chan,.54)
# Optional infield survey. The three directional channels follow the same
# solar vectors as the perimeter, with a separate near-contact silhouette.
if (out/'Infield.json').exists():
    field=json.loads((out/'Infield.json').read_text())
    suns=[(.28/.94,.18/.94),(-.92/.23,-.32/.23),(.96/.19,.24/.19)]
    for k,x,z,y,h,form in field['grove']:
        blot(x,z,1.37,1.21,3,.97)
        w=h*(.16 if form else .237)
        for chan,(a,b) in enumerate(suns):
            for v in np.arange(.28,.98,.048):
                span=w*(1.02-abs(v-.66)*1.96)
                blot(x+a*h*v,z+b*h*v,span*1.07,span,chan,.81)
            for v in np.arange(0,.42,.022):
                blot(x+a*h*v,z+b*h*v,.38,.38,chan,.67)
    for number,x,z,dx,dz,du,dv,y,height,depth,pack in field['fences']:
        for across in np.arange(-8.86,8.9,.28):
            a=x-across*dz
            b=z+across*dx
            r=.48 if number==2 else depth*.356
            for chan,(sx,sz) in enumerate(suns):
                for f in np.arange(.2,height+.08,.134):
                    blot(a+f*sx,b+f*sz,r,r,chan,.89)
with gzip.GzipFile(str(Path(__file__).resolve().parents[1]/'Assets/Resources/HanshinGroveLight.bytes'),'wb',mtime=0) as file:
    file.write(np.rint(visibility*255).astype('u1').tobytes())
