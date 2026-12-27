"""Kawasaki forecourt, paddock, paddock chute, stadium light clusters and infield.
All dimensions are metres, reconstruction of publicly visible structures.
"""
from math import sin,cos,pi,hypot,atan2,ceil
from mathutils import Vector as V
import random
def build(g):
    T,box,mesh,prism,tube,beam,guard,column,sign,let,chunk,flight,poly,route,shot,spot=[
        g[k] for k in 'T box mesh prism tube beam guard column sign lettering section flight polygon route shot spot'.split()]
    Z=V((0.,0.,1.))
    ice=(0xf0f2ed,0);blue=(0x12569c,3);navy=(0x103951,3);sky=(0x478cb6,3);red=(0xce4243,3)
    gray=(0x606565,3);con=(0xb7b9b5,7);steel=(0xb8c6ca,3);green=(0x386149,3);yellow=(0xebb345,12)
    lit=(0xfff8da,9);tile=(0xb8b3a7,1);dark=(0x233139,3);lawn=(0x699449,64);glass=(0x537886,5)
    rng=random.Random(10103)
    def paving(x,y,w,d,c,t=.018):
        box(x,y,t*.5,w,d,t,c,4)
    def bench(x,y):
        for i in (-.88,.88):
            for j in (-.22,.22):box(x+i,y+j,.223,.085,.08,.45,gray,2)
            box(x+i,y+.227,.59,.071,.09,.715,gray,2)
        for k in range(4):
            box(x,y+(k-1.5)*.131,.45,2.36,.117,.08,(0xa7774b,10),2)
        for k in range(2):box(x,y+.23,.71+k*.171,2.36,.074,.15,(0xac7e55,10),2)
    def strip(points,z,thick,c,mode=2):
        for a,b in zip(points,points[1:]):
            tube((*a,z),(*b,z),thick,c,mode,8)
    def pipefence(points,high=1.18):
        for h,c,t in [(high,ice,.096),(.68,red,.062),(.31,ice,.058)]:strip(points,h,t,c)
        for a,b in zip(points,points[1:]):
            length=hypot(b[0]-a[0],b[1]-a[1]);n=ceil(length/2.3)
            for j in range(n):
                x,y=[s+(t-s)*j/n for s,t in zip(a,b)]
                tube((x,y,0),(x,y,high),.09,ice,2)
        tube((*points[-1],0),(*points[-1],high),.09,ice,2)
    def blob(p,r,c,k=8):
        points=[];faces=[];paints=[]
        for i in range(6):
            for j in range(k):
                a=2*pi*(j+(i%2)*.5)/k
                lat=(i/5-.5)*pi*.92
                q=1+rng.uniform(-.15,.14)
                points.append(T((p[0]+r[0]*cos(a)*cos(lat)*q,p[1]+r[1]*sin(a)*cos(lat)*q,p[2]+r[2]*sin(lat))))
        for i in range(5):
            for j in range(k):
                a=i*k+j;b=i*k+(j+1)%k
                faces.append((a,b,b+k,a+k));paints.append((c+0x070605*(i//2),18))
        faces+=[tuple(reversed(range(k))),tuple(range(5*k,6*k))];paints+=[(c,18),(c+0x141714,18)]
        mesh(points,faces,paints)
    def tree(x,y,h=7):
        shaft=(0x654c36,10)
        tube((x,y,-.012),(x,y,h*.74),h*.045,shaft,2,9)
        for j in range(6):
            a=j*2.4
            q=(x+cos(a)*h*.156,y+sin(a)*h*.156,h*(.57+j*.059))
            tube((x,y,h*(.29+j*.073)),q,h*.022,shaft,2,6)
            blob(q,(.162*h,.167*h,.174*h),rng.choice((0x415f34,0x577734,0x537134,0x345237)),7)
    def hedge(x,y,w,d):
        box(x,y,.18,w,d,.36,con,2)
        box(x,y,.575,w-.08,d-.08,.51,(0x476338,18),2)
        for i in range(int(w/.57)):
            blob((x-w/2+.3+i*.57,y,.76),(.42,d*.51,.265),rng.choice((0x557138,0x607b41,0x446630)),5)
    # Winner's circle at the finish, 2026 blue surface and flanking ovals.
    chunk('KForecourt | blue winner circle')
    paving(1,-5.24,14.6,7.33,(0x3d444e,65),.043)
    paving(1,-5.24,13.27,6.13,(0x0054d1,26),.062)
    paving(1,-3.27,13.21,.067,(0xe2e8de,0),.073)
    # Ground lettering uses the local outlines streamed by the existing exporter.
    def ground_text(text,x,n,z,w,h,colour):
        first=len(g['vertices'])
        let(text,(x,n,z),(0,-1),w,h,colour)
        for i in range(first,len(g['vertices'])):
            p=g['vertices'][i];p.y-=p.z-z;p.z=z
    ground_text('KAWASAKI  KEIBA',1,-7.25,.074,9.92,.76,ice)
    for side in [-1,1]:
        x=1+side*5.8
        for y in [-5.7,-4.15]:tube((x,y,.06),(x,y,.58),.06,ice,2)
        pts=[(x,-4.96+1.15*cos(i*pi/14),1.08+.65*sin(i*pi/14)) for i in range(29)]
        for a,b in zip(pts,pts[1:]):tube(a,b,.058,ice,2)
        box(x,-4.94,.11,.36,2,.15,ice,2)
    route('ceremony',[(-9,-13,0),(1,-13,0),(1,-7,.062),(1,-2.4,.062),(1,-1,0)])
    spot('颁奖区',(1,-5.2,.062),(0,-23,4),'Winner')
    shot('blue-carpet',(6.7,-12.7,4.5),(1,-5,0),54)
    # Stone planter beds behind the forecourt and a low rail at the camera line.
    chunk('KForecourt | apron and planters')
    for u in [-86,-75,-54,-21,-10,29,47,72]:
        hedge(u,-2.1,6.55,1.16)
        if u in [-86,-54,47,72]:bench(u,-4.24)
    for u in [-93,-82,-59,-48,-25,-15,7,29,48,62,73]:
        for j in [0,1]:
            box(u+j*.28,-12,.009,.074,6.4,.016,(0x776f65,0))
    for u in (-86,-54,-22,30,62):
        box(u,-11,.012,1.36,1.36,.022,(0x4e5960,3))
        for i in range(8):box(u-.54+i*.155,-11,.025,.04,1.32,.01,steel)
    # Paddock. The walking ring is bounded by the actual rails, with a
    # break in the east end for the horse path on the first-corner side.
    chunk('KPaddock | parade and new green steps')
    cx,cy=39,-78
    def oval(rx,ry,n=80):return [(cx+rx*cos(i*pi*2/n),cy+ry*sin(i*pi*2/n)) for i in range(n)]
    poly(oval(22.1,7.78),-.05,.032,(0x805f4b,65),4)
    poly(oval(16.4,3.52),.038,.15,lawn,1)
    for radius,half in [(16.55,3.56),(22.28,7.91)]:
        ps=oval(radius,half)
        if radius<20:ps.append(ps[0])
        else:ps=ps[4:-3]
        pipefence(ps)
    for u in [26,34,44,52]:
        blob((u,cy,.31),(1.41,1.46,.53),0x507134)
        for j in range(14):
            a=j*pi/7
            blob((u+cos(a),cy+sin(a),.68),(.235,.235,.184),rng.choice((0xbe4246,0xe3a5a7,0xdfdcc3)),5)
    for s in [1,-1]:
        for j in range(6):
            y=cy+s*(9.41+.84*j);z=.15*(j+1)
            box(cx,y,z*.5,44,.84,z,(0x46a83e,64),3)
            box(cx,y-s*.384,z+.005,44,.069,.009,yellow)
            for u in [18,31,46,60]:
                box(u,y,z+.004,1.67,.774,.007,(0x77b653,64))
        guard((17,cy+s*14.02,.9),(61,cy+s*14.02,.9),1.18,2.,ice)
        for u in [17.12,61.1]:
            guard((u,cy+s*9.19,.15),(u,cy+s*13.93,.90),1.09,1.87,ice)
        for u in (23,38,53):
            column(u,cy+s*13.76,.9,4.29,.22,ice)
        box(cx,cy+s*12.53,4.35,45.1,3.95,.22,(0xebe8da,11),2)
        for u in [20,27,34,41,48,55]:
            box(u,cy+s*12.65,4.21,3.1,.31,.13,lit,2)
    box(14,-78,2.82,1.25,8.21,5.64,gray,2)
    box(14.68,-78,3.86,.20,7.85,3.11,navy,2)
    let('KAWASAKI',(14.81,-78,4.41),(1,0),6.81,.88,lit)
    let('パドック',(14.81,-78,3.31),(1,0),4.65,.65,ice)
    route('green-terrace',[(28,-69.85,0),(28,-68,.30),(28,-64.6,.90),(46,-64.6,.90)])
    # Additional front-on ascent from the apron end goes via the ring-side entry.
    spot('亮相圈',(39,-72.47,.032),(14,-78,3),'Paddock')
    shot('paddock',(61,-68.8,5.6),(33,-79,.6),58)
    # Entry to running surface. A marked opening replaces a bar across the lane.
    chunk('KChute | paddock to first turn')
    path=[(59,-78),(73,-78),(93,-62),(100,-51),(100,-30),(93,-12),(93,6),(91,29),(87,39)]
    right=[];left=[]
    for i,(u,n) in enumerate(path):
        x,y=path[max(0,i-1)];a,b=path[min(i+1,len(path)-1)]
        l=hypot(b-y,a-x);w=2.34
        left.append((u-w*(b-y)/l,n+w*(a-x)/l))
        right.append((u+w*(b-y)/l,n-w*(a-x)/l))
    # The original ring opening meets the running corridor tangentially.
    left[0]=(60.15,-75.55);right[0]=(60.15,-80.45)
    for side in (left,right):
        pipefence(side[:6]+[(side[5][0],.5)])
        pipefence(side[7:])
    for i in range(6):
        pts=[right[i],right[i+1],left[i+1],left[i]]
        if i==5:pts=[right[i],(right[i][0],.5),(left[i][0],.5),left[i]]
        poly(pts,-.019,.021,(0x917056,65),4)
    for j in range(7):
        column(97,-48+5*j,0,4.27,.24,ice)
        column(103,-48+5*j,0,4.27,.24,ice)
    box(100,-35,4.37,6.71,28,.23,(0xb8c3c7,11),2)
    sign(100,-21,3.48,5.48,.93,'馬 場 入 場 口','HORSE ENTRANCE',(0,1),blue,True)
    route('horse-chute',[(38,-72.22,.032),(49,-73.4,.032),(56,-75.04,.032),(59,-78,.032)]+[(x,y,0) for x,y in path[1:]])
    route('ring-back',[(38,-83.65,.032),(27,-82.47,.032),(21.55,-80.23,.032),(19.9,-78,.032),(22,-75,.032),(28,-73.3,.032),(38,-72.22,.032)])
    spot('马场入口',(93,-9,0),(93,18,0),'Horse gate')
    shot('chute',(100,-42,1.83),(100,-26,1.44),63)

    # Promenade, shopping centre (former stand 3), main gate and service wing.
    chunk('KStreet | plaza and entrance')
    def frontage(x,y,w,d,h,name='',side=1,tone=(0xbdb9a9,7),levels=3,*,piers=False,low_eaves=False):
        front=y+side*d/2
        # These buildings have visibly shuttered facades, no public interiors.
        box(x,y,h/2,w,d,h,tone,2)
        box(x,y,h+.175,w+.81,d+.85,.35,ice,2)
        count=ceil(w/6)
        bay=w/count
        for level in range(levels):
            step=h/levels
            z=step*(level+.54)
            box(x,front+.095*side,z+.325*step,w+.08,.2,.36,ice,2)
            for k in range(count):
                u=x+(k+.5-count*.5)*bay
                box(u,front+side*.035,z,bay-.61,.095,step*.46,glass,2)
                box(u,front+side*.127,z,.074,.112,step*.47,steel,2)
                if level==0:
                    box(u+bay*.427,front+.14*side,step/2,.21,.36,step,steel,2)
            for sign0 in (-1,1):
                for j in range(max(1,int(d/5))):
                    box(x+(w*.5+.03)*sign0,y-d*.5+2.45+j*5,z, .115,3.23,step*.46,glass,2)
        for k in range(1+int(w/18)):
            u=x+k*16.8+.8-w*.43
            if abs(u-x)>w*.5-1.25:continue
            box(u,y,h+.8,2.22,1.45,.91,gray,2)
            box(u,y,h+1.31,2.27,1.47,.11,con,2)
        panel_face=.495
        if piers:
            # Mount the lightbox on the projecting piers. The back of the
            # enclosure seats 140 mm into them.
            inset,depth=.38,.78
            for j in range(21):
                box(x-73+7.25*j,front+side*inset,10.8,2.2,depth,21.6,
                    (0xc3b296 if j%3 else 0x855743,7),2)
            panel_face=inset+depth/2+.23
        if name:
            # The one-storey halls have a projecting canopy at 3.555 m.
            # Fit both signs into the clear fascia above it, below the roof.
            centre,height=(h-1.35,2.4) if low_eaves else (h-1.9,3.3)
            box(x,front+side*(panel_face-.185),centre,min(28,w*.87),.37,height,navy,2)
            let(name,(x,front+side*(panel_face+.035),centre-.05),(0,side),
                min(25,w*.79),1.62 if low_eaves else 2.28,ice)
    frontage(-224,-33,156,41,22,'マーケットスクエア 川崎イースト',1,(0xbaad94,7),4,piers=True)
    for j in range(8):
        x=-291+19*j
        beam((x,-13,22.3),(x,-15,25),.29,.41,steel,2)
        box(x,-14.8,25,4.65,.59,1.65,gray,2)
        for q in range(7):box(x-1.93+.64*q,-14.45,25,.56,.2,1.31,lit,2)
    for x in [-136,-128,-120,-112]:
        box(x,-47,3.08,1.1,5.6,6.16,con,2)
        box(x,-47,.84,1.65,5.84,1.68,navy,2)
        box(x,-47,5.44,1.51,5.99,.26,blue,2)
    for i in range(3):
        for u in [-134,-132,-130]:
            x=u+i*8
            box(x,-47,.48,.29,1.78,.96,gray,2)
            box(x,-47,.97,.31,1.84,.13,steel,2)
            box(x,-47.69,1.09,.22,.36,.145,blue,2)
    box(-124,-47,6.21,31,8.3,.62,ice,2)
    for s in [-1,1]:
        box(-124,-47+s*4.13,6.58,30.99,.33,2.09,blue,2)
        let('川 崎 競 馬 場',(-124,-47+s*4.31,6.61),(0,s),21,1.45,lit)
    for i in range(16):box(-139+i*2,-47,5.84,.19,6.16,.12,lit)
    route('main-entrance',[(-125,-91,0),(-125,-53,0),(-125,-41,0),(-125,-6,0),(-101,-6,0),(-51,-6,0)])
    spot('正门',(-125,-68,0),(-125,-46,4),'Main gate')
    shot('main-gate',(-109,-77,3),(-124,-47,4),50)
    shot('mall',(-116,38,12),(-204,-17,10),55)
    shot('mall-sign',(-232,10,1.7),(-224,-11.5,20.05),40)
    frontage(137,-48,45,23,10.2,'検 量 棟',1,(0xd6d6ce,7),2)
    frontage(185,-10,52,19,8.2,'',1,(0xd1c9bc,7),2)
    frontage(-356,-47,62,33,11,'',1,(0xcad0c6,7),3)
    # Central court, service halls, grass-edge benches and park road.
    chunk('KInfield | twin halls and plaza')
    frontage(63,84.5,67,19,6.55,'内 馬 場',1,(0xe2e0cd,7),1,low_eaves=True)
    frontage(63,127.5,63,19,6.55,'休 憩 所',-1,(0xe2e0cd,7),1,low_eaves=True)
    for n,s in [(84.5,1),(127.5,-1)]:
        for side in (-1,1):
            beam((63,n,8.02),(63,n+side*10.5,6.72),69,.19,(0x708080,3),2)
        for i in range(11):
            x=33+6*i
            column(x,n+s*12,0,3.33,.23,ice)
            box(x,n+s*11.08,3.42,6,3.71,.27,ice,2)
            if i%2==0:bench(x-1.7,n+s*11.16)
    for i in range(12):
        x=-89+7.35*i
        for n in [107,110]:box(x,n,.013,1.85,.11,.018,ice)
    for u in [-93,107]:
        for r,c in [(8.4,(0xb78365,1)),(6.93,(0xded5be,1)),(2.7,(0xb28266,1))]:
            tube((u,105,-.02),(u,105,.024+.015*(9-r)),r*2,c,4,48)
        for j in range(20):
            a=pi*j/10
            poly([(u+r*cos(a+v),105+r*sin(a+v)) for r,v in [(6.85,-.137),(3.0,0),(6.85,.137)]],.035,.061,(0x984638,1))
    for n in [45,81,132,162]:
        for u in [-99,-101]:
            box(u,n,.023,.327,8,.039,ice)
    spot('内场广场',(20,105,0),(75,105,3),'Park court')
    route('infield-avenue',[(-91,105,.12),(-57,105,0),(-12,105,0),(8.5,105,0),(54,105,0),(105,105,.11)])
    shot('infield-hall',(9.6,111,3.3),(63,93,2.18),60)
    chunk('KParking | bays and markings')
    cars=[]
    for y in (55,66,73,85,92,117,124,136,143,153):
        for j in range(64):
            x=-296.5+j*2.83
            if -267<x<-257 or -212<x<-200 or -162<x<-153:continue
            box(x-1.36,y,.009,.093,5.41,.014,ice)
            if rng.random()>.37:continue
            cars.append((x,y,rng.choice([-1,1]),rng.choice((0xeaeae6,0xacb4b4,0x313f4a,0x872e37,0x424c54,0x314e61))))
    for n in (50.1,98.42,111.42,158.12):
        box(-204,n,.011,182,.10,.019,ice)
    for k in range(-288,-103,8):box(k,105,.011,3.2,.138,.019,ice)
    for j in range(0,len(cars),36):
        chunk('KParking | compact cars %02d'%j)
        for x,y,s,hue in cars[j:j+36]:
            car=(hue,3)
            box(x,y,.61,1.81,4.26,.84,car,2)
            # Sloped glass cabin follows the silhouette used by physics.
            def hull(h,d,w,off):
                return [T((x+w*a,y+off*s+d*b,h)) for a,b in [(-1,-1),(1,-1),(1,1),(-1,1)]]
            prism(hull(.99,1.55,.873,-.11),hull(1.53,.9,.764,-.24),(0x273941,5),2)
            box(x,y-.24*s,1.57,1.56,1.84,.12,car,2)
            for a in (-1,1):
                box(x,y+2.13*a,.55,1.72,.13,.18,gray,2)
                box(x,y+2.158*a,.743,.51,.076,.235,ice)
                for b in (-1,1):
                    box(x+.643*b,y+2.11*a,.87,.38,.145,.20,red if a!=s else ice,2)
                    tube((x+.75*b,y+1.32*a,.32),(x+.946*b,y+1.32*a,.32),.61,dark,2,9)
                    tube((x+.94*b,y+1.32*a,.32),(x+.958*b,y+1.32*a,.32),.34,steel,0,8)
    spot('内场停车区',(-191,103,0),(-146,103,0),'Parking')
    route('park-lane',[(-278,103,0),(-150,103,0),(-105,103,0)])
    shot('parking',(-268,102,8.6),(-190,91,1),58)
    # LED arrays. Local placement is estimated from the spacing of towers.
    def lights(x,n,direction,height=16.3):
        p=V((x,n,0));v=V((*direction,0)).normalized();t=V((v.y,-v.x,0))
        tube(p,p+Z*.74,.85,con,2,12)
        tube(p+Z*.55,p+Z*height,.38,gray,2,10)
        for s in (-1,1):
            beam(p+Z*(height-4.2),p+t*2.7*s+Z*height,.144,.23,steel,2)
            beam(p+t*.27*s+Z*.4,p+t*.27*s+Z*(height-.04),.076,.09,steel,2)
        for j in range(14):
            a=p+Z*(j*.92+.85)
            beam(a-t*.28,a+t*.28,.09,.05,steel,2)
        top=p+Z*height
        for j in range(3):
            m=top+Z*.646*j
            beam(m-t*3.35,m+t*3.35,.27,.50,gray,2)
            for i in range(-4,5):
                center=m+t*i*.716
                beam(center+v*.19-Z*.062-t*.29,center+v*.19-Z*.062+t*.29,.159,.433,lit,2)
    chunk('KLights | back straight gantries')
    for x in [-274,-238,-202,-166,-130,-94,-58,25,61]:lights(x,173,(0,1))
    for x in [-271,-216,-160,-104,42,98]:lights(x,215,(0,-1),19)
    chunk('KLights | north and turns')
    for x in [-410,-370,-331,-104]:lights(x,-5,(0,1),19.5)
    for j in range(1,6):
        a=j*pi/6
        for s,ox in [(1,76.5),(-1,-274.5)]:
            v=(sin(a)*s,cos(a))
            lights(ox+v[0]*71,105+v[1]*71,v,15.9)
    # Stadium planting. LOD applies only to leaf and blade detail.
    for label,points in [
        ('rear',[(x,231,rng.uniform(5.8,9.1)) for x in range(-329,128,9)]),
        ('east',[(x,-8,rng.uniform(4.9,7.6)) for x in range(-322,-147,11)]),
        ('main',[(x,-88,rng.uniform(6.1,8.7)) for x in range(-288,-140,13)]+[(-104,n,7.6) for n in range(-94,-19,10)]),
        ('lawn',[(x,167,rng.uniform(4.,6.)) for x in range(-84,100,14)]+[(u,116,5.5) for u in (-76,-48,-15,1)]),
        ('stable',[(x,-101,rng.uniform(6.5,9)) for x in range(-90,168,10)])]:
        chunk('05 Garden | Kawasaki '+label)
        for pt in points:tree(*pt)
    chunk('KPark | clipped beds')
    for u in range(-287,-104,17):
        hedge(u,40,12,1.1)
        hedge(u,165.3,12,1.15)
    for u in [-74,-63,-52,-41,-30,-19,0]:
        bench(u,132)
        hedge(u,134,6.35,1.11)
    for u in (109,120,131,142):
        tree(u,83,5.4)
    # Near grass is drawn over planted ground by KawasakiGrass. No baked
    # tufts on the paved paths. Keep street decoration on its own seed.
    rng=random.Random(10103409)
    # Street paving and legible laneways at the rear of the grandstands.
    chunk('KStreet | forecourt streets')
    for u,n,w,d in [(-120,-122,690,14),(-119,246,693,13),(210,67,15,320),(-455,63,14,317)]:
        paving(u,n,w,d,(0x565a5b,65),.026)
        for t in range(-int(max(w,d)/2)+5,int(max(w,d)/2),8):
            box(u+(t if w>d else 0),n+(t if w<d else 0),.034,3.86 if w>d else .16,.16 if w>d else 3.86,.013,ice)
        for k in (-1,1):
            box(u+(w*.45*k if w<d else 0),n+(d*.45*k if w>d else 0),.036,w if w>d else .18,.18 if w>d else d,.012,ice)
    for x in (-130,-119,101):
        for j in range(14):box(x,-128+.94*j,.039,4.8,.415,.015,ice)
    shot('park-lawn',(-62,131,1.23),(-60,108,1.9),53)
    shot('infield-night',(103,147,24),(-30,-11,8),57,0,3)
    shot('stands-rain',(13,108,3.1),(0,-20,10),40,2,2)

    # The Dec 2026 stair graphics and March perimeter renewal are represented
    # by original geometric galloping-horse silhouettes, not the source photos.
    def runner(s,t):
        def oval_at(x,y,a,b):
            return ((s-x)/a)**2+((t-y)/b)**2<1
        def stroke(x,y,u,v,r):
            k=max(0,min(1,((s-x)*(u-x)+(t-y)*(v-y))/((u-x)**2+(v-y)**2)))
            return (s-x-(u-x)*k)**2+(t-y-(v-y)*k)**2<r*r
        if oval_at(.45,.54,.214,.118) or stroke(.59,.52,.73,.72,.062) or stroke(.72,.75,.845,.69,.042):return 1
        if stroke(.70,.76,.718,.82,.013) or stroke(.30,.57,.171,.60,.032) or stroke(.171,.60,.049,.493,.024):return 1
        if any(stroke(*p) for p in [(.32,.5,.242,.33,.037),(.243,.34,.068,.29,.019),(.34,.5,.3,.244,.024),(.30,.24,.375,.13,.016),
            (.583,.48,.758,.368,.028),(.752,.37,.864,.225,.016),(.563,.475,.61,.262,.021),(.61,.27,.54,.172,.015)]):return 1
        if oval_at(.43,.68,.118,.046) or stroke(.41,.72,.525,.85,.051) or stroke(.52,.84,.669,.738,.02):return 2
        if oval_at(.577,.865,.041,.071):return 3
        return 0
    chunk('KArt | stand stair and Route 409 wall')
    for j in range(28):
        x=-33-j*10.4/28-(1.6 if j>=17 else 0)+.004
        h=-4.5+(j+.5)*4.5/28
        for k in range(104):
            u=-8.7+(k+.5)*5.4/104
            shape=runner((k%52+.5)/52,(j+.5)/28)
            ink=[(0x2572a2 if j>=8 else 0x238364,0),(0x543027 if k<52 else 0x182231,0),ice,yellow][shape]
            box(x,u,h,.004,5.4/104+.00002,4.5/28-.002,ink)
    for y,side in [(-8.97,1),(-3.03,-1)]:
        box(-30,y,-2.31,5.16,.05,1.74,navy,2)
        let('全日本２歳優駿' if side==1 else '川崎記念',(-30,y+side*.029,-2.02),(0,side),4.54,.45,ice)
        let('FOREVER YOUNG' if side==1 else 'LIGHT WARRIOR',(-30,y+side*.029,-2.61),(0,side),4.61,.27,yellow)
    shot('step-art',(-29,-5.89,-3.04),(-40,-6,-1.49),52)
    for x,w in [(-224,158),(-19,168),(155,74)]:
        box(x,-110,1.53,w,.26,3.06,ice,2)
        box(x,-110,3.09,w+.1,.39,.14,gray,2)
        for j in range(int(w//9)):
            u=x-w/2+j*9+4.9
            col=[blue,navy,(0x146395,3),sky][j%4]
            box(u,-110.148,1.5,8.93,.045,2.84,col,2)
            if j%3==0:
                let('川 崎 競 馬 場',(u,-110.18,1.82),(0,-1),7.82,.83,ice)
                let('K A W A S A K I   K E I B A',(u,-110.18,.92),(0,-1),7.66,.38,lit)
            else:
                for m in range(17):
                    h=.36+rng.random()**2*1.6
                    box(u+(m-8)*.51,-110.18,.14+h/2,.48,.014,h,navy)
                    if m%3==2:box(u+(m-8)*.51,-110.19,h,.28,.012,.13,lit)
                # Original modular silhouette, one solid colour run per row.
                for r in range(26):
                    inside=False
                    for k in range(65):
                        fill=k<64 and runner((k+.5)/64,(r+.5)/26)
                        if fill and not inside:begin=k;inside=True
                        if not fill and inside:
                            box(u+((begin+k)*.5-32)*.104,-110.21,.223+(r+.5)*.10,(k-begin)*.104,.016,.102,ice if j%2 else yellow)
                            inside=False
    shot('route409',(-169,-119,1.68),(-181,-110,1.9),54)
    # Visible timing fixtures sit behind the course rail and outside the
    # stock finish prop. They never select or toggle the user's event gate.
    chunk('KCourse | photo finish and clock tower')
    for u in (-5.4,5.4):
        hedge(u,27.5,6.3,1.16)
        for j in range(19):
            blob((u+(j-9)*.31,27.28,.99),(.226,.23,.194),rng.choice([0xe7e3d1,0xd34c4c,0xb53346]),5)
    for u in (-.49,.49):
        tube((u,27.5,0),(u,27.5,5.78),.28,ice,2,10)
        tube((u,27.5,.03),(u,27.5,1.11),.34,blue,2,10)
    box(0,27.5,3.22,.39,.57,6.44,ice,2)
    box(0,27.19,2.59,.10,.06,5.1,red,2)
    box(0,27.49,5.47,2.14,.82,.89,blue,2)
    let('GOAL',(0,27.05,5.51),(0,-1),1.96,.57,lit)
    tube((0,27.63,6.72),(0,27.14,6.72),1.75,blue,2,28)
    tube((0,27.14,6.72),(0,27.07,6.72),1.48,lit,2,28)
    let('K',(0,27.05,6.72),(0,-1),1.17,1.08,blue)
    shot('photo-finish',(-16,7,2.55),(0,27,3.84),41)
    # The site is fenced at the ends. The visible rail and all service gaps
    # remain accessible from the promenade, with no invisible map boundary.
    chunk('KBoundary | service yards')
    for x in (-433,190):
        for y0,y1 in [(30,91),(115,190)]:
            pipefence([(x,y0),(x,y1)],1.36)
    for x in [-89,-26,46,112]:
        for y in [227]:
            bench(x,y)
    for x,y in [(-395,169),(-341,215),(144,204),(188,40)]:
        frontage(x,y,23,9,6.75,'',1,(0xc9ccc4,7),2)
    chunk('05 Garden | Kawasaki borders')
    for side,centre in [(-1,-274.5),(1,76.5)]:
        for j in range(21):
            angle=.55+1.96*j/20
            x=centre+side*116*sin(angle);n=105+116*cos(angle)
            if abs(n-105)<13 or abs(n-169)<8 and side<0:continue
            tree(x,n,rng.uniform(4,8.5))
    for x in range(-334,152,9):
        if -141<x<-107 or 90<x<116:continue
        tree(x,-113.1,rng.uniform(4.6,7.1))
    for x in range(-293,-112,10):
        tree(x,34.7,rng.uniform(3.12,4.27))
    shot('city-night',(-161,80,40),(0,-74,16),49,0,3)
    # Extra outside route discloses the open exit rather than testing through a wall.
    route('front-street',[(-125,-133,0),(-125,-111,0),(-125,-91,0)])
