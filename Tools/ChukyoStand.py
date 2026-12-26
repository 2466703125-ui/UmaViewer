"""Chukyo after 2012, local x toward Pegasus, n away from the home straight.
Run via Blender 5.2 with -- <QA root>. Execute ChukyoStandBake.py afterwards.
All dimensions in metres. The production render and collision streams come
from the same authored faces, via the existing HanshinBlender HNG2 writer.
"""
import bpy, sys, csv, json, math
from pathlib import Path
from mathutils import Vector as V
tools=Path(__file__).resolve().parent
qa=Path(sys.argv[sys.argv.index('--')+1])
report=qa/'Stand'
report.mkdir(parents=True,exist_ok=True)
dst=report/'preview' if '--preview' in sys.argv else tools.parent/'Assets'/'Resources'/'Chukyo'/'Stand'
dst.mkdir(parents=True,exist_ok=True)
def load(path):
    exec(compile(path.read_text(encoding='utf-8-sig'),str(path),'exec'),globals())
__name__='chukyo'
load(tools/'HanshinBlender.py')
binary=dst/'District.bytes'
rng.seed(10007)
bpy.ops.wm.read_factory_settings(use_empty=True)
scene=bpy.context.scene
scene.unit_settings.system='METRIC'
scene.unit_settings.scale_length=1
scene.render.resolution_x=2560
scene.render.resolution_y=1440
scene.render.resolution_percentage=100
scene['Venue']='Chukyo, 2012 redevelopment. Pegasus and Twin Hat'
scene['Reference']='CHUKYO_STAND.md. Authored reconstruction. No original game assets included.'
bpy.context.preferences.filepaths.save_version=0
jp=bpy.data.fonts.load('C:/Windows/Fonts/YuGothB.ttc')
latin=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf')
from math import radians
layout={'angle':5,'origin':[-131.970056923,62.736784073,.145],
        'trim':[{'mesh':'base01','count':4967,'spans':[12,37,1843,4746]},
                {'mesh':'base04','count':9689,'spans':[1466,1647,1938,1983,2052,2183,2308,2363,8398,8493,8571,8890]}]}
(report/'layout.json').write_text(json.dumps(layout,indent=2),encoding='utf8')
angle=radians(layout['angle'])
co,si=cos(angle),sin(angle)
ox,oz,h0=layout['origin']
def site(x,n,h):
    return V((ox+co*x-si*n,oz+si*x+co*n,h0+h))
def worldpoint(p):
    x,z,y=site(*p)
    return tuple(round(val,5) for val in (x,y,z))
def part(name,lod=0):
    global frame
    section(name,lod,True)
    frame=site
def save(file,header,rows):
    with file.open('w',newline='',encoding='utf8') as f:
        w=csv.writer(f,lineterminator='\n')
        w.writerow(header.split(','));w.writerows(rows)
def deck(x1,x2,n1,n2,h,c=tile,th=.28,mode=1):
    assert x1<x2 and n1<n2,(x1,x2,n1,n2)
    box((x1+x2)*.5,(n1+n2)*.5,h-th*.5,x2-x1,n2-n1,th,c,mode,con)
def wall(x1,x2,n,h,top,c=con,d=.20):
    assert x1<x2 and top>h
    box((x1+x2)*.5,n,(h+top)*.5,x2-x1,d,top-h,c,2)
def cuts(lo,hi,gaps):
    pos=lo
    for a,b in sorted(gaps):
        assert a>=pos and b>a and b<=hi,(pos,a,b,hi)
        if a>pos+.001:yield pos,a
        pos=b
    if hi>pos+.001:yield pos,hi
glass_panels=[];seats=[];shots=[];paths={};probes=[];places=[];lights=[]
def pane(a,b,h,t,division=2.9):
    x1,n1=a;x2,n2=b
    glass_panels.append(((x1,n1,(h+t)/2),(x2,n2,(h+t)/2),.049,t-h))
    for y in [h+.055,t-.055]:
        beam((x1,n1,y),(x2,n2,y),.145,.11,steel,2)
    num=ceil(hypot(x2-x1,n2-n1)/division)
    for j in range(num+1):
        x=x1+(x2-x1)*j/num;n=n1+(n2-n1)*j/num
        box(x,n,(h+t)/2,.125,.125,t-h-.21,steel,2)
def route(name,points):
    assert name not in paths
    paths[name]=[worldpoint(p) for p in points]
def camera(name,a,b,lens=54):
    shots.append([name,*worldpoint(a),*worldpoint(b),lens])
    cam=bpy.data.cameras.new(name)
    cam.lens=18/math.tan(radians(lens)/2)
    cam.clip_end=8000
    obj=bpy.data.objects.new(name,cam)
    scene.collection.objects.link(obj)
    obj.location=site(*a)
    obj.rotation_euler=(site(*b)-obj.location).to_track_quat('-Z','Y').to_euler()
    if scene.camera is None:scene.camera=obj
def spot(zh,en,p,yaw):
    x,y,z=worldpoint(p)
    places.append(dict(zh=zh,en=en,x=x,y=y,z=z,heading=(yaw-layout['angle'])%360))
def probe(point,half,dx=1,dn=0):
    probes.append([*worldpoint(point),round(co*dx-si*dn,7),round(si*dx+co*dn,7),half])
def lum(x,n,h,length=2.8,warm=.57,power=.76):
    box(x,n,h+.045,length+.18,.33,.08,rim)
    box(x,n,h-.011,length,.245,.034,lit)
    lights.append([*worldpoint((x,n,h-.05)),7.8,warm,power])
