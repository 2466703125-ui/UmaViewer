"""Kyoto's park and steeplechase. Loaded by the common metric Blender writer.

Self-contained geometry, no new shaders or embedded third party media. Each
ground frame is fitted to the local Kyoto survey. Local s points along
travel, t is its left-handed Unity XZ perpendicular (-dz,dx). Blender
coordinates are always (world X, world Z, height).
"""

def kyoto_at(reference):
    x,z,dx,dz,y,du,dv=reference
    return lambda s,t,h:V((x+dx*s-dz*t,z+dz*s+dx*t,y+h+du*s+dv*t))


def kyoto_hurdle(item):
    global frame
    num=item['id']
    H,D,pack=item['profile']
    span=item['half']
    orient=kyoto_at(item['frame'])

    def layer(label,limit=0):
        global frame
        section('06 Infield | Kyoto hurdle %02d %s'%(num,label),limit,True)
        frame=orient

    def bank(low,high,w0,w1,col,mode=0,x0=0.,x1=0.,half=None):
        def course_ring(w,h,x):
            return [orient(x+a*w*.5,b*(span if half is None else half),h)
                    for a,b in ((-1.,-1.),(1.,-1.),(1.,1.),(-1.,1.))]
        prism(course_ring(w0,low,x0),course_ring(w1,high,x1),col,mode)

    water=num==2
    cane=num==5
    body=1. if water else D
    sill=.51 if water else .56 if cane else .62
    layer('water' if water else 'bamboo' if cane else 'brush')
    toe=(0x4c4b34,10)
    face=(0x8c784b if cane else 0x718334,26)
    crop=(0x775c36 if cane else 0x364d24,26)
    crownpaint=(0x986f3d if cane else 0x4d6727,28 if cane else 26)
    # Continuous bearing bank and overlying hedge. They use the visible
    # profile, including the sloping sides and caps, as the stop geometry.
    bank(-.08,.102,body,body-.018,toe,2)
    bank(.102,sill,body-.018,pack+.105,face,2)
    bank(sill,H-.103,pack,pack*.92,crop,2)
    bank(H-.103,H,pack*.92,pack*.84,crownpaint,2)
    taper=((body-.018)-(pack+.105))*.5/(sill-.102)
    for side in (-1,1):
        def margin(y):
            return side*((body-.018)*.5-(y-.102)*taper+.004)
        # Approach board, contrasting white band and dark top piping.
        for low,high,col in [(.113,.197,(0x7b6039,10)),(sill-.146,sill-.028,(0xeee7c9,0)),
                             (sill-.026,sill+.004,(0x425123,0))]:
            bank(low,high,.038,.038,col,0,margin(low),margin(high),span-.012)
    if water:
        # Physical grass remains below the visual water film. The three
        # shallow edges have walkable top faces and close against the bank.
        box(1.85,0,.035,2.7,span*2-.086,.018,(0x356862,27))
        box(3.161,0,.014,.078,span*2,.118,(0xc1bda5,7),1)
        for end in (-1,1):
            box(1.811, end*(span-.032),.018,2.622,.064,.115,(0xa39d7f,10),1)
    # White posts and small approach-side number plates are their own
    # solids; both leave a real opening at the end of the race surface.
    for end in (-1,1):
        t=end*(span-.135)
        box(.008,t,.92,.149,.16,2.115,(0xdce3da,0),2)
        box(.008,t,2.009,.176,.189,.067,light,2)
        box(.008,t,1.93,.164,.178,.103,(0xc24f37,3) if end<0 else (0xefeee3,0))
        box(-.142,t,1.654,.155,.52,.518,(0xf3eee3,0),2)
        box(-.224,t,1.654,.014,.46,.463,(0x142f30,0))
        lettering(str(num),(-.2335,t,1.654),(-1,0),.32,.372,light)
    layer('bindings',112)
    for side in (-1,1):
        count=ceil(2*span/.715)
        for k in range(count+1):
            t=(k/count-.5)*(2*span-.176)
            beam((margin(.084),t,.084),(margin(sill-.015),t,sill-.015),.052,.043,(0x715534,10))
            for y in [.154,sill-.075]:
                tube((margin(y)+side*.012,t,y),(margin(y)+side*.031,t,y),.033,rim,0,6)
        for h in [.246,.318,.389,.46]:
            if h<sill-.144:tube((margin(h),-span+.046,h),(margin(h),span-.046,h),.022,(0x9b855e,10),0,6)
    if cane:
        layer('canes',100)
        palette=([0xb3925a,0x977447,0x91693d,0xc3a665,0x96844e])
        cut=(0xd2bd86,10)
        count=round((span-.10)*2/.063)
        for side in (-1,1):
            for k in range(count+1):
                t=(k/count-.5)*(2*span-.198)
                dst=t+rng.uniform(-.0024,.0024)
                x0=side*pack*.506
                x1=side*pack*rng.uniform(.438,.471)
                top=H+rng.uniform(-.038,.015)
                matc=(rng.choice(palette),10)
                root=V((x0,t,sill-.016));tip=V((x1,dst,top))
                tube(root,tip,.049,matc,0,6)
                for a in (.29,.695):
                    node=root.lerp(tip,a+rng.uniform(-.036,.036))
                    tube(node-Z*.007,node+Z*.007,.057,(0x886331,10),0,6)
                tube(tip-Z*.01,tip+Z*.004,.047,cut,0,6)
                for j in range(2):
                    x=side*(.068+j*.17+rng.uniform(0,.09))*pack
                    tube((x,t,H-.098),(x+.016*side,t-.009,H+rng.uniform(.004,.032)),.052,matc,0,5)
            for h in (sill+.134,H-.224,H-.178):
                x=side*(pack*(.508-.048*(h-sill)/(H-sill))+.017)
                tube((x,-span+.083,h),(x,span-.083,h),.023,ink,0,6)
    else:
        layer('clipped foliage',195)
        shades=(0x41652c,0x577631,0x314f2a,0x617928,0x638535,0x527032)
        crowns.clear()
        count=ceil((span*2-.49)/.33)
        for i in range(count+1):
            t=(i/count-.5)*(2*span-.49)
            for side in (-1,1):
                for fraction in (.29,.754):
                    x=side*(pack*(.5-.035*fraction)-.151)
                    crown(x,t+rng.uniform(-.068,.068),sill+(H-sill)*fraction,
                          rng.uniform(.195,.236),rng.choice(shades))
            tiers=max(2,ceil((pack-.22)/.31))
            for j in range(tiers):
                u=(j/(tiers-1)-.5)*(pack*.89-.24)
                r=rng.uniform(.205,.248)
                crown(u,t+rng.uniform(-.051,.051),H-r*.881,r,rng.choice(shades))
        layer('autumn tips',56)
        for clump in crowns[::3]:leafwork(*clump)
        crowns.clear()


