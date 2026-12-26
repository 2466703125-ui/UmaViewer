"""Local registration of GSI elevation and OSM contextual footprints.
The OSM-derived feature file stays separate for attribution and repeatability.
"""
from pathlib import Path
import csv,sys,math,json
import numpy as np
from scipy.spatial import cKDTree
from scipy.ndimage import map_coordinates
from scipy.optimize import least_squares
import shapely as sh
q=Path(sys.argv[1])
g=q/'Geodata'
features=json.loads((g/'yodo.json').read_text(encoding='utf8'))['elements']
def xy(w):
    return np.asarray([[(p['lon']-135.725)*91392,(p['lat']-34.90667)*110942] for p in w['geometry']])
def project(p,a):
    x,z,r=a
    return p@np.array([[np.cos(r),np.sin(r)],[-np.sin(r),np.cos(r)]])+[x,z]
def samples(st):
    return sh.get_coordinates(sh.line_interpolate_point(st,np.arange(0,st.length,.8)))
# Register the long axis of the grandstand, keeping the hull of the old
# outer circuit aligned with the rendered front straight. Not a cadastral fit.
v=np.deg2rad(-8.75)
bearing=np.deg2rad(36.)
origin=project(np.array([230.,-205.]),[0,0,bearing])
align=np.r_[origin,bearing-v]
def to_model(p):return project(p-align[:2],[0,0,-align[2]])
dem=np.load(g/'Yodo.npz')
def terrain(p):
    en=project(p,align)
    px=dem['x']+(en[...,0])/dem['m']
    py=dem['y']-(en[...,1])/dem['m']
    return map_coordinates(np.nan_to_num(dem['h'],nan=13.49),[py,px],order=1,mode='nearest')-13.49
# Fit under the exact visible outer terrain rim. No proxy geography over the circuit.
parts=[]
for k in ['base','turf','dirt']:
    for i in range(2):
        a=np.loadtxt(q/'Survey'/(k+'_lm0'+str(i)+'-triangles.csv'),delimiter=',',skiprows=1)[:,1:].reshape(-1,3,5)
        parts.append(a[:,:,[0,2,1]])
alltri=np.vstack(parts)
u=sh.union_all(sh.polygons(alltri[:,:,:2].round(2)),grid_size=.01)
area=sh.Polygon(max(sh.get_parts(u),key=lambda a:a.area).exterior).buffer(.2)

def datum(points):return project(np.asarray(points),[0,0,v])
stand=sh.Polygon(datum([[-373,168],[81,168],[81,315],[-81,315],[-81,450],[-479,450],[-479,315],[-455,315],[-455,235],[-373,235]]))
foot=sh.union_all([area,stand])
if foot.geom_type!='Polygon':foot=max(sh.get_parts(foot),key=lambda a:a.area)
foot=sh.Polygon(foot.exterior).buffer(1).simplify(.1)
edge=samples(foot.exterior);tree=cKDTree(edge)
near=alltri.reshape(-1,3)
rim=near[cKDTree(near[:,:2]).query(edge)[1],2]
uv=project(edge,[0,0,-v])
rim=np.where((uv[:,1]>205)&(uv[:,0]>-484)&(uv[:,0]<85),.06,rim)
rim=np.clip(rim,-6.6,1.)
def base(p):
    d,k=tree.query(p)
    h=terrain(p)
    # Preserve plausible transitions around the 1F and service-road boundary.
    return np.interp(d,[0,6,32,110],[0,.15,.62,1])*np.clip(h,-8,10)+np.interp(d,[0,6,32,110],[1,.85,.38,0])*(rim[k]-.1)
# Variable density grid. Dense public approaches, then increasingly sparse horizon.
def axis(a,b):
    v=np.unique(np.r_[np.arange(-8520,-1450,156),np.arange(-1450,a,32),np.arange(a,b,4),np.arange(b,1450,32),np.arange(1450,8520,156)])
    return v.astype(float)