pearl=(0xe7e5df,7);sand=(0xd1be92,7);turq=(0x3e8989,3);navy=(0x25415b,3)
ocean=(0x2372a6,2);sky=(0x5088ad,2);scarlet=(0xba2721,3);clay=(0x92514a,8)
champagne=(0xe1c061,3);cobalt=(0x1e4792,3);mist=(0x91b4bb,5)
ash=(0x705349,10);pewter=(0x6a7779,3);charcoal=(0x1e252b,0)
def seat(x,n,h,color,seat_width=.49,desk=False):
    # Shared folded profile, separate supports. The row spacing always leaves
    # a narrow front footway, plus a 2 m access aisle between blocks.
    path=[(n-.233,h+.381),(n+.142,h+.381),(n+.246,h+.862),
          (n+.182,h+.89),(n+.093,h+.471),(n-.22,h+.458)]
    w=seat_width*.5
    prism([site(x-w,p,t) for p,t in path],[site(x+w,p,t) for p,t in path],color,2)
    box(x+w-.016,n-.016,h+.625,.078,.31,.054,pewter,2)
    box(x+w-.016,n+.037,h+.538,.048,.057,.146,steel,2)
    if desk:
        box(x,n-.65,h+.677,seat_width+.014,.26,.05,teak,2)
        box(x,n-.715,h+.336,.049,.052,.665,steel,2)
def stand_bank(name,x0,length,n0,h,rows,pitch,rise,blocks,count,palette,desk=False):
    part('01 Chukyo | '+name)
    span=length/blocks
    aisles=[x0+span*i for i in range(blocks+1)]
    treads=ceil(rise/.175)
    assert .08<rise/treads<.18
    for i,x in enumerate(aisles):
        for k in range(rows*treads):
            n=n0+pitch*k/treads
            y=h+rise*(k+1)/treads
            a=x-1 if i else x
            b=x+1 if i<blocks else x
            deck(a,b,n,n+pitch/treads,y,con,.32,3)
            box((a+b)/2,n+.061,y+.005,b-a-.13,.045,.01,yellow)
        if i in (0,blocks):
            xx=x+(.088 if not i else -.088)
            guard((xx,n0,h),(xx,n0+pitch*rows,h+rise*rows))
    for i in range(blocks):
        a=aisles[i]+1;b=aisles[i+1]-1
        for j in range(rows):
            z=h+(j+1)*rise
            n=n0+j*pitch
            deck(a,b,n,n+pitch,z,con,rise+.17)
            center=n+pitch-.285
            k=i*rows+j
            num=round(count*(k+1)/(blocks*rows))-round(count*k/(blocks*rows))
            step=min(.75,(b-a-.16)/num)
            assert step>=.509,(name,step)
            seats.append([name,i,j,num,a,b,center,z,step])
            x0=(a+b-num*step)*.5
            box((a+b)*.5,center-.027,z+.332,num*step-.14,.114,.111,dark,2)
            supports=ceil(num*step/2.55)
            for q in range(supports):
                x=x0+(q+.5)*step*num/supports
                box(x,center-.027,z+.142,.091,.102,.285,steel,2)
            for q in range(num):
                seat(x0+(q+.5)*step,center,z,palette[(q+i+j*2)%len(palette)],min(.51,step*.89),desk)
    for n,x in [(n0+.08,aisles[0]+.055),(n0+.08,aisles[-1]-.055)]:
        column(x,n,h-.43,h+1,.08,steel)
    return aisles

levels=[round(i*5.04,3) for i in range(7)]
stair_centers=(-64.,30.,92.)
def stair_core(x,base,top=6):
    """Twin returns. Front egress at n=28.4, clear of the lower rails.
    The mid landing spans both flights and is independent of the upper slab.
    """
    part('02 Chukyo | Switchback %g'%x)
    lo=30.;hi=35.7
    path=[]
    for i in range(base,top-1):
        y=i*5.04;t=y+5.04
        flight((x-1.4,lo,y),(x-1.4,hi,y+2.52),2.78,16)
        flight((x+1.4,hi,y+2.52),(x+1.4,lo,t),2.78,16)
        deck(x-2.8,x+2.8,hi,38.28,y+2.52,tile,.32,3)
        guard((x-2.72,38.18,y+2.52),(x+2.72,38.18,y+2.52))
        for side in (-1,1):
            xx=x+side*2.72
            guard((xx,hi,y+2.52),(xx,38.18,y+2.52))
        path.extend([(x-1.4,28.45,y),(x-1.4,37,y+2.52),
                     (x+1.4,37,y+2.52),(x+1.4,28.45,t)])
        # Level identification and a warm wash over each turn.
        sign(x,38.29,y+4.46,3.42,.81,
             ('B1' if i<0 else str(i+1)+'F')+'   /   '+str(i+2)+'F','CHUKYO   •   STAIRS',(0,-1),navy,True)
        lum(x,37,y+7.04)
    for i in range(base,top):
        y=i*5.04
        guard((x-2.98,38.45,y),(x+2.98,38.45,y))
        for side in (-1,1):
            xx=x+side*2.96
            guard((xx,30,y),(xx,38.45,y))
        # At the top only one lane continues down. At the bottom the other
        # lane has no access. Physical guardrails protect both openings.
        if i==base:guard((x+.08,30,y),(x+2.96,30,y))
        if i==top-1:guard((x-2.96,30,y),(x-.08,30,y))
        sign(x,29.86,y+3.34,4.24,.93,
             '階段    '+('B1' if i<0 else str(i+1)+'F'),'STAIRS    |    PEGASUS' if x>0 else 'STAIRS    |    TWIN HAT',(0,-1),jade,True)
        for dx in (-1.65,1.65):
            tube((x+dx,29.86,y+3.815),(x+dx,29.86,y+4.79),.038,rim)
    route(('pegasus-' if x>0 else 'twin-')+str(int(abs(x)))+'-stairs',path)
