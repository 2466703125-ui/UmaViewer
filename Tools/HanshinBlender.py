"""Blender 5.2 LTS - Hanshin. Headless, metric. CLI -- Field.json source.blend asset.bytes.
Draw in local (U,N,H) coordinates, or use worldFrame for district/station.
No Unity asset extraction. Edit the saved meshes and re-export via --export.
"""
import bpy, mathutils, sys, json, math, gzip, struct, random, os
import numpy as np
from mathutils import Vector as V
from math import pi, sin, cos, sqrt, ceil, atan2, hypot
from pathlib import Path
args=sys.argv[sys.argv.index('--')+1:]
if __name__=='__main__':datafile,blendfile,binary=map(Path,args[:3])
rng=random.Random(10009)
U,N=.95246,.30465
def local(x,z,h):return V((x*U-z*N,x*N+z*U,h))
def world(x,z,h):return V((x,z,h))
def xy(u,n,h):return V((u*U+n*N,n*U-u*N,h))
frame=xy
def T(p):return frame(*p)
Z=V((0,0,1))
# Collision values match each visible polygon. 1 is traversable, 2 shell.
# For stepped slabs, the top is the measured tread and the underside is solid.
con=(0xbbbcb7,7);light=(0xe3e4da,0);dark=(0x394849,3);steel=(0xa3afae,3)
jade=(0x176056,3);teal=(0x247469,3);brass=(0xd7ae5d,3);tile=(0xbab8a9,1)
glass=(0x537883,5);lit=(0xf9f1cf,9);wood=(0x985d34,10);mem=(0xebeada,11)
teak=(0xac8362,10);rim=(0x69787c,3);ink=(0x112c32,0);yellow=(0xe5b848,12)
material={}
def mat(key):
    if key in material:return material[key]
    rgb,k=key
    m=bpy.data.materials.new('H%02d-%06x'%(k,rgb))
    c=tuple((v/255)**2.2 for v in (rgb>>16,(rgb>>8)&255,rgb&255))+(1,)
    m.diffuse_color=c;m['rgb']=rgb;m['kind']=k;m.use_nodes=True
    p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
    p.inputs['Base Color'].default_value=c
    p.inputs['Roughness'].default_value={3:.32,5:.13,1:.54,10:.45}.get(k,.8)
    if k in (3,20):p.inputs['Metallic'].default_value=.78 if k==20 else .62
    if k==20:p.inputs['Roughness'].default_value=.265
    if k==9:p.inputs['Emission Color'].default_value=c;p.inputs['Emission Strength'].default_value=2.2
    material[key]=m
    return m
def section(name,limit=0,worldFrame=False):
    global frame,vertices,faces,paints,collision,chunk,distance
    if 'chunk' in globals():flush()
    frame=world if worldFrame else xy
    chunk=name;distance=limit;vertices=[];faces=[];paints=[];collision=[]
def flush():
    if not faces:return
    me=bpy.data.meshes.new(chunk)
    me.from_pydata(vertices,[],faces)
    if me.validate():raise ValueError('invalid topology: '+chunk)
    palette=dict.fromkeys(paints)
    for i,m in enumerate(palette):
        me.materials.append(mat(m));palette[m]=i
    me.polygons.foreach_set('material_index',np.asarray([palette[c] for c in paints],dtype='i'))
    if chunk.startswith(("05 Garden","06 Infield")):
        me.polygons.foreach_set("use_smooth",np.array([c[1]==18 for c in paints],dtype=bool))
    attr=me.attributes.new('Surface','INT','FACE');attr.data.foreach_set('value',np.array(collision,dtype='i'))
    obj=bpy.data.objects.new(chunk,me);obj['Distance']=distance;obj['Hanshin']=True
    folder=chunk.split(' | ')[0]
    coll=bpy.data.collections.get(folder)
    if not coll:
        coll=bpy.data.collections.new(folder);bpy.context.scene.collection.children.link(coll)
    coll.objects.link(obj);me.update()
def mesh(pts,indices,colors,flags=0):
    b=len(vertices)
    vertices.extend(pts)
    for j,f in enumerate(indices):
        faces.append(tuple(b+k for k in f));paints.append(colors[j] if isinstance(colors,list) else colors)
        collision.append(flags[j] if isinstance(flags,list) else flags)
def prism(bottom,top,c,mode=0,side=None):
    n=len(bottom)
    ix=[tuple(range(n-1,-1,-1)),tuple(range(n,2*n))]
    ix.extend((i,(i+1)%n,(i+1)%n+n,i+n) for i in range(n))
    shell=side or c
    flags={1:[2,1]+[2]*n,3:[2,1]+[0]*n,4:[0,1]+[0]*n}.get(mode,mode)
    mesh(bottom+top,ix,[shell,c]+[shell]*n,flags)
def polygon(poly,lo,hi,c,mode=0,side=None):
    if sum(x*q-y*p for (x,y),(p,q) in zip(poly,poly[1:]+poly[:1]))<0:poly=list(reversed(poly))
    prism([frame(x,y,lo) for x,y in poly],[frame(x,y,hi) for x,y in poly],c,mode,side)
def box(x,y,h,w,d,t,c,mode=0,side=None):
    a=w*.5;b=d*.5
    polygon([(x-a,y-b),(x+a,y-b),(x+a,y+b),(x-a,y+b)],h-t*.5,h+t*.5,c,mode,side)
def beam(a,b,w,d,c,mode=0,sides=4):
    a=T(a);b=T(b);axis=(b-a).normalized()
    i=axis.cross(Z)
    if i.length<.001:i=V((U,-N,0)) if frame==xy else V((1,0,0))
    i.normalize();j=axis.cross(i).normalized()
    if sides==4:of=[i*w*s*.5+j*d*t*.5 for s,t in [(-1,-1),(1,-1),(1,1),(-1,1)]]
    else:of=[i*w*.5*cos(2*pi*k/sides)+j*d*.5*sin(2*pi*k/sides) for k in range(sides)]
    prism([a+v for v in of],[b+v for v in of],c,mode)
def tube(a,b,w,c=steel,mode=0,sides=8):beam(a,b,w,w,c,mode,sides)
def column(x,y,b,t,d=.6,c=con):
    tube((x,y,b+.04),(x,y,t-.032),d,c,2,16)
    tube((x,y,b),(x,y,b+.32),d+.08,rim,2,16)
    tube((x,y,t-.21),(x,y,t),d+.21,steel,2,16)
guardposts=set()
def guard(a,b,y=1.16,posts=1.8,colour=steel):
    a,b=V(a),V(b);v=b-a
    m=ceil(v.length/posts)
    for k in range(m+1):
        p=a+v*(k/m)
        key=tuple(round(q,3) for q in T(p))
        if key in guardposts:continue
        guardposts.add(key)
        tube(p-Z*.012,p+Z*y,.069,colour,2)
    for h,d in [(y,.077),(.14,.045),(.5,.034),(.81,.035)]:tube(a+Z*h,b+Z*h,d,colour,2)