xx=axis(-620,575);zz=axis(-330,539)
p=np.stack(np.meshgrid(xx,zz),-1).reshape(-1,2)
d,k=tree.query(p)
sh.prepare(foot)
inside=sh.contains_xy(foot,p[:,0],p[:,1]);sd=np.where(inside,-d,d)
h=terrain(p)
r=np.linalg.norm(p,axis=1)
h=np.where(d<135,base(p),h)
h=np.where(inside,np.where(d<9,rim[k]-.18-np.maximum(0,d-1)*.09,-8),h)
# Two overlapping rings. No stand-in floor below explored areas or below track.
idx=np.arange(len(p)).reshape(len(zz),len(xx))
a=idx[:-1,:-1].flatten();a=a[sd[a]>-10.]
b=a+1;c=b+len(xx);e=c-1
fs=np.vstack([np.stack([a,b,c],1),np.stack([a,c,e],1)])
m=sd[fs].min(1);fs=fs[m> -12.4]
np.savez_compressed(g/'land.npz',v=np.c_[p,h].astype('f'),faces=fs.astype('i'),sd=sd.astype('f'),edge=edge,rim=rim,align=align)
# Where the station viaduct leaves the authored forecourt, feather it back
# into the broader relief. Do not place generated city footprints on rail.
rail=sh.LineString(datum([[-750,366],[-477,393],[-335,417],[-235,424],[-139,418],[-82,405],[-16,389],[83,345],[200,282]]))
data={'buildings':[],'streets':[],'water':[]}
zone=foot.buffer(4);sh.prepare(zone)
for w in features:
    tags=w.get('tags',{})
    if len(w.get('geometry',[]))<2:continue
    a=to_model(xy(w))
    if 'building' in tags and len(a)>3:
        poly=sh.Polygon(a).buffer(0).simplify(.39)
        if poly.geom_type!='Polygon' or poly.area<12 or sh.intersects(zone,poly) or sh.distance(rail,poly)<9:continue
        a=np.array(poly.exterior.coords)[:-1];ctr=np.array(poly.centroid.coords[0])
        try:h=float(tags.get('height',0))
        except ValueError:h=0
        if not 2<h<120:
            try:h=3.15*float(tags.get('building:levels',0))
            except ValueError:h=0
        if not 2<h<120:
            h=3.1*(2+(w['id']%3==0)) if poly.area<225 else (10+min(10,poly.area/110)+w['id']%3)
        data['buildings'].append([int(w['id']),a.round(2).tolist(),round(float(base(ctr[None,:])[0]),2),round(h,2)])
    elif 'highway' in tags or tags.get('railway')=='rail':
        idx=tags.get('highway','rail')
        if len(a)<2 or idx=='footway':continue
        street=sh.difference(sh.LineString(a),zone if idx!='rail' else zone.union(rail.buffer(9)))
        for path in sh.get_parts(street):
            if path.geom_type!='LineString' or path.length<4:continue
            arr=np.asarray(sh.segmentize(path,11.).coords)
            coords=np.c_[arr,np.where(tree.query(arr)[0]<135,base(arr),terrain(arr))]
            data['streets'].append([idx,coords.round(2).tolist()])
    elif tags.get('natural')=='water' and len(a)>3 and not sh.intersects(zone,sh.Polygon(a)):
        data['water'].append(a.round(2).tolist())
print('METRES',np.round(foot.bounds,2),'terrain',len(fs),[(k,len(v)) for k,v in data.items()])
(g/'district.json').write_text(json.dumps(data,separators=(',',':')),encoding='utf8')
(g/'NOTICE.txt').write_text('Derived, simplified OpenStreetMap features © OpenStreetMap contributors, ODbL 1.0. https://www.openstreetmap.org/copyright\nProcessed GSI elevation https://maps.gsi.go.jp/development/demtile.html. Approximate model coordinates and elevations.\n',encoding='utf8')