def tile_grid(x1,x2,n1,n2,y,voids,c=tile):
    # Partition around real vertical openings. Shared slab sides are not walls.
    parts=sorted({n1,n2}|{n for _,_,a,b in voids for n in (a,b)})
    for z,w in zip(parts,parts[1:]):
        holes=[(a,b) for a,b,l,r in voids if z>=l and w<=r]
        for a,b in cuts(x1,x2,holes):deck(a,b,z,w,y,c,.32,3)
def booth(x,n,h,width,text,accent,face=-1):
    # Recessed food counters with front worktop, knee space, side screens,
    # warm slat front, service menu, shelving and task luminaires.
    box(x,n,h+.52,width,1.6,1.04,ash,2)
    box(x,n,h+1.078,width+.04,1.85,.086,pearl,2)
    box(x,n-1.52*face,h+1.93,width,.18,3.86,sand,2)
    for side in (-1,1):
        box(x+side*(width/2-.084),n-.41*face,h+1.97,.172,2.51,3.94,teak,2)
    for j in range(int(width/.194)):
        dx=-width*.5+.13+j*.194
        box(x+dx,n+.812*face,h+.542,.078,.042,.922,teak)
    box(x,n-.2*face,h+3.81,width,2.4,.28,accent,2)
    sign(x,n+.955*face,h+3.29,width-.025,.915,text,'CHUKYO   •   FOOD HALL',(0,face),accent,True)
    for j in range(3):
        dx=(j-1)*width*.28
        box(x+dx,n-1.36*face,h+2.21,width*.248,.09,.86,ink,2)
        for k in range(5):
            box(x+dx,n-1.30*face,h+2.52-.132*k,width*.18,.024,.034,champagne if not k else light)
    lum(x,n+.15*face,h+3.58,width*.7,.82)
def kiosks(x,n,h,count):
    for j in range(count):
        xx=x+(j-(count-1)*.5)*.96
        box(xx,n,h+.646,.887,.712,1.292,pearl,2)
        box(xx,n,h+1.422,.882,.74,.75,pewter,2)
        box(xx,n-.386,h+1.481,.67,.034,.38,ink,2)
        box(xx,n-.408,h+1.48,.59,.014,.301,(0x80b4c1,9))
        box(xx,n-.476,h+.97,.689,.262,.12,steel,2)
        box(xx,n-.374,h+.689,.402,.055,.092,dark,2)
        box(xx,n,h+1.875,.87,.71,.153,turq,2)
        for k in range(3):box(xx-.14+.14*k,n-.413,h+1.197,.103,.035,.055,lit)
    sign(x,n-.32,h+2.55,count*.93,.65,'発売 ・ 払戻','TICKETS',(0,-1),turq,True)
    for dx in (-.35,.35):tube((x+count*dx,n-.32,h+1.91),(x+count*dx,n-.32,h+2.245),.05,rim,2)
def gallery_lights(a,b,n,h,j=0):
    for i in range(ceil((b-a)/6)):
        x=a+2+6*i
        if x>=b:break
        if n==40.6 and ((-52.3<x<-22.7 and j in (2,3,4)) or (48.7<x<76.3 and j<=5)):continue
        lum(x,n,h+4.59,2.59,.46+.15*(j%2))
def passage(x,n,h,width,name):
    for signum in (-1,1):
        xx=x+signum*width*.5
        box(xx,n,h+1.95,.225,.36,3.9,pewter,2)
        box(xx,n-.185,h+1.51,.181,.02,.357,lit)
    box(x,n,h+3.95,width+.35,.35,.48,teal,2)
    lettering(name,(x,n-.181,h+3.96),(0,-1),width-.35,.317,light)
    lettering(name,(x,n+.181,h+3.96),(0,1),width-.35,.317,light)
    box(x,n,h+.004,width-.22,.4,.008,yellow)
def bench(x,n,h):
    for j in range(4):
        box(x,n-.199+j*.133,h+.427,2.24,.112,.097,teak,2)
    for j in (-1,1):
        box(x+j*.80,n,h+.188,.135,.48,.376,pewter,2)
def fixture_row(a,b,h,floor):
    # Concrete perimeter columns, aluminium crown, numbered level bands.
    for x in [a+3+i*7.5 for i in range(int((b-a)/7.5))]:
        column(x,24.6,h,h+4.72,.56,pearl)
        tube((x,24.6,h+1.6),(x,24.6,h+1.82),.578,teal,0,16)
        if (x-a-3)%30==0:
            lettering(str(floor)+'F',(x,24.305,h+1.723),(0,-1),.28,.158,lit)
    for n in [23.6,28.2,40.6,48.3]:
        gallery_lights(a,b,n,h,floor)
    for x in [a+2.9+j*15 for j in range(int((b-a)/15))]:
        # Transfer the grid to the perimeter of tall voids. Neither a column
        # through the auditorium rows nor an unsupported beam over the atrium.
        if -51 < x < -24 and floor in (2,3,4):continue
        if 50 < x < 75 and floor <= 5:continue
        if all(abs(x-v)>5.1 for v in stair_centers):
            column(x,37.9,h,h+4.72,.65,pearl)
        box(x,42.8,h+4.52,.36,17,.32,con,2)

