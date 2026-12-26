"""Subtract native tiled door ramps from the old gap caps, retaining their returns.
Run with the original repair JSON, the measured base04 csv and an output JSON.
"""
from pathlib import Path
import sys, json
import numpy as np
import shapely as sh
src,measured,dst=map(Path,sys.argv[1:4])
doc=json.loads(src.read_text('utf8'))
tri=np.array(doc['top']).reshape(-1,3,3)
edge=np.array(doc['edge']).reshape(-1,4,3)
v=np.loadtxt(measured,delimiter=',',skiprows=1)[:,1:].reshape(-1,3,5)
p=v[:,:,:3]
norm=np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0])
norm/=np.maximum(1e-9,np.linalg.norm(norm,axis=1))[:,None]
ramp=(norm[:,1]>.94)&(norm[:,1]<.995)&(p[:,:,1].max(1)>.2)&(p[:,:,1].max(1)<1.2)&(p[:,:,1].min(1)<-.4)
assert ramp.sum()==8 and v[ramp,:,3].min()>.81 and v[ramp,:,4].max()<.75
u,n=.95246,.30465
uv=np.stack([(p[:,:,0]*u-p[:,:,2]*n)/(u*u+n*n),(p[:,:,0]*n+p[:,:,2]*u)/(u*u+n*n)],axis=2)
holes=sh.union_all(sh.polygons(uv[ramp]))
assert len(sh.get_parts(holes))==4 and 125<holes.area<126
# A small overlap under the physical side walls protects the original mesh seams.
mask=holes.buffer(-.013,join_style='mitre')
out=[]
for a in tri:
    footprint=sh.Polygon(a[:,[0,2]])
    if not footprint.intersects(mask):
        out.append(a)
        continue
    part=footprint.difference(mask)
    if part.is_empty or part.area<.000001:continue
    plane=np.linalg.solve(np.column_stack((a[:,0],a[:,2],np.ones(3))),a[:,1])
    for t in sh.get_parts(sh.constrained_delaunay_triangles(part)):
        if t.area<.0000002:continue
        points=sh.get_coordinates(t)[:3]
        out.append([[x,x*plane[0]+z*plane[1]+plane[2],z] for x,z in points])
area=sh.area(sh.polygons(np.array(out)[:,:,[0,2]])).sum()
removed=sh.area(sh.polygons(tri[:,:,[0,2]])).sum()-area
assert abs(removed-mask.area)<.005
# Retaining walls immediately beneath each sill are buried, and stay closed.
doc['area']=round(doc['area']-removed,5)
doc['top']=np.array(out).round(6).flatten().tolist()
dst.write_text(json.dumps(doc,separators=(',',':')),encoding='utf8')
print('Ramp triangles',np.flatnonzero(ramp),'restored m2',round(removed,3),'floor left',doc['area'])