def deck(x1,x2,y1,y2,h=5.55,c=tile,th=.38):
    box((x1+x2)/2,(y1+y2)/2,h-th*.5,x2-x1,y2-y1,th,c,1,con)
def flight(start,end,width,count,landing=1.6):
    a,b=V(start),V(end)
    v=b-a;v.z=0
    d=v.normalized();l=V((-d.y,d.x,0))
    cuts=0 if count<=20 else (count-1)//17;run=(v.length-landing*cuts)/count
    assert .27<run<.53 and .10<(b.z-a.z)/count<.19,(run,(b.z-a.z)/count)
    pitch=(b.z-a.z)/count;pt=a.copy();pa=pt.copy()
    for k in range(count):
        nxt=pt+d*run+Z*pitch
        if k+1==count:nxt=b.copy()
        def tread(p,q,thick):
            base=p.copy();base.z=q.z
            w=width*.5
            top=[T(s) for s in [base-l*w,q-l*w,q+l*w,base+l*w]]
            prism([p-Z*thick for p in top],top,(0xb9b7ab,1),3,con)
            for off,c in [(.048,rim),(.094,yellow)]:
                r=base+d*off+Z*.006
                beam(r-l*(w-.14),r+l*(w-.14),.032,.011,c)
        def hand(p,q):
            for sign in [-1,1]:
                off=l*((width*.5-.095)*sign)
                r=p+off;s=q+off
                beam(r-Z*.19,s-Z*.19,.16,.39,con,2)
                for z in [.64,1.01]:tube(r+Z*z,s+Z*z,.06,steel,2)
                m=ceil((s-r).length/1.25)
                for j in range(m+1):
                    if j==0 and (p-a).length>.001:continue
                    t=r.lerp(s,j/m)
                    tube(t-Z*.035,t+Z*1.01,.05,steel,2)
        tread(pt,nxt,.32)
        pt=nxt
        if cuts and (k+1)%17==0 and k+1<count:
            hand(pa,pt);nxt=pt+d*landing;tread(pt,nxt,.32);hand(pt,nxt);pa=pt=nxt
    hand(pa,pt)
def arch(x,z,h,span,rise,c,depth=.15,sides=14):
    pts=[(x,z+span*.5*cos(pi*i/sides),h+rise*sin(pi*i/sides)) for i in range(sides+1)]
    for a,b in zip(pts,pts[1:]):beam(a,b,depth,depth,c)
def panel(a,b,d,e,col,th=.08):
    top=[T(x) for x in (a,b,d,e)]
    if (top[1]-top[0]).cross(top[2]-top[0]).z<0:top.reverse()
    prism([p-Z*th for p in top],top,col)


typography={}
def lettering(text,pos,front,width,height,c=light):
    """Vector outline signage, front is the horizontal normal."""
    if text not in typography:
        cv=bpy.data.curves.new('wayfinding','FONT')
        cv.body=text;cv.align_x='CENTER';cv.align_y='CENTER';cv.resolution_u=3
        cv.font=jp if not text.isascii() else latin
        ob=bpy.data.objects.new('layout',cv)
        bpy.context.scene.collection.objects.link(ob)
        bpy.context.view_layer.update()
        m=ob.to_mesh();m.calc_loop_triangles()
        vs=[v.co.copy() for v in m.vertices]
        fs=[tuple(t.vertices) for t in m.loop_triangles if t.area>1e-9]
        typography[text]=vs,fs
        ob.to_mesh_clear();bpy.data.objects.remove(ob,do_unlink=True);bpy.data.curves.remove(cv)
    vs,fs=typography[text]
    if not fs:raise ValueError('empty text geometry '+text)
    f=V((*front,0)).normalized();right=V((-f.y,f.x,0))
    xmin,xmax=min(v.x for v in vs),max(v.x for v in vs)
    ymin,ymax=min(v.y for v in vs),max(v.y for v in vs)
    scale=min(width/(xmax-xmin),height/(ymax-ymin))
    mesh([T(V(pos)+(right*(v.x-(xmin+xmax)*.5)+Z*(v.y-(ymin+ymax)*.5))*scale) for v in vs],fs,c)
def sign(x,n,h,w,d,txt,sub,face=(0,1),col=jade,solid=False,letterOffset=.086):
    f=V((*face,0));p=V((x,n,h));side=V((-f.y,f.x,0))
    # Overhead stair boards also obstruct the third-person camera.
    beam(p-side*w*.5,p+side*w*.5,.17,d,col,2 if solid else 0)
    beam(p-side*(w*.5-.055)-Z*(d*.449)+f*.089,p+side*(w*.5-.055)-Z*(d*.449)+f*.089,.04,d*.06,brass)
    lettering(txt,p+f*letterOffset+Z*(d*.13),face,w*.88,d*.44,lit)
    if sub:lettering(sub,p+f*letterOffset-Z*(d*.245),face,w*.9,d*.18,(0xc9e9e0,9))