def pegasus():
    # Roof blocks follow the constructor's 7.5 m grid. The leading edge is a
    # translucent-looking twin-curved membrane, backed by a tapered steel web.
    part('01 Chukyo | Pegasus wing roof')
    deck(0,120,20.8,52.5,30.24,pearl,.63,2)
    for i in range(17):
        x=i*7.5
        column(x,21,0,34.57,.88,pearl)
        beam((x,21,34.5),(x,-16,38.5),.33,.44,pearl,2)
        beam((x,21,30.66),(x,-16,38.5),.41,.58,steel,2)
        beam((x,21,34.5),(x,52.5,31.74),.35,.43,pearl,2)
        for j in range(9):
            z=21-4*j
            beam((x,z,34.5+(21-z)*4/37),(x,z-4,30.66+(25-z)*7.84/37),.134,.146,pewter)
        if i==16:continue
        for k in range(8):
            def roofpoint(q,n):
                arc=sin(q*pi)
                return (x+7.5*q,n-.57*arc*(n< -14),34.7+(21-n)*4/37+arc*(.57 if n<0 else .14))
            for a,b in [(-16,-7),(-7,1),(1,21)]:
                panel(roofpoint(k/8,a),roofpoint((k+1)/8,a),
                      roofpoint((k+1)/8,b),roofpoint(k/8,b),mem if a<0 else pearl,.14)
            beam(roofpoint(k/8,-16),roofpoint((k+1)/8,-16),.19,.26,light)
        box(x+3.75,36.8,31.88,7.48,31.53,.15,pearl)
        for j in range(8):
            z=25.5+j*2.62
            beam((x+.34,z,32.02),(x+7.16,z,32.02),2.22,.092,(0x324e62,5))
            for k in range(7):box(x+.34+k*1.137,z,32.077,.024,2.22,.023,steel)
        for j in range(5):
            z=2+4*j
            y=30.66+(21-z)*7.84/37
            beam((x,z,y),(x+7.5,z,y),.23,.24,steel)
            lum(x+3.75,z,y-.17,2.59,.41)
        for z in (-11,-6,-1):
            y=30.66+(21-z)*7.84/37
            beam((x,z,y),(x+7.5,z,y),.11,.16,steel)
        for z in (-12,-7,-2,3):
            beam((x,z,30.66+(21-z)*7.84/37),(x+7.5,z-4,30.66+(25-z)*7.84/37),.056,.061,pewter)
    wall(0,120,21,30.16,34.5,pearl,.47)
    for j in range(15):
        x=2.65+7.51*j
        wall(x,x+5.57,20.69,30.74,33.83,glass,.16)
    wall(41.95,78.05,20.48,30.73,33.9,jade,.29)
    lettering('CHUKYO  RACECOURSE',(60,20.32,32.4),(0,-1),33,1.84,light)
    # End fins and rooftop steward's box.
    for x in (.17,119.83):
        beam((x,52.5,29.65),(x,21,29.65),.35,4.05,pearl,2)
        beam((x,21,32.98),(x,-15.95,38.5),.52,.8,pearl,2)
    box(67.5,29,33.48,21,6.7,3.2,pearl,2)
    box(67.5,25.56,33.53,20.8,.22,2.12,glass,2)
    for i in range(15):box(57.1+1.485*i,25.418,33.5,.084,.13,2.2,steel)
    box(67.5,28.4,35.23,21.81,8.46,.32,light,2)
    for x in (59,75):tube((x,28,35.3),(x,28,39.15),.094,steel)
    # The low main bank has two ground-level entrances. Upper rows align
    # with the public galleries. The front landings remain accessible.
    kiwi=[(0x718d49,2),(0x879a58,2),(0x8b9b55,2),(0x5c9350,2)]
    citrus=[(0xce8442,2),(0xcc6c36,2),(0xca9250,2),(0xdca253,2)]
    ivory=[(0xb99c74,2),(0xc7ab84,2),(0xb7956b,2)]
    for i,(a,width,count) in enumerate([(0,26,250),(34,52,500),(94,26,250)]):
        stand_bank('Pegasus sun terrace '+str(i),a,width,2.4,0,8,1.2,.63,
                   round(width/13),count,citrus if i==1 else kiwi)
        # Closed visible ends and service areas beneath the terrace.
        for x in (a+.046,a+width-.046):
            for j in range(8):
                z=2.4+1.2*j
                top=(j+1)*.63-.31
                box(x,z+.6,top/2,.09,1.2,top,pearl,2)
        wall(a,a+width,12.09,0,4.8,pearl)
    part('01 Chukyo | Pegasus entrances')
    for x in (30,90):
        deck(x-4,x+4,2.4,12,5.04,con,.38,3)
        passage(x,12.06,0,7.6,'ENTRANCE    '+str(1 if x==30 else 2))
        for z in (3.15,7.36):lum(x,z,4.54,4.37)
        guard((x-4,2.49,5.04),(x+4,2.49,5.04))
        for dx in (-3.94,3.94):guard((x+dx,2.54,5.04),(x+dx,11.95,5.04))
    for i,num,col in [(2,672,kiwi),(3,592,citrus),(4,465,ivory)]:
        y=levels[i];rows=5 if i<4 else 4
        start=12 if i==2 else 10.5
        rise=.385 if i<4 else .44
        pitch=1.31 if i<4 else 1.52
        xlist=stand_bank('Pegasus %dF'%(i+1),0,120,start,y-rise*rows,rows,pitch,rise,8,num,col,i>=4)
        deck(0,120,start+rows*pitch,21,y,tile,.34,3)
        lip=y-rise*rows
        deck(0,120,start-1.83,start,lip,tile,.35,3)
        wall(0,120,start-1.8,lip-.55,lip+.42,pearl,.235)
        wall(0,120,start-1.94,lip-.292,lip-.135,jade,.047)
        for x in (.1,119.9):guard((x,start-1.74,lip),(x,start,lip))
        if i==4:pane((0,start-1.8),(120,start-1.8),lip+.42,y+4.56,2.5)
        else:guard((0,start-1.8,lip+.35),(120,start-1.8,lip+.35),.825)
        for x in (.08,119.92):guard((x,start+rows*pitch,y),(x,21,y))
        route('pegasus-seat-'+str(i+1),[(50,27,y),(50,19.8,y),(45,19.8,y),
                (45,start-.91,lip),(59,start-.91,lip)])
    part('01 Chukyo | Pegasus press and galleries')
    deck(0,120,12,21,levels[1],tile,.36,3)
    deck(0,120,15,21,levels[5],tile,.44,3)
    pane((0,15),(120,15),levels[5],30.1,2.5)
    wall(0,120,14.97,levels[5]-.58,levels[5]+.09,pearl,.253)
    for x in (.165,119.835):
        guard((x,12,levels[1]),(x,21,levels[1]))
        pane((x,15),(x,21),levels[5],30.1)
    for i in [1,2,3,4]:
        y=levels[i]
        # Upper-stand glass fins, end caps and weathered leading strips.
        for x in (.165,119.835):
            if i>1:pane((x,17.5),(x,21),y,y+4.61,1.75)
        gallery_lights(0,120,20.3,y)
    for x in (.122,119.878):pane((x,8.74),(x,17.5),18.82,24.72)
    deck(0,120,8.69,15,25.2,pearl,.39,2)
    for i in range(8):
        xx=8.4+i*14.74
        box(xx,17.25,26.02,11,.57,.108,ash,2)
        for side in (-1,1):box(xx+side*4.58,17.26,25.59,.15,.54,.78,pewter,2)
        for j in range(6):
            pos=xx-4.87+j*1.94
            seat(pos,18.1,25.2,sky)
            box(pos,18.1,25.396,.153,.182,.391,steel,2)
    lettering('CHUKYO   RACECOURSE',(61,14.829,25.04),(0,-1),16,.42,navy)
    route('pegasus-street',[(30,1.3,0),(30,14.25,0),(30,18.23,0),(28,18.23,0),(28,28.45,0)])
    route('pegasus-front',[(47,27,5.04),(47,14.4,5.04),(60,14.4,5.04),(60,.95,0)])
    camera('pegasus-wing',(29,-75,9),(62,13,15),49)
    camera('pegasus-seats',(60,14,6.64),(32,3,4.05),56)
    camera('pegasus-box',(73,19.6,21.78),(49,8.2,19.5),52)
    spot('飞马露台','Pegasus',(60,13.4,5.04),173)
    spot('五楼指定席','Reserved',(75,19.4,20.16),180)

