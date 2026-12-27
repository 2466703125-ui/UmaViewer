"""Build the original Kawasaki additions for Blender 5.2 LTS and Unity.
blender --background --factory-startup --python-exit-code 3 -P Tools/Kawasaki.py -- QA_DIR
Run KawasakiPlan.py first. --course-only is an early integration build.
"""
import sys,bpy,json,math,csv,random,hashlib
from pathlib import Path
from math import sin,cos,pi,hypot,atan2,degrees,ceil
from mathutils import Vector as V
args=sys.argv[sys.argv.index('--')+1:]
qa=Path(args[0]).resolve()
tools=Path(__file__).resolve().parent
dst=tools.parent/'Assets/Resources'
sys.path.insert(0,str(tools))
sys.dont_write_bytecode=True
plan=json.loads((qa/'plan.json').read_text())
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.context.preferences.filepaths.save_version=0
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.render.resolution_x,scene.render.resolution_y,scene.render.resolution_percentage=2560,1440,100
scene['Site']='Kawasaki Dec 2026 | local metres | +U racing direction, +N infield'
scene['Origin']='Unity X -120, Z 112.15. No native character or game meshes embedded'
g={'__name__':'kawasaki','__file__':str(tools/'HanshinBlender.py')}
exec(compile(Path(g['__file__']).read_text(encoding='utf-8-sig'),g['__file__'],'exec'),g)
offset=[0.,0.]
def site(u,n,h=0):return V((-120-u-offset[0],112.15-n-offset[1],h))
def world(p):
    x,z,y=site(*p);return [round(x,5),round(y,5),round(z,5)]