def stairs_and_subway():
    section('01 Nigawa | retaining structure',worldFrame=True)
    # Sunken station hall and road overpass. The earth mesh has two real cuts.
    deck(535,650,373,383,-5.6,tile,.44)
    deck(664,682,373,383,-.9,tile,.56)
    box(592.5,378,-1.31,115,10,.82,con,2)
    for side in [-1,1]:
        n=378+side*5.19
        box(591,n,-3.3,146,.38,4.8,(0xb8c9bf,7),2)
        box(591,n,-5.42,145.985,.435,.36,dark,2)
        box(509,n,-3.3,18,.38,4.8,con,2)
        box(592.5,n,-2.19,115,.45,.15,jade)
        box(592.5,n,-2.04,115,.44,.035,brass)
        for j in range(24):
            x=536+j*4.9
            box(x,n,-3.47,.14,.51,3.91,steel)
        tube((535,378+side*4.86,-4.64),(650,378+side*4.86,-4.64),.056,steel,2)
        for x in range(536,651,2):tube((x,378+side*4.86,-4.64),(x,n,-4.64),.045)
    # Top landscaping surrounds open stairwells and has its own coping.
    for n in [367.5,388.5]:box(591,n+(.105 if n>378 else -.105),-1.275,181.986,10.79,.721,(0x728661,4))
    for x,w in [(504,8),(673,18)]:box(x,378,-1.46,w,9.96,1.03,con)
    for x0,x1 in [(508,535),(650,664),(664,682)]:
        for n in [372.88,383.12]:guard((x0,n,-.9),(x1,n,-.9))
    # Retained grade behind the station entrance. Provide a return stair.
    box(681.86,378,.41,.28,10,2.62,(0xaec5bb,7),2)
    sign(681.636,378,.54,5.8,1.4,'仁川駅','NIGAWA  STATION',(-1,0))
    flight((650,378,-5.6),(664,378,-.9),9.94,28)
    flight((535,378,-5.6),(508,378,5.55),9.94,66)
    for signum in (-1,1):
        tube((508,378+signum*4.9,-1.5),(508,378+signum*4.9,5.3),.65,con,2,12)
        # Visible side stringers at the rising end keep the stair structurally supported.
        beam((534,378+signum*4.76,-6),(508,378+signum*4.76,5.04),.40,.70,con,2)
    for x in [516,522]:
        for n in [373.6,382.4]:column(x,n,-1.5,5.1-(x-508)*.415,.55)
    section('01 Nigawa | concourse lights and tile',230,True)
    for n in [374.25,381.75]:
        box(592.5,n,-5.59,115,.31,.019,yellow)
        for x in range(536,650,2):box(x,n,-5.576,1.97,.036,.013,brass)
    for x in range(537,651,4):
        box(x,378,-1.81,.23,9.97,.18,rim)
        for n in [374.28,376.83,379.17,381.72]:
            box(x,n,-1.93,.34,1.52,.095,dark)
            box(x,n,-1.99,.28,1.41,.05,lit)
    for x in [542,576,610,644]:
        sign(x,378,-2.48,5.2,.92,'阪神競馬場','HANSHIN RACECOURSE    /    MAIN GATE',(1,0))
        sign(x-.169,378,-2.48,5.2,.92,'仁川駅','NIGAWA STATION',(-1,0))
        for n in [376,380]:tube((x,n,-2.2),(x,n,-1.68),.055,dark)
    for j in range(11):
        x=541.3+9.8*j
        for s in [-1,1]:
            n=378+4.96*s
            box(x,n,-3.64,7.85,.075,1.88,rim)
            box(x,n-.05*s,-3.64,7.75,.05,1.78,[ink,jade,(0x454658,0)][j%3])
            # Original course graphics: staggered lane markings and distance legends.
            for k in range(5):
                beam((x-3.8,n-.083*s,-4.44+k*.067),(x+3.8,n-.083*s,-4.14+k*.07),.014,.022,brass if k%2 else light)
            lettering(['HANSHIN    /    2 000 m','TURF    /    1 689 m','DIRT    /    1 517.6 m','TURF    /    2 089 m'][j%4],(x,n-.076*s,-3.48),(0,-s),6.9,.51)
def bridge():
    section('02 Link | station gallery',worldFrame=True)
    deck(298,508,373,383)
    # Miter from the east-west covered passage to the stand axis.
    outer=xy(167,432,0);inner=xy(155,432,0)
    polygon([(298,383),(262.3,383),(inner.x,inner.y),(outer.x,outer.y),(289,373),(298,373)],5.17,5.55,tile,1,con)
    for n,pts in [(383,[(508,383),(262.3,383),(inner.x,inner.y)]),(373,[(508,373),(289,373),(outer.x,outer.y)])]:
        for a,b in zip(pts,pts[1:]):guard((*a,5.55),(*b,5.55))
    for x in list(range(302,509,12))+[278,292]:
        for n in [374.2,381.8]:column(x,n,-6.6,5.18,.67)
        box(x,378,4.88,1.1,9.96,.62,con)
    box(403,375,5.564,210,.31,.025,yellow)
    for n in [373.13,382.87]:box(403,n,5.81,209.974,.24,.5,(0xb5c7b7,7),2)
    for x in range(278,509,6):
        for n in [373.21,382.79]:
            box(x,n,7.17,.21,.24,3.24,jade,2)
            beam((x,n,7.48),(x,378+(n-378)*.62,10.176),.13,.14,teal)
        arch(x,378,8.75,9.6,1.83,light,.17,12)
        if x>=506:continue
        def sectionAt(i,dx):
            a=pi*i/12
            return (x+dx,378+4.8*cos(a),8.8+1.83*sin(a))
        for j in range(12):
            panel(sectionAt(j,0),sectionAt(j+1,0),sectionAt(j+1,6),sectionAt(j,6),mem)
            if j%3==0:beam(V(sectionAt(j,.018))-Z*.106,V(sectionAt(j,5.982))-Z*.106,.118,.16,steel)
        if x%48==14:
            for n in [376,380]:tube((x,n,9.09),(x,n,10.46),.061,dark)
            sign(x,378,8.69,5.4,.89,'阪神競馬場','MAIN  GATE      2F',(1,0))
    section('02 Link | approach to 2F')
    deck(155,167,340,432)
    for x in [155,167]:
        guard((x,340,5.55),(x,432,5.55))
        box(x,386,5.68,.25,91.95,.251,con,2)
    for n in range(342,433,6):
        for u in [155.32,166.68]:
            if (n-342)%12==0:
                column(u,n,-6.45 if n>361 else -.03,5.17,.64)
            box(u,n,7.45,.24,.30,3.8,teal,2)
            beam((u,n,8.13),(161+(u-161)*.66,n,10.46),.14,.15,light)
        pts=[(161+5.72*cos(i*pi/12),n,9.3+1.6*sin(i*pi/12)) for i in range(13)]
        for a,b in zip(pts,pts[1:]):
            beam(a,b,.18,.18,light)
            if n<432:
                panel(a,b,V(b)+V((0,6,0)),V(a)+V((0,6,0)),mem)
        box(161,n,9.45,11.5,.19,.21,steel)
        for u in [157,165]:box(u,n,9.29,1.53,.22,.11,lit)
    box(161,341,9.37,11.5,2.2,.18,mem)
    for u in (155.35,166.65):box(u,341,7.47,.19,.24,3.86,teal,2)
    # Canopy at the turning head.
    box(161,438,9.55,14,12,.38,light)
    for u in [155.3,166.7]:column(u,440,-6.6,9.36,.49)
    for k in range(8):
        u=155.65+1.53*k
        box(u,360,6.096,.35,2.16,1.108,steel,2)
        box(u,360,6.69,.36,2.2,.13,jade)
        box(u,360.61,6.77,.23,.37,.09,ink)
        box(u,361.094,6.33,.24,.035,.16,(0x5de3bc,9))
    for x in [155.4,166.6]:box(x,360,7.26,.46,.46,3.462,light,2)
    sign(161,360,8.82,11.8,1.39,'阪神競馬場   正門','HANSHIN RACECOURSE    /    2F    MAIN GATE')
    sign(161,359.831,8.82,11.8,1.39,'出口    仁川駅','EXIT    /    NIGAWA STATION',(0,-1))
    box(157.4,386,5.563,.32,92,.023,yellow)