def twin_hat():
    # The second building steps back from the open-air Pegasus front.
    part('02 Chukyo | Twin Hat facade')
    for q in range(4):
        y=levels[q+1]
        lip=y-1.98
        n=8+.72*q
        deck(-84,-3,n,n+1.85,lip,con,.35,3)
        deck(-84,-3,n+1.85+6*1.29,21,y,tile,.33,3)
        wall(-84,-3,n,lip-.62,lip+.53,pearl,.36)
        wall(-84,-3,n-.2,lip-.412,lip-.18,navy,.075)
        wall(-84,-3,n-.205,lip-.129,lip-.056,turq,.062)
        pane((-84,n),(-3,n),lip+.53,lip+4.64,2.25)
        for x in (-83.92,-3.08):pane((x,n),(x,21),lip,lip+4.66,3.31)
        for j in range(9):
            x=-84+81*j/8
            beam((x,n-.08,lip-.35),(x,n+.72,lip+4.64),.294,.308,pearl,2)
        for x in (-69,-43,-16):
            lum(x,n+.84,lip+4.01,5.55)
        a=stand_bank('Twin Hat seat '+str(q+2),-84,81,n+1.85,lip,6,1.29,.33,6,
                     [560,540,520,451][q],[sky,ocean,(0x295985,2)] if q<2 else
                     [(0x53697b,2),(0x64678d,2)],q==3)
        route('twin-seat-'+str(q+2),[(-45.5,27,y),(-45.5,20.17,y),(-43.5,20.17,y),(-43.5,n+.94,lip),(-34,n+.94,lip)])
    part('02 Chukyo | Twin Hat covered walk')
    for a,b in cuts(-84,-3,[(-67,-60),(-29,-22)]):
        wall(a,b,16,0,4.16,pearl)
        for j in range(int((b-a)/3.61)):
            box(a+1.93+3.61*j,15.86,1.94,3.24,.12,2.91,glass,2)
    for x in (-63.5,-25.5):
        passage(x,16,0,6.74,'TWIN   HAT')
    deck(-84,-3,16,21,25.2,tile,.41,3)
    pane((-84,16),(-3,16),25.2,30,2.55)
    for x in (-83.9,-3.1):pane((x,16),(x,21),25.2,30)
    for x in (-84,-3):
        for k in range(5):
            n=8+.72*k
            beam((x,n,2.98+5.04*k),(x,21,5.04+5.04*k),.26,.47,pearl,2)
    for i in range(9):
        x=-84+81*i/8
        column(x,21,0,32.43,.87,pearl)
        beam((x,6.3,35.23),(x,35.6,37.78),.32,.49,pearl,2)
        beam((x,16,29.96),(x,35.4,39.55),.49,.71,pewter,2)
        beam((x,35.4,39.55),(x,52.6,32.7),.56,.71,pewter,2)
        beam((x,6.3,35.1),(x,21,30.1),.35,.32,steel)
        for j in range(5):
            z=8+2.56*j
            beam((x,z,35.23+.088*(z-6.3)),(x,z+2.56,35-.34*(z-3.74)),.19,.19,steel)
        if i==8:continue
        right=x+81./8
        panel((x,6,35.57),(right,6,35.57),(right,35.8,38.18),(x,35.8,38.18),pearl,.45)
        panel((x,35.8,38.18),(right,35.8,38.18),(right,52.6,33.11),(x,52.6,33.11),pearl,.45)
        box((x+right)/2,6.07,35.21,right-x,.356,.68,pearl,2)
        box((x+right)/2,20.94,31.26,right-x,.26,2.03,glass,2)
    deck(-84,0,20.91,52.53,30.24,pearl,.56,2)
    for x in (-83.5,-3.5):
        beam((x,6.3,35.1),(x,21,30.1),.36,.45,steel)
    wall(-84,-3,10.58,23.03,25.42,pearl,.235)
    wall(-60,-27,10.404,23.13,25.26,navy,.179)
    lettering('TWIN   HAT',(-43.5,10.296,24.21),(0,-1),20,1.34,light)
    # Pair of shallow vaulted crest roofs over the glazed hall.
    for x in (-63.75,-23.25):
        for i in range(14):
            a=(i/14-.5)*pi;b=((i+1)/14-.5)*pi
            xx=x+19*sin(a);x2=x+19*sin(b)
            ht=37.9+2.76*cos(a);h2=37.9+2.76*cos(b)
            panel((xx,29,ht-.37),(x2,29,h2-.37),(x2,43,h2),(xx,43,ht),mem,.23)
            beam((xx,28.94,ht-.41),(x2,28.94,h2-.41),.17,.215,steel)
    # Eight-sided service tower at the measured end of the west wing.
    tube((-96.2,45.85,0),(-96.2,45.85,39.5),22.48,pearl,2,8)
    for i in range(1,8):
        tube((-96.2,45.85,i*5.04-3.48),(-96.2,45.85,i*5.04-1.05),22.52,glass,2,8)
        tube((-96.2,45.85,i*5.04-.32),(-96.2,45.85,i*5.04),22.64,pewter,2,8)
    tube((-96.2,45.85,39.5),(-96.2,45.85,41.1),23.42,pearl,2,8)
    tube((-96.2,45.85,41.1),(-96.2,45.85,44.51),16.96,steel,2,8)
    box(-84.82,45.86,14.86,2.8,15.3,29.66,pearl,2)
    spot('双帽玻璃席','Twin Hat',(-43.5,10.28,3.06),185)
    camera('twin-hat',(-104,-43,11),(-39,18,16),54)
    camera('glass-hall',(-27,11.01,4.74),(-43.5,16,5.94),60)
