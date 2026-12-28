"""Kawasaki site plan in metres. Python 3.10+, scipy, shapely 2.1+.
+u follows the home straight. +n points from the grandstand into the course.
No stock mesh is included. Anchor at the stock finish and fit each end to
aerial observations. Consult KAWASAKI.md for the provenance and tolerances.
"""
import csv,json,sys
from pathlib import Path
import numpy as np
from scipy.interpolate import CubicSpline
from shapely import Polygon,LineString,Point,box,union_all,constrained_delaunay_triangles
from shapely.geometry.polygon import orient
from shapely.ops import substring
qa=Path(sys.argv[1])
qa.mkdir(exist_ok=True,parents=True)
# Reference points transformed from the local aerial grid (+16.5m,-2m).
# Fit C1 transitions to a shared home line n=25 and a back line n=185.
west=[(76.5,25),(116.8,35.3),(146.5,64.6),(158,105),(148.4,146.5),(117,175.1),(76.5,185)]
east=[(-274.5,25),(-313.9,36.8),(-342.5,65.8),(-353.5,105),(-343.3,144.7),(-314.6,174.5),(-274.5,185)]
def bend(ctrl):
    a=np.array(ctrl)
    t=np.r_[0,np.cumsum(np.linalg.norm(np.diff(a,axis=0),axis=1))]
    s=np.sign(a[1,0]-a[0,0])
    c=CubicSpline(t,a,bc_type=((1,[s,0]),(1,[-s,0])))
    return c(np.linspace(0,t[-1],111)).tolist()
field=Polygon(bend(west)+bend(east)[::-1])
# Straight 1600 m start spur at x=284.36 (u=-404.36), clear the actual
# stack of start stalls. The small north service flare is not a race loop.
apron=field.buffer(25,quad_segs=8)
spur=box(-432,0,-264,25)
track=apron.union(spur).difference(field)
assert track.is_valid and track.geom_type=='Polygon' and len(track.interiors)==1
plan={}
def tri(name,shape):
    assert shape.is_valid,name
    faces=[list(orient(t,sign=1).exterior.coords)[:3] for t in constrained_delaunay_triangles(shape).geoms if t.area>1e-7]
    assert abs(sum(Polygon(t).area for t in faces)-shape.area)<.01,name
    plan[name]=faces
tri('KDirt | left handed sand',track)
# Grade-separated L-shaped public crossing. Open stair cut, ramp well,
# and continuous upper racing ground. Do not triangulate over either well.
entrance=box(-45,-9,-33,-3)
ramp=box(5.5,74,11.5,103)
turf=field.buffer(-2.2)
lanes=union_all([box(-106,26,-98,183),box(-100,100,91,110),box(-100,49,-93,82),
                 box(7,33,12,101),box(1,102,100,109),box(65,23,96,49),
                 box(-301,49,-111,98),box(-304,111,-110,158),box(-329,100,-98,110),
                 box(-209,96,-202,114),box(-265,96,-259,116),box(-313,80,-291,129),
                 box(-112,47,-99,159),box(-298,155,-100,163),box(-290,43,-101,51),
                 box(-7,71,103,98),box(16,112,100,153)])
# Continuous radii on the parking apron, footpaths and lawn inlets. Fit
# the bend before clipping the ramp well; the opening stays exactly 6 m.
lanes=(lanes.buffer(1.55,quad_segs=5).buffer(-3.1,quad_segs=5)
       .buffer(1.55,quad_segs=5).simplify(.012,preserve_topology=True))
service=field.buffer(-3.6).difference(field.buffer(-8.4))
paving=turf.intersection(lanes.union(service)).difference(ramp)
tri('KPark | turf and verges',turf.difference(paving).difference(ramp))
tri('KWay | loop road and squares',paving)
tri('KVerge | rail shoulder',field.difference(turf))
grounds=box(-481,-146,236,268)
outer=grounds.difference(track.union(field)).difference(entrance)
forecourt=outer.intersection(box(-339,-102,121,19))
tri('KPlaza | paddock and stand paving',forecourt)
tri('KService | rear and perimeter streets',outer.difference(forecourt))
# Calibrate the course and independent probes before launching any checks.
def coords(p):return [[round(x,6),round(y,6)] for x,y in p.coords]
def start_at_goal(shape):
    line=orient(shape,sign=1).exterior
    d=line.project(Point(0,25))
    assert abs(line.interpolate(d).x)<1e-4
    return LineString(list(substring(line,d,line.length).coords)+list(substring(line,0,d).coords)[1:])