def galleries():
    section('03 Atrium | public viewing decks')
    # The stock parade ring centre is (204,304). Preserve its 2 ground gates.
    deck(154,254,326,340)
    deck(154,169,278,326)
    deck(239,254,278,326)
    deck(169,239,258.55,282)
    for a,b in [((154,278),(154,340)),((254,289),(254,340)),((167,340),(254,340)),((154,340),(155,340)),
                ((169,282),(239,282)),((169,282),(169,326)),((239,282),(239,326)),
                ((169,326),(239,326)),((169,259),(169,278)),((239,259),(239,278))]:
        guard((*a,5.55),(*b,5.55))
        tangent=(V((*b,0))-V((*a,0))).normalized()
        beam(V((*a,5.08))+tangent*.019,V((*b,5.08))-tangent*.019,.26,.43,light)
        beam(V((*a,4.826))+tangent*.029,V((*b,4.826))-tangent*.029,.279,.082,jade)
    for x in [161,247]:
        flight((x,264,0),(x,278,5.55),7.5,33)
        for signum in [-1,1]:
            ua=x+signum*3.75
            guard((ua,278,5.55),(154 if signum<0 and x<200 else 239 if signum<0 else 169 if x<200 else 254,278,5.55))
            for y,z in [(268,1.49),(274,3.62),(277,4.75)]:
                column(ua,y,0,z,.39)
        for s in (-1,1):
            beam((x+s*3.2,264,0),(x+s*3.2,270.36,2.53),.29,.32,con)
            beam((x+s*3.2,271.9,2.53),(x+s*3.2,278,5.26),.29,.32,con)
    for n in [281,325.96,338.5]:
        for x in ([169,181,193,205,217,229,239] if n==281 else [168,180,192,216,228,240] if n<330 else [155,167,179,191,203,215,227,239,251]):
            column(x,n,0,5.18,.61)
        box(204,n,4.97,70 if n<335 else 99,.42,.46,con)
    for x in [155.25,167.97,240.03,252.75]:
        for n in [283,293,312,322,331]:
            column(x,n,.0,5.18,.62)
        box(x,308,4.96,.42,60,.45,con)
    # Main floor meets the existing 8.32m measured 3F slab, clear to ceiling.
    flight((228.36,277,5.55),(228.36,270,8.308),5.6,16)
    deck(222.07,234.65,258.07,270,8.308)
    for x in [222.2,234.52]:
        guard((x,258.45,8.308),(x,270,8.308))
        column(x,269.45,5.55,7.93,.46)
        guard((x,270,8.308),(228.36+(-2.8 if x<228 else 2.8),270,8.308))
    for x in [222.12,234.61]:box(x,258.25,9.41,.32,.39,2.21,jade,2)
    # Rear balconies and long fascia above the ring.
    for level in [14.16,19.70]:
        deck(163,244,258.71,262.11,level,con)
        guard((163,262.11,level),(244,262.11,level))
        for x in [163,244]:guard((x,258.71,level),(x,262.11,level))
        box(203.5,262.07,level-.33,81.034,.265,.44,light)
        for x in range(165,244,6):beam((x,258.52,level-2.05),(x,261.9,level-.43),.13,.17,steel)
    for x in [174.6,184.8,197.3,209.8,222.3,234.8]:
        column(x,260,0,5.17,.52)
    # Folded steel fascia and recessed information display.
    box(204,328.2,10.07,25.5,2.3,8.42,(0xa9aeae,7),2)
    for x in [192.1,215.9]:box(x,328.2,5.83,.82,2.02,.65,steel,2)
    box(204,326.99,10.13,23.34,.17,6.69,ink,2)
    box(204,326.88,12.37,23.15,.105,1.9,jade)
    lettering('HANSHIN    /    PADDOCK',(204,326.826,12.38),(0,-1),20,1.08,lit)
    for j,(a,b) in enumerate([('TURF  /  INNER','1 689 m'),('TURF  /  OUTER','2 089 m'),('DIRT','1 517.6 m')]):
        h=11.03-1.35*j
        lettering(a,(199,326.9035,h),(0,-1),9.24,.63,(0xb2dcd9,9))
        lettering(b,(211,326.9035,h),(0,-1),6.38,.74,(0xffce6f,9))
        box(204,326.88,h-.65,21.8,.06,.042,rim)
    for x in [192,216]:
        for j in range(6):box(x,326.9,7.67+j*.93,.43,.52,.08,steel)
    for x in range(193,216,2):box(x,329.426,10,.065,.16,7.7,rim)
    section('03 Atrium | crescent roof')
    # Tapered radial trusses and scalloped translucent membrane. Ring girder
    # supported around the perimeter, straight gallery side bears on pilasters.
    for x in [151,162,176,191,204,217,232,246,257]:
        if x in (151,257):column(x,259.62,-.04,23.65,.68)
        else:beam((x,258.59,20.25),(x,260,23.64),.41,.55,light)
    box(204,259.88,23.45,106,.66,.74,light)
    def node(i,j):
        a=i*pi/24
        r=.088+.912*j/8
        return V((204+53*cos(a)*r,259.85+44.15*r+45*sin(a)*r,25.24-4.41*r*r-4.1*r*r*sin(a)+1.48*sin(pi*r)))
    def girder(a,b,depth):
        tube(a,b,.32,light,0,10);tube(a-Z*depth,b-Z*depth,.225,steel)
        tube(a,b-Z*depth,.106,light);tube(b,b-Z*depth,.114,light)
    for i in range(25):
        for j in range(8):girder(node(i,j),node(i,j+1),1.28)
        if i%3==0:
            x,y,h=node(i,8)
            onDeck=(x>=154.6 and x<=253.4 and 326.35<y<339.55)
            column(x,y,5.55 if onDeck else -.02,h-1.08,.72,light)
            for s in [-1,1]:
                if 0<=i+s<=24:tube((x,y,h-4),node(i+s,8)-Z*1.32,.23,light)
        if i==24:continue
        girder(node(i,8),node(i+1,8),1.25)
        for j in range(8):
            a,b,d,e=node(i,j),node(i+1,j),node(i+1,j+1),node(i,j+1)
            m=(a+b)/2-Z*(.07+j*.042);r=(d+e)/2-Z*(.07+(j+1)*.042)
            if j in (0,2,4,6):tube(a,b,.15,steel)
            col=mem if (i+j)%3 else (0xe2e5da,11)
            panel(a,m,r,e,col,.058);panel(m,b,d,r,col,.058)
            if j==6:
                beam(m+Z*.025,m-Z*1.49,.067,.068,rim)
                tube(m-Z*1.41,m-Z*1.72,.49,dark,0,12)
                tube(m-Z*1.716,m-Z*1.77,.44,lit,0,12)
    # Fill spandrels at the fan apex and triangular returns to the stand.
    apex=V((204,259.73,23.8))
    for i in range(24):
        a,b=node(i,0),node(i+1,0)
        tri=[T(apex),T(a),T(b)]
        prism([p-Z*.09 for p in tri],tri,mem);tube(apex,a,.16,light)
        tube(apex-Z*.22,a-Z*1.28,.126,steel)
        tube(a,a-Z*1.28,.114,light)
    for i,s in [(0,1),(24,-1)]:
        edge=[apex]+[node(i,k) for k in range(9)]
        for j in range(9):
            a,b=edge[j],edge[j+1]
            p=(a.x,259.35,23.8);q=(b.x,259.35,23.8)
            panel(a,b,q,p,mem)
            tube(b,q,.25,light);beam(b-Z*1.1,V(q)-Z*.45,.22,.21,steel)
    # Bowstring brace carried on real canopy posts.
    for x in [151,257]:
        for n in [272,287]:
            column(x,n,-.05,23.6-(n-259.5)*3.05/44.5,.55)
            beam((x,n,20.7),(x,259.8,23.56),.29,.31,light)
        beam((x,259.5,23.6),(x,304,20.55),.46,.57,light)
