"""Tokyo's park and steeplechase. Loaded by the common metric Blender writer.

Self-contained geometry, no new shaders or embedded third party media. Each
ground frame is fitted to the local Tokyo survey. Local s points along
travel, t is its left-handed Unity XZ perpendicular (-dz,dx). Blender
coordinates are always (world X, world Z, height).
"""

def tokyo_at(reference):
    x,z,dx,dz,y,du,dv=reference
    return lambda s,t,h:V((x+dx*s-dz*t,z+dz*s+dx*t,y+h+du*s+dv*t))


def tokyo_hurdle(item):
    global frame
    num=item['id']
    H,D,pack=item['profile']
    span=item['half']
    orient=tokyo_at(item['frame'])

    def layer(label,limit=0):
        global frame
        section('06 Infield | hurdle %02d %s'%(num,label),limit,True)
        frame=orient

    def bank(low,high,w0,w1,col,mode=0,x0=0.,x1=0.,half=None):
        def course_ring(w,h,x):
            return [orient(x+a*w*.5,b*(span if half is None else half),h)
                    for a,b in ((-1.,-1.),(1.,-1.),(1.,1.),(-1.,1.))]
        prism(course_ring(w0,low,x0),course_ring(w1,high,x1),col,mode)

    water=num==1
    cane=num in (2,3,5)
    synthetic=num==2
    body=1.3 if water else D
    sill=.51 if water else .56 if cane else .62
    layer('water' if water else 'bamboo' if cane else 'brush')
    toe=(0x4c4b34,10)
    face=(0x8c784b if cane and not synthetic else 0x718334,26)
    crop=(0x1b5942 if synthetic else 0x775c36 if cane else 0x364d24,26)
    crownpaint=(0x2c6a45 if synthetic else 0x986f3d if cane else 0x4d6727,28 if cane else 26)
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
        box(2,0,.039,2.7,span*2-.064,.017,(0x356862,27))
        box(3.317,0,.027,.073,span*2,.102,(0xc1bda5,7),1)
        for end in (-1,1):
            box(1.977, end*(span-.029),.017,2.669,.064,.119,(0xa39d7f,10),1)
        for i in range(19):
            # Narrow reflected streaks and edging break up the shallow pan.
            u=rng.uniform(.81,3.12);t=rng.uniform(-span+1.1,span-1.1)
            beam((u,t-.38,.050),(u+.027,t+.31,.050),.016,.003,(0x83a298,27))
    # White wings and small approach-side number plates are their own
    # solids; both leave a real opening at the end of the race surface.
    for end in (-1,1):
        t=end*(span-.135)
        box(.008,t,.92,.149,.16,2.005,(0xdce3da,0),2)
        box(.008,t,1.937,.176,.189,.067,light,2)
        box(.008,t,1.836,.164,.178,.103,(0xc24f37,3) if end==1 else jade)
        box(-.142,t,1.566,.155,.52,.518,(0xf3eee3,0),2)
        box(-.224,t,1.566,.014,.46,.463,(0x142f30,0))
        lettering(str(num),(-.2335,t,1.566),(-1,0),.32,.372,light)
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
        palette=([0x487d4e,0x32704d,0x4e9153,0x27804a] if synthetic
                 else [0xb3925a,0x977447,0x91693d,0xc3a665,0x96844e])
        cut=(0x74aa50 if synthetic else 0xd2bd86,10)
        count=round((span-.10)*2/.063)
        for side in (-1,1):
            for k in range(count+1):
                t=(k/count-.5)*(2*span-.198)
                dst=t+rng.uniform(-.0024,.0024)
                x0=side*pack*.506
                x1=side*pack*rng.uniform(.438,.471)
                top=H+rng.uniform(-.052,.015)
                matc=(rng.choice(palette),10)
                root=V((x0,t,sill-.016));tip=V((x1,dst,top))
                tube(root,tip,.049,matc,0,6)
                for a in (.29,.695):
                    node=root.lerp(tip,a+rng.uniform(-.036,.036))
                    tube(node-Z*.007,node+Z*.007,.057,(0x2a683e if synthetic else 0x886331,10),0,6)
                tube(tip-Z*.01,tip+Z*.004,.047,cut,0,6)
                for j in range(2):
                    x=side*(.068+j*.17+rng.uniform(0,.09))*pack
                    tube((x,t,H-.098),(x+.016*side,t-.009,H+rng.uniform(.004,.046)),.052,matc,0,5)
            for h in (sill+.134,H-.224,H-.178):
                x=side*(pack*(.508-.048*(h-sill)/(H-sill))+.017)
                tube((x,-span+.083,h),(x,span-.083,h),.023,ink,0,6)
    else:
        layer('clipped foliage',195)
        shades=(0x41652c,0x577631,0x314f2a,0x617928,0x638535,0x527032)
        crowns.clear()
        count=ceil((span*2-.39)/.329)
        for i in range(count+1):
            t=(i/count-.5)*(2*span-.39)
            for side in (-1,1):
                for w in [.28,.76]:
                    crown(side*pack*.396,t+rng.uniform(-.09,.09),
                          sill+(H-sill)*w,rng.uniform(.204,.272),rng.choice(shades))
            for o in (-.26,0,.26):
                crown(o*pack,t,H-.153,rng.uniform(.19,.244),rng.choice(shades))
        layer('spring tips',56)
        for v in crowns[::2]:
            leafwork(*v)


