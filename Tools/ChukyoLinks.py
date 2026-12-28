"""Author Chukyo access ways from the six surveyed daylight caps and a separate paddock connection.
Reads the local 10007 Chukyo survey; no game mesh or texture enters the output.
Coordinates in the layout are track-aligned U,N,H. Output is Unity XYZ in metres.
"""
import csv, json, math, sys
from pathlib import Path
import numpy as np

ROOT=Path(__file__).resolve().parents[1]
QA=Path(sys.argv[1]) if len(sys.argv)>1 else ROOT.parent/'Course-Test'/'Chukyo'
OUT=ROOT/'Assets'/'Resources'/'Chukyo'/'Links'
OUT.mkdir(exist_ok=True,parents=True)
C,S=math.cos(math.pi/36),math.sin(math.pi/36)
def world(u,n,h):
    return np.array([u*C-n*S,h,u*S+n*C])
def near(p): return np.asarray(p,dtype=float)
def pair(p):return [round(float(x),6) for x in p]
def direction(p):
    p=near(p);return p/np.linalg.norm(p)
def across(d):
    return np.array([-d[2],0,d[0]])
def level(v):return v*[1,0,1]
def save(name,cols,rows):
    with (OUT/(name+'.csv')).open('w',newline='',encoding='utf8') as f:
        w=csv.writer(f,lineterminator='\n')
        w.writerow(cols.split(','))
        w.writerows(rows)

caps=[]
def end(i,j,check):
    name=f'base_lm0{i}'
    t=np.loadtxt(QA/'Survey'/(name+'-triangles.csv'),skiprows=1,delimiter=',')[:,1:].reshape(-1,3,5)[:,:,:3]
    vertices=t[j:j+2].reshape(-1,3)
    bottom=np.unique(vertices[vertices[:,1]<-3.8],axis=0)
    assert len(bottom)==2 and np.linalg.norm(bottom.mean(0)-check)<.04
    caps.append(dict(mesh=name,count=len(t),first=j,x=check[0],y=check[1],z=check[2]))
    return bottom.mean(0),level(bottom[1]-bottom[0])*.5
# Closed ends measured before the stand cuts.
east=end(0,255,[107.105,-4,73.037]);park=end(0,1411,[118.716,-4.89,-20.927])
inner=end(1,537,[-73.175,-5.27675,-30.386]);screen=end(1,541,[-124.595,-5.27675,-43.708])
west=end(1,1629,[-183.285,-4,44.651]);middle=end(1,1640,[-112.414,-4,50.975])
runs=[];trips=[];probes=[];stops=[];shots=[]
def tag(p,d,name,en):
    stops.append(dict(zh=name,en=en,x=p[0],y=p[1],z=p[2],heading=math.degrees(math.atan2(d[0],d[2]))))
def shot(key,p,d,fov):
    shots.append([key,*pair(p),*pair(d),fov])
def node(x,z,y,angle,width=2.25):
    a=math.radians(angle+5)
    return world(x,z,y),np.array([-math.sin(a)*width,0,math.cos(a)*width])
def route(name,items,public=False,probe=(),dead=False):
    # A sweep is a sequence of full-width paired cross sections. Hand-oriented
    # first and last sections share the actual native vertices, including skew.
    rows=[];points=[]
    for j,(p,r) in enumerate(items):
        d=level(items[min(len(items)-1,j+1)][0]-items[max(j-1,0)][0])
        if across(d)@r<0:r=-r
        rows.append(dict(x=p[0],y=p[1],z=p[2],rx=r[0],rz=r[2]))
        points.append(p)
        if j in probe:
            cross=direction(r)
            probes.append([*pair(p),round(cross[0],7),round(cross[2],7),round(float(np.linalg.norm(r)),5)])
    runs.append(dict(name=name,sections=rows,public=public,closeSide=dead))
    return points
def arc(x,n,r,start,finish,h,steps):
    return [node(x+r*math.cos(math.radians(a)),n+r*math.sin(math.radians(a)),h,a+90) for a in np.linspace(start,finish,steps+1)]