def vec(p):return dict(zip('xyz',world(p)))
g.update(xy=site,frame=site,U=-1.,N=0.,jp=bpy.data.fonts.load('C:/Windows/Fonts/YuGothB.ttc'),
         latin=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf'),binary=dst/'KawasakiGrounds.bytes',standGlass=True)
T,box,mesh,prism,tube,beam,guard,post,sign,let,chunk,flight,poly=[g[k] for k in 'T box mesh prism tube beam guard column sign lettering section flight polygon'.split()]
Z=V((0.,0.,1.))
links=[];shots=[];stops=[];spans=[];views=[]
def route(name,path):
    assert len(path)>1 and all(hypot(a[0]-b[0],a[1]-b[1])>.38 for a,b in zip(path,path[1:])),name
    links.extend((name,*world(p)) for p in path)
def shot(name,p,target,fov=48,weather=0,time=1):
    shots.append((name,*world(p),*world(target),fov,weather,time))
    if len(views)<8:views.extend([vec(p),vec(target)])
def spot(zh,p,target,en=None):
    x,h,z=world(p);a,b,c=world(target)
    en=en or {'一号看台':'Stand 1','二楼连廊':'Skywalk','二号看台':'Stand 2','特别观览席':'Box seats','内栏观赛台':'Apron','木马游园区':'Play park'}.get(zh)
    stops.append(dict(zh=zh,en=en or ('Site %02d'%(len(stops)+1)),x=x,y=h,z=z,heading=round(degrees(atan2(a-x,c-z)),4)))
g.update(spot=spot,route=route,shot=shot)
ice=(0xf0f2ed,0);blue=(0x12569c,3);navy=(0x103951,3);sky=(0x478cb6,3);red=(0xce4243,3)
gray=(0x606565,3);con=(0xb7b9b5,7);steel=(0xb8c6ca,3);green=(0x386149,3);yellow=(0xebb345,12)
lit=(0xfff8da,9);tile=(0xb8b3a7,1);dark=(0x233139,3)
def segment(p,q,c,wide=.11,h=.725,solid=2):
    tube((*p,h),(*q,h),wide,c,solid,8)
def drawplan():
    for name,faces in plan['mesh'].items():
        c={'KDirt':(0xbba388,63),'KPark':(0x6d904a,64),'KWay':(0x747877,65),
           'KVerge':(0x899c57,64),'KPlaza':(0xb2b3ad,1),'KService':(0x8c8a80,65)}[name.split()[0]]
        chunk(name)
        for f in faces:
            mesh([site(*p,0) for p in f],[(0,1,2)],c,1)
    for i,(name,pts) in enumerate(plan['rail']):
        chunk('KRail | %s %02d'%(name,i))
        for j,(a,b) in enumerate(zip(pts,pts[1:])):
            p=V((*a,.735));q=V((*b,.735))
            # Ten-sided cap and joint. Same upper chord for vault and landing.
            tube(p,q,.13,ice,2,10)
            tube(p-Z*.315,q-Z*.315,.062,red if name=='inside' else ice,2,8)
            spans.extend([vec((*a,.80)),vec((*b,.80))])
            d=(q-p).normalized()
            if j%3==0:
                tube(p+d*.012,p+d*.146,.143,(0xe3e5e3,3),2,10)
                tube(p+d*.152,p+d*.19,.136,red if name=='inside' else blue)
        for j,(u,n) in enumerate(pts):
            tube((u,n,0),(u,n,.737),.091,green if name=='inside' else steel,2,8)
            tube((u,n,.012),(u,n,.127),.148,gray,2,8)
            tube((u,n,.55),(u,n,.69),.104,ice)
    chunk('KCourse | distance markers')
    inner=[V((*p,0)) for p in plan['inner']]
    total=sum((b-a).length for a,b in zip(inner,inner[1:]))
    for km in range(1,12):
        d=total*(1-km/12)
        for a,b in zip(inner,inner[1:]):
            if (b-a).length<d:d-=(b-a).length;continue
            v=(b-a).normalized();side=V((-v.y,v.x,0));m=a+v*d+side*1.11;break
        tint=red if km%2==0 else blue
        # One striped shaft and one shared sign, with the approaching face
        # turned slightly towards the racing line. The reverse is parallel.
        # Two separate angled disks used to slice through one another's type.
        poleN=20
        rings=[site(*(m+V((.1245*cos(j*2*pi/poleN),.1245*sin(j*2*pi/poleN),k*3.30/8))))
               for k in range(9) for j in range(poleN)]
        faces=[];paints=[]
        for k in range(8):
            for j in range(poleN):
                l=k*poleN+j;r=k*poleN+(j+1)%poleN
                faces.append((l,r,r+poleN,l+poleN))
                paints.append(tint if k%2==0 else ice)
        faces.extend([tuple(range(poleN-1,-1,-1)),tuple(range(8*poleN,9*poleN))])
        mesh(rings,faces,paints+[tint,steel],2)
        tube(m+Z*3.29,m+Z*3.395,.096,steel,2,14)
        face=(-v-side*.46).normalized()
        centre=m+Z*3.85
        tube(centre-face*.064,centre+face*.064,1.08,tint,2,48)
        for s in (-1,1):
            f=face*s
            let(str(km),centre+f*.075,(f.x,f.y),.795,.67,lit)
    # Service markers outside the running surface.
    for u,n,s in [(-406,-.98,'1600'),(-206,-.98,'1400'),(88,211.4,'2100')]:
        side=1 if n<0 else -1
        box(u,n,1.16,.12,.12,2.32,steel,2)
        box(u,n,2.36,2.64,.17,.91,blue,2)
        let(s+' m',(u,n+.10*side,2.36),(0,side),2.32,.54,lit)
    for name,pts in plan['routes'].items():route(name,[(*p,0) for p in pts])
    spot('砂地直道',(-34,17,0),(9,17,0),'Home')
    spot('一二弯',(162,105,0),(161,124,0),'First turn')
    spot('对面直道',(15,192,0),(-14,192,0),'Back')
    spot('三四弯',(-363,105,0),(-361,82,0),'Far turn')
    spot('1600 起点',(-399,14,0),(-362,14,0),'1600 m')
    shot('grandstands',(-82,60,17),(0,-26,9),48)
    shot('sand',(-32,12,1.13),(-9,21,1.9),54)
    shot('vision',(-42,145,9),(-18.5,214.45,11.55),43)
    shot('lawn',(-65,162,22),(-14,82,2),50)
    shot('aerial',(-79,-196,448),(-114,87,0),51)
    shot('turn',(170,99,3),(157,61,1.2),56)
    shot('night-stretch',(-133,14,3),(-22,0,5),50,0,3)
    shot('rain-finish',(-27,11,1.58),(0,-19,3),57,2,2)
    shot('snow-rail',(27,15,1.6),(19,22,.72),45,3,1)
def crossing():
    # Main passage centreline (-33,-6) to (8.5,-6) to (8.5,74).
    # Cutouts are part of the terrain mesh generated in KawasakiPlan.py.
    chunk('KLink | covered public passage')
    floor=(0xc5b9a4,50);wall=(0xe0e5df,51);rail=(0xb5b7ba,54)
    for u,n,w,d in [(-10.75,-6,44.5,6),(8.5,35.5,6,77)]:
        box(u,n,-4.68,w,d,.36,floor,1)
        box(u,n,-.23,w,d,.41,wall,2)
    for u,n,w,d in [(-10.65,-9.14,44.7,.28),(-13.75,-2.86,38.5,.28),(5.36,35.5,.28,77),(11.64,32.5,.28,83)]:
        # The walls terminate inside the ceiling slab. The topmost 90 mm
        # belongs to the track, paving and continuous turf above the passage.
        box(u,n,-2.295,w,d,4.41,wall,2)
        for h,c,size in [(-4.27,gray,.34),(-3.32,sky,.17),(-3.12,blue,.04)]:
            box(u,n,h,w+.022,d+.022,size,c)
    for x in range(-31,11,4):
        box(x,-6,-.51,.51,2.75,.16,lit,2)
        for n in [-8.71,-3.29]:
            if x>5 and n>-4:continue
            box(x,n,-.69,.19,.47,.5,gray,2)
    for n in range(0,74,4):
        box(8.5,n,-.51,2.8,.45,.16,lit,2)
        for x in [5.77,11.23]:box(x,n,-.7,.47,.21,.53,gray,2)
        if n%12==0:
            for x,side in [(5.52,1),(11.48,-1)]:
                box(x,n,-2.38,.028,1.63,1.1,blue)
                let('川 崎',(x+.023*side,n,-2.38),(side,0),1.3,.44,lit)
    for x,n,w,d in [(-12.25,-6,41.5,.32),(8.5,34.08,.32,79.84)]:box(x,n,-4.488,w,d,.021,yellow)
    sign(8.5,4,-1.62,4,.9,'芝生広場   ↑','INFIELD PARK',(0,-1),blue,True,letterOffset=.094)
    sign(-14,-6,-1.62,4,.9,'スタンド   ↑','GRANDSTANDS',(1,0),blue,True,letterOffset=.094)
    chunk('KLink | west stair and return')
    flight((-33,-6,-4.5),(-45,-6,0),5.82,28,1.6)
    for n in [-9.14,-2.86]:
        # Only the open stair and ramp wells have a proud coping under
        # the guardrails. Keep the approaches flush and clear at each end.
        box(-39,n,-2.22,12,.28,4.56,wall,2)
        guard((-45,n,0),(-33,n,0),1.13)
    guard((-33,-9,0),(-33,-3,0))
    for n in [-9.21,-2.79]:
        for x in [-44.7,-39,-33.32]:post(x,n,0,3.45,.19,steel)
    box(-39,-6,3.59,13,7.24,.28,sky,2)
    box(-39,-6,3.42,12.95,7.14,.07,ice,2)
    sign(-45.65,-6,3.09,5.8,.88,'内馬場  地下通路','INFIELD   •   UNDERPASS',(-1,0),navy,True,letterOffset=.094)
    chunk('KLink | lawn ramp')
    # Sloped concrete top, side retaining walls, rails and the pitched exit roof.
    top=[site(*p) for p in [(5.5,74,-4.5),(11.5,74,-4.5),(11.5,103,0),(5.5,103,0)]]
    prism([v-Z*.3 for v in top],top,floor,3)
    beam((8.5,74,-4.488),(8.5,103,.012),.32,.019,yellow)
    for x,s in [(5.36,1),(11.64,-1)]:
        box(x,88.5,-2.22,.28,29,4.56,wall,2)
        guard((x,74,0),(x,103,0),1.15)
        for h in [.82,1.05]:
            tube((x+s*.23,74,h-4.5),(x+s*.23,103,h),.071,rail,2)
        for n in range(74,104,4):
            post(x-s*.26,n,0,3.24,.17,steel)
            box(x+s*.20,n,(n-103)*4.5/29+.94,.21,.04,.05,gray,2)
        beam((x-s*.65,88.5,3.24),(8.5,88.5,4.15),30.6,.17,ice,2)
    guard((5.5,74,0),(11.5,74,0))
    sign(8.5,103,2.81,5.1,.93,'スタンド・正門','MAIN GATE',(0,1),blue,True,letterOffset=.094)
    route('underpass',[(-49,-6,0),(-45,-6,0),(-33,-6,-4.5),(-19,-6,-4.5),(8.5,-6,-4.5),(8.5,31,-4.5),(8.5,74,-4.5),(8.5,103,0),(8.5,108,0)])
    route('above-passage',[(-18,14,0),(19,14,0)])
    spot('地下入口',(-49,-6,0),(-36,-6,-4),'Passage')
    spot('地下连廊',(8.5,-6,-4.5),(8.5,9,-4.5),'Concourse')
    spot('内场出口',(8.5,106,0),(8.5,91,-1.86),'Exit')
    shot('stair',(-48,-6,1.8),(-32,-6,-3.15),61)
    shot('subway',(8.5,18,-2.94),(8.5,39,-2.59),68,2,1)
    shot('park-exit',(8.5,90,-.24),(8.5,105,1),66,2,1)
    shot('shop-stairs',(-78.32,-30.76,2.02),(-76.59,-34.43,1.15),49.53)
    shot('ramp-lawn',(-4,61.15,6.95),(6,74.15,.72),49)
    shot('five-hundred',(-285,190.15,3.15),(-295.116,181.254,3.11),39)
    shot('marker-side',(-295.116,189.15,3.85),(-295.116,181.254,3.85),29)
    shot('grass-detail',(-2,114.15,.47),(-15,124.15,.8),54)
    shot('grass-rain',(-2,114.15,.47),(-15,124.15,.8),54,2,1)
    shot('grass-snow',(-2,114.15,.47),(-15,124.15,.8),54,3,1)
    shot('grass-night',(-2,114.15,.47),(-15,124.15,.8),54,0,3)
    # The two walls under the lawn continue to either side of the walkway.
    route('ramp-lawn',[(-9,66,0),(1.5,66,0),(8.5,66,0),(18,66,0)])
    route('shop-aisle',[(-77,-38,.034),(-69,-38,.034),(-61,-38,.034),(-51,-38,.034)])

def board():
    chunk('KScreen | 72 metre back straight display')
    box(-18.5,216,11.55,73.8,2.96,17.74,blue,2)
    box(-18.5,214.50,11.55,72.35,.07,16.27,dark,2)
    box(-18.5,216,1.45,73.4,2.8,2.90,gray,2)
    box(-18.5,216,20.46,74.2,3.37,.19,steel,2)
    for u in range(-54,19,6):
        box(u,217.55,10.5,.37,.29,20.8,steel,2)
        beam((u,217.8,16.8),(u,220.3,.1),.31,.35,steel,2)
        for h in [3,9.5,15]:box(u+2.7,217.7,h,5.26,.16,.15,gray,2)
        box(u,214.56,1.48,1.02,.104,1.44,dark,2)
        for j in range(9):box(u,214.48,.92+j*.14,.91,.095,.037,steel)
    let('K A W A S A K I    K E I B A',(-18.5,214.49,20.01),(0,-1),26,.58,lit)
    spot('巨型屏幕',(-20,178,0),(-19,212,10),'Vision')
    shot('night-screen',(-26,143,4.22),(-18.5,214,10),39,0,3)
    shot('rain-screen',(-26,143,4.22),(-18.5,214,10),39,2,3)
def weather_views():
    # Fixed camera just inside the home rail. Capture all four periods
    # with each of the four weather settings using the existing Player.
    return [(f'weather-{w}-{t}',-22.,3.6,84.15,-140.,5.,135.15,48,w,t)
            for w in range(4) for t in range(4)]
def save():
    g['flush']()
    def write(name,head,rows):
        with (qa/name).open('w',encoding='utf8',newline='') as f:
            w=csv.writer(f);w.writerow(head.split(','));w.writerows(rows)
    write('links.csv','run,x,y,z',links)
    write('shots.csv','name,x,y,z,tx,ty,tz,fov,weather,time',shots+weather_views())
    (dst/'KawasakiSite.json').write_text(json.dumps(dict(places=stops,railEnds=spans,views=views),ensure_ascii=False,indent=1),encoding='utf8')
    bpy.context.view_layer.update()
    blend=qa/'Kawasaki.blend'
    bpy.ops.wm.save_as_mainfile(filepath=str(blend),compress=True)
    g['export']()
    file=dst/'KawasakiGrounds.bytes'
    sha=lambda:hashlib.sha256(file.read_bytes()).hexdigest()
    before=sha()
    if '--course-only' not in args:
        bpy.ops.wm.open_mainfile(filepath=str(blend))
        g['export']()
        assert before==sha(),'Save/reopen mismatch'
    print('KAWASAKI_HNG2',before,'links',len(links),'spots',len(stops),'photos',len(shots)+len(weather_views()))
drawplan()
crossing()
board()
if '--course-only' not in args:
    import KawasakiStands,KawasakiPark,KawasakiDistrict
    KawasakiStands.build(g,du=38.5,dn=-18.)
    offset[:]=[16.5,-2.]
    KawasakiPark.build(g)
    offset[:]=[0.,0.]
    KawasakiDistrict.build(g)
    if '--local-only' not in args:
        import KawasakiContext
        KawasakiContext.build(g)
    # Append after the original destinations so their hotkeys remain stable.
    spot('四楼后廊',(-49.85,-54.03,15.154),(-49.85,-48.,12.634),'4F rear stairs')
save()