def tokyo_groves(survey):
    """Keep all planted trees on their own footprint and random streams."""
    grove=survey['grove']
    rng.seed(1000605)
    for n in sorted(set(int(row[0]) for row in grove)):
        section('06 Infield | Fuchu copse %02d'%n,967,True)
        crowns.clear()
        for key,x,z,y,height,form in grove:
            if key!=n:continue
            race_tree(x,z,y,height,form)
            for j in range(7):
                a=j*2.4+height
                d=rng.uniform(.24,.53)
                crown(x+cos(a)*d,z+sin(a)*d,y+.043,rng.uniform(.135,.201),
                      rng.choice([0x456b38,0x799349,0x586e35,0x3a602f]))
        section('06 Infield | Fuchu leaves %02d'%n,69,True)
        for tip in crowns[::6]:leafwork(*tip)
    section('06 Infield | Okeyaki landmark',0,True)
    # The present tree is a hackberry. Five ascending scaffold limbs split
    # into lower horizontal fans and a taller, irregular centre.
    x,z,y,w,h=survey['hero']
    rng.seed(1000660)
    root=V((x,z,y))
    bark=(0x5f503c,25)
    shadow=(0x413b32,25)

    def taper(a,b,base,tip,paint,mode=0,n=9):
        e=(b-a).normalized()
        u=e.cross(Z)
        if u.length<.001:u=V((1,0,0))
        u.normalize()
        v=e.cross(u)
        ring=[.5*(cos(i*2*pi/n)*u+sin(i*2*pi/n)*v) for i in range(n)]
        prism([a+base*p for p in ring],[b+tip*p for p in ring],paint,mode)
    q=root+V((.21,-.32,4.8))
    q2=root+V((.17,.52,11.7))
    taper(root-Z*.51,q,1.75,1.29,bark,2,18)
    taper(q-Z*.32,q2,1.28,.66,bark,2,13)
    crowns.clear()
    for i in range(12):
        a=i*2.399963
        off=V((cos(a),sin(a),0))
        taper(root+off*rng.uniform(1.04,1.56)-Z*.36,
              root+off*.32+Z*rng.uniform(.71,1.53),.43,.39,shadow,2,7)
    palette=[0x698942,0x416833,0x4f7531,0x355b32,0x7d9943,0x658139]
    for i in range(14):
        a=2.4*i+.34
        f=i/13
        d=V((cos(a),sin(a),0))
        lateral=V((-sin(a),cos(a),0))
        base=q.lerp(q2,f*.88)
        bend=base+d*rng.uniform(1.21,2.42)+Z*2.66
        limb=root+d*w*(.222-.108*f)+Z*h*(.449+.285*f)
        taper(base,bend,.76-.28*f,.58-.22*f,bark)
        taper(bend,limb,.582-.22*f,.252,shadow)
        for j in (-1,0,1):
            apex=limb+d*w*(.13-.08*f)+lateral*(j*rng.uniform(1.72,3.52))
            apex+=Z*rng.uniform(1.35,3.91)
            taper(limb,apex,.267,.082,bark,0,7)
            spread=rng.uniform(2.,3.73)
            crown(*apex,spread,rng.choice(palette))
            for m in range(4):
                theta=m*2.4+a
                point=apex+V((cos(theta),sin(theta),rng.uniform(-.55,.65)))*spread*.81
                crown(*point,spread*rng.uniform(.43,.69),rng.choice(palette))
    # The base of the landmark is not a flat lawn. Only small attached
    # shoots grow from the root collar, preserving the nearby service path.
    for k in range(10):
        a=k*2.42
        crown(x+.88*cos(a),z+.85*sin(a),y+.092,.341,rng.choice(palette))
    # Match the measured native bounding width and the height above grade.
    # The painted anchors share these vertices with the leaf generator.
    scale_x=w/(max(p.x for p in vertices)-min(p.x for p in vertices))
    scale_h=h/(max(p.z for p in vertices)-y)
    for p in {id(v):v for v in vertices}.values():
        p.x=x+(p.x-x)*scale_x
        p.y=z+(p.y-z)*scale_x
        p.z=y+(p.z-y)*scale_h
    section('06 Infield | Okeyaki filigree',89,True)
    for v in crowns[::2]:leafwork(*v)
    crowns.clear()


def tokyo_site(name,x,z,y,ax=1.,az=0.,limit=0):
    global frame
    section('04 Tokyo | '+name,limit,True)
    frame=tokyo_at((x,z,ax,az,y,0,0))


def tokyo_disc(x,z,base,top,radius,col,mode=0,n=18,ry=None):
    p=[(x+radius*cos(i*2*pi/n),z+(radius if ry is None else ry)*sin(i*2*pi/n))
       for i in range(n)]
    polygon(p,base,top,col,mode)


def tokyo_bench(x,t,back=True):
    brown=(0x9c7449,10)
    for s in (-1,1):
        for q in (-1,1):
            beam((x+s*.72,t+q*.269,-.049),(x+s*.72,t+q*.185,.415),.064,.073,dark,2)
        beam((x+s*.72,t-.274,.391),(x+s*.72,t+.276,.391),.08,.063,rim,2)
        if back:beam((x+s*.72,t-.227,.362),(x+s*.72,t-.316,.924),.067,.052,dark,2)
    for i in range(4):
        box(x,t+(i-1.5)*.128,.444,1.81,.117,.053,brown,2)
    if back:
        for i in range(3):
            box(x,t-.243-i*.02,.605+i*.116,1.791,.043,.107,teak,2)


def tokyo_mark(x,t,w,h,caption,sub,paint=jade):
    for a in (-1,1):
        x1=x+a*(w-.26)*.5
        tube((x1,t,-.07),(x1,t,h+.31),.077,steel,2)
        box(x1,t,.092,.21,.204,.239,con,2)
    sign(x,t,h,w,.801,caption,sub,(0,1),paint,True)