def lobby():
    # The operator's map places the food street at 3F. Keep a straight
    # circulation lane between the original seating bowl and new portal.
    section('03 Atrium | upper lobby')
    box(228.36,257.58,10.96,13.02,.42,.65,(0xaeb4af,7),2)
    sign(228.36,257.29,11.32,11.75,1.04,'パドック    /    正門','2F    /    PADDOCK     AND     MAIN GATE',(0,-1))
    for x in [222.18,234.54]:
        box(x,257.6,9.55,.31,.39,2.51,teal,2)
        box(x,257.57,8.46,.34,.43,.34,rim,2)
    for x in (218.2,224,230.8,238.6,244.9,251.3):
        # Cable trays, louvred lighting rails, recessed downlights
        box(x,249.31,13.43,.265,16.87,.24,rim)
        for n in (242,246.8,251.6,256.4):
            tube((x,n,13.51),(x,n,14.22),.08,steel)
            box(x,n,13.22,.41,2.18,.21,con)
            box(x,n,13.105,.32,2.08,.041,lit)
    for x in (236.1,249.3):
        # Frames sit against the rear face of the existing windows.
        for k in range(7):
            box(x+k*1.75,257.683,9.948,.061,.267,2.994,rim)
        box(x+5.25,257.708,9.10,10.59,.21,.10,steel)
        box(x+5.25,257.705,10.62,10.59,.2,.06,steel)
        box(x+5.25,257.746,8.53,10.6,.26,.471,(0x617876,7),2)
    for x in [218.8,239.15,243.35,251.78]:
        # Waiting benches, physically separate seats and back rests.
        for k in [-1,1]:
            box(x+k*1.34,256.63,8.504,.116,.57,.448,rim,2)
            box(x+k*1.34,256.89,8.78,.122,.089,.93,rim,2)
        for k in range(5):
            box(x,256.36+.13*k,8.784,3.51,.12,.142,teak,2)
        for h in (8.985,9.16):box(x,256.96,h,3.49,.116,.15,wood,2)
        for k in [-1,0,1]:
            box(x+k*1.56,256.615,8.975,.042,.51,.055,steel,2)
            tube((x+k*1.56,256.43,8.831),(x+k*1.56,256.43,8.995),.042,steel)
    # Opening between the adjacent 1F public bays, above walking headroom.
    box(169.35,249.1,5.05,.63,18.603,.269,con,2)
    for x in [159.1,164.7,173.4,179.1]:
        for n in [242.5,247.6,252.7,256.9]:
            box(x,n,4.757,2.203,.289,.357,(0x788a89,3))
            box(x,n,4.574,2.15,.23,.036,lit)
    for x in [215.2,241.5]:
        # Blade signs on brackets, never freestanding floating graphics.
        for offset in [-2.4,2.4]:beam((x+offset,257.78,11.59),(x+offset,257.25,11.59),.133,.156,rim)
        sign(x,257.25,11.47,7.58,1.026,'グルメストリート','GOURMET STREET    /    3F',(0,-1),ink)
def plaza():
    section('04 Concourse | wayfinding',315)
    sign(184,261,3.62,17.5,1.52,'中央コンコース    1F','CENTRAL CONCOURSE     /     TRACKSIDE')
    for x in [177,191]:tube((x,261,4.29),(x,261,5.23),.068)
    for x in (224,232.8):beam((x,258.31,11.02),(x,258.84,11.02),.12,.13,rim)
    sign(228.4,258.84,11.47,10.34,1.18,'スタンド    3F','GRANDSTAND   /   GOURMET STREET')
    for x in [161,247]:
        sign(x,264.32,4.45,7.82,.97,'パドック    2F','PADDOCK    /    MAIN GATE',(0,-1),solid=True)
        for k in [-1,1]:box(x+k*3.82,264.32,2.08,.16,.23,4.16,teal,2)
        sign(x,281,8.7,6.3,1.05,'中央コンコース','1F    /    TRACKSIDE',solid=True)
        for j in [-1,1]:
            box(x+j*3.04,281,6.9,.13,.13,2.70,teal,2)
    # Free-standing counters, awnings, deep reveals, displays, timber benches.
    section('04 Concourse | public hall')
    for i,x in enumerate([185,202,214]):
        box(x,261.25,7.1,10.5,.49,3.1,(0x566a69,7),2)
        box(x,262.65,8.76,10.81,3.34,.26,teal,2)
        box(x,263.65,6.04,9.85,.81,.98,wood,2)
        box(x,263.65,6.57,10.14,.94,.08,con,2)
        for s in [-1,1]:box(x+s*5.07,263,7.13,.19,2.42,3.16,teak,2)
        for k in [-3,0,3]:
            box(x+k,261.57,7.54,2.85,.21,1.15,ink)
            for j in range(4):box(x+k-.2,261.68,7.84-j*.21,2.23-abs(j-k)*.12,.045,.042,light)
            box(x+k,263.76,6.84,.53,.28,.43,dark,2)
            box(x+k,263.918,6.88,.41,.04,.25,glass)
            box(x+k,263.31,8.58,2.54,.23,.1,lit)
        sign(x,264.37,8.64,10.55,.91,['ご案内','カフェ','ドリンク'][i],['INFORMATION','CAFE','REFRESHMENTS'][i],col=ink)
    for n in [288,298,310,320]:
        for u in [156.35,251.65]:
            for s in [-1,1]:box(u,n+s*1.13,5.75,.64,.09,.4,dark,2)
            for j in range(5):box(u+(j-2)*.118,n,5.99,.105,3,.082,wood,2)
            for j in range(3):box(u+(-.28 if u<200 else .28),n,6.18+j*.134,.068,3,.113,teak,2)
            for s in [-1,1]:box(u+(-.28 if u<200 else .28),n+s*1.13,6.24,.067,.088,.51,dark,2)
    # Two accessible grades joined by actual landings, outside the east stairs.
    for k in range(2):
        x=261+5*k
        a,b=(268,308) if k==0 else (308,268)
        low=2.775*k;high=low+2.775
        pts=[(x-2,a,low),(x+2,a,low),(x+2,b,high),(x-2,b,high)]
        if b<a:pts.reverse()
        top=[T(p) for p in pts];prism([p-Z*.32 for p in top],top,tile,1,con)
        for s in [-1,1]:
            guard((x+s*1.97,a,low),(x+s*1.97,b,high))
            for j in range(1,6):
                n=a+(b-a)*j/5;h=low+2.775*j/5
                if h>.45:column(x+s*1.75,n,-.08,h-.31,.33)
    deck(259,268,308,313,2.775)
    guard((259,313,2.775),(268,313,2.775))
    for x in [259,268]:
        guard((x,308,2.775),(x,313,2.775))
        column(x,312.7,0,2.4)
    deck(254,268,260,268);deck(254,258.7,268,289)
    for a,b in [((254,260),(268,260)),((268,260),(268,268)),((254,260),(254,278)),((258.7,268),(258.7,289)),((258.7,289),(254,289)),((258.7,268),(264,268))]:
        guard((*a,5.55),(*b,5.55))
    for x in [254.45,267.5]:
        for n in [261,267.5]:column(x,n,0,5.18)
    for n in [275,283.5,288]:column(258,n,0,5.17)


