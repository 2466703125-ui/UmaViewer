"""Infield links. Run Blender 5.2 in background with -- QA_FOLDER.
Sill measurements and derived connections are separated in INFIELD_LINKS.md.
"""
import struct, random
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
    blend=qa/(name+'-Links.blend')
    scene=bpy.context.scene
    scene.unit_settings.system='METRIC'
    scene.render.resolution_x=2560;scene.render.resolution_y=1440;scene.render.resolution_percentage=100
    scene['Route']=name+' | infield passages and grade changes. Interior alignment inferred.'
    g={'__name__':'link_author','crowns':[]}
    def load(file):
        path=tools/file
        g['__file__']=str(path)
        exec(compile(path.read_text(encoding='utf-8-sig'),str(path),'exec'),g)
    load('HanshinBlender.py')
    g.update(jp=bpy.data.fonts.load('C:/Windows/Fonts/YuGothB.ttc'),
             latin=bpy.data.fonts.load('C:/Windows/Fonts/arialbd.ttf'),
             binary=resources/(name+'Links.bytes'))
    if tokyo:g['U'],g['N']=cos(pi/90),-sin(pi/90)
    T,box,beam,let,prism,mesh=(g[k] for k in ('T','box','beam','lettering','prism','mesh'))
    def chunk(s,d=0):g['section']('02 '+name+' | Links '+s,d)
    pale=(0xe1dfd3,51); dark=(0x35464b,52); joint=(0x4d5652,52)
    clay=(0xa25745 if tokyo else 0x98513c,53); pad=(0x334748,55)
    tile=(0xbeb9aa,50); alu=(0xa9b4b5,54); brass=(0xce9a53,54)
    jade=(0x11585a if tokyo else 0x1a5947,56); chalk=(0xfffcdd,56)
    ocean=(0x22647b,56); yellow=(0xe1a938,56); lamp=(0xfff4d7,57)
    stone=(0xb8baae,58); ext=(0xd7ccba,59); iron=(0x36534c,60)
    gold=(0xe9b037,60); steel=(0xb7bfbd,61); red=(0xb86250,62)
    routes={}; cover=[]
    def slab(points,h0,h1,colour,flag=0,side=None):
        def ring(h):
            return [T(v+Z*(h if isinstance(h,(float,int)) else h[k])) for k,v in enumerate(points)]
        prism(ring(h0),ring(h1),colour,flag,side)
    def tube(a,b,r,c=alu,solid=2):beam(a,b,r,r,c,solid,8)
    def sign(p,f,w,h,title,caption,col=jade):
        f=V((f[0],f[1],0)).normalized();r=Z.cross(f)
        beam(p-r*w*.5,p+r*w*.5,.072,h,col,2)
        beam(p-r*w*.493+f*.039-Z*h*.419,p+r*w*.493+f*.039-Z*h*.419,.012,h*.038,brass)
        let(title,p+f*.041+Z*(h*.103),f.xy,w*.915,h*.487,chalk)
        let(caption,p+f*.041-Z*(h*.238),f.xy,w*.90,h*.175,lamp)
    def unit(a,b):
        d=b-a;d.z=0;return d.normalized()
    def smooth(points,trim=10):
        # Quadratic bends, bounded end tangents. Height interpolates by the
        # same parameter to carry slopes continuously around each corner.
        p=list(map(V,points));out=[p[0]]
        for a,b,c in zip(p,p[1:],p[2:]):
            delta=(unit(a,b)-unit(b,c)).length
            if delta<.03:out.append(b);continue
            r=min(trim,(a-b).length*.43,(c-b).length*.43)
            u=b+(a-b).normalized()*r;v=b+(c-b).normalized()*r
            m=max(7,ceil(r*1.41))
            for i in range(m+1):
                f=i/m;out.append(u.lerp(b,f).lerp(b.lerp(v,f),f))
        out.append(p[-1])
        return out
    def light(p,d,w):
        for h,k,l,c in ((.03,.242,.03,dark),(.069,.182,.048,alu),(.102,.129,.028,lamp)):
            a=w*(.47 if c==lamp else .5)
            beam(p-d*a-Z*h,p+d*a-Z*h,k,l,c)
    def markers(a,b,r,paint):
        # Ribbed yellow guidance blocks with double raised bars.
        beam(a+Z*.012,b+Z*.012,.302,.018,paint)
        for t in (-.093,-.031,.031,.093):
            beam(a+Z*.023+r*t,b+Z*.023+r*t,.022,.006,paint)
    def railing(p,q,public=True,exterior=False):
        mat=steel if exterior else alu
        base=iron if exterior else jade
        d=q-p; count=ceil(d.length/1.6)
        for i in range(count+1):
            v=p+d*(i/count)
            tube(v,v+Z*.972,.056,base)
            tube(v,v+Z*.103,.12,mat)
            tube(v+Z*.071,v+Z*.086,.132,base,0)
        for y in ([.265,.64,.98] if public else [.5,.92]):
            tube(p+Z*y,q+Z*y,.065 if y>.8 else .039,mat if y>.56 else base)
    def gallery(key,points,w,horse=False,ends=None,roof=3.16,low=None,trim=10,opening=None):
        path=smooth(points,trim);s=[path[0]]
        for a,b in zip(path,path[1:]):
            m=max(1,ceil((b-a).length/2.12))
            s.extend(a.lerp(b,i/m) for i in range(1,m+1))
        edges=[]
        for i,p in enumerate(s):
            d=unit(s[max(0,i-1)],s[min(len(s)-1,i+1)])
            r=Z.cross(d)
            c=roof if low is None else min(roof,low(p)-p.z)
            pair=[p-w*r,p+w*r]
            if ends and i in (0,len(s)-1) and ends[int(i!=0)]:
                pair=sorted(map(V,ends[int(i!=0)]),key=lambda a:r.dot(a-p))
                assert (pair[1]-pair[0]).dot(r)>1.9
            edges.append((pair,d,c))
            assert c>1.88,(key,p,c)
        def at(i,sign,inside,height):
            (a,b),d,c=edges[i]; return (a if sign<0 else b)-Z.cross(d)*sign*inside+Z*height
        # Keep the complete visible straight. Distant underground bays
        # behind other parts of the racecourse can be culled independently.
        limit=470 if key=='Garden arcade' else 350
        chunk(key+' shell',limit)
        dist=0;nxt=1.8;bay=0
        for i,(p,q) in enumerate(zip(s,s[1:])):
            (a,b),d,h=edges[i];(u,v),e,k=edges[i+1]
            left=Z.cross(d);side=Z.cross(e)
            if i%24==23:chunk(key+' bay '+str(i),limit)
            slab([a,u,v,b],-.135,0,clay if horse else tile,4)
            slab([a-left*.15,u-side*.15,v+side*.15,b+left*.15],[h,k,k,h],[h+.115,k+.115,k+.115,h+.115],pale,2)
            cover.append((p,q,max((b-a).length,(v-u).length)*.5,(p.z+h+q.z+k)*.5))
            length=(q-p).length;lit=nxt<=dist+length
            if lit:bay+=1
            for j in (-1,1):
                if opening and j==opening[0] and abs((p.x+q.x)*.5-opening[1])<opening[2]:continue
                def member(t,y,m,n,colour,solid=0,sides=4):
                    beam(at(i,j,t,y),at(i+1,j,t,y),m,n,colour,solid,sides)
                l=[at(i,j,-.155,0),at(i+1,j,-.155,0),at(i+1,j,0,0),at(i,j,0,0)]
                if j>0:l.reverse()
                slab(l,-.135,[h,k,k,h],pale,2)
                member(.015,.105,.047,.207,joint,2)
                member(.134,.007,.154,.012,dark)
                member(.15,.014,.021,.007,alu)
                member(.096,.014,.016,.007,alu)
                member(.028,.65,.067,1.08,pad if horse else (0x718c88,51),2)
                member(.018,1.231,.055,.123,jade if horse else ocean)
                member(.024,1.316,.052,.023,brass)
                member(.09,.923,.073,.073,alu,2,8)
                beam(at(i,j,.065,.901),at(i,j,0,.81),.035,.042,alu)
                if min(h,k)>2.25:
                    for off,dep,th,col in ((.17,.083,.174,dark),(.22,.128,.047,alu),(.28,.085,.035,brass)):
                        beam(at(i,j,off,h-dep),at(i+1,j,off,k-dep),th,.061,col)
                if lit:
                    beam(at(i,j,.012,1.34),at(i,j,.012,h),.024,.024,alu)
                    if h>2.62 and bay%3==1:
                        # Framed, two-colour landscape relief. Alternating
                        # Japanese ridgelines and rail motifs between joints.
                        mid=at(i,j,.026,1.91)
                        depth=-left*j
                        if (p-q).length>1.23 and d.dot(e)>.9998 and 1<i<len(s)-3:
                            mid+=d*.84
                            beam(mid-d*.775,mid+d*.775,.038,.814,dark)
                            face=mid+depth*.024
                            beam(face-d*.746,face+d*.746,.016,.754,(0xabc6c9,56))
                            for m,(col,bias) in enumerate([((0x789ba1,56),0),((0x466e68,56),-.117),((0x254c43,56),-.193)]):
                                xs=[face+depth*(.011+m*.003)+d*(t/12-1)*.744 for t in range(25)]
                                ys=[bias+.067*sin(t*.59+bay)+.047*sin(t*1.02+m)+(max(0.,.248-abs(t-9-m*3)*.061) if m==0 else 0) for t in range(25)]
                                for t in range(24):
                                    quad=[xs[t]-Z*.37,xs[t+1]-Z*.37,xs[t+1]+Z*ys[t+1],xs[t]+Z*ys[t]]
                                    if j<0:quad.reverse()
                                    mesh([T(vv) for vv in quad],[(0,1,2,3)],col)
            if not horse:markers(p,q,left,yellow)
            if lit:
                f=(nxt-dist)/length;centre=p.lerp(q,f)+Z*(h+(k-h)*f)
                light(centre,left,min(1.86,w*1.27))
                if bay%2 and min(h,k)>2.39:
                    beam(p+Z*(h-.042)-left*(p-a).length,p+Z*(h-.042)+left*(p-b).length,.124,.078,stone)
                nxt+=4.6
            dist+=length
        return path

    def entry(key,rows,top,horse,title,sub,roof=None):
        # Ordered sections, portal first. Deck() removes precisely these
        # triangles from the live view. The two sides can have different
        # elevations, notably at the twisted exit on the backstretch.
        chunk(key+' mouth')
        edges=[(V((u,v,h)),V((x,y,e[0] if e else h))) for u,v,x,y,h,*e in rows]
        # Where the side wall falls away, split at the actual height of
        # each finish. A shallow end cannot suppress an entire long bay.
        def height(p):return top if not callable(top) else top(p)
        raw=edges;edges=[raw[0]]
        for (a,b),(u,v) in zip(raw,raw[1:]):
            d0=height(a)-a.z;d1=height(u)-u.z
            if abs(d0-d1)>.01:
                for t in sorted((d0-h)/(d0-d1) for h in [1.31,1.1,.98,.52,.17,.082] if min(d0,d1)+.025<h<max(d0,d1)-.025):
                    edges.append((a.lerp(u,t),b.lerp(v,t)))
            edges.append((u,v))
        pts=[(a+b)*.5 for a,b in edges]
        f=unit(pts[0],pts[1]);r=Z.cross(f)
        if (edges[0][1]-edges[0][0]).dot(r)<0:edges=[(b,a) for a,b in edges]
        width=(edges[0][1]-edges[0][0]).length
        p=pts[0];sill=height(p)
        lintel=min(sill-.08,p.z+3.18)
        if lintel-p.z>2.57:
            h=min(.669,lintel-p.z-2.21)
            pos=p+Z*(lintel-p.z-h*.5)+f*.16
            sign(pos,f,min(3.75,width-.28),h,title,sub)
            # Readable from both travel directions. The painted back face
            # sits on the actual board, away from its suspension brackets.
            nf=(-f).xy
            let('本馬場方面' if horse and 'DIRT' in sub else '出口',pos-f*.042+Z*(h*.092),nf,2.52,h*.437,chalk)
            let(sub if horse else 'EXIT    /    '+sub,pos-f*.042-Z*(h*.245),nf,min(3.1,width-.46),h*.164,lamp)
            beam(pos-f*.043-r*1.358-Z*h*.423,pos-f*.043+r*1.358-Z*h*.423,.013,h*.042,brass)
        else:
            b=edges[0][1]
            sign(b+Z*1.591+f*1.485-r*.117,-r,2.38,.421,title,sub)
        # Continuous steel frame carries the header and its slim luminaire.
        if sill-lintel>.095:
            q=p+Z*(sill-p.z)
            beam(q-r*width*.5-Z*((sill-lintel)*.5),q+r*width*.5-Z*((sill-lintel)*.5),.218,sill-lintel+.023,stone,2)
        edge1,edge2=edges[0]
        pt=edge1.copy();qt=edge2.copy();pt.z=qt.z=lintel
        beam(pt,qt,.226,.124,iron,2)
        beam(pt+f*.114,qt+f*.114,.046,.061,brass)
        if lintel-p.z>2.57:
            for j in (-1,1):
                pt=p+f*.153+r*j*min(1.286,width*.368)
                pt.z=lintel
                beam(pt-Z*.08,pt+Z*.089,.061,.061,steel)
        for i,(pair,other) in enumerate(zip(edges,edges[1:])):
            a,b=pair;u,v=other
            # Bilinear road surface. Carry the guide ribs through bends by
            # interpolating their two edges on the same section as the floor.
            count=max(1,ceil(max((u-a).length,(v-b).length)/1.33))
            def row(t):
                l=a.lerp(u,t);rgt=b.lerp(v,t);c=(l+rgt)*.5
                side=(rgt-l).normalized()
                return [l,c-side*.156,c+side*.156,rgt]
            for k in range(count):
                one=row(k/count);two=row((k+1)/count)
                for m in range(3):
                    band=m==1 and not horse
                    quad=[one[m],two[m],two[m+1],one[m+1]]
                    slab(quad,-.085,0,gold if band else red if horse else ext,4)
                    if band:
                        for off in (.16,.385,.615,.84):
                            rib=[one[1].lerp(one[2],off-.037),two[1].lerp(two[2],off-.037),
                                 two[1].lerp(two[2],off+.037),one[1].lerp(one[2],off+.037)]
                            slab(rib,.001,.009,gold)
            for j,(p,q,o,t) in enumerate(((a,u,b,v),(b,v,a,u))):
                inside=unit(p,o);otherSide=unit(q,t)
                end1=height(p)-p.z-.028;end2=height(q)-q.z-.028
                # Wall surfaces follow both changing datum lines. Longitudinal
                # grates, coping and pads have separate, readable silhouettes.
                def liner(lo,hi,off,depth,col,flag):
                    x=[p+inside*off,q+otherSide*off,q+otherSide*(off+depth),p+inside*(off+depth)]
                    top1=min(end1,hi);top2=min(end2,hi)
                    if min(top1,top2)<=lo+.008:return
                    if j:x.reverse()
                    slab(x,lo,[top1,top2,top2,top1],col,flag)
                liner(-.019,9,.007,.047,stone,2)
                liner(.025,.239,.055,.016,joint,0)
                liner(.108,1.024,.052,.048,pad if horse else (0x718983,58),2)
                liner(1.036,1.208,.055,.035,jade,0)
                liner(1.222,1.255,.055,.033,brass,0)
                def member(off,h,m,n,c,solid=0,num=4):
                    beam(p+inside*off+Z*h,q+otherSide*off+Z*h,m,n,c,solid,num)
                member(.167,.027,.156,.016,joint)
                member(.291,.026,.036,.01,chalk)
                m=ceil((q-p).length*6.8)
                for k in range(m):
                    pos=p.lerp(q,(k+.5)/m)+Z*.037
                    beam(pos+inside*.104,pos+inside*.229,.026,.009,alu)
                if min(end1,end2)>.924:
                    member(.155,.88,.066,.066,alu,2,8)
                    for k in range(ceil(m/11)):
                        pos=p.lerp(q,k/ceil(m/11))
                        beam(pos+inside*.067+Z*.768,pos+inside*.155+Z*.872,.043,.045,alu)
                        if k%2==0 and height(pos)-pos.z>1.28:
                            beam(pos+inside*.056+Z*1.26,pos+inside*.056+Z*(height(pos)-pos.z-.044),.022,.021,joint)
                            beam(pos+inside*.113+Z*.44,pos+inside*.113+Z*.653,.063,.053,lamp)
                if i==0:
                    tube(p+inside*.1,p+inside*.1+Z*end1,.21,jade,2)
                    for t in (.18,.82,1.26):
                        tube(p+inside*.1+Z*t,p+inside*.1+Z*(t+.062),.22,brass,0)
                if min(end1,end2)>.016:
                    beam(p+inside*.037+Z*end1,q+otherSide*.037+Z*end2,.155,.072,pale)
            if roof is not None:
                cover.append((pts[i],pts[i+1],width*.5,roof))
                for k in range(2):
                    mid=pts[i].lerp(pts[i+1],(k+.4)/2);mid.z=roof
                    for t in (-.28,.28):light(mid+r*(t*width),f,1.42)
                for t in (-.319,.319):
                    y=pts[i]+r*(width*t);z=pts[i+1]+r*(width*t);y.z=z.z=roof-.049
                    beam(y,z,.113,.082,dark)
        return [(a+b)*.5 for a,b in raw]
    def ends(row):
        a,b,c,d,h,*e=row
        return [(a,b,h),(c,d,e[0] if e else h)]
    def junctions(p,d,title,sub,back=None):
        pos=V(p);f=V((*d,0));r=Z.cross(f)
        sign(pos,d,2.78,.501,title,sub)
        if back:
            label,caption,height=back
            let(label,pos-f*.046+Z*.052,(-f).xy,2.54,.23,chalk)
            let(caption,pos-f*.046-Z*.121,(-f).xy,2.48,.078,lamp)
            beam(pos-r*1.33-f*.044-Z*.212,pos+r*1.33-f*.044-Z*.212,.014,.022,brass)
            for t in (-1,1):
                start=pos+r*t*1.13+Z*.242
                tube(start,start+Z*height,.052,alu,0)
        else:
            for t in (-1,1):
                start=pos+r*t*1.13
                beam(start-f*.016,start-f*.147,.115,.128,dark,2)
    def garden():
        chunk('Rose court stair and lower garden')
        a=V((-23.187,48.11,-2.041));b=V((-20.626,46.456,-2.041))
        c=V((-21.395,50.846,-3.452));d=V((-18.74,49.147,-3.452))
        low=(c+d)*.5;hi=(a+b)*.5;f=unit(low,hi);r=Z.cross(f)
        for k in range(9):
            t=k/9;u=(k+1)/9
            p,q,v,w=c.lerp(a,t),d.lerp(b,t),d.lerp(b,u),c.lerp(a,u)
            h=w.z+.014
            for vtx in (p,q,v,w):vtx.z=h
            slab([p,w,v,q],-1.5,0,ext,4,stone)
            beam(p+f*.049+Z*.006,q+f*.049+Z*.006,.083,.011,iron)
            beam(p+f*.047+Z*.013,q+f*.047+Z*.013,.027,.008,gold)
        for j,(p,q) in enumerate(((c,a),(d,b))):
            offset=r*(1 if j==0 else -1)
            t=[p-offset*.11,q-offset*.11,q+offset*.11,p+offset*.11]
            if j:t.reverse()
            slab(t,-1.5,.224,stone,2);slab(t,.224,.268,ext,2)
            railing(p+Z*.233,q+Z*.233,True,True)
            for k in range(3):
                pt=p.lerp(q,(k+.5)/3)-offset*.12+Z*.157
                beam(pt-f*.092,pt+f*.092,.039,.039,lamp)
        for p in (low-f*.42,hi+f*.42):
            beam(p-r*1.326+Z*.025,p+r*1.326+Z*.025,.313,.032,gold)
            for k in range(22):
                for j in (-1,0,1):
                    t=p+r*(k-10.5)*.115+f*j*.093
                    tube(t+Z*.041,t+Z*.05,.047,gold,0)
        # Retaining edges are otherwise only a single featureless vertical
        # face. Keep the stair entrance and switchback landing unobstructed.
        west=V((-27.029,50.592,-2.041));east=V((-11.022,40.251,-2.21))
        planters=[]
        for j,(p,q) in enumerate(((west,a),(b,east))):
            face=Z.cross(unit(p,q));offset=face*.049
            x=p+offset;y=q+offset
            depth=1.46
            beam(x-Z*.706,y-Z*.706,.14,depth,stone,2)
            beam(x+Z*.056,y+Z*.056,.286,.133,ext,2)
            beam(x-Z*.164+face*.074,y-Z*.164+face*.074,.032,.129,iron)
            railing(x+Z*.11,y+Z*.11,True,True)
            div=ceil((q-p).length/1.24)
            for k in range(div):
                t=(k+.25)/div
                u=x.lerp(y,t)+face*.075
                beam(u-Z*.233,u-Z*1.27,.027,.026,joint)
            # Narrow flower beds stay inside the grass below the coping.
            u=x.lerp(y,.085)+face*.483;v=x.lerp(y,.91 if j==0 else .48)+face*.483
            u.z=-3.443;v.z=-3.443 if j==0 else -3.076
            beam(u+Z*.128,v+Z*.128,.72,.462,(0x87634a,58),2)
            beam(u+Z*.358,v+Z*.358,.759,.071,ext,2)
            beam(u+Z*.397,v+Z*.397,.654,.029,(0x483928,60))
            for k in range(ceil((u-v).length/.41)):
                t=k/ceil((u-v).length/.41)
                mid=u.lerp(v,t)
                beam(mid+face*.362-Z*.052,mid+face*.362+Z*.327,.016,.019,joint)
            planters.append((u,v,face))
        chunk('Rose garden spring planting',82)
        rng=random.Random(63491)
        for u,v,face in planters:
            length=(v-u).length
            for j in range(ceil(length*8)):
                t=(j+.5)/ceil(length*8)
                center=u.lerp(v,t)+face*rng.uniform(-.18,.18)+Z*.406
                high=center+Z*rng.uniform(.214,.443)
                tube(center,high,.015,(0x50623c,60),0)
                for k in range(18):
                    a0=rng.uniform(0,pi*2);along=V((cos(a0),sin(a0),rng.uniform(.02,1.14))).normalized()
                    side=Z.cross(along).normalized()*rng.uniform(.034,.066)
                    root=center.lerp(high,rng.uniform(.08,.84));tip=root+along*rng.uniform(.114,.233)
                    mid=root.lerp(tip,.5);spine=mid+Z*.027
                    col=(rng.choice((0x384d27,0x475f25,0x648042,0x5b7736,0x789545)),60)
                    mesh([T(x) for x in (root,mid-side,tip,mid+side,spine)],[(0,1,4),(1,2,4),(2,3,4),(3,0,4)],col)
                tone=rng.choice((0xda6861,0xf8a1a6,0xf8d3c1,0xd34c62,0xffe5c7))
                for k in range(10):
                    t=k*pi*.8;along=V((cos(t),sin(t),.46+k*.097))
                    side=Z.cross(along)*.028;tip=high+along*(.082-k*.004)
                    mid=high.lerp(tip,.7)
                    mesh([T(x) for x in (high,mid-side,tip,mid+side)],[(0,1,2,3)],(tone,60))
                tube(high+Z*.034,high+Z*.067,.048,gold,0)
        chunk('West rose slope')
        routes['rose-stairs']=[low-f*2,low,hi,hi+f*1.85]
        # Approach from the rose pergola without closing the through path.
        # End the inner guard before the turning landing. The threshold laps
        # the original retaining wall by 9 cm to avoid a fine gap.
        n0=50.64;n1=53.17;y=(n0+n1)*.5
        def cross(x,h,n=n0):return V((x,n,h)),V((x,n1,h))
        start=cross(-41.13,-3.419);high=cross(-29.48,-2.024);out=cross(-27.15,-2.024)
        line=cross(-43.55,-3.419)
        slab([line[0],start[0],start[1],line[1]],-.063,0,ext,4,stone)
        beam(start[0]+Z*.004,start[1]+Z*.004,.073,.008,iron)
        for k in (-43.21,-42.87,-42.53,-42.19,-41.85,-41.51):
            box(k,53.004,-3.414,.271,.233,.015,gold)
        # Fill the narrow strip between the render face and old retaining wall.
        slab([start[0]-V((0,.242,0)),high[0]-V((0,.118,0)),high[0],start[0]],-1.5,0,stone,2)
        for (p,q),(v,w) in ((start,high),(high,out)):
            slab([p,v,w,q],-1.55,0,ext,4,stone)
            slab([p,v,w,q],-.185,-.126,iron)
            for k in range(1,ceil((p-v).length/.53)):
                t=k/ceil((p-v).length/.53)
                beam(p.lerp(v,t)+Z*.004,q.lerp(w,t)+Z*.004,.013,.009,joint)
        slab([high[0]-V((0,.173,0)),out[0]-V((0,.173,0)),out[0],high[0]],-.083,0,ext,4)
        for a,b in [(start[0],high[0]),(start[1],high[1]),(high[1],out[1]),out]:
            beam(a+Z*.082,b+Z*.082,.142,.164,stone,2)
            railing(a+Z*.147,b+Z*.147,True,True)
        # The accessible face of the cheek wall is solid, the top walkable.
        for a,b in [(start[1],high[1]),(high[1],out[1]),out]:
            m=(b-a).length
            for k in range(ceil(m/.85)):
                p=a.lerp(b,k/ceil(m/.85));q=a.lerp(b,(k+1)/ceil(m/.85))
                beam(p-Z*.795,q-Z*.795,.091,1.55,stone,2)
                if k%3==1:beam(p-Z*.282,q-Z*.282,.111,.048,lamp)
        routes['rose-ramp']=[(-41.97,55.45,-3.477),(-41.97,y,-3.419),(-28.52,y,-2.024),(-28.52,48.06,-2.048)]
        routes['rose-garden']=[(-18.41,55.89,-3.452),(-26,56.14,-3.45),(-33.5,56.4,-3.45)]
        sign(V((-28.47,53.077,-1.34)),(0,-1),1.94,.415,'バラ園   スロープ','ROSE GARDEN   /   SLOPE')

    def fuchu():
        west=[(-211.2,152.425,-211.168,156.952,-3.217),(-226.909,152.345,-226.949,156.677,-3.217),
              (-243.802,151.716,-244.245,155.964,-1.592),(-251.915,151.175,-252.537,155.478,-.729),
              (-260.18,150.128,-261.445,154.673,0,-.091)]
        east=[(-188.32,152.601,-188.23,157.228,-3.217),(-169.175,152.522,-169.117,157.11,-3.217),
              (-148.22,152.434,-148.143,157.11,0)]
        a=entry('Dirt west',west,0,True,'地下馬道   西口','DIRT COURSE   /   WEST')
        b=entry('Dirt east',east,0,True,'地下馬道   東口','DIRT COURSE   /   EAST')
        y=154.83
        c=gallery('Dirt',[a[0],(-201.83,y,-3.217),(-197.67,y,-3.217),b[0]],2.24,True,
                  [ends(west[0]),ends(east[0])],2.91,opening=(1,-199.75,2.08))
        routes['dirt']=a[::-1]+c[1:-1]+b+[(-144,154.78,0)]
        d=gallery('Paddock spur',[(-199.75,157.07,-3.217),(-199.75,186,-5.89),(-181.92,204,-5.89),(-181.92,223.604,-5.135)],2.08,
                  True,[None,[(-184,223.505,-5.27),(-179.84,223.703,-5)]],3.88,lambda p:-.31)
        routes['paddock']=b[::-1]+[(-199.75,y,-3.217)]+d+[(-181.92,225.505,-5.135),(-164,225.505,-4.219)]
        junctions((-199.75,152.683,-1.271),(0,1),'←  東口      西口  →','DIRT COURSE')
        junctions((-199.75,157.37,-.788),(0,-1),'パドック方面','PADDOCK',('ダートコース','DIRT COURSE',.39))
        junctions((-181.92,227.275,-3.15),(0,-1),'←  パドック     本馬場  →','PADDOCK       /       TURF')
        west=[(-164.702,53.85,-164.938,61.904,-3.019),(-159.1,53.931,-159.05,61.959,-2.947),
              (-154.239,53.987,-154.19,62.013,-2.763),(-148.223,54.066,-148.174,62.083,-2.534,-2.529),
              (-142.006,54.15,-141.957,62.156,-2.29),(-134.833,54.205,-134.946,62.238,-2.041)]
        east=[(179.086,91.095,178.904,96.849,-4.454),(183.479,91.181,183.275,96.939,-4.454),
              (201.05,91.522,200.761,97.3,-2.558),(223.015,91.949,222.685,97.753,-.014)]
        a=entry('Garden west',west,1.024,False,'馬場内   西地下通路','INFIELD   /   WEST',1.49)
        b=entry('Garden east',east,-.014,False,'馬場内   東地下通路','INFIELD   /   EAST')
        c=gallery('Garden arcade',[a[0],(-206,57.88,-7.61),(-206,6,-7.71),(-111,6,-7.71),(-107,6,-7.71),
                   (154,6,-7.71),(154,93.97,-5.87),b[0]],2.78,False,
                   [ends(west[0]),ends(east[0])],3.28,lambda p:-.49,opening=(-1,-109,2))
        routes['garden-crossing']=[(-129,58.25,-2.041)]+a[::-1]+c[1:-1]+b
        south=[(-57.322,-88.572,-53.869,-88.547,-5.241),(-57.66,-73.412,-54.354,-73.302,-3.457),
               (-58.008,-61.468,-54.658,-61.305,-1.49)]
        z=entry('South',south,-1.49,False,'南口   地下通路','SOUTH')
        d=gallery('South arcade',[z[0],(-55.59,-105,-6.48),(-109,-105,-7.31),(-109,3.22,-7.71)],2,False,
                  [ends(south[0]),None],3.28)
        routes['south']=z[::-1]+d[1:]+[(-109,6,-7.71)]+[p for p in c if p.x< -110][::-1]+a[1:]
        for x,face,jp,en in [(-185,1,'西口   バラ園','WEST   /   ROSE GARDEN'),(-132,-1,'東口   南口','EAST   /   SOUTH'),
                              (-87,1,'西口   南口','WEST   /   SOUTH'),(20,-1,'東口','EAST'),(119,1,'西口   バラ園','WEST   /   ROSE GARDEN')]:
            junctions((x,6,-4.88),(face,0),jp,en,('馬場内   地下通路','INFIELD',.32))
        junctions((-109,3,-4.88),(0,1),'南口','SOUTH',('東口 ・ 西口','EAST    /    WEST',.29))
        junctions((-109,8.66,-5.79),(0,-1),'←   西口      東口   →','WEST     /     EAST')
        # Reuse the eight surveyed column axes, including the two short
        # legs over the high parapet. There are no extra posts in the lane.
        chunk('West canopy truss')
        # Two measured eave perimeters. Folded soffit, bolted bottom chord,
        # sloped Warren bracing and a continuous gutter replace the blurry
        # stock graphic without deleting the original weather roof.
        eaves=[(-121.92,52.261),(-122.071,63.808),(-166.311,63.223),(-166.159,51.678)]
        underside=[(-122.775,52.963),(-122.909,63.086),(-165.362,62.524),(-165.228,52.401)]
        for j in range(4):
            k=(j+1)%4
            a=V((*eaves[j],2.193));b=V((*eaves[k],2.193))
            c=V((*underside[j],1.49));d=V((*underside[k],1.49))
            outward=unit(a,b).cross(Z);out=outward*.051-Z*.047
            panel=[c+out,d+out,b+out,a+out]
            mesh([T(x) for x in panel],[(0,1,2,3)],(0x2b3e41,60))
            lip=outward*.095
            beam(c+lip-Z*.078,d+lip-Z*.078,.177,.108,steel)
            beam(c+lip-Z*.123,d+lip-Z*.123,.183,.036,iron)
            beam(a+lip-Z*.04,b+lip-Z*.04,.18,.107,steel)
            beam(a+lip+Z*.068,b+lip+Z*.068,.237,.153,iron)
            beam(a+lip+Z*.156,b+lip+Z*.156,.27,.029,brass)
            beam(a+lip+Z*.359,b+lip+Z*.359,.242,.183,iron)
            div=round((a-b).length/1.439)
            for i in range(div):
                x=a.lerp(b,i/div)+lip-Z*.035
                y=a.lerp(b,(i+1)/div)+lip-Z*.035
                foot=c.lerp(d,(i+.5)/div)+lip-Z*.078
                beam(x,foot,.073,.063,steel)
                beam(foot,y,.073,.063,steel)
                beam(x-.071*unit(a,b),x+.071*unit(a,b),.193,.159,jade)
                tube(x+outward*.092,x+outward*.119,.057,brass,0)
        for x,z in [(-123.68,53.23),(-123.799,62.64),(-155.73,53.063)]:
            base=V((x,z,-2.039));head=V((x,z,1.485))
            tube(base,head,.128,steel,2)
            for d in (.45,1.68,3.14):
                tube(base+Z*d,base+Z*(d+.056),.163,iron,0)
                beam(base+Z*d,base+Z*d+V((.46,0,0)),.045,.04,iron)
        for x,n,h in [(-155.155,62.29,.33),(-155.035,53.08,-2.041),(-144.225,62.4,-.71),
                      (-144.095,53.19,-2.041),(-134.555,62.62,-2.041),(-134.425,53.14,-2.041),
                      (-123.115,53.29,-2.041),(-123.245,62.77,-2.041)]:
            p=V((x,n,h))
            tube(p,V((x,n,1.49)),.595,jade,2)
            tube(p,p+Z*.233,.668,steel,2)
            for y in (h+.278,1.154):
                tube(V((x,n,y)),V((x,n,y+.042)),.613,brass,0)
            beam(V((x,n,.662)),V((x,n+(.957 if n<58 else -.957),1.38)),.164,.16,jade,2)
        for x in (-134.49,-123.18):
            box(x,58.015,1.358,.31,9.93,.246,iron,2)
            for n in (55.19,60.865):light(V((x,n,1.237)),V((0,1,0)),1.31)
        for n in (53.49,62.63):
            box(-144.27,n,1.398,43.2,.139,.16,iron)
        for n in (55.45,60.87):
            box(-128.83,n,1.455,11.4,.208,.078,joint)
        for x in (-131.65,-128.83,-126):
            for n in (55.45,60.87):light(V((x,n,1.487)),V((1,0,0)),1.68)
        for i in (-1,1):
            box(-123.18,58.125+i*1.521,1.099,.098,.087,.42,steel)
        sign(V((-123.18,58.125,.594)),(1,0),4.114,.812,'馬場内   西地下通路','INFIELD    /    WEST')
        let('バラ園   芝生広場',(-123.231,58.125,.64),(-1,0),3.66,.36,chalk)
        let('ROSE GARDEN    /    LAWN',(-123.231,58.125,.393),(-1,0),3.77,.115,lamp)
        p=V((-134.833,54.205,-2.041));q=V((-134.946,62.238,-2.041))
        u=V((-122.56,54.205,-2.041));v=V((-122.56,62.238,-2.041))
        slab([p,u,v,q],-.052,.016,ext,4)
        markers((p+q)*.5+Z*.013,(u+v)*.5+Z*.013,V((0,1,0)),gold)
        for n in (54.52,61.91):
            box(-128.724,n,-2.021,12.2,.169,.014,iron)
            box(-128.724,n+.114,-2.021,12.2,.035,.013,brass)
        for x in (-134.53,-122.89):
            for i in range(11):
                box(x,56.316+i*.38,-2.011,.32,.354,.024,gold)
        cover.append(((p+q)*.5,(u+v)*.5,4.4,1.49))
        west=[(347.222,229.193,347.27,232.838,-5.938),(338.778,229.188,338.825,232.848,-4.424),
              (329.363,229.189,329.432,232.848,-2.81),(324.656,229.189,324.735,232.848,-2.007)]
        east=[(364.058,227.374,364.892,231.84,-5.938),(370.268,226.288,371.105,230.832,-5.018),
              (387.774,223.391,388.565,227.877,-2.121)]
        a=entry('East return A',west,-2.007,True,'連絡馬道','EAST   /   A')
        b=entry('East return B',east,-2.122,True,'連絡馬道','EAST   /   B')
        c=gallery('East return',[a[0],(353,231,-5.938),b[0]],1.84,True,[ends(west[0]),ends(east[0])],3.28)
        routes['east-return']=a[::-1]+c[1:-1]+b
        garden()
    def nigawa():
        west=[(-3.942,92.277,-3.935,96.867,-3.576),(-27.549,92.03,-27.721,96.499,-1.181)]
        east=[(14.837,92.473,14.858,97.158,-3.576),(38.684,92.619,38.5,97.42,-1.252)]
        a=entry('Inner west',west,-1.113,True,'地下馬道   西口','INFIELD   /   WEST')
        b=entry('Inner east',east,-1.252,True,'地下馬道   東口','INFIELD   /   EAST')
        c=gallery('Inner',[a[0],(3.3,94.69,-3.576),(7.3,94.69,-3.576),b[0]],2.18,True,
                  [ends(west[0]),ends(east[0])],2.124,opening=(1,5.3,2))
        routes['inner']=a[::-1]+c[1:-1]+b
        west=[(-17.676,183.703,-17.742,187.127,-4.635),(-35.007,183.369,-35.073,186.793,-3.065),
              (-52.338,183.036,-52.404,186.459,-1.495)]
        east=[(16.024,184.352,15.958,187.774,-4.635),(34.74,184.712,34.672,188.135,-3.065),
              (53.456,185.073,53.386,188.495,-1.495)]
        d=entry('Outer west',west,-.927,True,'連絡馬道   西口','HOME STRAIGHT   /   WEST')
        e=entry('Outer east',east,-.927,True,'連絡馬道   東口','HOME STRAIGHT   /   EAST')
        z=gallery('Outer',[d[0],(3.3,185.77,-4.635),(7.3,185.77,-4.635),e[0]],1.75,True,
                  [ends(west[0]),ends(east[0])],3.22,opening=(-1,5.3,2))
        routes['outer']=d[::-1]+z[1:-1]+e
        t=gallery('Horse crossing',[(5.3,96.87,-3.576),(5.3,120,-5.33),(5.3,163,-5.83),(5.3,184.02,-4.635)],
                  2,True,roof=3.22,low=lambda p:-1.452-min(.58,max(0.,(p.y-101)*.018)))
        routes['crossing']=b[::-1]+[(5.3,94.69,-3.576)]+t+[(5.3,185.77,-4.635)]+d
        junctions((5.3,92.613,-2.012),(0,1),'←   東口       西口   →','INFIELD')
        junctions((5.3,187.415,-2.68),(0,-1),'←   西口       東口   →','HOME STRAIGHT')
        junctions((5.3,183.83,-2.1),(0,1),'馬場内','INFIELD',('スタンド側','HOME STRAIGHT',.30))
        west=[(308.696,84.259,303.359,90.199,-3.673),(302.186,81.067,297.23,87.442,-3.645),
              (294.934,78.809,290.673,85.543,-3.21),(287.181,77.423,284.765,84.974,-2.638),
              (275.874,77.024,275.958,84.634,-1.393),(264.567,76.624,267.164,84.377,-.01,-.007)]
        east=[(293.477,205.809,299.435,206.171,-2.597),(292.968,203.044,299.04,201.966,-2.451),
              (291.745,200.285,297.267,197.474,-2.015),(289.901,198.344,293.489,193.381,-1.506),
              (287.559,196.952,289.003,191.402,-.984),(284.238,196.305,284.348,190.645,-.473),
              (272.729,196.083,272.842,190.174,0)]
        a=entry('Infield arcade',west,-.018,False,'馬場内   地下通路','INFIELD    /    HANSHIN')
        b=entry('Stand arcade',east,0,False,'スタンド   地下通路','GRANDSTAND')
        c=gallery('West arcade',[a[0],(322,102,-5.51),(322,220,-5.48),(296.46,220,-3.957),b[0]],
                  2.92,False,[ends(west[0]),ends(east[0])],3.18,lambda p:-.321)
        routes['public']=a[::-1]+c[1:-1]+b
        junctions((322,125,-2.784),(0,1),'馬場内','INFIELD',('スタンド','GRANDSTAND',.41))
        junctions((322,194,-2.773),(0,-1),'スタンド','GRANDSTAND',('馬場内','INFIELD',.41))
        west=[(-368.627,5.695,-368.711,11.572,-3.387),(-358.322,5.797,-360.055,12.054,-2.205,-2.353),(-344.304,5.937,-344.451,12.923,-.54,-.569)]
        east=[(-155.123,-30.46,-151.178,-26.355,-3.34),(-152.867,-32.003,-148.565,-28.362,-2.806,-2.909),
              (-143.09,-49.401,-137.687,-47.673,-1.738,-1.42)]
        mid=[(-256.929,-9.976,-251.767,-7.452,-3.141),(-260.208,-2.331,-255.113,.08,-2.051),
             (-261.367,6.184,-255.905,7.931,-1.499)]
        a=entry('West paddock',west,-.2,True,'馬場内   連絡通路','WEST')
        b=entry('East paddock',east,-.665,True,'馬場内   連絡通路','EAST')
        z=entry('Middle paddock',mid,-.843,True,'馬場内   連絡通路','INFIELD')
        c=gallery('Backstretch',[a[0],(-384,8.63,-5.27),(-384,-65,-6.4),(-302,-65,-8.91),(-232.2,-65,-8.91),(-228.2,-65,-8.91),
                  (-190,-65,-5.95),(-163,-18.76,-4.688),b[0]],2.27,True,[ends(west[0]),ends(east[0])],
                  3.23,lambda p:-.94 if p.x> -180 else -.61,opening=(1,-230.2,2))
        t=gallery('Infield spur',[(-230.2,-62.73,-8.91),(-230.2,-41,-6.51),(-250.02,-17.56,-4.23),z[0]],2,True,
                  [None,ends(mid[0])],3.17,lambda p:-.927)
        routes['backstretch']=a[::-1]+c[1:-1]+b
        routes['back-spur']=z[::-1]+t[::-1][1:]+[(-230.2,-65,-8.91)]+[p for p in c if p.x> -229]+b[1:]
        junctions((-230.2,-67.154,-7.06),(0,1),'←   東口       西口   →','BACKSTRETCH')
    if tokyo:fuchu()
    else:nigawa()
    with (qa/(name+'-links.csv')).open('w',newline='') as fp:
        w=csv.writer(fp);w.writerow(['run','x','y','z'])
        for key,path in routes.items():
            for p in path:
                x,z,y=T(p);w.writerow([key,round(x,5),round(y,5),round(z,5)])
    # Segment bounds in field coordinates for the existing shelter maps.
    with (resources/(name+'LinkCover.bytes')).open('wb') as fp:
        for a,b,r,h in cover:fp.write(struct.pack('<6f',a.x,a.y,b.x,b.y,r,h))
    g['flush']()
    bpy.ops.wm.save_as_mainfile(filepath=str(blend),compress=True)
    bpy.ops.wm.open_mainfile(filepath=str(blend))
    assert all(o.data.attributes.get('Surface') for o in bpy.context.scene.objects if o.type=='MESH')
    g['export']()
    print('LINKS_REOPENED',name,len(bpy.context.scene.objects))
for venue in (True,False):build(venue)