def tokyo_mini(rail):
    """A fixed miniature railway with a pedestrian crossing on the north path."""
    global frame
    h=-1.01517
    tokyo_site('Mini railway loop',0,0,h)
    points=[V((*p,0)) for p in rail]
    tangent=[(points[(i+1)%len(points)]-points[i-1]).normalized()for i in range(len(points))]
    offs=[V((-a.y,a.x,0))for a in tangent]
    slate=(0x545457,16)
    def strip(a,b,y0,y1,c,mode=0):
        # Consecutive rails share sections, avoiding overlapping end caps.
        v=[];ix=[];flags=[]
        for p,n in zip(points,offs):
            v.extend([T(p+n*d+Z*y) for d,y in ((a,y0),(b,y0),(b,y1),(a,y1))])
        for i in range(len(points)):
            k=i*4
            l=(k+4)%len(v)
            for j in range(4):
                m=(j+1)%4
                ix.append((k+j,k+m,l+m,l+j))
                flags.append(mode if j==2 else 0)
        mesh(v,ix,c,flags)
    strip(-.625,.625,-.073,.019,slate,1)
    for side in (-1,1):
        c=side*.236
        strip(c-.034,c+.034,.039,.079,rim)
        strip(c-.023,c+.023,.077,.099,(0xb0b6b2,3),1)
    tokyo_site('Mini railway sleepers',0,0,h,limit=122)
    for i,p in enumerate(points):
        n=offs[i]
        q=p+Z*.031
        beam(q-n*.427,q+n*.427,.104,.037,(0x795b3c,10))
        for side in (-1,1):
            a=q+side*.267*n
            tube(a+Z*.006,a+Z*.042,.052,steel,0,6)
    # White and jade ride-on train. Cars take individual tangents, including
    # both wheel bogies positioned along the established track direction.
    s=np.cumsum([0.]+[(b-a).length for a,b in zip(points,points[1:])])
    green=(0x117e77,3)
    pearl=(0xf2f1dc,3)
    magenta=(0xc74463,0)
    cab=(0x18353c,5)
    tokyo_site('Fuchu local miniature train',0,0,h)
    for idx in range(6):
        station=5.55+idx*2.156
        def sample(d):
            return V((float(np.interp(d,s,[p.x for p in points])),
                      float(np.interp(d,s,[p.y for p in points])),0))
        center=sample(station)
        a=(sample(station+.75)-sample(station-.75)).normalized()
        frame=tokyo_at((center.x,center.y,a.x,a.y,h,0,0))
        for u in (-.64,.64):
            beam((u,-.234,.197),(u,.234,.197),.064,.061,rim)
            for side in (-1,1):
                v=side*.236
                tube((u,v-.028,.197),(u,v+.028,.197),.197,dark,2,12)
                tube((u,v+side*.026,.197),(u,v+side*.037,.197),.102,steel,0,10)
        box(0,0,.247,1.65,.424,.094,dark,2)
        if idx!=0:box(-1.079,0,.282,.46,.091,.076,rim,2)
        if idx in (0,5):
            front=-1 if idx==0 else 1
            profile=[(-1.01,.56,.87),(-.153,.56,.87),(.079,.529,.83),(.31,.48,.691),
                     (.61,.435,.543),(.9,.348,.459),(1.027,.158,.40)]
            # Explicit longitudinal polygon strips retain a round shoulder
            # and the low nose of a miniature train at eye height.
            sections=[]
            for u,b,roof in profile:
                mid=.262+.36*(roof-.262)
                sections.append([frame(front*u,front*v*b,y) for v,y in
                                 [(-.38,.26),(.38,.26),(.49,.29),(.5,mid),(.5,mid+.022),
                                  (.457,roof-.055),(.32,roof-.012),(0.,roof),
                                  (-.32,roof-.012),(-.457,roof-.055),(-.5,mid+.022),(-.5,mid),(-.49,.29)]])
            ring=len(sections[0])
            faceset=[tuple(range(ring-1,-1,-1)),tuple(range((len(sections)-1)*ring,len(sections)*ring))]
            colors=[green,green]
            for i in range(len(sections)-1):
                for j in range(ring):
                    m=(j+1)%ring
                    faceset.append((i*ring+j,i*ring+m,(i+1)*ring+m,(i+1)*ring+j))
                    color=pearl if j in (0,1,2,11,12) else magenta if j in (3,10) else green
                    if i==2 and 5<=j<=8:color=cab
                    colors.append(color)
            mesh([p for ringpts in sections for p in ringpts],faceset,colors,2)
            for side in (-1,1):
                box(front*(-.496),side*.281,.617,.581,.022,.164,cab)
                tube((front*.84,side*.118,.428),(front*.9,side*.118,.445),.056,lit)
        else:
            box(0,0,.352,1.969,.514,.169,pearl,2)
            box(0,0,.442,1.996,.521,.035,magenta,2)
            box(0,0,.49,1.983,.518,.076,green,2)
            box(0,0,.555,1.88,.307,.07,(0x283e41,10),2)
            for side in (-1,1):
                box(0,side*.32,.231,1.811,.186,.038,rim,2)
                for k in range(7):
                    box((k-3)*.24,side*.257,.37,.17,.018,.089,cab)
            for u in (-.683,.114,.749):
                for side in (-1,1):tube((u,side*.12,.556),(u,side*.12,.791),.031,steel,2)
                tube((u,-.137,.789),(u,.137,.789),.041,dark,2)
    tokyo_site('Miniature railway halt',-36,-50,h)
    # The level crossing is open, the barriers rest vertically. Nothing
    # spans the walk at head height. Mounts are outside both rails.
    for side in (-1,1):
        x=side*1.46
        z=side*2.313
        box(x,z,.084,.481,.479,.237,con,2)
        tube((x,z,.166),(x,z,2.67),.117,yellow,2,12)
        for j in range(6):
            tube((x,z,.234+.31*j),(x,z,.387+.31*j),.123,ink,0,12)
        for a in (-1,1):
            beam((x-.047*a,z-a*.438,1.841),(x-.047*a,z+a*.438,2.718),.143,.139,yellow,2)
            for b in (-1,1):
                y=2.279+b*.294
                c=z+a*b*.294
                beam((x-.047*a,c-a*.082,y-.082),(x-.047*a,c+a*.082,y+.082),.15,.145,ink)
            tube((x-.11,z+a*.207,1.59),(x+.11,z+a*.207,1.59),.267,dark,2,16)
            tube((x+side*.096,z+a*.207,1.59),(x+side*.142,z+a*.207,1.59),.19,
                 (0xb53623 if a==1 else 0x542d29,5),0,12)
        box(x,z,.644,.255,.29,.457,(0xe5b02f,3),2)
        for j in range(9):
            beam((x+side*.135,z,.65+j*.291),(x+side*.135,z,.941+j*.291),
                 .073,.075,yellow if j%2 else ink,2)
    for j in range(7):
        box(.041,(j-3)*.504,.051,2.156,.495,.078,(0x8c8377,10),1)
    # Roof and slender posts sit beside the train. The platform is reached
    # from the plaza through the central break between the benches.
    box(2.446,-11.93,.035,3.241,13.62,.143,(0xc3bba3,1),1)
    box(.977,-11.93,.111,.144,13.171,.011,yellow)
    for j in range(5):
        y=-18.16+j*3.138
        for x in (1.18,3.79):
            tube((x,y,.071),(x,y,2.739),.108,jade,2)
            tube((x,y,.088),(x,y,.277),.166,rim,2)
        beam((.932,y,2.61),(3.979,y,2.61),.126,.172,steel,2)
    for j in range(8):
        c=(0x7fb7a5,11) if j%2==0 else mem
        a0=-19+j*1.764
        panel((.502,a0,2.71),(4.452,a0,2.71),(4.452,a0+1.754,2.71),(.502,a0+1.754,2.71),c,.082)
    box(2.475,-11.951,2.776,3.941,14.159,.112,jade,2)
    for x in (.479,4.463):
        box(x,-11.953,2.667,.112,14.171,.272,(0x317d72,3),2)
    sign(2.474,-4.813,2.53,4.108,.639,'ミニ新幹線','FUCHU    /    MINI  RAILWAY',solid=True)
    for j in (2,7,12):
        y=-18.32+j
        a=(-36+3.273,-50+y,0,1,h+.105,0,0)
        frame=tokyo_at(a)
        tokyo_bench(0,0)