def kyoto_banquette(item):
    """Single elevated, walkable turf table on the grand-jump branch."""
    global frame
    uplift,length,_=item['profile']
    span=item['half']
    section('06 Infield | Kyoto bank 09 table',0,True)
    frame=kyoto_at(item['frame'])
    # A single walk surface avoids artificial catches between turf strips.
    box(0,0,(uplift-.08)*.5,length,2*span,uplift+.08,(0x769248,16),1,(0x826641,10))
    for s in (-1,1):
        x=s*(length*.5+.006)
        for k in range(7):
            box(x,0,.056+k*.093,.021,2*span,.081,[(0x786247,10),(0x947953,10)][k%2])
        box(x,0,.682,.029,span*2,.098,(0xe2e6d2,0))
        box(x,0,.767,.026,span*2,.064,(0x556833,26))
        for j in range(17):
            z=(j/16-.5)*(2*span-.18)
            box(x+s*.013,z,.296,.034,.089,.68,(0x5a4a3c,10))
        t=s*(span-.061)
        beam((-length*.5,t,.79),(length*.5,t,.79),.125,.024,(0xebebe3,0))
        for side in (-1,1):
            a=side*(length*.5-.129)
            box(a,t,1.3,.141,.149,1.073,(0xe8eadb,0),2)
            box(a,t,1.824,.149,.161,.069,jade,2)
            if side<0:
                box(a-.115,t,1.522,.13,.43,.43,(0xe4e8dd,0),2)
                box(a-.185,t,1.522,.012,.396,.396,(0x133931,0))
                lettering('9',(a-.193,t,1.522),(-1,0),.33,.34,light)
    section('06 Infield | Kyoto bank 09 sod',94,True)
    frame=kyoto_at(item['frame'])
    for k in range(2900):
        x=rng.uniform(-length*.5+.03,length*.5-.03)
        t=rng.uniform(-span+.15,span-.15)
        h=rng.uniform(.014,.069)
        a=rng.uniform(0,2*pi)
        p=frame(x,t,uplift-.004)
        w=V((cos(a),sin(a),0))*.009
        v=V((-.016*sin(a),.016*cos(a),h))
        mesh([p-w,p+w,p+v*.55+w,p+v*.55-w,p+v],[(0,1,2,3),(3,2,4)],
             (rng.choice([0x668635,0x7e9b45,0x84944a,0x49672a]),19))