def public_floors():
    for x in stair_centers:stair_core(x,0)
    for i,h in enumerate(levels[:-1]):
        part('02 Chukyo | Level '+str(i+1))
        voids=[(x-2.9,x+2.9,30,38.33) for x in stair_centers] if i else []
        atrium=(50,75,31.25,42.5)
        media=(-51,-24,31.25,41)
        if 1<=i<=4:voids.append(atrium)
        if i in (2,3):voids.append(media)
        tile_grid(-84,120,21,52.5,h,voids)
        for a,b,l,r in voids:
            if (a,b,l,r) not in (atrium,media):continue
            for x in (a-.08,b+.08):guard((x,l-.08,h),(x,r+.08,h))
            for n in (l-.08,r+.08):guard((a-.08,n,h),(b+.08,n,h))
        if i:
            deck(-3,0,18.18,21,h,tile,.29,3)
            pane((-3,18.25),(0,18.25),h,h+4.85)
        # The lightwell is left open through the four intermediate floors.
        fixture_row(-84,-3,h,i+1)
        fixture_row(0,120,h,i+1)
        for x in (-83.87,119.87):
            if i==0:
                for a,b in [(21,26),(31,52.5)]:pane((x,a),(x,b),h,h+4.81)
            else:pane((x,21),(x,52.5),h,h+4.82)
        for x in (-3.5,5.5,40.5,83.5,109):
            kiosks(x,36.3,h,5)
        if i in (0,1):
            for k,x in enumerate((-77,-62,-47,-32,-17,9,24)):
                booth(x,47.07,h,11.8,('きしめん','天ぷら','茶屋','カレー','珈琲','うどん','かつ丼')[k],
                      (navy,clay,jade,ash)[k%4])
            for x in (-70,-55,-40,-25,16,31):bench(x,44.27,h)
        else:
            for x in (-73,-53,-32,-14,11,32,56,78,98,112):bench(x,45.2,h)
        for x in (-76,-13,47,102):
            sign(x,26.65,h+3.72,6.9,.841,
                 'ツインハット    /    ペガサス','TWIN HAT     ◀     '+str(i+1)+'F     ▶     PEGASUS',
                 (0,-1),navy if x<0 else jade,True)
            for dx in (-2.99,2.99):tube((x+dx,26.65,h+4.13),(x+dx,26.65,h+4.77),.052,pewter)
        # Two display halls connected at every public level.
        for a,b in cuts(-84,120,[(43,49),(82,89)] if not i else [(40,100)]):
            pane((a,52.43),(b,52.43),h,h+4.73)
        if not i:
            passage(46,52.44,0,5.87,'PADDOCK')
            passage(85.5,52.44,0,6.84,'MAIN   GATE')
        route('stand-spine-'+str(i+1),[(-80,27,h),(-63,27,h),(-3,27,h),(31,27,h),(111,27,h)])
    part('02 Chukyo | Media Hall')
    # A small auditorium with its own stepped rake in the 2F to 4F void.
    wall(-50.98,-24.02,40.93,5.04,19.79,navy)
    wall(-47.8,-27.2,40.72,8.57,17.99,charcoal,.21)
    wall(-47.4,-27.6,40.54,8.97,17.59,(0x305069,9),.18)
    lettering('CHUKYO',(-37.5,40.43,14.57),(0,-1),14,2.22,lit)
    lettering('R A C E C O U R S E',(-37.5,40.43,11.92),(0,-1),13,.641,champagne)
    for row in range(8):
        n=32.13+row*.94
        h=5.04+(8-row)*.157
        deck(-48,-27,n-.46,n+.48,h,navy,h-5.03,3)
        for j in range(31):
            if j in (9,10,19,20):continue
            x=-47.31+j*.652
            box(x,n-.029,h+.435,.542,.498,.154,(0x903948,2),2)
            box(x,n-.241,h+.7,.56,.081,.51,(0x88384a,2),2)
            box(x,n,h+.19,.098,.123,.38,pewter,2)
    for x in (-48,-27):guard((x,31.66,6.296),(x,39.65,5.04))
    guard((-48,31.66,6.296),(-27,31.66,6.296))
    route('media-hall',[(-50,27,5.04),(-50,33,5.04),(-50,39,5.04)])
    camera('media-screen',(-37.5,30.1,7.71),(-37.5,40.54,11.33),67)
    camera('six-floors',(51.75,35.8,2.48),(74.85,38.2,10),66)
    camera('ticket-hall',(34,26.52,1.68),(55,28.9,2.07),57)
    camera('food-hall',(-33,42.31,6.76),(-48.5,46.7,7.09),61)
    spot('飞马中庭','Atrium',(58,33,0),15)
    spot('映像厅','Media Hall',(-50,33,5.04),53)
    spot('美食街','Food Hall',(-44,42.56,5.04),330)