def tokyo_kids():
    """Rebuilt former horse link and the swings south of ticket hall A."""
    global frame
    y=-.32190
    tokyo_site('Air pillows',-132,-69,y)
    sand=(0xd4bc86,16)
    blue=(0x348b9c,3)
    warm=(0xdf7650,3)
    # Children can reach both ends via gaps between the rope runs.
    tokyo_disc(0,0,-.078,.053,14.6,sand,1,44,10.61)
    # A single stitched surface for all three crests. The maximum grade is
    # gentle enough for the support sweep, with no interior collision faces.
    vertices_d=[];faces_d=[];colors_d=[];nx=75;nz=40
    for iz in range(nz+1):
        for ix in range(nx+1):
            u=ix/nx*24.-12.;v=iz/nz*11.-5.5
            a=max(0,1-(v/5.5)**2)
            b=max(0,min(1,(12.-abs(u))*.28))
            height=.058+a**1.39*b**1.28*(1.43+.67*cos(u*.84))
            vertices_d.append(frame(u,v,height))
            if ix and iz:
                q=iz*(nx+1)+ix
                faces_d.append((q-nx-2,q-nx-1,q,q-1))
                colors_d.append((0xf1efdf if ix%7 else 0xe2e3d4,11))
    mesh(vertices_d,faces_d,colors_d,1)
    for side in (-1,1):
        for i in range(13):
            x=13.84*cos(pi*(i/15+.091))
            t=side*10.118*sin(pi*(i/15+.091))
            tube((x,t,.025),(x,t,.747),.095,(0xae916d,10),2,10)
            tube((x,t,.745),(x,t,.79),.111,(0xf0d395,10),0,10)
            if i:
                mid=((x+qx)*.5,(t+qt)*.5,.56)
                tube((qx,qt,.695),mid,.043,mem,2)
                tube(mid,(x,t,.695),.043,mem,2)
            qx,qt=x,t
    for x in (-15.,15.):
        tokyo_bench(x,-10.73)
    tokyo_mark(9.42,9.,3.36,1.372,'ふわふわドーム','KIDS    GARDEN',(0x2f8577,3))
    tokyo_site('Swings and starting stalls',-166,-76,y)
    box(0,0,.008,11.8,7.96,.091,(0x9bc081,16),1)
    # The gate-shaped swing rack uses painted posts, bridle rods and
    # numbered stalls. Seats and short chains have their own visible solids.
    palette=[0xdd553d,0x426fa4,0xd2ac36,0x37925c]
    green=(0x1a7360,3)
    for v in (-1.224,1.224):
        beam((-5.16,v,3.055),(5.16,v,3.055),.169,.221,green,2)
        for d in (-1,1):
            tube((d*5.016,v,.305),(d*5.016,v,3.482),.136,(0xf8f5e6,3),2)
            tube((d*5.016-.135,v,.29),(d*5.016+.136,v,.29),.524,dark,2,14)
            tube((d*5.016-.166,v,.29),(d*5.016+.166,v,.29),.23,steel,2,14)
        for i in range(5):
            x=(i-2)*2.446
            beam((x,v,.095),(x,v,3.921),.139,.127,green,2)
            if v<0:
                beam((x,v,3.065),(x,-v,3.065),.181,.191,green,2)
                beam((x,0,3.065),(x,0,3.875),.126,.119,green,2)
                tube((x,0,3.284),(x,0,3.416),.197,rim,2,10)
            box(x,v,.164,.291,.215,.314,(0x769083,3),2)
    for i,c in enumerate(palette):
        x=(i-1.5)*2.446
        box(x,0,3.875,2.416,2.461,.171,steel,2)
        for side in (-1,1):
            box(x,1.251*side,3.491,2.326,.126,.703,(c,3),2)
            lettering(str(i+3),(x,1.318*side,3.491),(0,side),.508,.487,light)
        tube((x-1.222,0,3.349),(x+1.222,0,3.349),.111,steel,2)
        for side in (-1,1):
            s=x+.261*side
            tube((s,0,.591),(s,0,3.372),.032,steel,2,6)
            tube((s,0,.616),(s,0,1.248),.057,(c,3),2)
            for j in range(22):
                tube((s,0,1.294+j*.09),(s,0,1.324+j*.09),.044,rim,0,5)
        box(x,0,.592,.598,.293,.066,(c,3),2)
        box(x,-.153,.733,.566,.048,.273,(c,3),2)
    sign(0,1.31,4.257,7.4,.709,'東京競馬場','T O K Y O     R A C E C O U R S E',(0,1),green,True)
    # Low play tower on the west side of the swing rack.
    tokyo_site('Garden bridge',-167,-66,y)
    for x,col in [(-6.,blue),(6.,warm)]:
        box(x,0,1.292,2.732,2.5,.177,teak,1)
        for i in (-1,1):
            for j in (-1,1):
                tube((x+i*1.24,j*1.153,-.054),(x+i*1.24,j*1.153,3.56),.129,col,2)
            box(x,i*1.154,1.868,2.451,.077,.994,col,2)
            tube((x-1.34,i*1.154,2.394),(x+1.34,i*1.154,2.394),.078,yellow,2)
        base=[frame(x+a*1.542,b*1.387,3.474)for a,b in ((-1,-1),(1,-1),(1,1),(-1,1))]
        top=[frame(x+a*.08,b*.084,4.46)for a,b in ((-1,-1),(1,-1),(1,1),(-1,1))]
        prism(base,top,col,2)
        for j in range(9):
            box(x+(1.43+j*.393)*(1 if x>0 else -1),0,1.216-j*.147,.39,1.77,.29,(0xc28c4d,10),3)
    for i in range(22):
        x=-4.43+i*.421
        box(x,0,1.295-.26*(1-(x/4.65)**2),.401,2.01,.139,teak,1)
    for end in (-1,1):
        tube((-4.83,end,2.355),(4.83,end,2.355),.064,blue,2)
        for i in range(31):
            x=-4.576+i*.305
            tube((x,end,1.294-.26*(1-(x/4.65)**2)),(x,end,2.362),.035,teal,2)
    tokyo_mark(0,4.12,3.811,1.43,'馬場内キッズガーデン','FUCHU    /    PLAY    GARDEN',blue)