def kyoto_lake(lake):
    """A closed water contour with holes, a wet granite retaining wall,
    cap stones, and transverse joints, all registered to existing top edges.
    """
    y=lake['level']
    section('06 Infield | Benten water',0,True)
    for tri in lake['water']:
        mesh([V((x,z,y)) for x,z in tri],[(0,1,2)],(0x426e68,17))
    points=[V((x,z,0)) for x,z in lake['shore'][:-1]]
    count=len(points)
    normals=[]
    for i,p in enumerate(points):
        before=(p-points[i-1]).normalized()
        after=(points[(i+1)%count]-p).normalized()
        normals.append((Z.cross(before)+Z.cross(after))/max(.42,1.+before.dot(after)))

    def corner(i,offset,height):
        return points[i]+normals[i]*offset+Z*height

    def shell(i,left,right,bottom,top,col,flag):
        j=(i+1)%count
        def ring(h):return [corner(i,left,h),corner(j,left,h),corner(j,right,h),corner(i,right,h)]
        prism(ring(bottom),ring(top),col,flag)

    shades=[(0x847e70,7),(0x8d8879,7),(0x918d83,7),(0x7d7b70,7)]
    for i in range(count):
        if i%8==0:section('06 Infield | Yodo revetment %02d'%(i//8),0,True)
        # Low exposed coping interacts with the capsule up to its top.
        shell(i,-.254,.055,y-.27,.025,(0x716d64,7),1)
        shell(i,-.291,.094,.025,.128,(0xb7b2a4,7),1)
        j=(i+1)%count
        a,b=points[i],points[j]
        left=Z.cross((b-a).normalized())
        # Dark wash zone and the mineral deposit at the current water level.
        for z,h,col in ((y+.07,.22,(0x495343,7)),(y+.216,.035,(0x969382,7))):
            d=Z*z+left*.055
            beam(a+d,b+d,.037,h,col)
        n=ceil((b-a).length/2.06)
        for k in range(n):
            p=a.lerp(b,k/n)
            q=a.lerp(b,(k+1)/n)
            if k:beam(p+left*.059+Z*(y+.25),p+left*.059+Z*.021,.018,.018,(0x514f4a,7))
            beam(p+left*.056-Z*.072,q+left*.056-Z*.072,.014,.105,rng.choice(shades))

    # The green paper rail had no thickness. Follow each real segment, with
    # its own terminal rather than connecting across the service entrances.
    number=0
    for route in lake['rails']:
        nodes=[V((x,z,0)) for x,z in route]
        clean=[nodes[0]]
        for q in nodes[1:]:
            if (q-clean[-1]).length>.18:clean.append(q)
        for index,(p,q) in enumerate(zip(clean,clean[1:])):
            if number%11==0:section('06 Infield | Yodo rail %02d'%(number//11),0,True)
            number+=1
            green=(0x27584c,3)
            for height,size in ((.34,.048),(.893,.044),(1.469,.062)):
                beam(p+Z*height,q+Z*height,size,size,green,2,6)
            panels=ceil((p-q).length/2.49)
            for step in range(panels+(index==len(clean)-2)):
                origin=p.lerp(q,step/panels)
                box(origin.x,origin.y,.042,.18,.18,.194,(0x969687,7),2)
                tube(origin-Z*.041,origin+Z*1.51,.078,green,2)
                tube(origin+Z*1.507,origin+Z*1.525,.088,(0x487366,3),0,6)
            if index==0 or index==len(clean)-2:
                off=min(1.,1.51/(q-p).length)
                a,b=(p,p.lerp(q,off)) if index==0 else (q,q.lerp(p,off))
                beam(a+Z*1.376,b+Z*.195,.046,.046,green,2)
    # Additional wires are thinner than the player capsule. Near LOD only.
    number=0
    for route in lake['rails']:
        points=[V((x,z,0)) for x,z in route]
        for a,b in zip(points,points[1:]):
            if (b-a).length<.18:continue
            if number%9==0:section('06 Infield | Yodo mesh %02d'%(number//9),96,True)
            number+=1
            for z in (.153,.514,.707,1.076,1.257):
                beam(a+Z*z,b+Z*z,.012,.012,(0x41675a,3))
            for i in range(ceil((b-a).length/.218)):
                p=a.lerp(b,(i+.5)/ceil((b-a).length/.218))
                beam(p+Z*.152,p+Z*1.467,.007,.007,(0x315548,3))


def kyoto_fountains(water):
    """Two independent fountain arrays. The pump pattern is interpretive.
    Spray is split by viewing distance; motion is supplied by kind 29.
    """
    for side,x,z in [('West',-237.,9.25),('East',-13.,-29.53)]:
        section('06 Infield | Benten jets '+side,0,True)
        base=V((x,z,water))
        # Submerged header pipes and brass nozzles. Float no walkway here.
        tube(base-Z*.47,base+Z*.079,2.64,(0x475953,3),0,24)
        jets=[]
        for count,radius,reach,head in ((16,1.172,5.75,1.81),(10,.75,3.95,3.47),(5,.32,1.77,5.64)):
            for i in range(count):
                a=2*pi*i/count+radius
                radial=V((cos(a),sin(a),0))
                root=base+radial*radius
                jet=(root,radial,reach*rng.uniform(.964,1.041),head*rng.uniform(.963,1.05))
                jets.append(jet)
                tube(root+Z*.054,root+Z*.266,.114,(0x67756d,3),0,7)
                tube(root+Z*.234,root+Z*.284,.112,brass,0,7)
        # Each liquid strand retains its circular section about a tangent
        # and follows a gravitational parabola until it hits the surface.
        def at(j,t):
            p,d,reach,lift=j
            return p+d*(t*reach)+Z*(.245*(1-t)+4*lift*t*(1.-t))
        for j in jets:
            d=j[1]
            n=Z.cross(d)
            ix=[]
            pts=[]
            shades=[]
            for i in range(17):
                t=i/16
                centre=at(j,t)
                tangent=(at(j,t+.002)-at(j,t-.002)).normalized()
                up=tangent.cross(n)
                size=(.048+t*.021)*rng.uniform(.92,1.1)
                for k in range(5):
                    a=2*pi*k/5
                    pts.append(centre+(n*cos(a)+up*sin(a))*size)
                    if i>0:
                        b=(i-1)*5
                        m=(k+1)%5
                        ix.append((b+k,b+m,b+5+m,b+5+k))
                        shades.append((rng.choice([0xdee8de,0xd6e2df,0xb7cdd1,0xb9d2d3]),29))
            mesh(pts,ix,shades)
        # Split tips and foamy landing bores have their own near LOD.
        section('06 Infield | Benten spray '+side,316,True)
        for j in jets:
            p=at(j,1.)
            for n in range(46):
                t=rng.uniform(.29,.994)
                q=at(j,t)
                rad=.037+.208*t*t
                q+=V((rng.uniform(-1,1),rng.uniform(-1,1),rng.uniform(-.625,1.)))*rad
                s=rng.uniform(.009,.04)
                d=(at(j,t-.01)-at(j,t+.01)).normalized()
                a,b=V((s,0,0)),V((0,s,0))
                mesh([q-a,q+b,q+a,q-b,q+d*s*1.65,q-d*s*1.65],
                     [(0,1,4),(1,2,4),(2,3,4),(3,0,4),(0,5,1),(1,5,2),(2,5,3),(3,5,0)],
                     (rng.choice([0xecf1ea,0xe2e9e4,0xd5e2e0]),29))
            for k in range(14):
                angle=2*pi*k/14
                q=p+V((cos(angle),sin(angle),0))*rng.uniform(.08,.54)
                a=V((.069*cos(angle),.069*sin(angle),0))
                b=Z.cross(a)
                mesh([q-a,q+b,q+a,q-b,q+Z*rng.uniform(.06,.28)],
                     [(0,4,1),(1,4,2),(2,4,3),(3,4,0)],(0xe3e9e1,29))
        for i in range(5):
            r=7.1+i*.586
            for k in range(61):
                if rng.random()<.16+i*.111:continue
                a=k*2*pi/61+i
                b=a+.1013
                def ring(t,s):return base+V((s*cos(t),s*sin(t),.021+.009*cos(5*t)))
                mesh([ring(a,r),ring(a,r+.074),ring(b,r+.074),ring(b,r)],[(0,1,2,3)],(0x98b7b8,29))


def kyoto_benten():
    """Replace the plane with a volumetric torii on the same sill.
    The island's wooden platforms and landing are original geometry.
    """
    global frame
    section('06 Infield | Benten gate',0,True)
    frame=kyoto_at((-119.515,-11.9959,1.,0.,-.71995,0.,0.))
    red=(0xb54127,0)
    lacquer=(0xc34d34,0)
    slate=(0x333d3b,3)
    for side in (-1,1):
        root=V((side*1.44,0,0))
        top=V((side*1.33,0,3.841))
        tube(root-Z*.132,root+Z*.159,.52,(0xa5a091,7),2,12)
        tube(root+Z*.127,top,.259,red,2,12)
        tube(root+Z*.109,root+Z*.441,.3,slate,2,12)
        tube(root+Z*.417,root+Z*.454,.311,(0x997d4e,3),2,12)
        tube(top-Z*.08,top+Z*.028,.389,lacquer,2,12)
        box(side*1.52,0,3.196,.247,.251,.137,red,2)
    box(0,0,3.033,4.13,.154,.207,red,2)
    box(0,0,3.532,.173,.144,.693,red,2)
    for i in range(14):
        u=2*i/14-1
        v=2*(i+1)/14-1
        for height,thick,depth,width,color in ((3.792,.151,.278,2.334,lacquer),
                                                 (3.934,.144,.347,2.444,slate)):
            a=V((u*width,0,height+.138*u**4))
            b=V((v*width,0,height+.138*v**4))
            beam(a,b,depth,thick,color,2)
    for side in (-1,1):
        box(0,side*.102,3.277,.314,.065,.606,brass,2)
        box(0,side*.143,3.277,.268,.027,.561,(0x243a35,0))
        lettering('弁',(0,side*.16,3.377),(0,side),.147,.179,(0xd6bd73,0))
        lettering('天',(0,side*.16,3.161),(0,side),.147,.179,(0xd6bd73,0))
    # A modest rope, supports and folded shide above head clearance.
    for k in range(22):
        def rope(i):
            x=(i/11-1)
            return V((x*1.279,.031,2.64+.193*x*x))
        tube(rope(k),rope(k+1),.038,(0xafa070,10),0,6)
        if k in (4,9,13,18):
            p=rope(k)
            for j in range(4):
                q=p+V((.058*(-1)**j,0,-.062))
                beam(p,q,.011,.056,(0xf7f4e6,0))
                p=q
    section('06 Infield | Benten trees',0,True)
    crowns.clear()
    for i,(x,z,h) in enumerate([(-109.32,-9.47,5.45),(-110.91,-17.12,5.01),
              (-113.93,-9.49,4.82),(-124.85,-4.64,6.30),(-131.17,-10.45,8.71),(-125.73,-18.03,7.97)]):
        race_tree(x,z,-.71995,h,1 if i in (0,3) else 0)
        for k in range(6):
            a=k*2.4+.21
            r=rng.uniform(.23,.65)
            crown(x+r*cos(a),z+r*sin(a),-.59,rng.uniform(.217,.45),rng.choice([0x748b47,0x566c31,0x7a873d]))
    section('06 Infield | Benten leaves',90,True)
    for v in crowns[::2]:leafwork(*v)
    crowns.clear()


def kyoto_planting(garden):
    global frame
    section('06 Infield | West trees',0,True)
    crowns.clear()
    for x,z,y,h,k in garden['trees']:race_tree(x,z,y,h,k)
    section('06 Infield | West leaves',88,True)
    for c in crowns[::4]:leafwork(*c)
    crowns.clear()
    for start in range(0,len(garden['herbs']),50):
        section('06 Infield | Benten reeds %03d'%start,270,True)
        for x,z,y,r,k in garden['herbs'][start:start+50]:
            if k==0:
                crown(x,z,y+.38*r,r,rng.choice([0x769447,0x7d923a,0x678039,0x506f45]))
                continue
            for j in range(20):
                a=j*2.4+y
                d=V((cos(a),sin(a),0))
                w=Z.cross(d)*rng.uniform(.017,.039)
                p=V((x,z,y-.052))+d*rng.uniform(.01,.104)
                blade=d*r*rng.uniform(.41,.96)
                h=r*rng.uniform(.72,1.84)
                m=p+blade*.35+Z*h*.74
                q=p+blade+Z*h
                mesh([p-w,p+w,m+w*.79,m-w*.79,q],[(0,1,2,3),(3,2,4)],
                     (rng.choice([0x9f9748,0xafac57,0x8f923e,0x7f8c39]),19))
                if j%8==2:
                    beam(p,q+Z*.18,.013,.013,(0x96854c,0))
                    tube(q+Z*.18,q+Z*.325,.035,(0xd4c392,0),0,5)
        section('06 Infield | Benten reed leaves %03d'%start,74,True)
        for c in crowns:leafwork(*c)
        crowns.clear()
    for i,(x,z,dx,dz) in enumerate(garden['rings']):
        section('06 Infield | Yodo rescue %d'%i,0,True)
        frame=kyoto_at((x,z,dx,dz,0,0,0))
        box(0,.07,.96,.12,.095,.77,(0x386354,3),2)
        for j in range(24):
            a=j*pi/12.
            b=(j+1)*pi/12.
            tube((.321*cos(a),.145,.98+.321*sin(a)),(.321*cos(b),.145,.98+.321*sin(b)),
                 .119,light if j%6 in (0,1) else (0xde572a,0),2,6)


def kyoto_maintenance(road):
    """Interrupt shoulder runs at all crossing mouths and uneven seams.
    Preserve the central swept lane and its original wearing surface.
    """
    rings=road['rings']
    active=road['active']
    runs=[]
    start=None
    for i,ok in enumerate(active+[False]):
        if ok and start is None:start=i
        if not ok and start is not None:
            if i-start>20:runs.append((start+1,i-1))
            start=None
    for j,(lo,hi) in enumerate(runs):
        for i in range(lo,hi):
            if (i-lo)%47==0:section('06 Infield | Patrol edges %d %03d'%(j,i),0,True)
            r0=[V(v) for v in rings[i]]
            r1=[V(v) for v in rings[i+1]]
            # Tapered, sunk precast edge to each side. The shoes ride
            # precisely on the coping. No extra volume in the centre.
            for end in (-1,1):
                p,q=r0[3+3*end],r1[3+3*end]
                a,b=r0[3+2*end],r1[3+2*end]
                if max(abs(p.z-a.z),abs(q.z-b.z))>.024:continue
                redge=p.lerp(a,.461)
                sedge=q.lerp(b,.461)
                top=[p,q,sedge,redge] if end<0 else [q,p,redge,sedge]
                paint=(rng.choice([0xa1947e,0x9a8d79,0xa99a83,0x9e917d]),7)
                # 18-22 mm bead above the supported substrate. No side
                # snag between adjacent short coping pieces.
                prism([p-Z*.141 for p in top],top,paint,4)
                if i%19 in (2,3) and end<0:
                    drain=[redge,sedge,b,a]
                    prism([p-Z*.096 for p in drain],[p+Z*.002 for p in drain],(0x5b615d,23),4)
                if i%5==0:
                    beam(p+Z*.001,redge+Z*.001,.016,.004,(0x6b6658,7))
        # Small stones along the gravel margin are visual only. Their
        # placement follows each measured strip rather than flat world Y.
        for i in range(lo,hi):
            if (i-lo)%36==0:section('06 Infield | Shoulder %d %03d'%(j,i),72,True)
            r0=[V(v) for v in rings[i]]
            r1=[V(v) for v in rings[i+1]]
            for end in (-1,1):
                p,q=r0[3+2*end],r1[3+2*end]
                a,b=r0[3+end],r1[3+end]
                if np.ptp([p.z,q.z,a.z,b.z])>.035:continue
                for k in range(rng.randint(3,8)):
                    t=rng.random()
                    anchor=p.lerp(q,t).lerp(a.lerp(b,t),rng.uniform(.01,.88))
                    root=anchor-Z*.024
                    radius=rng.uniform(.017,.038)
                    h=rng.uniform(.012,.024)
                    pts=[root+V((radius*cos(k*1.2566),radius*sin(k*1.2566)*.68,0)) for k in range(5)]
                    mesh(pts+[root+Z*h],[(k,(k+1)%5,5) for k in range(5)],
                         (rng.choice([0x8a826f,0x737065,0xb0a388,0xa2957e]),16))


def kyoto_island_path():
    """Individually seated flagstones under the island gate."""
    global frame
    section('06 Infield | Benten paving',0,True)
    frame=kyoto_at((-119.515,-11.9959,1.,0.,-.71995,0.,0.))
    for k in range(15):
        t=-5.437+.72*k
        shift=.067*sin(k*.63)
        twowide=k%3!=0
        for side in ((-1,1) if twowide else (0,)):
            extent=.494 if twowide else .994
            x=.503*side+shift
            low=-.354
            high=.354
            plan=[(-extent+.097,low),(.81*extent,low),(extent,low+.081),(extent-.021,high-.073),
                  (extent-.114,high),(-extent+.063,high),(-extent,high-.143),(-extent,low+.086)]
            polygon([(x+a,t+b) for a,b in plan],-.064,rng.uniform(.024,.034),
                    (rng.choice([0x909489,0x81867e,0xa7a79d,0x888e88]),7),4)
    section('06 Infield | Benten moss',65,True)
    frame=kyoto_at((-119.515,-11.9959,1.,0.,-.71995,0.,0.))
    crowns.clear()
    for k in range(57):
        t=rng.uniform(-5.63,5.13)
        if abs(t)<.48:continue
        side=rng.choice([-1,1])
        u=side*rng.uniform(1.17,1.43)
        crown(u,t,.032,rng.uniform(.084,.163),rng.choice([0x637136,0x636a25,0x8b983f]))
    for clump in crowns[::2]:leafwork(*clump)
    crowns.clear()


def build_kyoto_park(qa):
    global frame
    original=frame
    tips=crowns[:]
    state=rng.getstate()
    try:
        data=json.loads((Path(qa)/'Park'/'site.json').read_text(encoding='utf8'))
        rng.seed(1000809)
        for item in data['jumps']:
            if item['id']==9:kyoto_banquette(item)
            else:kyoto_hurdle(item)
        rng.seed(1000817)
        kyoto_lake(data['lake'])
        kyoto_fountains(data['lake']['level'])
        kyoto_benten()
        kyoto_planting(data["garden"])
        rng.seed(1000831)
        kyoto_maintenance(data["road"])
        kyoto_island_path()
    finally:
        frame=original
        crowns[:]=tips
        rng.setstate(state)