laps={};profile=dict(hz=60,max_step_m=.26,height_step_m=.185,closure_m=.24,rounding_m=.00025,origin='initial',routes={})
for name,offset,backward in [('inner',1.5,False),('outer-rain',21,False),('jog-reverse',8,True)]:
    line=start_at_goal(field.buffer(offset,quad_segs=8))
    arr=[line.interpolate(d).coords[0] for d in np.linspace(0,line.length,1+round(line.length/4))]
    if backward:arr.reverse()
    laps[name]=arr
    length=LineString(arr).length
    profile['routes'][name]=dict(legs=len(arr)-1,min_m=round(length*.99,2),max_m=round(length*1.01,2),official_m=1200)
def world(u,n,h=0):return (-120-u,h,112.15-n)
def write(name,head,rows):
    with (qa/name).open('w',encoding='utf8',newline='') as f:
        w=csv.writer(f);w.writerow(head.split(','));w.writerows(rows)
write('laps.csv','run,x,y,z',[(tag,*world(*p)) for tag,pts in laps.items() for p in pts])
(qa/'profile.json').write_text(json.dumps(profile,indent=2))
# Continuous rail sweeps. Open the at-grade horse entrance on each side.
# Keep the full approach throat into the home straight unobstructed.
def cut_for_horses(line,u0,u1,n0,n1):
    return line.difference(box(u0,n0,u1,n1))
rail=[]
for label,loop,cut in [('inside',field.exterior,(86,96,23,36)),('outside',track.exterior,(89,98,-6,12))]:
    r=cut_for_horses(loop,*cut)
    for part in getattr(r,'geoms',[r]):
        if part.length<.5:continue
        corners=[0.]
        p=np.array(part.coords)
        for j in range(1,len(p)-1):
            a=p[j]-p[j-1];b=p[j+1]-p[j]
            if np.dot(a,b)<.86*np.linalg.norm(a)*np.linalg.norm(b):corners.append(part.project(Point(p[j])))
        corners.append(part.length)
        for a,b in zip(corners,corners[1:]):
            if b-a<.02:continue
            rail.append((label,coords(LineString([part.interpolate(t) for t in np.linspace(a,b,max(2,int(np.ceil((b-a)/2.45))+1))]))))
samples=[]
for run,tag,target in [('home','inside',(-162,25)),('away','inside',(-140,185)),('turn','inside',(158,105)),('far','outside',(-377,114))]:
    a,b=min(((np.array(a),np.array(b)) for l,p in rail if tag==l for a,b in zip(p,p[1:])),key=lambda t:np.linalg.norm((t[0]+t[1])/2-target))
    dx,dz=(b-a)/np.linalg.norm(b-a)
    samples.append([run,*world(*((a+b)/2)),-dz,dx,.80])
write('rails.csv','name,x,y,z,dx,dz,top',samples)
write('probes.csv','name,x,y,z,dx,dz,halfWidth',[(s,*world(*p),*d,w) for s,p,d,w in [
    ('passage-west',(-19,-6,-4.5),(0,1),3),('cross-home',(8.5,12,-4.5),(1,0),3),
    ('park-side',(8.5,63,-4.5),(1,0),3),# First surface here is the visible handrail, .23 from post centre, OD .071.
    ('ramp',(8.5,88.5,-2.25),(1,0),3.14-.23-.071/2),
    ('course',(-156,12.5,0),(0,1),12.5-.065)]])
# Store planned start paths explicitly. Do not infer an acceptance route
# from the avatar's recorded path.
courses={'grid-1400':[(-205.8,21),(-185,21),(-108,20),(-20,20),(4,20)],
         'grid-1600':[(-404.36,19),(-362,19),(-302,19),(-245,19),(-204,19)],
         'grid-2100':[(87.09,191),(76.5,191),(-60,191),(-198,191),(-272,191)]}
for k,pts in courses.items():
    assert track.buffer(-.32).covers(LineString(pts)),k
s=dict(mesh=plan,rail=rail,routes=courses,inner=coords(start_at_goal(field)),outer=coords(track.exterior))
(qa/'plan.json').write_text(json.dumps(s,separators=(',',':')))
print('Kawasaki plan',field.length,'outer with spur',track.exterior.length,profile['routes'])
print('surface partition',sum(len(q) for q in plan.values()),'rail edges',sum(len(r)-1 for _,r in rail))