def tokyo_market():
    """Spring food event on the original paved square, clear of both LEDs."""
    global frame
    y=-.58631
    tokyo_site('Spring market gate',101,75,y)
    green=(0x165846,3)
    apricot=(0xd87344,3)
    for s in (-1,1):
        x=4.476*s
        for t in (-.372,.372):
            box(x,t,.131,.481,.475,.339,con,2)
            beam((x,t,.283),(x,t,4.145),.158,.146,green,2)
        for j in range(6):
            a=.69+j*.543
            beam((x-.024,-.34,a),(x-.024,.34,a+.486),.046,.049,teak)
            beam((x+.024,.34,a),(x+.024,-.34,a+.486),.046,.049,teak)
        box(x,0,4.252,.474,1.388,.282,apricot,2)
    box(0,0,3.69,8.928,.745,1.072,green,2)
    for s in (-1,1):
        sign(0,.433*s,3.689,8.767,.994,'肉バル  TOKYO','F U C H U    /    S P R I N G    M A R K E T',
             (0,s),green,True)
    # Wide centre aisles and paired, colour coded canopies.
    palette=[0x9e3e2d,0x21675b,0x38617c,0xbd8039,0x815345]
    menus=[('牛たん弁当','BEEF   /   RICE'),('そば・うどん','SOBA    /    UDON'),
           ('ドリンク','COLD    DRINKS'),('炭火焼','BARBECUE'),('今川焼','SWEETS    /    TEA')]
    for side in (-1,1):
        tokyo_site('Market stalls %d'%side,0,0,y)
        for i in range(6):
            # +t faces out of the stall toward the plaza.
            x=102.5+side*26.5
            z=27.5+i*7.45
            frame=tokyo_at((x,z,0,side,y,0,0))
            paint=(palette[(i+side)%len(palette)],11)
            caption,sub=menus[(i+side)%len(menus)]
            for a in (-1,1):
                for b in (-1,1):
                    u,t=a*3.1,b*2.286
                    tube((u,t,-.071),(u,t,2.806),.088,steel,2)
                    box(u,t,.162,.359,.35,.348,con,2)
                    beam((u,t,2.106),(a*2.458,t,2.706),.053,.052,steel)
                box(a*3.1,-.954,1.284,.046,2.739,2.576,(0xe1d6b7,11),2)
                box(a*3.136,-.955,.46,.057,2.729,.16,paint)
            box(0,-2.283,1.29,6.159,.079,2.597,mem,2)
            box(0,0,2.673,6.757,5.226,.147,paint,2)
            for b in (-1,1):
                # The sloped canvas has three contrasting seams and a
                # separate ridge. Eaves meet a shallow canvas valance.
                pts=[(-3.406,2.62*b,2.791),(3.406,2.62*b,2.791),
                     (2.266,0,3.924),(-2.266,0,3.924)]
                panel(*pts,mem,.072)
                for j in (-1,0,1):
                    beam((j*2.12,.039*b,3.916),(j*2.84,2.622*b,2.799),.091,.023,paint)
                panel((b*3.411,-2.619,2.79),(b*3.411,2.619,2.79),
                      (b*2.286,.031,3.914),(b*2.286,-.031,3.914),mem,.071)
            tube((-2.316,0,3.919),(2.316,0,3.919),.067,paint)
            box(0,2.591,2.488,6.76,.096,.356,paint,2)
            box(0,2.644,2.33,6.714,.028,.046,mem)
            lettering(caption,(0,2.653,2.532),(0,1),4.181,.241,lit)
            box(0,1.849,.518,5.12,.86,1.074,paint,2)
            box(0,1.851,1.098,5.251,1.026,.091,teak,2)
            box(0,2.289,.583,4.963,.051,.739,(0xf1ddac,1))
            lettering(sub,(0,2.318,.59),(0,1),4.013,.209,dark)
            box(1.578,-1.692,.479,2.597,.764,1.028,steel,2)
            box(1.578,-1.692,1.028,2.693,.826,.099,rim,2)
            box(-2.16,-1.687,.974,1.188,.876,2.026,light,2)
            box(-2.16,-1.243,1.157,1.057,.067,1.369,glass,2)
            for j in range(4):box(-2.16,-1.204,.66+j*.309,1.038,.026,.027,rim)
            # Condiments, trays, and a card reader on every counter.
            for j in range(3):
                u=1.75-j*.183
                tokyo_disc(u,1.781,1.137,1.364,.065,[(0xc54827,3),yellow,jade][j],n=9)
                tokyo_disc(u,1.781,1.356,1.421,.031,light,n=9)
            for j in range(2):
                box(-.082-j*.774,1.786,1.171,.688,.606,.072,steel)
                box(-.082-j*.774,1.786,1.209,.639,.563,.023,(0x965929,10))
            box(-2.165,1.953,1.2,.442,.283,.129,dark)
            box(-2.165,1.944,1.337,.38,.094,.219,ink)
            box(-2.165,1.998,1.345,.281,.034,.144,glass)
            for u in (-2.46,2.46):
                tube((u,2.294,2.653),(u,2.294,2.217),.024,dark)
                tokyo_disc(u,2.294,2.042,2.244,.14,lit,n=10)
            # Menu panels use separate support feet, leaving a side gap.
            box(-2.766,2.763,.747,.727,.111,1.,wood,2)
            box(-2.766,2.824,.752,.654,.026,.918,(0x25463c,0))
            lettering('No. %02d'%(i+1 if side<0 else i+7),(-2.766,2.839,1.027),(0,1),.566,.111,light)
            for j in range(3):
                box(-2.81,2.84,.883-j*.123,.427-.044*j,.014,.027,light)
            for u in (-3.054,-2.482):
                for d in (-1,1):
                    beam((u+d*.023,2.772+d*.266,-.055),(u+d*.023,2.77,1.233),.043,.044,wood,2)
    tokyo_site('Market terrace',0,0,y)
    for x in (90,116):
        for j,z in enumerate((32.,44.,56.,65.)):
            for side in (-1,1):
                tokyo_bench(x,z+side*1.336,False)
                for u in (-.733,.733):
                    beam((x+u,z+side*.51,-.069),(x+u,z+side*.327,.827),.081,.091,dark,2)
            for k in range(7):
                box(x,z+.149*(k-3),.795,2.241,.141,.095,teak,2)
            tube((x,z,-.047),(x,z,3.317),.085,rim,2,10)
            tokyo_disc(x,z,.002,.11,.29,dark,2,14)
            for k in range(12):
                t0=k*pi/6;t1=t0+pi/6
                def pp(a,r,h):return (x+r*cos(a),z+r*sin(a),h)
                c=(palette[(j+x//10)%5],11) if k%2 else mem
                panel(pp(t0,2.254,2.364),pp(t1,2.254,2.364),pp(t1,.043,3.214),pp(t0,.043,3.214),c,.041)
                beam(pp(t0,.017,3.169),pp(t0,2.231,2.311),.035,.037,steel)
                beam(pp(t0,2.232,2.297+.003*(k%2)),pp(t1,2.232,2.297+.003*(k%2)),.039,.169,c,2)
    for x in (71.22,134.394):
        for z in (29.,46.,63.):
            box(x,z,.072,1.06,1.06,.237,con,2)
            tube((x,z,.002),(x,z,4.921),.101,steel,2)
            box(x+.08,z,4.827,1.514,.068,.067,steel)
            banner=(0xa04a37 if z<46 else 0x2c6e63,11)
            box(x+.058,z,3.671,1.322,.059,2.304,banner,2)
            lettering('TOKYO',(x+.058,z+.033,4.29),(0,1),1.22,.187,light)
            lettering('春',(x+.058,z+.034,3.521),(0,1),.746,.765,light)
            box(x+.058,z+.039,2.714,1.09,.032,.06,yellow)


def tokyo_stables():
    """Six detached quarantine barns in the measured exercising oval."""
    global frame
    h=-.01413
    pine=(0x275546,3)
    wooddark=(0x513d2f,10)
    mint=(0x537d6b,3)
    plaster=(0xdedaca,7)
    for j,z in enumerate((-17.6,-1.244,15.111)):
        tokyo_site('International stable row %d'%(j+1),0,0,h)
        for side in (-1,1):
            x=214+side*21
            num=2*j+int(side>0)+1
            # Two stalls open onto a gated grass turnout. The inner
            # service doors remain closed in this infield visit.
            frame=tokyo_at((x,z,0,side,h,0.,0.))
            box(0,0,.074,13.954,10.712,.262,con,1)
            box(0,-.512,1.717,12.591,7.614,3.216,plaster,2)
            box(0,-.524,.543,12.666,7.654,.89,(0x826650,7),2)
            for k in range(-11,12):
                box(k*.541,-4.34,1.96,.045,.083,2.622,(0xc2c4b3,7))
            for d in (-1,1):
                box(d*6.321,-.524,1.997,.112,7.62,2.941,pine,2)
                for m in range(13):
                    box(d*6.376,-3.867+m*.561,1.901,.067,.035,2.603,mint)
                # Narrow side clerestories.
                for t in (-2.425,.967):
                    box(d*6.441,t,2.069,.106,2.136,1.094,light,2)
                    box(d*6.497,t,2.09,.072,1.98,.927,glass)
                    for k in range(3):
                        box(d*6.534,t-.503+k*.507,2.09,.029,.043,.907,steel)
                # Deep shaded opening, split timber doors, iron latches.
                u=d*3.251
                box(u,3.33,1.701,4.244,.13,3.018,wooddark,2)
                box(u,3.399,1.572,3.91,.072,2.748,(0x1f302e,0),2)
                for k in (-1,1):
                    p=u+k*.953
                    box(p,3.46,.962,1.85,.105,1.497,teak,2)
                    for m in range(9):
                        box(p+(.196*(m-4)),3.517,.959,.173,.026,1.392,
                            [(0x9b7047,10),(0x845f3b,10),(0xa37a4e,10)][m%3])
                    for y in (.331,1.584):
                        box(p,3.551,y,1.807,.052,.111,wooddark,2)
                    beam((p-k*.799,3.593,.343),(p+k*.799,3.593,1.569),.061,.092,wooddark)
                    box(p-k*.736,3.625,1.17,.218,.056,.084,rim)
                    for m in range(9):
                        tube((p+.198*(m-4),3.475,1.699),(p+.198*(m-4),3.475,2.919),.023,steel,0,6)
                tube((u-2.159,3.55,3.083),(u+2.159,3.55,3.083),.083,rim,2)
                box(u,3.492,2.935,3.857,.089,.109,mint,2)
                box(u,3.491,1.704,3.837,.131,.088,pine,2)
                for xx in (-2.05,2.05):
                    box(u+xx,3.52,1.601,.141,.143,2.979,mint,2)
                # Individual side gate beneath the eaves.
                box(d*5.899,3.43,1.432,.688,.188,2.52,pine,2)
                box(d*5.893,3.533,1.863,.484,.066,.557,glass)
            for u in (-6.442,0,6.442):
                beam((u,4.771,.176),(u,4.771,3.467),.14,.141,light,2)
                beam((u,4.762,2.718),(u,4.07,3.481),.091,.109,rim)
            sign(0,4.859,2.636,1.042,.68,'%02d'%num,'BARN',(0,1),pine,True)
            # Folded metal hipped roof and vented ridge, all supported.
            poly=[(-6.986,-5.413),(6.986,-5.413),(6.986,5.413),(-6.986,5.413)]
            top=[(-4.874,-.628),(4.874,-.628),(4.874,.628),(-4.874,.628)]
            box(0,0,3.41,14.073,10.882,.244,mint,2)
            prism([frame(*p,3.487) for p in poly],[frame(*p,4.819) for p in top],pine,2)
            for t in (-1,1):
                for i in range(-9,10):
                    beam((i*.701,5.424*t,3.49),(i*.498,.626*t,4.829),.028,.041,mint)
                tube((-7.03,5.429*t,3.403),(7.03,5.429*t,3.403),.179,rim,2)
                for i in (-1,1):
                    tube((i*6.93,5.407*t,-.021),(i*6.93,5.407*t,3.403),.119,rim,2)
            box(0,0,5.052,9.288,1.017,.491,ink,2)
            for t in (-.512,.512):
                for k in range(4):box(0,t,4.911+.104*k,9.183,.057,.038,mint)
            box(0,0,5.289,9.666,1.355,.105,pine,2)
            # Grass paddocks are shallow and gated. No full-block collider
            # spans the path between the two rows.
            for s in (-1,1):
                for i in range(3):
                    t=-4.596-2.142*i
                    tube((s*5.731,t,-.074),(s*5.731,t,1.364),.121,light,2)
                for y in (.48,.916,1.279):
                    beam((s*5.731,-8.906,y),(s*5.731,-4.39,y),.079,.11,light,2)
            for i in range(1,5):
                u=(i-2.5)*2.2924
                tube((u,-8.884,-.074),(u,-8.884,1.371),.119,light,2)
            for y in (.48,.916,1.279):
                beam((-5.797,-8.906,y),(5.797,-8.906,y),.078,.116,light,2)
            if side<0:
                # The older native oval includes a small dirt half. Cover
                # only the inside of these three paddocks with grass.
                box(0,-6.907,-.014,11.38,3.879,.103,(0x6f8b3d,4),1)
    tokyo_site('Exercise ring rail',214.75,-2.015,h)
    # Fitted to the inside of the original oval. The northeast service
    # opening is left clear. Its existing outer hedge remains unchanged.
    line=[]
    for cx,start in ((-20.,pi*.5),(20.,pi*1.5)):
        for k in range(37):
            a=start+k*pi/36
            point=V((cx+31.6*cos(a),30.72*sin(a),0))
            point.y+=point.x*.0217
            line.append(point)
    # Subdivide the two straight portions. Keep an opening at the
    # entrance and both cross-service lanes by skipping those spans.
    extra=[]
    for a,b in zip(line,line[1:]+line[:1]):
        count=ceil((b-a).length/2.91)
        extra.extend(a.lerp(b,i/count)for i in range(count))
    for a,b in zip(extra,extra[1:]+extra[:1]):
        if abs(a.x)<5.63 or abs(a.y)<3.1:continue
        tube(a-Z*.071,a+Z*1.224,.084,light,2)
        for u,d in ((1.19,.113),(.659,.071)):
            tube(a+Z*u,b+Z*u,d,light,2)
    tokyo_mark(6.034,27.751,5.094,1.575,'国際厩舎','INTERNATIONAL    STABLES',pine)


def tokyo_rose_walk():
    """The infield rose tunnel and low spring planting behind Turf Vision."""
    global frame
    rng.seed(1000609)
    section('06 Infield | Rose tunnel',0,True)
    frame=tokyo_at((-27.91,55.25,1.,0.,-3.45173,0.,0.))
    darkgreen=(0x234a35,3)
    crowns.clear()
    flowers=[]
    def roses(x,t,y,r):
        crown(x,t,y,r,rng.choice([0x315936,0x4b6732,0x526b31,0x49602b,0x709135]))
        pts,ix,_=crowns[-1]
        center=(pts[0]+pts[-1])*.5
        color=rng.choice([0xd95373,0xeda5ad,0xbc394b,0xf0c989,0xe9615d])
        for face in rng.sample(ix,6):
            a,b,c=[pts[k]for k in face[:3]]
            q=(a+b+c)/3
            n=(q-center).normalized()
            first=n.cross(V((.372,.57,.343))).normalized()
            second=n.cross(first)
            rad=rng.uniform(.057,.099)
            flowers.append((q,n,first,second,rad,color))
    def blossom():
        for q,n,first,second,r,col in flowers:
            p=q+n*.016
            pts=[q-n*.024,p+n*r*.53]
            fs=[];cc=[]
            for i in range(5):
                a=i*2*pi/5
                unit=sin(a)*first+cos(a)*second
                pts.append(p+unit*r+n*r*.205)
            for i in range(5):
                j=(i+1)%5
                fs.extend([(0,2+i,2+j),(1,2+j,2+i)])
                cc.extend([(col,19),(col if i%3 else 0xffd5b7,19)])
            mesh(pts,fs,cc)
        flowers.clear()
    # Curved steel ribs and spaced cross-struts leave both ends open.
    for i in range(7):
        x=-4.56+i*1.52
        for s in (-1,1):
            tube((x,s*1.911,-.099),(x,s*1.911,2.2),.082,darkgreen,2)
            box(x,s*1.911,.111,.316,.318,.323,(0xafa390,7),2)
        for j in range(13):
            a=j*pi/12
            u=1.911*cos(a);z=2.191+1.142*sin(a)
            if j:
                tube((x,lastu,lastz),(x,u,z),.079,darkgreen,2)
            if i==0 and j%2==0:
                tube((x-.01,u,z),(-x+.01,u,z),.056,jade,2)
            lastu,lastz=u,z
    for s in (-1,1):
        box(0,s*2.067,.127,9.96,.685,.399,(0x925e41,7),2)
        box(0,s*2.067,.321,10.096,.781,.115,(0xbb9575,7),2)
        for k in range(25):
            x=-4.779+k*.4
            roses(x,s*2.064,.55,rng.uniform(.32,.41))
        for i in (0,1,3,5,6):
            x=-4.56+i*1.52
            for k in range(7):
                roses(x+.091*sin(k*2),s*1.908,.901+.235*k,rng.uniform(.264,.362))
    for i in range(27):
        x=-4.55+i*.35
        for j in (0,2,4,6,8,10,12):
            if j in (2,4,8,10) and i%5==3:continue
            a=j*pi/12.
            roses(x,1.911*cos(a),2.192+1.142*sin(a),rng.uniform(.287,.449))
    section('06 Infield | Rose tunnel petals',116,True)
    blossom()
    for v in crowns[::6]:leafwork(*v)
    crowns.clear()
    section('06 Infield | Vision garden',0,True)
    frame=tokyo_at((0,0,1,0,-.58631,0,0))
    # South face toward the market. Existing display access at z>87
    # and the main approach at x=101 remain unobstructed.
    for x,z in ((118.,79.4),(126.,79.4),(76.,74.6),(83.,74.6)):
        box(x,z,.232,4.831,1.212,.558,(0x736d5f,7),2)
        box(x,z,.528,4.966,1.317,.117,(0xc9bea1,7),2)
        box(x,z,.596,4.684,1.051,.056,(0x523c27,10),2)
        for k in range(11):
            roses(x-2.15+k*.43,z+.159*cos(k*2),.789,rng.uniform(.341,.432))
    for x in (115.,123.,131.):
        tokyo_bench(x,75.17)
    frame=tokyo_at((112.17,79.712,-1,0,-.58631,0,0))
    tokyo_mark(0.,0.,3.128,1.52,'馬場内広場','INFIELD    /    EAST')
    section('06 Infield | Vision petals',101,True)
    blossom()
    for v in crowns[::4]:leafwork(*v)
    crowns.clear()


def build_tokyo_park(qa):
    global frame
    oldframe=frame
    saved=rng.getstate()
    oldtips=crowns[:]
    try:
        survey=json.loads((Path(qa)/'Park'/'site.json').read_text(encoding='utf8'))
        rng.seed(1000604)
        for item in survey['jumps']:
            tokyo_hurdle(item)
        tokyo_groves(survey)
        tokyo_market()
        tokyo_kids()
        tokyo_mini(survey['rail'])
        tokyo_stables()
        tokyo_rose_walk()
    finally:
        rng.setstate(saved)
        crowns[:]=oldtips
        frame=oldframe
