"""Metric horse routes for the Fuchu and Nigawa layers. Blender -- QA_FOLDER.
The two entrance sills and destination courts are fixed. Intervening bends,
finishes, slopes and service fittings are a design study, see HORSE_PASSAGES.md.
No character or bundled venue geometry is required to rebuild this layer.
"""
import bpy, sys, math, csv
from pathlib import Path
from mathutils import Vector as V
from math import sin,cos,pi,ceil,hypot
tools=Path(__file__).resolve().parent
qa=Path(sys.argv[sys.argv.index('--')+1])
resources=tools.parent/'Assets'/'Resources'
Z=V((0.,0.,1.))
def build(tokyo):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.preferences.filepaths.save_version=0
    name='Tokyo' if tokyo else 'Hanshin'
    blend=qa/(name+'-Horseway.blend')
    scene=bpy.context.scene
    scene.unit_settings.system='METRIC'
    scene.render.resolution_x=2560;scene.render.resolution_y=1440;scene.render.resolution_percentage=100
    scene['Route']=name+' | horse path between home straight and paddock. Interior alignment inferred.'
    g={'__name__':'horse_author','crowns':[]}
    def load(file):
        path=tools/file
        g['__file__']=str(path)
        exec(compile(path.read_text(encoding='utf-8-sig'),str(path),'exec'),g)
    load('HanshinBlender.py')
    g.update(jp=bpy.data.fonts.load('C:/Windows/Fonts/YuGothB.ttc'),
             latin=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf'),
             binary=resources/(name+'Horseway.bytes'))
    if tokyo:
        load('HanshinVision.py')
        load('TokyoStand.py')
        g['build_tokyo_stand'](qa,horseway=True)
        g['U'],g['N']=cos(pi/90),-sin(pi/90)
    T,box,beam,let,prism,mesh=(g[k] for k in ('T','box','beam','lettering','prism','mesh'))
    def chunk(s,d=0):g['section']('02 '+name+' | Horseway '+s,d)
    # 40-49 identify the low-sheen rubber, enamel, cement and brushed trim
    # family. The LED lens uses the same emissive paint as public lighting.
    concrete=(0xabaeaa,40);white=(0xd8d8cd,41);joint=(0x565e5b,42)
    rubber=(0xac5f52 if tokyo else 0x995544,43);steel=(0xabb7b5,44)
    pad=(0x404948,45);stripe=(0x185b63 if tokyo else 0x22654d,46)
    brass=(0xd6b279,44);cream=(0xfff5df,41);lamp=(0xfff3d5,47);red=(0xad4536,46)
    # Each station has an explicit horizontal tangent, so the inner and
    # outer radius strips meet even at the grade breaks and quarter circles.
    nodes=[]
    def node(u,n,h,theta,w,top):
        v=V((cos(theta),sin(theta),0.))
        nodes.append((V((u,n,h)),v,V((-v.y,v.x,0)),w,top))
    def line(x,y,z,w,top):
        p,f,_,a,low=nodes[-1]
        d=hypot(x-p.x,y-p.y)
        assert abs((x-p.x)*f.y-(y-p.y)*f.x)<.005
        m=max(1,round(d/1.13))
        for j in range(1,m+1):
            t=j/m
            node(p.x+(x-p.x)*t,p.y+(y-p.y)*t,p.z+(z-p.z)*t,
                 math.atan2(f.y,f.x),a+(w-a)*t,low+(top-low)*t)
    def bend(r,side):
        p,f,a,w,top=nodes[-1];o=p+a*(r*side)
        m=ceil(r*pi/2/.98)
        for j in range(1,m+1):
            t=math.atan2(f.y,f.x)+side*pi*.5*j/m
            node(o.x+r*sin(t)*side,o.y-r*cos(t)*side,p.z,t,w,top)
    if tokyo:
        node(-179.84,225.505,-5,pi,1.802,-1.05)
        line(-184,225.505,-5.27,2,-1.25)
        bend(6,-1)
        line(-190,303.1,-5.27,2,-1.25)
        bend(7,-1)
        incline=len(nodes)-1
        line(-157,310.1,-2.84,2,.492)
        mouth=len(nodes)-1
        line(-126,310.1,1.055,2,1.055)
        ground=1.055
    else:
        node(169.158,235.073,-2.554,pi*.5,2.2,-.221)
        line(169.158,239.4,-2.995,2.2,-.513)
        line(169.158,251,-4.19,2.2,-.549)
        bend(6,1)
        line(114,257,-4.19,2.2,-.549)
        bend(7,-1)
        line(107,293.7,-4.19,2.2,-.549)
        bend(7,-1)
        incline=len(nodes)-1
        line(118,300.7,-3.99,2.2,-.55)
        mouth=len(nodes)-1
        line(154,300.7,.002,2.2,.002)
        ground=0.
    end=len(nodes)-1
    # Local coordinate functions avoid UV-like warping of the rail tubes.
    def at(i,x=0,h=0,along=0):
        p,f,a,w,top=nodes[i]
        return p+a*x+f*along+Z*h
    def cap(i):return nodes[i][4]-nodes[i][0].z
    def half(i):return nodes[i][3]
    def member(a,b,w,d,col,solid=0,sides=4):
        beam(a,b,w,d,col,solid,sides)
    def strip(i,x,y,u,v,low,high,low2,high2,col,mode):
        assert x<y and u<v and low<high and low2<high2
        # Winding is +forward, +left.
        def ring(h,j):return [T(at(i,x,h)),T(at(i+1,u,j)),T(at(i+1,v,j)),T(at(i,y,h))]
        prism(ring(low,low2),ring(high,high2),col,mode)
    chunk('roadbed and concrete lining')
    for i in range(end):
        a,b=half(i),half(i+1)
        # Only the wearing course supports the runner. No end-cap colliders
        # across consecutive pieces of the rising pavement.
        strip(i,-a,a,-b,b,-.15,0,-.15,0,rubber,4)
        if i<mouth:
            hi,hj=cap(i),cap(i+1)
            strip(i,-a-.185,a+.185,-b-.185,b+.185,hi,hi+.118,hj,hj+.118,concrete,2)
        else:
            hi,hj=ground-at(i).z+.276,ground-at(i+1).z+.276
        for sign in (-1,1):
            # Four bays on the south return open onto the dirt-course spur.
            if tokyo and i<4 and sign==1:continue
            x,y=sorted([sign*a,sign*(a+.2)])
            u,v=sorted([sign*b,sign*(b+.2)])
            strip(i,x,y,u,v,-.15,hi,-.15,hj,concrete if i>=mouth else white,2)
            if i<mouth:
                for h,k,thick,col in [(.55,1.1,.057,pad),(1.22,.163,.026,stripe),(1.345,.029,.029,brass)]:
                    member(at(i,sign*(a-thick*.45),h),at(i+1,sign*(b-thick*.45),h),thick,k,col,2 if col==pad else 0)
            else:
                h=ground+.284
                p=at(i,sign*(a+.093));q=at(i+1,sign*(b+.093));p.z=q.z=h
                member(p,q,.27,.105,cream,2)
                for lift in [.361,.68,.971]:
                    member(p+Z*lift,q+Z*lift,.076,.076,stripe if lift<.9 else steel,2,8)
                if (i-mouth)%2==0 or i==end-1:
                    for r in ([p,q] if i==end-1 else [p]):
                        member(r,r+Z*.989,.078,.078,steel,2,8)
                        member(r,r+Z*.111,.158,.158,joint,2)
    # Transverse guard above the tunnel. It bears on the slab at both ends.
    p=nodes[mouth][0]
    w=half(mouth)+.15
    x=p.x-.121
    box(x,p.y,ground+.123,.29,w*2,.246,concrete,2)
    for j in range(5):
        y=p.y+w*(j/2-1)
        box(x,y,ground+.73,.077,.073,1.119,steel,2)
    for h in [.64,.964,1.265]:box(x,p.y,ground+h,.084,w*2+.053,.081,stripe,2)
    # Rails from the exit to the parade ring, with real gaps at the two
    # ends. Leave room under the west gallery around its roof mast.
    def rail(points):
        for a,b in zip(points,points[1:]):
            q=V((*a,ground));r=V((*b,ground));m=ceil((q-r).length/2.)
            for j in range(m):
                o=q.lerp(r,j/m)
                member(o,o+Z*1.213,.083,.083,stripe,2,8)
                member(o,o+Z*.145,.135,.135,steel,2)
            for h in [.44,.809,1.193]:member(q+Z*h,r+Z*h,.103,.086,cream,2,8)
        member(r,r+Z*1.208,.084,.084,stripe,2,8)
    if tokyo:
        rail([(-126,307.995),(-121.4,307.995),(-120,309.38),(-120,313.05)])
        rail([(-126,312.208),(-124.86,313.05)])
        # Keep the existing paving continuous under the raised rubber turn.
        g['polygon']([(-126,308.11),(-121.48,308.11),(-120.08,309.51),(-120.08,313.97),
                      (-124.8,313.97),(-124.8,313.02),(-126,312.09)],ground+.002,ground+.067,rubber,1)
    else:
        rail([(154,298.4),(158,298.4),(165,301.98),(169.7,301.98)])
        rail([(154,303.),(157.41,303.),(164.65,306.),(169.7,306.)])
        g['polygon']([(154,298.5),(158,298.5),(165,302.08),(169.82,302.08),
                      (169.82,305.89),(164.75,305.89),(157.34,302.9),(154,302.9)],.001,.043,rubber,1)
    chunk('portal joinery')
    if not tokyo:
        # Retain both original jambs, return the green leaves into the
        # side pockets and close the two unused sections of the reveal.
        for s in [-1,1]:
            box(169.158+s*4.35,235.149,-.539,4.29,.49,4.15,concrete,2)
            box(169.158+s*4.30,234.807,-.558,3.934,.208,3.952,stripe,2)
            for j in range(11):
                box(169.158+s*4.3,234.689,-2.34+j*.349,3.924,.06,.041,steel)
            box(169.158+s*2.301,234.707,-1.28,.208,.4,2.639,joint,2)
            box(169.158+s*2.765,234.623,-1.5,.061,.204,.316,brass,2)
        box(169.158,235.27,.686,4.511,1.558,1.814,concrete,2)
    else:
        box(-179.971,225.505,-.551,.28,4.052,1.09,concrete,2)
    def sign(p,n,w,h,title,sub):
        f=V((*n,0));r=V((-f.y,f.x,0))
        member(p-r*w*.5,p+r*w*.5,.102,h,stripe,2)
        member(p-r*(w*.49)+f*.061-Z*(h*.413),p+r*(w*.49)+f*.061-Z*(h*.413),.016,h*.033,brass)
        let(title,p+f*.059+Z*(h*.102),n,w*.89,h*.465,cream)
        let(sub,p+f*.059-Z*(h*.241),n,w*.8,h*.155,lamp)
    if tokyo:
        sign(V((-179.79,225.505,-.51)),(1,0),3.38,.841,'地下馬道','PADDOCK   /   TOKYO')
    else:
        sign(V((169.158,234.409,.557)),(0,-1),4.46,1.043,'地下馬道','PADDOCK   /   HANSHIN')
    sign(V((x+.212,p.y,ground+.74)),(1,0),3.84,.792,'本馬場へ','TO THE TRACK')
    sign(V((x-.207,p.y,ground+.74)),(-1,0),3.84,.792,'馬道 ・ 関係者専用','HORSE ROUTE    /    STAFF ONLY')
    if tokyo:
        # The stock approach is almost 80 m long. Follow the actual varying
        # left/right offsets and each half-metre break in grade, all the way
        # to the flat landing. Preserve the turf-side hedge and wearing course.
        chunk('approach lining and scuppers',215)
        slope=[(-97.505,223.833,227.851,.005),(-104.51,223.78,227.428,-.5),
               (-112.51,223.741,227.384,-1.),(-120.513,223.69,227.34,-1.5)]
        slope.extend((-128.501-j*8,223.703,227.313,-2.-.5*j) for j in range(7))
        slope.append((-179.852,223.703,227.313,-5.))
        for k,(a,b) in enumerate(zip(slope,slope[1:])):
            for s in [-1,1]:
                def edge(t):
                    x=a[0]+(b[0]-a[0])*t;j=1 if s<0 else 2
                    return V((x,a[j]+(b[j]-a[j])*t,a[3]+(b[3]-a[3])*t))
                def inward(d):return V((0,-s*d,0))
                p=edge(0);q=edge(1)
                for offset,width,clr in [(.115,.131,joint),(.219,.025,cream)]:
                    member(p+inward(offset)+Z*.013,q+inward(offset)+Z*.013,width,.006,clr)
                for j in range(ceil((p-q).length*6)):
                    v=edge(j/ceil((p-q).length*6))+Z*.018
                    member(v+inward(.049),v+inward(.181),.029,.009,steel)
                if k==0:continue
                def lining(l,h,d,thickness,col,physical):
                    pa=p+inward(d)+Z*l;pb=q+inward(d)+Z*l
                    top1=pa.copy();top2=pb.copy()
                    top1.z=min(p.z+h,-.033);top2.z=min(q.z+h,-.033)
                    if top1.z<=pa.z or top2.z<=pb.z:return
                    face=[pa,pb,top2,top1]
                    if s<0:face.reverse()
                    prism([T(o) for o in face],[T(o+inward(thickness)) for o in face],col,physical)
                lining(-.014,5.12,.014,.024,concrete,2)
                lining(.009,1.09,.039,.036,pad,2)
                if k>=3:
                    lining(1.133,1.272,.038,.021,stripe,0)
                    lining(1.292,1.324,.038,.022,brass,0)
                    member(p+inward(.118)+Z*.84,q+inward(.118)+Z*.84,.077,.077,steel,2,8)
                    for t in [.081,.43,.785]:
                        v=edge(t)+Z*.84
                        member(v+inward(.066),v+inward(.128),.061,.077,joint,2)
                if k>=4:
                    for t in [0,.333,.666]:
                        v=edge(t)+inward(.043)+Z*1.34
                        member(v,V((v.x,v.y,-.058)),.025,.018,joint)
                    v=edge(.51)+inward(.052)+Z*1.57
                    member(v+V((-.295,0,0)),v+V((.295,0,0)),.071,.137,steel,2)
                    member(v+V((-.262,-s*.039,0)),v+V((.262,-s*.039,0)),.017,.072,lamp)
                if k in (6,9) and s==(1 if k==6 else -1):
                    sign(edge(.24)+inward(.108)+Z*2.19,(0,-s),2.41,.663,'地下馬道   徐行','WALK HORSES ONLY')
                if k>=1:
                    u=p.copy();v=q.copy();u.z=v.z=-.041
                    member(u+inward(.04),v+inward(.04),.128,.074,stripe,2)
    # Lighting, wall panels and bumper rails. Keep all fittings either
    # within the kickboard line or explicitly represented by their hull.
    chunk('service and safety fittings',168)
    for i in range(mouth):
        a,b=half(i),half(i+1)
        p=at(i,0,cap(i));q=at(i+1,0,cap(i+1))
        for s in (-1,1):
            if tokyo and i<4 and s==1:continue
            u,v=s*(a-.36),s*(b-.36)
            member(at(i,u,cap(i)-.094),at(i+1,v,cap(i+1)-.094),.141,.068,joint)
            member(at(i,u,cap(i)-.135),at(i+1,v,cap(i+1)-.135),.068,.021,steel)
            if i%3==0:
                member(at(i,s*(a-.003),1.38),at(i,s*(a-.003),cap(i)),.021,.026,joint)
            member(at(i,s*(a-.096),.853),at(i+1,s*(b-.096),.853),.092,.092,steel,2,8)
            member(at(i,s*(a-.065),.848),at(i,s*(a-.065),.739),.117,.111,joint)
        if i%4==2:
            for c,k,d in [(joint,.211,.058),(steel,.205,.104),(lamp,.147,.132)]:
                but=.46 if c!=lamp else .365
                member(p.lerp(q,.5)-Z*d-nodes[i][2]*but,p.lerp(q,.5)-Z*d+nodes[i][2]*but,k,.043,c)
        if i%8==1:
            member(at(i,-a,cap(i)-.053),at(i,a,cap(i)-.053),.108,.094,concrete)
        if i%14==6 and i<mouth-4 and nodes[i][1].dot(nodes[i+1][1])>.9999:
            s=1 if i%28==6 else -1
            f=nodes[i][2]*-s;n=(f.x,f.y)
            sign(at(i,(a-.066)*s,1.92),n,2.064,.675,
                 'パドック   →' if s>0 else '←   パドック',
                 'PADDOCK    /    %02d'%(i//14+1))
            k=at(i,-(a-.045)*s,1.916)
            member(k-Z*.335,k+Z*.335,.195,.15,red,2)
            member(k+Z*.278,k+Z*.347,.198,.152,lamp)
        if i%4==0 and i>3 and nodes[i][1].dot(nodes[i+1][1])>.999:
            o=at(i,0,.004)
            for s in [-1,1]:
                # Painted chevrons face in the race-day direction.
                member(o+nodes[i][1]*.166+nodes[i][2]*(s*.233),o-nodes[i][1]*.053,.041,.005,(0xe6c9a3,41))
    chunk('drains and wearing edges',72)
    for i in range(end):
        a,b=half(i),half(i+1)
        for s in [-1,1]:
            p=at(i,s*(a-.162),.004);q=at(i+1,s*(b-.162),.004)
            member(p,q,.134,.007,joint)
            for j in range(8):
                r=p.lerp(q,j/8)+Z*.005;d=nodes[i][2]*.064
                member(r-d,r+d,.017,.008,steel)
            member(at(i,s*(a-.293),.006),at(i+1,s*(b-.293),.006),.037,.008,(0xe6c9a3,41))
        if i%4==0:
            member(at(i,-a+.26,.003),at(i,a-.26,.003),.017,.005,pad)
    # The CSV contains a series of steering targets, never per-frame positions.
    def coord(v):
        u,n,h=T(v);return [round(u,5),round(h,5),round(n,5)]
    points=([(-97.8,225.505,.02),(-175,225.505,-4.9)] if tokyo else
            [(168.91,204,0),(169.1,233.5,-2.37)])
    for j,(p,f,_,_,_) in enumerate(nodes):
        if j==0 or j==end or j==mouth or j==incline or f.dot(nodes[j-1][1])<.99999 or f.dot(nodes[j+1][1])<.99999:
            points.append(p)
    points+=([(-122.46,310.22,1.122),(-122.46,316.48,1.055),(-138,316.48,1.055)] if tokyo else
             [(157.3,300.71,.043),(165,304,.043),(177.2,304,.055)])
    with (qa/(name+'-route.csv')).open('w',newline='') as out:
        w=csv.writer(out);w.writerow(['x','y','z'])
        for v in points:w.writerow(coord(v))
    print(name,'links',len(points),'sill',at(0),'outlet',at(end),'minimum ceiling',min(cap(i) for i in range(mouth)))
    g['flush']()
    bpy.ops.wm.save_as_mainfile(filepath=str(blend),compress=True)
    bpy.ops.wm.open_mainfile(filepath=str(blend))
    assert all(o.data.attributes.get('Surface') for o in bpy.context.scene.objects if o.type=='MESH')
    g['export']()
    print('HORSEWAY_REOPENED',name,len(bpy.context.scene.objects))
for venue in (True,False):build(venue)