# Two crossroads below the tracks. Only the south junction has a closed side.
w=2.25
south=world(-129,-22,-5.28);north=world(-129,60.5,-4.48)
p1=route('south lateral',[inner,node(-85,-23.47,-5.28,177),node(-100,-22.72,-5.28,177),node(-118,-22,-5.28,180),node(-126.75,-22,-5.28,180)],probe=(2,))
p2=route('screen',[screen,node(-128.75,-28.25,-5.28,96,2.57),node(-129,-24.25,-5.28,90)])
p3=route('south junction',[node(-129,-24.25,-5.28,90),node(-129,-19.75,-5.28,90)],dead=True)
p4=route('return lane',[node(-129,-19.75,-5.28,90),node(-129,-10,-5.32,90),node(-129,10,-5.32,90),node(-129,30,-5.32,90),node(-129,49,-4.84,90),node(-129,58.25,-4.48,90)],probe=(2,))
runs.append(dict(name='north junction',sections=[dict(x=p[0],y=p[1],z=p[2],rx=r[0],rz=r[2]) for p,r in [node(-129,58.25,-4.48,90),node(-129,62.75,-4.48,90)]],public=False,closeSide=False))
p5=route('west approach',[west,node(-171,60.5,-4.18,0),node(-151,60.5,-4.48,0),node(-138,60.5,-4.48,0),node(-131.25,60.5,-4.48,0)],probe=(2,))
p6=route('home approach',[middle,node(-114,60.5,-4.12,180),node(-121,60.5,-4.48,180),node(-126.75,60.5,-4.48,180)])
p7=route('parade',[node(-129,62.75,-4.48,90),node(-129,77,-4.75,90),node(-129,102,-4.75,90),node(-129,122,-4.25,90),*arc(-123,134,6,180,90,-4,9),node(-119,140,-4,0)],probe=(2,))
# Public passage turns north around the existing long entrance ramp. Dips
# below the uphill turf before reaching the park-side curved ramp.
p8=route('playground',[east,*arc(116.44,52.423,11,90,0,-4.38,12),node(127.44,37,-5.65,-90,2.65),node(127.44,15,-5.71,-90,2.65),node(127.44,0,-5.71,-90,2.65),node(126,-9,-5.69,-110,2.7),node(119,-18,-5.44,-123,2.72),node(116.72,-23.7,-5.23,-97,2.76),park],True,probe=(15,))
# The first section of the public bend needs enough straight run to avoid
# the support of the original retaining wall.
def trip(name,points):
    for p in points:trips.append([name,*pair(p)])
mid=[near((-58,0,55.86)),near((-59.48,0,55.69)),near((-79.76,-1.54,53.88)),near((-94.68,-2.667,52.555))]
small=[near((-22.25,.01,-28.18)),near((-25.2,.01,-28.3)),near((-49.19,-2.63,-29.36))]
screen_up=[near((-106.7,.01,-110.7)),near((-107.43,.01,-107.815)),near((-116.01,-2.635,-75.75))]
west_up=[near((-216.2,.129,42.15)),near((-214.46,.129,42.06)),near((-199.313,-2,43.318))]
park_up=[near((118.42,-3.53,-29.81)),near((115.77,-2.12,-37.435)),near((109.8,-.39,-44.7)),near((107.9,.01,-47.4)),near((106.2,.01,-50.85)),near((104.2,.01,-55)),near((102,.01,-65))]
street=[near((46.5,.01,68.11)),near((48.04,.01,68.21)),near((59.43,-.77,69.14)),near((67.723,-1.333,69.815)),near((87.415,-2.667,71.425))]
trip('winner-parade',mid+p6+[north]+p7+[world(-100,140,-1.9275),world(-81,140,.145),world(-78,140,.145)])
trip('west-screen',west_up+p5+[north]+p4[::-1]+[south]+p2[::-1]+screen_up[::-1])
trip('inner-home',small+p1+[south]+p4+[north]+p6[::-1]+mid[::-1])
trip('public-park',street+p8+park_up)
tag(street[1],street[2]-street[1],'公园入口','Park gate')
tag(p8[15],p8[16]-p8[15],'公园地下道','Underpass')
tag(park_up[-1],park_up[-2]-park_up[-1],'内场乐园','Playground')
tag(mid[2],mid[3]-mid[2],'归途马道','Return')
tag(west_up[2],west[0]-west_up[2],'西侧坡道','West ramp')
tag(p4[2],north-p4[2],'地下分岔','Crossing')
tag(small[2],p1[0]-small[2],'内场坡道','Infield')
tag(screen_up[2],p2[0]-screen_up[2],'大屏西口','Screen ramp')
shot('park-mouth',street[2]+[0,2.8,0],p8[0]+[0,1.6,0],50)
shot('park-curve',park_up[-2]+[0,2,0],p8[-1]+[0,1.8,0],66)
shot('under-turf',p8[15]+[0,1.55,0],p8[16]+[0,1.45,0],64)
shot('horse-cross',p4[4]+[0,1.48,0],north+[0,1.55,0],62)
shot('board',near((-97,3,-12)),near((-92,8,-78)),31)
shot('town',near((245,213,313)),near((58,0,-105)),52)
shot('pony',near((266,5.2,-74)),near((300,1.2,-109)),53)
trip('pony-pens',[near((280,.01,-108)),near((280,.01,-88)),near((280,.01,-77)),near((318,.01,-77)),near((318,.01,-87)),near((318,.01,-108))])
tag(near((280,.01,-77)),near((0,0,-1)),'小马围场','Pony ring')
shot('stage',near((136,3,-77)),near((190,3.2,-89)),53)
save('links','run,x,y,z',trips)
save('probes','x,y,z,dx,dz,halfWidth',probes)
save('shots','name,x,y,z,tx,ty,tz,fov',shots)
(OUT/'Wayfinding.json').write_text(json.dumps(dict(caps=caps,paths=runs,places=stops),ensure_ascii=False,indent=1)+'\n',encoding='utf8')
print('Chukyo',len(caps),'native ends,',len(runs),'underground sections,',len(trips),'planned waypoints')
