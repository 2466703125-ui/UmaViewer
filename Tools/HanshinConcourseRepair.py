# Construct only the missing concourse paving from an existing surveyed mesh
# projection. No third-party models; native terrain remains untouched.
from pathlib import Path
import json, sys, math
import numpy as np,pandas as pd, shapely
from shapely.geometry import Polygon, box, Point, LineString
from shapely.ops import nearest_points
from shapely.geometry.polygon import orient
from shapely.strtree import STRtree
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.collections import PolyCollection

survey=Path(sys.argv[1]) if len(sys.argv)>1 else Path(r'D:\Projects\赛马娘\CourseViewer-Integrated-HanshinRefine\Views\Refinement')
out=Path(sys.argv[2]) if len(sys.argv)>2 else Path.home()/'HanshinSeamAudit'
out.mkdir(exist_ok=True)
U=np.array([.95246,0,-.30465]);N=np.array([.30465,0,.95246]);norm=U@U
data=[];polys=[]
for name in ['base_lm00','base_lm01','base04']:
 df=pd.read_csv(survey/(name+'-triangles.csv'))
 p=np.array([df[[a+'x',a+'y',a+'z']].values for a in 'abc']).transpose(1,0,2)
 n=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]);ny=n[:,1]/np.maximum(np.linalg.norm(n,axis=1),1e-6)
 q=np.stack([p@U,p@N,p[:,:,1]],-1)
 # Native base04 ground only: above-ground galleries and seat ramps
 # will get independent structural underside, not substitute terrain.
 match=(ny>.035)&(q[:,:,0].max(1)>7)&(q[:,:,0].min(1)<358)&(q[:,:,1].max(1)>203)&(q[:,:,1].min(1)<237)
 if name=='base04': match &= np.max(np.abs(q[:,:,2]),1)<.16
 for arr in q[match]:
  poly=Polygon(arr[:,:2])
  if poly.area>.0001 and poly.is_valid:
   polys.append(poly);data.append(arr)
# Venue footprint excludes racetrack/infield, rear plaza already present.
# Shape follows native front spectator edge, near the existing original paved
# strip; this is NOT an entire landscape plane.
domain=Polygon([(9.5,205),(142,209),(195,208),(278,205),(341,205),(356.0,209),(356.0,236.05),(9.5,236.05)])
cover=shapely.union_all(polys)
# A few centimetres of overlap BELOW the original grade joins real seams.
missing=domain.difference(cover.buffer(-.025)).buffer(0)
items=[orient(g,sign=1.0) for g in shapely.get_parts(missing) if g.geom_type=='Polygon' and g.area>.006]
tree=STRtree(polys)
vertices=[];solid=[];side_flags=[];seams=[];area=0.;tri=0
def grade(x,n): return -.025-.020*max(0,min(1,(n-235.6)/.45))
def P(x,n,y): return [round(float(x),5),round(float(y),5),round(float(n),5)]
def native_height(x,n):
 pt=Point(x,n); ids=tree.query(pt.buffer(.09))
 best=None
 for i in ids:
  poly=polys[i]; dist=poly.distance(pt)
  if dist>.08: continue
  q=pt if poly.covers(pt) else nearest_points(poly,pt)[0]
  a,b,c=data[i];x0=np.array([q.x,q.y])-a[:2]
  v=np.linalg.solve(np.stack([b[:2]-a[:2],c[:2]-a[:2]],axis=1),x0)
  h=a[2]+v[0]*(b[2]-a[2])+v[1]*(c[2]-a[2])
  # At a duplicated projected face prefer the closest grade surface;
  # depressed ramps remain their measured elevation.
  key=(round(dist,4), abs(h-grade(x,n)))
  if best is None or key<best[0]: best=(key,float(h))
 return best[1] if best else None
def flat(verts):return [coord for v in verts for coord in v]
def side(a,b):
 ax,an=a;bx,bn=b;ay,by=grade(ax,an),grade(bx,bn)
 ha,hb=native_height(ax,an),native_height(bx,bn)
 # Split into ≤2m segments before sampling actual skirt endpoints. At a
 # boundary shared with original ground a retaining face spans to the actual
 # neighbouring terrain height. Otherwise a short concrete slab edge.
 uppera=max(ay,ha) if ha is not None else ay
 upperb=max(by,hb) if hb is not None else by
 lowera=min(ay-.32,ha) if ha is not None else ay-.32
 lowerb=min(by-.32,hb) if hb is not None else by-.32
 if max(abs(uppera-lowera),abs(upperb-lowerb))<.03:return
 solid.extend(flat([P(ax,an,lowera),P(bx,bn,lowerb),P(bx,bn,upperb),P(ax,an,uppera)]))
 side_flags.append(1 if ha is not None and hb is not None and (ha>ay+.15 or hb>by+.15) else -1 if ha is not None and hb is not None and (ha<ay-.15 or hb<by-.15) else 0)
 if ha is not None and hb is not None and max(abs(ha-ay),abs(hb-by))>.15:
  seams.append((ax,an,ha,bx,bn,hb))
for i,item in enumerate(items):
 area+=item.area
 # constrained triangulation preserves actual holes and every edge.
 for g in shapely.get_parts(shapely.constrained_delaunay_triangles(item)):
  if g.area<.00001: continue
  a,b,c=list(g.exterior.coords)[:3]
  if not item.covers(g): raise ValueError("Triangle outside missing area")
  vertices.extend(flat([P(x,n,grade(x,n)) for x,n in [a,b,c]]));tri+=1
 # Only real exterior boundaries and inner rings of the new repair.
 for ring in (item.exterior,*item.interiors):
  points=list(ring.coords)
  for a,b in zip(points,points[1:]):
   length=math.dist(a,b)
   if length<.001: continue
   k=max(1,math.ceil(length/1.5))
   for j in range(k):
    aa=tuple(np.array(a)+(np.array(b)-a)*(j/k));bb=tuple(np.array(a)+(np.array(b)-a)*((j+1)/k));side(aa,bb)
# Measured numerical proof (new area vs original overlap).
overlap=shapely.intersection_area(missing,cover) if hasattr(shapely,'intersection_area') else missing.intersection(cover).area
print('Native projected surfaces',len(polys),'footprint area',round(domain.area,3),'new gap polygons',len(items),'gap area',round(area,3),'seam overlap',round(overlap,3),'triangles',tri,'edges',len(solid)//12,'retaining seams',len(seams))
json.dump({'surfaces':len(polys),'patches':len(items),'area':round(area,3),'overlap':round(overlap,3),'top':vertices,'edge':solid,'sideFlags':side_flags},open(out/'HanshinConcourseRepair.json','w'),separators=(',',':'))
fig,ax=plt.subplots(figsize=(17,6),layout='constrained')
def plot(g,color):
 for pp in shapely.get_parts(g):
  if pp.geom_type=='Polygon':
   xx,yy=pp.exterior.xy;ax.fill(xx,yy,facecolor=color,edgecolor='black',linewidth=.15,alpha=.75)
plot(domain.intersection(cover),'#91a4bf');plot(missing,'#d6ad6a');ax.axhline(236,color='k',ls='--');ax.set_xlim(8,357);ax.set_ylim(203,237);ax.set_aspect('equal');ax.set_title('Native coverage (blue) and ONLY new gap polygons (sand) inside surveyed public stand footprint')
ax.grid(alpha=.2);fig.savefig(out/'concourse-gap-patches.png',dpi=130)