def paddock():
    part('01 Chukyo | Horse entrance and B1')
    floor=-4-h0
    # Rear public court. The central missing stock tile is the location
    # of the ramp. The cuts include the exposed part of the B1 access stair.
    tile_grid(-84,121,52.5,112,0,[(7,45,63.75,68.25),(12,28,54,57.6)],(0xb6b3ab,21))
    tile_grid(-84,120,-.55,21,0,[],(0xbababa,21))
    # A shallow stone apron bridges the 20 cm difference to the native east
    # approach outside the stand. Two inset seams make the threshold visible.
    for a,b in ((120,124),(124,128)):
        def slope(x):return -.20*(x-120)/8
        pts=[site(x,n,slope(x)) for x,n in ((a,25.4),(b,25.4),(b,31.6),(a,31.6))]
        prism([p-Z*.18 for p in pts],pts,(0xbcb7a5,21),3,con)
        for n in (25.66,31.34):beam((a,n,slope(a)+.008),(b,n,slope(b)+.008),.162,.012,sand)
    # No solid face across the incoming underground portal.
    deck(6.85,7.01,63.75,68.25,floor,con,.31,3)
    def height(x):return floor*(1-(x-7)/38)
    for k in range(19):
        a=7+2*k;b=a+2
        ps=[site(x,n,height(x)) for x,n in ((a,63.75),(b,63.75),(b,68.25),(a,68.25))]
        prism([p-Z*.21 for p in ps],ps,(0x6a6d66,6),3,con)
        for side in (-1,1):
            n=66+2.25*side
            tube((a,n-.12*side,height(a)+.94),(b,n-.12*side,height(b)+.94),.071,light,2)
            tube((a,n-.12*side,height(a)+.04),(a,n-.12*side,height(a)+.94),.063,jade,2)
    for a,b in ((7,10),(23,45)):
        wall(a,b,63.645,floor,.16,pearl,.21)
    wall(7,45,68.355,floor,.16,pearl,.21)
    pane((10,63.716),(23,63.716),floor,-.29)
    wall(10,23,63.644,-.29,.15,steel,.212)
    for n in (63.645,68.355):guard((7,n,.06),(45,n,.06))
    guard((7,63.645,.06),(7,68.355,.06))
    box(7,66,-.3,.28,4.91,.58,con,2)
    lettering('PADDOCK',(7.152,66,-.276),(1,0),3.76,.32,light)
    # The lower gallery looks across the ramp through genuine thick glass.
    deck(8,29,53.4,63.66,floor,con,.32,3)
    wall(8,29,53.47,floor,-.31,pearl)
    for x in (8.08,28.92):
        box(x,58.57,(floor-.31)/2,.16,10.09,-.31-floor,pearl,2)
    # Use two flights with an explicit landing, climbing east to the plaza.
    flight((12,55.8,floor),(18.12,55.8,floor/2),3.58,13)
    deck(18.12,21.88,54,57.6,floor/2,tile,.32,3)
    flight((21.88,55.8,floor/2),(28,55.8,0),3.58,13)
    for n in (54.02,57.58):
        guard((12,n,0),(28,n,0))
        guard((18.12,n,floor/2),(21.88,n,floor/2))
    guard((12,54.02,0),(12,57.58,0))
    sign(17,62.82,-1.11,6.8,.75,'かちうまビュー','WINNERS VIEW',(0,-1),jade,True)
    for x in (10,15,20,25):
        lum(x,60.16,-.41)
        box(x,59.56,-3.98,3.21,.065,.011,yellow)
    route('winners-view',[(31,55.8,0),(20,55.8,floor/2),(10.38,55.8,floor),
          (10.38,60.67,floor),(17,60.67,floor),(17,62.41,floor)])
    camera('winners-view',(11,59.26,-2.37),(17,63.71,-2.09),57)
    camera('horse-ramp',(12,66,-1.63),(45,66,1.34),55)
    spot('胜马回场廊','Winners',(17,60.5,floor),0)
    # A rear fan of projecting galleries wraps the saddling ring.
    part('02 Chukyo | Paddock fan')
    def edge(q):return (40+60*q,57.1+11*(2*q-1)**2)
    for i in range(1,6):
        h=levels[i]
        for j in range(12):
            a,b=edge(j/12),edge((j+1)/12)
            poly=[(a[0],52.5),(b[0],52.5),b,a]
            polygon(poly,h-.36,h,tile,3,pearl)
            beam((*a,h-.13),(*b,h-.13),.18,.54,pearl,2)
            beam((*a,h-.41),(*b,h-.41),.13,.076,jade)
            if i<4:pane(a,b,h,h+4.71,2.7)
            else:guard((*a,h),(*b,h))
            if j%2==0:lum(a[0]+2.5,54.53,h-.53)
        for x,n in (edge(0),edge(1)):
            pane((x,52.5),(x,n),h,h+4.73)
    for j in range(13):
        x,n=edge(j/12)
        if j%2==0:column(x,n,0,30.1,.43,pearl)
        if j<12:
            b=edge((j+1)/12)
            polygon([(x,52.5),(b[0],52.5),b,(x,n)],29.84,30.24,pearl,2)
    # Ring walk, turf island, twin white rails and numbered stands.
    part('05 Garden | Chukyo paddock')
    def ellipse(k,w=27,d=14):return (73+w*cos(k*pi/48),82+d*sin(k*pi/48))
    for i in range(96):
        a,b=ellipse(i),ellipse(i+1)
        c,d=ellipse(i,21.75,8.75),ellipse(i+1,21.75,8.75)
        polygon([a,b,d,c],.008,.064,(0x886b57,6),4)
        polygon([c,d,(73,82)],.008,.088,(0x507b42,4),4)
        for p,q,inside in [(a,b,False),(c,d,True)]:
            if not inside and 49<=i<=54:continue
            for y in (.55,1.18):tube((*p,y),(*q,y),.095 if y>1 else .05,light,2)
            if i%2==0:tube((*p,.052),(*p,1.17),.094,teal,2)
    for j in range(18):
        x=52+j*2.47
        box(x,100.15,.87,.101,.102,1.74,teal,2)
        box(x,100.15,1.96,.935,.17,.665,jade,2)
        lettering(str(j+1),(x,100.053,1.96),(0,-1),.59,.476,lit)
    lettering('CHUKYO RACECOURSE',(73,82.22,1.4),(0,1),8.58,.74,light)
    # A flower border kept clear of the warm-up circuit.
    for i in range(86):
        a,b=ellipse(i,18.2,6.13),ellipse(i+1,18.2,6.13)
        beam((*a,.268),(*b,.268),.91,.36,(0x386337,4),2)
        for j in range(5):
            x=a[0]+rng.uniform(-.29,.29);n=a[1]+rng.uniform(-.28,.28)
            tube((x,n,.436),(x,n,.495),.134,[(0xf1e897,0),(0xf3b1af,0),(0xc85a49,0)][i%3],0,5)
    box(73,82,1.41,9.48,.43,2.63,jade,2)
    lettering('CHUKYO',(73,81.777,1.43),(0,-1),8.66,1.36,light)
    route('paddock-view',[(76.5,27,0),(76.5,40,0),(85.5,43,0),(85.5,55,0),(85.5,65.24,0),(65,65.24,0)])
    route('paddock-gallery',[(76.5,27,5.04),(76.5,44,5.04),(85,55.9,5.04),(67,55.9,5.04)])
    camera('paddock-high',(99,107,22),(61,69,5.37),56)
    camera('paddock-low',(85,61.1,1.68),(72,81,1.76),52)
    camera('paddock-fan',(68,103,3.44),(73,52,11.26),54)
    spot('亮相圈','Paddock',(79,64.4,0),343)