crowns=[]
def gardens():
    stands={}
    section('05 Garden | planted courts')
    for x in [91,120,135,280,295,310]:
        stands[x]=[]
        crowns.clear()
        for n in (283,314,334):
            w=9 if n!=334 else 11
            box(x,n,.205,w,4.7,.41,(0x878e82,7),2)
            box(x,n,.417,w-.4,4.3,.081,(0x514936,6),2)
            for s in [-1,1]:box(x,n+s*2.32,.467,w,.33,.16,teak,2)
            for j in [-1,1]:
                px=x+j*2.62;h=rng.uniform(5.5,8.2)
                tube((px,n,.36),(px,n,h*.79),.33,(0x635747,10),2)
                for k in range(8):
                    a=k*2.4;f=1 if k>0 else 0
                    end=(px+cos(a)*1.38*f,n+sin(a)*1.38*f,h*(1 if k==0 else rng.uniform(.56,.96)))
                    tube((px,n,h*.31),end,.122,(0x655948,10))
                    crown(*end,rng.uniform(1.23,1.92),[0x476e41,0x42683c,0x527b44,0x58764b][k%4])
        stands[x]=crowns.copy()
    for x in stands:
        section('05 Garden | underplanting %d'%x,115)
        crowns.clear()
        for n in (283,314,334):
            for j in range(23):
                px=x+rng.uniform(-3.9,3.9);pz=n+rng.uniform(-1.9,1.9)
                crown(px,pz,.6,.49,0x4e7035 if j%2 else 0x738642)
                for k in range(5):
                    cx=px+rng.uniform(-.36,.36);cz=pz+rng.uniform(-.32,.32);h=rng.uniform(.91,1.19)
                    tube((cx,cz,.6),(cx,cz,h),.012,(0x587032,4),0,4)
                    c=([0xeac4ad,0xedddd4,0xce899c,0xe4b674][(j//6)%4],0)
                    center=frame(cx,cz,h)
                    for l in range(5):
                        a=l*1.256637+j*.7
                        d=V((cos(a),sin(a),.48+rng.uniform(-.27,.33)))
                        p=center+d*.035;t=V((-d.y,d.x,0))*.022
                        mesh([center,p+t,center+d*.058,p-t],[(0,1,2),(0,2,3)],c)
                    tube((cx,cz,h-.005),(cx,cz,h+.011),.023,(0xd9a03c,0),0,5)
        section('05 Garden | folded leaves %d'%x,58)
        for plant in stands[x]+crowns:leafwork(*plant)
def crown(x,y,h,w,rgb):
    pts=[frame(x,y,h-w*.77)];ix=[];cc=[]
    for j in range(3):
        for k in range(8):
            a=k*pi*.25+j*.36;r=w*[.64,1,.7][j]*rng.uniform(.82,1.16)
            pts.append(frame(x+r*cos(a),y+r*sin(a),h+w*((j-1)*.53+rng.uniform(-.14,.15))))
    pts.append(frame(x,y,h+.92*w))
    for k in range(8):
        l=(k+1)%8
        ix.extend([(0,l+1,k+1),(25,k+17,l+17)])
        for i in [1,9]:ix.append((i+k,i+l,i+l+8,i+k+8))
    # Smooth the large shade masses, then grow folded leaves from actual
    # faces. Each clump shares its attachment points with its near LOD.
    # Bind the infield leaves to the same diagonal that leafwork samples.
    # Blender is free to split a warped quad on the opposite diagonal.
    surface=ix
    if chunk.startswith('06 Infield'):
        surface=[tri for f in ix for tri in ([f] if len(f)==3 else [f[:3],(f[0],f[2],f[3])])]
    mesh(pts,surface,(rgb,18))
    crowns.append((pts,ix,w))
def leafwork(pts,ix,width):
    colors=[0x5c873e,0x67894a,0x83a358,0x436f33,0x4d7d3c] if width>1 else [0x647f38,0x486830,0x94ae4e,0x8f9e44,0x668038]
    center=(pts[0]+pts[-1])*.5
    for _ in range(112 if width>1 else 20):
        f=rng.choice(ix)
        a,b,c=pts[f[0]],pts[f[1]],pts[f[2]]
        if len(f)==4 and rng.random()>.5:b,c=c,pts[f[3]]
        u,v=rng.random(),rng.random()
        if u+v>1:u,v=1-u,1-v
        p=a+(b-a)*u+(c-a)*v
        normal=(p-center).normalized()
        theta=rng.uniform(0,6.283)
        ray=V((cos(theta),sin(theta),rng.uniform(-1.0,1.3)))
        d=(normal*.86+ray).normalized()
        t=d.cross(Z).normalized()
        size=rng.uniform(.085,.211) if width>1 else rng.uniform(.044,.112)
        p-=normal*.014;q=p+d*size*.46
        mesh([p,q+t*size*.29,p+d*size-Z*size*.17,q-t*size*.29,q+Z*size*.105],
             [(0,1,4),(4,1,2),(4,2,3),(4,3,0)],(rng.choice(colors),19))
def district(data):
    section('06 Hyogo | terrain',worldFrame=True)
    xx,zz=data['x'],data['z']
    pts=[(x,z,data['y'][j][i]) for j,z in enumerate(zz) for i,x in enumerate(xx)]
    ix=[];co=[];nx=len(xx)
    for j,z in enumerate(zz[:-1]):
        for i,x in enumerate(xx[:-1]):
            if 500<=x<682 and 362<=z<394:continue
            k=j*nx+i
            h=pts[k][2]
            ix.append((k,k+1,k+nx+1,k+nx))
            co.append((0x577350 if h>75 else 0x697c57 if h>28 else 0x838779 if h>1 else 0x778064,13))
    mesh(pts,ix,co)
    v=data['rim']
    for a,b in zip(v,v[1:]):
        mesh([a,b,(*b[:2],-7),(*a[:2],-7)],[(0,1,2,3)],(0x6e7365,7))
    # Spatial batches. Actual OSM footprint locations; fallback roof heights
    # are explicitly estimates. All landscape here is background only.
    batches={}
    for p,b,t,tag,known in data['buildings']:
        x,z=p[0];batches.setdefault((int(x//480),int(z//480)),[]).append((p,b,t,tag,known))
    for cell,cluster in sorted(batches.items()):
        section('07 Takarazuka | %d %d'%cell,2650,True)
        for p,b,t,tag,known in cluster:
            col=[0xaaa89e,0xb2ada4,0xababb0,0x9c9486,0xb6aaa1,0xb3b6b4,0x969996][tag%7]
            roof=[0x706f6f,0x596363,0x6c7277,0x8b7870,0x777a79,0x667078][tag%6]
            polygon(p,b,t,(roof,14),0,(col,15))
            if len(p)==4 and max(math.dist(p[0],p[1]),math.dist(p[1],p[2]))<21 and tag%4:
                a,b,c,d=[V((*v,t)) for v in p]
                if (a-b).length>(b-c).length:a,b,c,d=b,c,d,a
                a1=(a+b)*.5+Z*1.54;b1=(d+c)*.5+Z*1.54
                mesh([a,b,c,d,a1,b1],[(0,1,4),(1,2,5,4),(2,3,5),(3,0,4,5)],(roof,14))
    section('08 Rivers | roads and rail',2800,True)
    for p,w,k in data['roads']:
        color=[(0x51595b,16),(0x69675e,3),(0x607f84,17)][k]
        verts=[];idx=[]
        for j,a in enumerate(p):
            v=V(p[min(j+1,len(p)-1)])-V(p[max(j-1,0)])
            side=V((-v.y,v.x,0)).normalized()*w*.5
            verts.extend([V(a)-side,V(a)+side])
            if j:idx.append((j*2-2,j*2,j*2+1,j*2-1))
        mesh(verts,idx,color)
    section('09 Survey | centre lines',worldFrame=True)
    # Curves only in Blender; they are never elevated paint on live racing surfaces.
    coll=bpy.data.collections.new('09 Survey | alignment guides');bpy.context.scene.collection.children.link(coll)
    for key,p in data['profiles'].items():
        cv=bpy.data.curves.new(key.upper(),'CURVE');cv.dimensions='3D';cv.bevel_depth=.32;cv.bevel_resolution=1
        spl=cv.splines.new('POLY');spl.points.add(len(p)-1)
        for pt,v in zip(spl.points,p):pt.co=(*v,1)
        spl.use_cyclic_u=True
        cv.materials.append(mat(({'inner':0xf6b646,'outer':0x36eeb7,'dirt':0xef8061}[key],0)))
        ob=bpy.data.objects.new(key+' | edge + 5m',cv);coll.objects.link(ob)
def export():
    # Interleaved vertex streams fed to Unity Mesh.SetVertexBufferData. Split
    # per polygon rather than per triangle. Face domain keeps seam normals.
    objs=sorted((o for o in bpy.context.scene.objects if o.type=='MESH' and o.get('Hanshin')),key=lambda o:o.name)
    total=0;nv=0;counts=[0,0,0]
    with gzip.GzipFile(str(binary),'wb',compresslevel=4,mtime=0) as f:
        f.write(struct.pack('<4si',b'HNG2',len(objs)))
        for o in objs:
            me=o.data;me.calc_loop_triangles()
            n=len(me.loops);tri=len(me.loop_triangles)
            def get(col,attr,d=1,t='i'):
                a=np.empty(len(col)*d,dtype=t);col.foreach_get(attr,a)
                return a.reshape(-1,d) if d>1 else a
            idx=get(me.loops,'vertex_index');v=get(me.vertices,'co',3,'f')
            rot=np.array(o.matrix_world,dtype='f')
            v=v@rot[:3,:3].T+rot[:3,3]
            fidx=np.repeat(np.arange(len(me.polygons)),get(me.polygons,'loop_total'))
            norm=get(me.polygons,'normal',3,'f')@np.linalg.inv(rot[:3,:3])
            norm/=np.maximum(np.linalg.norm(norm,axis=1,keepdims=True),1e-10)
            paint=np.array([[m['rgb']>>16,(m['rgb']>>8)&255,m['rgb']&255,m['kind']] for m in me.materials],dtype='u1')
            rgba=paint[get(me.polygons,'material_index')[fidx]]
            vb=np.empty((n,28),dtype='u1')
            vb[:,:12]=np.ascontiguousarray(v[idx][:,[0,2,1]]).view('u1')
            normals=norm[fidx]
            hedge=o.name.startswith(("08 Hedge | Low ","08 Hedge | Tall "))
            if o.name.startswith("05 Garden") or hedge:
                mask=rgba[:,3]==(32 if hedge else 18)
                if hedge:
                    # Only soften the living canopy, retaining each leaflet's
                    # fold and each stem's edges. Never weld nearby plants.
                    mix=np.zeros((len(v),3),dtype=np.float64)
                    np.add.at(mix,idx[mask],rgba[mask,:3])
                    weights=np.bincount(idx[mask],minlength=len(v))
                    mix/=np.maximum(weights,1)[:,None]
                    rgba[mask,:3]=np.rint(mix[idx[mask]]).astype('u1')
                avg=np.zeros_like(v);np.add.at(avg,idx[mask],normals[mask])
                avg/=np.maximum(np.linalg.norm(avg,axis=1,keepdims=True),1e-10)
                normals[mask]=avg[idx[mask]]
            vb[:,12:24]=np.ascontiguousarray(normals[:,[0,2,1]]).view('u1')
            vb[:,24:]=rgba
            ind=get(me.loop_triangles,'loops',3)[:,[0,2,1]].copy()
            flag=get(me.attributes['Surface'].data,'value')[get(me.loop_triangles,'polygon_index')]
            assert np.isfinite(v).all() and set(flag.tolist())<={0,1,2}
            name=o.name.encode('utf-8')
            f.write(struct.pack('<iiiii',len(name),int(o['Distance']),n,tri*3,len(v)));f.write(name)
            f.write(vb.tobytes());f.write(ind.tobytes())
            # Compact collision buffers; no invisible boxes around public circulation.
            for kind in [1,2]:
                ids=idx[ind[flag==kind]]
                used,mapped=np.unique(ids,return_inverse=True)
                f.write(struct.pack('<ii',len(used),ids.size))
                f.write(v[used][:,[0,2,1]].astype('<f4').tobytes());f.write(mapped.astype('<i4').tobytes())
                counts[kind]+=ids.size//3
            total+=tri;nv+=n
    print('HANSHIN_EXPORT',len(objs),'chunks',total,'tri',nv,'split vertices; physics',counts,'gzip',binary.stat().st_size)
if __name__=='__main__' and '--export' not in args:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene=bpy.context.scene
    scene.unit_settings.system='METRIC';scene.unit_settings.scale_length=1
    scene['District']='OpenStreetMap contributors, ODbL; Geospatial Information Authority of Japan DEM, processed'
    scene['Scope']='Nigawa and parade ring layers. Original Unity viewer supplies the linked track, main stand and terrace.'
    jp=bpy.data.fonts.load('C:/Windows/Fonts/YuGothB.ttc');latin=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf')
    stairs_and_subway();bridge();galleries();lobby();plaza();gardens()
    interiors=Path(__file__).with_name('HanshinInteriors.py')
    exec(compile(interiors.read_text(encoding='utf-8-sig'),str(interiors),'exec'),globals())
    wings=Path(__file__).with_name('HanshinWings.py')
    exec(compile(wings.read_text(encoding='utf-8-sig'),str(wings),'exec'),globals())
    build_interiors()
    front=Path(__file__).with_name('HanshinForecourt.py')
    exec(compile(front.read_text(encoding='utf-8-sig'),str(front),'exec'),globals())
    build_front()
    vision=Path(__file__).with_name('HanshinVision.py')
    exec(compile(vision.read_text(encoding='utf-8-sig'),str(vision),'exec'),globals())
    build_vision(json.loads((blendfile.parent/'Grove.json').read_text()))
    spec=blendfile.parent/'Infield.json'
    if spec.exists():
        infield=Path(__file__).with_name('HanshinInfield.py')
        exec(compile(infield.read_text(encoding='utf-8-sig'),str(infield),'exec'),globals())
        build_infield(json.loads(spec.read_text()))
    district(json.loads(datafile.read_text()));flush()
    # Directional survey bookmarks for inspection. No external file links.
    for name,eye,target in [('Paddock',(176,324,7.12),(209,299,6.5)),('Gate',(161,380,7.2),(161,354,8.2)),('Gallery',(225,274,7.2),(183,298,6.4)),('Aerial',(406,674,375),(106,156,0)),
                            ('Media',(160.1,261.4,1.67),(165,255.71,1.86)),('Services',(178.32,257.52,7.18),(174.88,246,7.04)),
                            ('Gourmet',(131.6,240.28,10.86),(137.62,247.27,11.11)),('Stairs',(232.57,240.51,9.98),(234.71,248.8,10.29)),
                            ('Reserved',(191.4,241.85,16.44),(195.64,249,16.21)),('Fifth',(136.53,252.9,22.01),(140.98,247.91,21.19)),
                            ('Home straight',(208,162,3.33),(166,221,6.75)),
                            ('Winners',(244,175,6.04),(258.7,193.55,1.52)),
                            ('Descent',(168.7,222,.71),(169.12,235,1.05)),
                            ('East Landing',(67.52,242.61,7.19),(71.6,247.95,7.177)),
                            ('West Landing',(310.9,242.08,16.43),(306.6,248.08,16.31)),
                            ('Smart Seats',(55.4,236.96,10.88),(48.9,233,10.29)),
                            ('East food court',(52.51,241.36,7.23),(58.13,247.83,7.19)),
                            ('Rear court',(122,308,5),(97,255,12)),
                            ('East portal',(30,284,2.22),(18,258,4)),
                            ('Turf Vision',(136,132,4),(118.74,85.93,7.96)),
                            ('Groves',(-335,-115,54),(-418,-135,7)),
                            ('Water',(70,104,1.6),(61,110,-.5)),
                            ('Crossing',(96,-56,4),(110,-59,.5)),
                            ('Bamboo',(155,8,1.9),(165,12,.4)),
                            ('Infield',(272,53,52),(253,25,0)),
                            ('Group',(143.03,244.2,27.48),(143.03,250.26,27.15))]:
        cam=bpy.data.cameras.new(name);cam.lens=25;cam.clip_end=14000
        o=bpy.data.objects.new(name,cam);scene.collection.objects.link(o);o.location=xy(*eye);o.rotation_euler=(xy(*target)-o.location).to_track_quat('-Z','Y').to_euler()
        scene.camera=o
    scene.render.resolution_x=2560;scene.render.resolution_y=1440
    scene.render.resolution_percentage=100
    rig=bpy.data.collections.new('COL_Lookdev_Lights')
    scene.collection.children.link(rig)
    for x in [71.06,307.32]:
        for i,h in enumerate([0,5.55,9.26,14.79,20.32,25.85]):
            for j in [-1,1]:
                lamp=bpy.data.lights.new('EV indirect','AREA');lamp.shape='RECTANGLE'
                lamp.size=9.82;lamp.size_y=.22;lamp.energy=264;lamp.color=(1,.867,.703)
                o=bpy.data.objects.new('EV %s %dF %d'%('W' if x>180 else 'E',i+1,j),lamp)
                o.location=xy(x,246.06+j*1.607,h+(2.8 if i==1 else 3.25))
                rig.objects.link(o)
    sun=bpy.data.lights.new('Sun','SUN');sun.energy=2.7
    obj=bpy.data.objects.new('Sun',sun);scene.collection.objects.link(obj);obj.rotation_euler=(.42,-.6,.7)
    for area in bpy.context.screen.areas:
        if area.type=='VIEW_3D':
            space=area.spaces.active;space.clip_end=20000;space.clip_start=.05
            space.region_3d.view_location=xy(204,304,9);space.region_3d.view_distance=158
            space.shading.color_type='MATERIAL';space.shading.show_cavity=True
    bpy.context.preferences.filepaths.save_version=0
    bpy.ops.wm.save_as_mainfile(filepath=str(blendfile),compress=True)
    bpy.ops.wm.open_mainfile(filepath=str(blendfile))
if __name__=='__main__':export()