def finish_build():
    part('03 Tokyo | Glass Chukyo')
    for a,b,d,t in glass_panels:beam(a,b,d,t,mist,2)
    flush()
    # The seat log counts spectator banks only.
    assert sum(r[3] for r in seats if r[0].startswith('Pegasus'))==2729
    assert sum(r[3] for r in seats)==4800
    save(report/'seats.csv','group,block,row,count,x0,x1,n,h,pitch',seats)
    save(report/'lights.csv','x,y,z,r,warm,power',lights)
    save(dst/'links.csv','run,x,y,z',([name,*p] for name,pts in paths.items() for p in pts))
    save(dst/'probes.csv','x,y,z,dx,dz,halfWidth',probes)
    save(dst/'shots.csv','name,x,y,z,tx,ty,tz,fov',shots)
    (dst/'Binding.json').write_text(json.dumps(dict(places=places,trim=layout['trim']),ensure_ascii=False,indent=2),encoding='utf8')
    sun=bpy.data.lights.new('Daylight','SUN')
    sun.energy=2.8;sun.angle=.038
    obj=bpy.data.objects.new('Daylight',sun)
    scene.collection.objects.link(obj)
    obj.rotation_euler=(.64,.28,.2)
    scene.world=bpy.data.worlds.new('Chukyo')
    scene.world.color=(.42,.52,.64)
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            view=area.spaces.active
            view.clip_end=9000;view.clip_start=.08
            view.region_3d.view_distance=176
            view.region_3d.view_location=site(12,25,8)
            view.region_3d.view_rotation=(site(24,17,9)-site(-35,-106,49)).to_track_quat('-Z','Y')
            view.shading.color_type='MATERIAL'
            view.overlay.show_overlays=False
    bpy.context.view_layer.update()
    savepath=str((report/('ChukyoStand-preview.blend' if '--preview' in sys.argv else 'ChukyoStand.blend')).resolve())
    bpy.ops.wm.save_as_mainfile(filepath=savepath,compress=True)
    bpy.ops.wm.open_mainfile(filepath=savepath)
    summary=[]
    for ob in bpy.context.scene.objects:
        if ob.type!='MESH':continue
        me=ob.data
        assert len(me.polygons)==len(me.attributes['Surface'].data)>0
        summary.append([ob.name,len(me.vertices),len(me.loop_triangles),ob['Distance']])
    save(report/'authored.csv','group,verts,tri,LOD',sorted(summary))
    export()
    print('CHUKYO_REOPENED',len(summary),'objects',len(places),'places',len(paths),'routes',len(lights),'lights')
    print('CHUKYO_SURVEY',layout)
    if '--qa' in sys.argv:
        sys.argv=[sys.argv[0],'--',str(qa),str(dst)]
        load(tools/'ChukyoStandQA.py')

pegasus()
twin_hat()
public_floors()
paddock()
load(tools/'ChukyoStandTrain.py')
probe((30,12.06,0),3.6875)
probe((-63.5,16,0),3.2575)
probe((46,52.44,0),2.8225)
probe((85.5,52.44,0),3.3075)
camera('chukyo-stand',(-99,-139,60),(9,28,15),47)
finish_build()
