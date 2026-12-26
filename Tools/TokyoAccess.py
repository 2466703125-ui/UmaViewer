"""Pedestrian connections in Tokyo-stand coordinates. Local commissioning, spring 2025.
Way centre-lines registered with the existing TokyoDistrict transform.
Derived from OpenStreetMap © OpenStreetMap contributors (ODbL 1.0).
See TOKYO_ACCESS.md for sources, changes to the alignments and structural assumptions.
"""
def build_access(qa):
    import csv
    global frame
    folder=Path(qa)/'Access'
    folder.mkdir(exist_ok=True)
    sin2,cos2=sin(pi/90),cos(pi/90)
    def site(u,n,h):
        return V((cos2*u-sin2*n,sin2*u+cos2*n,h))
    def unity(p):
        a,b,h=site(*p)
        return round(a,5),round(h,5),round(b,5)
    def write(name,header,rows):
        with (folder/(name+'.csv')).open('w',encoding='utf-8',newline='') as f:
            w=csv.writer(f);w.writerow(header.split(','));w.writerows(rows)
    def sight(name,a,b,fov=65):
        shots.append(['access-'+name,*unity(a),*unity(b),fov])
    def spot(zh,en,p,to):
        u,y,n=unity(p);x,_,z=unity(to)
        spots.append([zh,en,u,y,n,round(math.degrees(atan2(x-u,z-n)),3)])
    def rad(p,r,temperature,power):
        lamps.append([*unity(p),r,temperature,power])
    spots=[];shots=[];walks=[];lamps=[];supports=[];profiles=[]
    alabaster=(0xebe9da,0);aluminium=(0xb4c1c0,3);iron=(0x314446,3)
    graphite=(0x556065,3);stone=(0xc8c0ae,7);putty=(0xb2ac9f,1);lead=(0x697d84,3)
    cypress=(0x1c514d,3);pine=(0x24695e,3);tint=(0x43616b,5)
    walnut=(0x9b6748,10);orange=(0xd99c38,12);ruby=(0x9c4442,3)
    soffit=(0xd4d2c6,11);silver=(0xdce1da,3);sky=(0x297791,3);enamel=(0xf3edde,0)
    pale=(0xc4cbcd,3);sun=(0xe4bc54,12);stoneband=(0x918f83,7)
    # u,n,h, half width. The first 28.66 m of the Keio route absorb the
    # offset from the supplied apron. Lead-in to JR skirts the original
    # west pavilion. Keep the former facade, opening and slopes intact.
    keio=[(-48,307.5,5.305,5),(-48,336.159,6.3,4.3),
          (-43.9855,436.8768,10.02,4.3),(-43.72,442.4,10.02,11.8),
          (-43.1,461.9,10.02,11.8),(-42.7995,467.4333,10.02,4.3),
          (-37.9559,596.8635,10.02,4.3),(-37.62,602.7,10.02,6.22),
          (-37.16,618.2,10.02,6.22),(-36.52,636.1,10.02,6.22)]
    jr=[(-311.5,274.55,5.305,4),(-324,274.55,5.93,4),(-340,282,6.81,4),
        (-382,282,8.88,4),(-396,274,8.88,4),(-411,248,8.88,4),
        (-416,236,8.88,4),(-424,230.73,8.88,4),(-442.0079,237.4924,8.88,4),
        (-485.8252,253.8151,9.11,4),(-523.8344,266.9796,9.3,4),
        (-556.3948,278.6133,9.48,4),(-569.0798,279.881,9.58,4),
        (-584.9686,281.2534,9.75,4),(-617.3064,284.0353,10.31,4),
        (-670.6265,313.7179,12.4,4),(-682.9273,337.66,13.23,4),
        (-690.0127,370.4452,14.12,4),(-700.6,422.55,14.14,4),
        (-704.4063,441.3574,14.14,4),(-708.4,459.9,14.14,4)]
    # Elevation at footings. Ground priority at the overlapping context edge
    # follows the actual paved apron. No false ground under the viaduct.
    from mathutils.bvhtree import BVHTree
    terrain=np.load(qa/'Geodata'/'land.npz')
    v=terrain['v'];faces0=terrain['faces']
    def patch(v0,fs):
        centre=v0[fs].mean(axis=1)
        mask=(centre[:,0]<60)&(centre[:,0]>-890)&(centre[:,1]>138)&(centre[:,1]<707)
        ix,idx=np.unique(fs[mask],return_inverse=True)
        return BVHTree.FromPolygons(v0[ix].tolist(),idx.reshape(-1,3).tolist(),all_triangles=True)
    terrain0=patch(v,faces0)
    survey=np.loadtxt(qa/'Survey'/'base_lm01-triangles.csv',skiprows=1,delimiter=',')[:,1:].reshape(-1,5)[:,[0,2,1]]
    terrain1=patch(survey,np.arange(len(survey)).reshape(-1,3))
    def grade(p):
        if -311.5<p.x<103.5 and 296<p.y<389:return 1.055
        ray=site(p.x,p.y,28)
        hits=[tree.ray_cast(ray,(0,0,-1))[0] for tree in (terrain0,terrain1)]
        return max((r.z for r in hits if r is not None),default=-.61)
    # Connect girders at exact mitres. Surface 3 exports a walkable top
    # and a collidable underside but no blocking transverse faces inside
    # the path. Edge parapets follow the same physical cross sections.
    connectors=[]
    def corridor(path,kind):
        global frame
        west=kind=='Honmachi'
        points=[V(q[:3]) for q in path];axis=[];mitre=[]
        for a,b in zip(points,points[1:]):
            f=b-a;f.z=0;axis.append(f.normalized())
        for i in range(len(points)):
            d0=axis[max(0,i-1)];d1=axis[min(len(axis)-1,i)]
            m=(d0+d1)/(1+d0.dot(d1))
            mitre.append(V((m.y,-m.x,0)))
        profiles.extend([[kind,i,*path[i],*unity(p)] for i,p in enumerate(points)])
        leading=[V((-300,274.55,5.305))] if west else [V((-48,302.1,5.305))]
        walk=leading+points[:-1]+[points[-1].lerp(points[-2],.25)]
        connectors.append(walk)
        for tag,seq in [('out',walk),('in',walk[::-1])]:
            walks.extend([['access-'+kind.lower()+'-'+tag,*unity(p)] for p in seq])
        derivative=0;last_edge=last_crown=0
        for i,(start,end) in enumerate(zip(points,points[1:])):
            width=path[i][3];endwidth=path[i+1][3]
            d=axis[i];L=(end-start).dot(d);slope=(end.z-start.z)/L
            assert 0<L and abs(slope)<.055
            terminal=i==len(points)-2
            gate=i==(4 if west else 3)
            memorial=west and i>=8 and i<=17
            truss=not west and i in (1,5)
            swell=(not west and i in (2,4,6))
            hall=gate or terminal or swell or (i==7 and not west) or (i==18 and west)
            spine=V((d.y,-d.x,0))
            ribs=aluminium if not west else cypress
            white=soffit if west else enamel
            eave=4.47 if hall else (3.93 if west else 4.21)
            if not west and i==0:eave=4.03
            camber=.62 if truss else .32 if not hall else .24
            prefix='11 Access | %s %02d'%(kind,i)
            def station(x,y,h=0):
                t=y/L
                # Offset tapers at each change of direction. Distances x are
                # true cross-track offsets, including across wide gate bays.
                return start.lerp(end,t)+mitre[i].lerp(mitre[i+1],t)*x+Z*h
            def place(x,y,h):return site(*station(x,y,h))
            def part(label,limit=0):
                global frame
                section(prefix+' '+label,limit,True);frame=place
            def w(y):return width+(endwidth-width)*y/L
            def jamb(y,wid,depth,z0,z1,color=iron,flag=2):
                box(0,y,(z0+z1)/2,wid,depth,z1-z0,color,flag)
            def strip(l,r,left,right,y0,y1,z,th,c,flag=0,side=None):
                top=[T(p) for p in [(l,y0,z),(r,y0,z),(right,y1,z),(left,y1,z)]]
                prism([p-Z*th for p in top],top,c,flag,side)
            part('deck')
            floor_tile=((0x99958a,1) if west else (0x9f988e,1)) if terminal or gate else ((0xa8a496,1) if west else putty)
            segments=max(1,ceil(L/5.45)) if abs(slope)>.0001 else 1
            factors=(-1,-.77,-.625,-.35,0,.35,.625,.77,1) if abs(slope)>.0001 else (-1,1)
            for j in range(segments):
                low=L*j/segments;high=L*(j+1)/segments
                for q0,q1 in zip(factors,factors[1:]):
                    strip(q0*w(low),q1*w(low),q0*w(high),q1*w(high),low,high,0,.15,
                          floor_tile,3,con)
            # Width approximately 2.8 m beyond each 3 m-spaced main girder.
            for x in (-1.5,1.5):
                beam((x,.005,-.56),(x,L-.005,-.56),.103,.811,lead,2)
                for h in (-.974,-.193):beam((x,.005,h),(x,L-.005,h),.573,.08,graphite,2)
            # A measured approach. Roof pitch of 4.5 m on the station bridge.
            pitch=4.5 if truss else 4.76 if west else 5.1
            ribsN=max(1,round(L/pitch))
            stations=[j*L/ribsN for j in range(ribsN+1)]
            if not west and i==5:stations=[4.5*j for j in range(29)]+[L]
            # Cover the interfaces between the different roof profiles with
            # transverse folded flashing. A single joint serves both sides.
            if i and (abs(last_edge-eave)>.01 or abs(last_crown-camber)>.01):
                for k0 in range(12):
                    xx=k0/6-1;yy=(k0+1)/6-1
                    a0=min(last_edge+last_crown*(1-xx*xx),eave+camber*(1-xx*xx))
                    a1=max(last_edge+last_crown*(1-xx*xx),eave+camber*(1-xx*xx))
                    b0=min(last_edge+last_crown*(1-yy*yy),eave+camber*(1-yy*yy))
                    b1=max(last_edge+last_crown*(1-yy*yy),eave+camber*(1-yy*yy))
                    p=[T(p0) for p0 in [(xx*(width+.27),-.04,a0-.09),(xx*(width+.27),-.04,a1+.056),
                                         (yy*(width+.27),-.04,b1+.056),(yy*(width+.27),-.04,b0-.09)]]
                    prism(p,[p0+site(d.x*.08,d.y*.08,0) for p0 in p],silver,2)
            last_edge=eave;last_crown=camber
            for j,y in enumerate(stations[:-1]):
                ww=w(y)
                beam((-ww,y,-.381),(ww,y,-.381),.248,.452,lead,2)
                for x in (-1,1):
                    beam((1.48*x,y,-.873),((ww-.38)*x,y,-.263),.12,.19,aluminium)
                    xx=(ww-.16)*x
                    if truss or memorial or not hall:
                        beam((xx,y,.12),(xx,y,eave),.167,.183,ribs,2)
                    else:beam((xx,y,.12),(xx,y,eave),.37,.414,alabaster,2)
                    if truss:
                        ny=stations[j+1]
                        beam((xx,y,.224 if j%2==0 else eave-.08),
                             ((w(ny)-.16)*x,ny,eave-.08 if j%2==0 else .224),.217,.185,ribs,2)
                beam((-ww+.11,y,eave-.097),(ww-.11,y,eave-.097),.205,.25,ribs,2)
                for signum in (-1,1):
                    beam(((ww-.183)*signum,y,eave-1.02),
                         ((ww-1.25)*signum,y,eave-.193),.14,.14,ribs,2)
            for side in (-1,1):
                def edge(offset,y,h):return ((w(y)-offset)*side,y,h)
                # Enclosed plinth and cap with visible tubes in the openings.
                beam(edge(.093,0,-.21),edge(.093,L,-.21),.179,.77,lead,2)
                beam(edge(.22,0,.419),edge(.22,L,.419),.17,.838,stone if not west else cypress,2)
                beam(edge(.215,0,.845),edge(.215,L,.845),.222,.083,aluminium,2)
                for z in (1.015,1.194):tube(edge(.27,0,z),edge(.27,L,z),.059,steel,2,6)
                beam(edge(.06,0,eave+.058),edge(.06,L,eave+.058),.211,.46,ribs,2)
                for j in range(ceil(L/2.25)):
                    y=j*L/ceil(L/2.25)
                    beam(edge(.27,y,.866),edge(.27,y,1.194),.055,.056,aluminium,2)
            # Broad central vault and perimeter fascias.
            def arc(q,y,h=0):
                return ((w(y)+.27)*q,y,eave+camber*(1-q*q)+h)
            samples=np.linspace(-1,1,11 if truss else 5)
            for j,(q,r) in enumerate(zip(samples,samples[1:])):
                top=[T(p) for p in (arc(q,0),arc(r,0),arc(r,L),arc(q,L))]
                prism([p-Z*.085 for p in top],top,lead,2,white)
                if j>0:beam(arc(q,0,-.101),arc(q,L,-.101),.063,.055,light)
            # Thermal breaks and inset tile borders.
            part('ceiling and paving',222)
            for x in (-1,1):
                for inset,wid,col,z in [(.449,.185,stoneband,.007),(.573,.033,brass,.008)]:
                    strip((width-inset)*x-wid/2,(width-inset)*x+wid/2,
                          (endwidth-inset)*x-wid/2,(endwidth-inset)*x+wid/2,0,L,z,.017,col)
                for y,t in zip(stations,stations[1:]):
                    p=(w(y)-.39)*x
                    beam((p,y,.167),(p,t,.167),.072,.047,lead)
            strip(-2.62,-2.31,-2.62,-2.31,0,L,.009,.023,sun)
            for y in stations[:-1]:
                beam((-w(y)+.35,y,.006),(w(y)-.35,y,.006),.058,.013,lead)
                for x in (-1,1):
                    q=(w(y)-.69)*x
                    box(q,y+.42,eave-.12,.134,.112,.253,graphite)
                    beam((q,y-.02,eave-.256),(q,y+.61,eave-.256),.191,.057,silver)
            if hall and not swell:
                spacing=2.94 if gate else 4.32
            else:spacing=4.5 if truss else 5
            count=max(1,round(L/spacing))
            for j in range(count):
                y=L*(j+.5)/count;ww=w(y)
                for x in [-1.84,1.84] if ww<7 else [-8,-4,0,4,8]:
                    hanger=camber*(1-(x/(ww+.27))**2)+.117
                    for delta in (-.84,.84):
                        box(x,y+delta,eave-.17+.5*hanger,.042,.059,hanger+.026,graphite)
                    box(x,y,eave-.228,.31,min(L*.8,2.31),.13,graphite)
                    box(x,y,eave-.31,.227,min(L*.78,2.21),.045,lit)
                    for shift in (-.046,.046):box(x+shift,y,eave-.336,.018,1.98,.009,enamel)
                rad(station(0,y,eave-.31),6.8 if hall else 5.4,.45 if west else .28,.77 if hall else .56)
                if ww>=7:
                    for x in (-7,7):rad(station(x,y,eave-.31),5.6,.58,.78)
            for y in stations[:-1]:
                for q,r in zip(samples,samples[1:]):
                    beam(arc(q,y,-.136),arc(r,y,-.136),.095,.11,ribs)
            # Aligned tactile paving with raised strips, drain slots and expansion joints.
            part('joints and fittings',87)
            for off in (-.114,-.041,.041,.114):
                strip(-2.465+off-.014,-2.465+off+.014,-2.465+off-.014,-2.465+off+.014,
                      0,L,.015,.009,(0xf5ce62,12))
            for y in stations[:-1]:
                for s0 in (-1,1):
                    xx=(w(y)-.176)*s0
                    for h in (.799,3.463):
                        box(xx-s0*.103,y,h,.137,.317,.271,graphite)
                        for dz in (-.077,.077):
                            box(xx-s0*.183,y,h+dz,.036,.061,.061,aluminium)
                    # Vertical joints in stone parapets and periodic drain inlets.
                    beam(((w(y)-.309)*s0,y,.19),((w(y)-.309)*s0,y,.78),.019,.023,rim)
                    x=(w(y)-.446)*s0
                    box(x,y+.28,.013,.179,.43,.012,iron)
                    for b0 in range(6):box(x,y+.107+.069*b0,.026,.165,.021,.016,steel)
            # Pier axes. Along the station bridge, measured from the station,
            # cantilever 13.5 m, 31.5 m, 40.5 m and 44 m.
            part('supports')
            if not west and i==5:
                piers=[0,L-85.5,L-45,L-13.5]
            elif not west and i==1:
                piers=[0,27.2,61,96]
            else:
                piers=[L*q/ceil(L/20) for q in range(ceil(L/20))]
            if not west and i==0:piers=[8.65,20.8]
            if west and i==0:piers=[8.55]
            for y in piers:
                p=station(0,y);ground=grade(p)
                stepdown=p.z-ground
                if stepdown<1.42:raise ValueError((kind,i,y,'pier clearance',stepdown))
                supports.append([kind,i,round(y,4),*unity(p),round(ground,5),round(stepdown,4)])
                if not west and i==5 and y>110:
                    for x in (-1.57,1.57):
                        beam((x,y,-stepdown-.62),(x,y,-1.38),.75,.74,graphite,2)
                        beam((x,y,-stepdown),(x,y,-stepdown+.76),1.1,1.1,con,2)
                        beam((x,y,-stepdown+.41),(-x,y,-1.66),.11,.11,iron,2)
                else:
                    tube((0,y,-stepdown-.95),(0,y,-1.31),1.649,stone,2,12)
                    tube((0,y,-stepdown-.58),(0,y,-stepdown+.45),2.3,con,2,12)
                    tube((0,y,-1.924),(0,y,-1.416),1.94,stone,2,12)
                box(0,y,-1.566,5.06,1.813,.389,con,2)
                for x in (-1.5,1.5):
                    box(x,y,-1.206,.771,.77,.397,iron,2)
                    for h in (-1.36,-1.29,-1.19,-1.095,-1.01):
                        box(x,y,h,.795,.793,.035,aluminium)
            # Entrance halls. Ticket aisles including the central lane stay open.
            if gate or terminal:
                label=('西門' if west else '正門') if gate else ('府中本町駅' if west else '府中競馬正門前駅')
                english=('WEST GATE' if west else 'MAIN GATE') if gate else ('FUCHUHOMMACHI    /    JR' if west else 'FUCHUKEIBA-SEIMOMMAE    /    KO46')
                part('admission and gatehouse')
                mid=L*.52;ww=min(width,endwidth)
                for s0 in (-1,1):
                    x=s0*(ww-.64)
                    box(x,mid,1.971,1.03,L*.835,3.91,alabaster,2)
                    box(x-s0*.51,mid,.554,.089,L*.79,.93,stoneband,2)
                    box(x-s0*.536,mid,1.96,.093,L*.742,1.445,tint,2)
                    for y in np.linspace(.131*L,.87*L,6):
                        box(x-s0*.581,y,1.951,.086,.089,1.465,iron)
                    box(x-s0*.584,mid,1.199,.198,L*.77,.111,aluminium,2)
                    box(x-s0*.534,mid,3.14,.13,L*.808,.125,sky if not west else pine)
                    # Staff windows with a glazed transom, shelf and ticket aperture.
                    inward=(-s0,0)
                    box(x-s0*.597,mid,2.381,.054,L*.738,.052,aluminium)
                    for q in (-.238,0,.238):
                        yc=mid+L*q
                        box(x-s0*.611,yc,1.574,.032,.924,.56,iron)
                        box(x-s0*.634,yc,1.564,.015,.818,.476,(0x708283,5))
                        box(x-s0*.651,yc,1.383,.042,.382,.108,graphite)
                        box(x-s0*.657,yc,1.237,.197,1.02,.047,steel)
                        box(x-s0*.614,yc,2.051,.015,.214,.214,putty)
                        for hh in [2.009,2.042,2.075]:
                            box(x-s0*.626,yc,hh,.012,.154,.017,graphite)
                    box(x-s0*.59,mid,2.885,.057,3.31,.356,cypress if west else iron)
                    lettering('ご案内    /    INFORMATION' if gate else 'きっぷ    /    TICKETS',
                              (x-s0*.625,mid,2.885),inward,3.082,.179,lit)
                # Small kiosks span the sides of the entrance hall.
                maxrow=2 if ww<5 else 3 if ww<8 else 6
                for j in range(-maxrow,maxrow):
                    x=(j+.5)*1.58
                    box(x,mid,.48,.324,1.816,.956,steel,2)
                    box(x,mid,1.008,.36,1.88,.134,graphite,2)
                    for s0 in (-1,1):
                        box(x,mid+s0*.626,1.097,.27,.373,.093,iron,2)
                        box(x,mid+s0*.623,1.147,.217,.227,.015,(0x8ddff2,9))
                        box(x,mid+s0*.91,.917,.176,.083,.108,(0x6bc596,9))
                        box(x,mid+s0*.934,.389,.215,.044,.539,pine if west else sky)
                        for h in (.201,.245,.289):
                            box(x,mid+s0*.961,h,.141,.015,.015,iron)
                        box(x,mid+s0*.923,.741,.243,.041,.096,graphite)
                        box(x,mid+s0*.947,.749,.168,.012,.025,steel)
                    box(x,mid,.057,.342,1.84,.114,graphite)
                    box(x,mid,1.079,.209,.436,.012,iron)
                    for j0 in (-.17,-.112,.112,.17):
                        box(x,mid+j0,1.088,.139,.014,.008,steel)
                for side in (-1,1):
                    sign(0,mid+side*2.01,3.49,min(2*ww-1.61,11.48),1.07,label,english,
                         (0,side),cypress if west else iron,True)
                    for x in (-2.448,2.448):
                        box(x,mid+side*2.01,4.346,.067,.082,.71,aluminium)
                    for x in [-2.46,2.46]:
                        box(x,mid+side*1.523,.009,.57,.462,.014,sun)
                for x in (-1.58,1.58):
                    for y in (mid-1.99,mid+1.99):
                        box(x,y,.012,.439,.141,.011,(0x167363,2))
                if not west and gate:
                    for x in (-7.97,-5.42,5.42,7.97):
                        tube((x,L*.266,0),(x,L*.266,4.45),.489,stone,2,12)
                        tube((x,L*.736,0),(x,L*.736,4.45),.489,stone,2,12)
                    for x in (-8.85,8.85):
                        rad(station(x,L*.50,3.05),5,.43,.7)
                if terminal:
                    # Closed platform-side boundary and adjacent ticket machines.
                    jamb(L-.126,2*ww,.252,0,eave+.22,stone)
                    jamb(L-.278,2*ww-.4,.08,1.53,3.44,tint)
                    for x in np.arange(-ww+.16,ww,1.251):
                        box(x,L-.338,2.496,.092,.079,1.94,aluminium)
                    for s0 in (-1,1):
                        for j in range(2):
                            x=(1.37+1.134*j)*s0
                            box(x,L-.79,1.21,1.092,.77,2.42,aluminium,2)
                            box(x,L-1.188,1.28,.77,.105,.648,iron,2)
                            box(x,L-1.246,1.28,.659,.018,.522,(0x82bcc6,9))
                            box(x,L-1.174,2.158,1.051,.089,.344,cypress if west else sky)
                            lettering('きっぷ',(x,L-1.223,2.16),(0,-1),.65,.165,lit)
                            box(x,L-1.266,1.427,.618,.018,.114,tint)
                            for row in range(2):
                                for col in range(-1,2):
                                    box(x+.188*col,L-1.263,1.137+row*.138,.151,.012,.094,pine if west else sky)
                            box(x,L-1.213,.815,.803,.155,.119,steel,2)
                            box(x,L-1.178,.555,.556,.065,.083,graphite)
                    sign(0,L-.55,3.934,5.6,.807,'のりば','PLATFORMS',(0,-1),graphite,True)
                    box(0,L-.868,-.79,ww*2,1.62,1.19,lead,2)
                    # Back-of-house mass, on the railway side of the paid area.
                    if west:
                        box(-20.5,L-9,-2.686,32.52,30.61,9.91,stone,2)
                        box(-20.5,L-9,2.87,32.56,30.64,1.22,graphite,2)
                        box(-20.5,L-9,3.82,33.4,31.73,.712,silver,2)
                        for k in range(14):
                            box(-4.159,L-23.3+k*2.16,2.822,.23,.175,1.41,light)
                    else:
                        box(0,L+4.529,-.98,23.6,9.086,7.2,stone,2)
                        box(0,L+4.529,3.41,23.72,9.084,1.64,tint,2)
                        box(0,L+4.529,4.45,24.15,9.24,.452,silver,2)
                        for j in range(11):
                            x=11.89+j*9.21
                            for y in [L+5.81,L+11.019]:
                                tube((x,y,-3.72),(x,y,2.509),.233,iron,2)
                            box(x,L+8.73,2.529,9.18,7.451,.317,stone,2)
                            box(x,L+8.73,-1.159,9.208,7.36,2.064,con,2)
                            box(x,L+5.21,-.104,9.208,.25,.046,sun)
            # A succession of plaques rather than reusing protected photographs.
            if memorial and i in (8,9,10,13,14,16,17):
                part('derby gallery',170)
                editions={8:(2012,'ディープブリランテ'),9:(2014,'ワンアンドオンリー'),
                          10:(2016,'マカヒキ'),13:(2018,'ワグネリアン'),
                          14:(2020,'コントレイル'),16:(2022,'ドウデュース'),17:(2024,'ダノンデサイル')}
                year,horse=editions[i]
                x=width-.423;y=L*.48
                box(x,y,1.937,.145,5.258,2.132,cypress,2)
                box(x-.081,y,1.937,.027,5.03,1.89,(0x224243,0))
                for dh in (-.888,.888):box(x-.107,y,1.937+dh,.047,4.92,.039,brass)
                lettering(horse,(x-.122,y,2.06),(-1,0),4.53,.617,alabaster)
                lettering('%d    /    JAPANESE DERBY'%year,(x-.122,y,1.468),(-1,0),4.51,.22,brass)
                for q in (-2.222,2.222):
                    beam((x-.16,y+q,.849),(x-.16,y+q,3.64),.081,.075,ribs,2)
            if (not west and i in (1,5)) or (west and i in (2,9,14,17)):
                part('wayfinding',201)
                y=L*.528
                if not west and i==1:jtxt,esub='正門','MAIN GATE'
                else:jtxt,esub=('府中本町駅','JR    FUCHUHOMMACHI') if west else ('府中競馬正門前駅','KEIO    KO46')
                sign(0,y-.114,3.229,4.81,.807,jtxt,esub,(0,-1),iron,True)
                sign(0,y+.114,3.229,4.81,.807,'東京競馬場' if i!=2 else 'フジビュースタンド',
                     'TOKYO RACECOURSE' if i!=2 else 'FUJI VIEW STAND',(0,1),cypress,True)
                for x in (-1.453,1.453):box(x,y,4.018,.053,.107,.821,silver)
            if i==0:
                part('threshold',186)
                for q in (-1,1):
                    box(q*(width-.33),.32,2.168,.33,.427,4.39,iron,2)
                    box(q*(width-.33),.557,1.51,.29,.063,.815,sky,2)
                box(0,.26,4.15,2*width+.257,.4,.323,ribs,2)
                # Stand ceiling is lower than the pedestrian bridge.
                box(0,.27,3.873,2*width,.23,.414,stone,2)
                for y in (1.69,1.98):
                    box(0,y,.012,2*width-.87,.233,.013,sun)
                sign(0,3.27,3.16,5.89,.847,'フジビュースタンド' if west else 'パドック',
                     'FUJI VIEW STAND   /   2F' if west else 'PADDOCK   /   FUJI VIEW STAND',(0,1),iron,True)
                sign(0,3.065,3.16,5.89,.847,'西門   府中本町駅' if west else '正門   府中競馬正門前駅',
                     'WEST GATE    /    JR' if west else 'MAIN GATE    /    KEIO',(0,-1),cypress,True)
                for x in (-1.94,1.94):box(x,3.16,3.858,.083,.094,.638,graphite)
            derivative+=L
        print('FUCHU_WALK',kind,round(derivative,3),flush=True)
    corridor(keio,'Keio')
    corridor(jr,'Honmachi')
    between=connectors[0][::-1]+[V((-48,274.55,5.305))]+connectors[1]
    walks.extend([['access-through',*unity(p)] for p in between])
    spot('京王正门前','Keio station',(-37.22,620.42,10.02),(-38,599,10.02))
    spot('竞马场正门','Main Gate',(-43.21,459.56,10.02),(-43.41,446,10.02))
    spot('府中本町站','Fuchuhommachi',(-705.11,444.968,14.14),(-703,431,14.14))
    spot('西门','West Gate',(-408.65,252.13,8.88),(-397,272,8.88))
    sight('keio',(-37.51,620.8,11.62),(-36.79,629,11.81))
    sight('keio-truss',(-39.17,580.11,11.62),(-41.8,495,11.92),72)
    sight('keio-structure',(-105,525,8.05),(-40,530,9.72),59)
    sight('main-gate',(-43.71,444.29,11.63),(-43.31,453,11.93),76)
    sight('paddock-entry',(-47.65,324.4,7.49),(-48,301.1,7.04))
    sight('jr',(-704.92,443.46,15.74),(-707,452.3,15.96))
    sight('jr-curve',(-665.1,310.9,13.81),(-679.4,331,14.47),70)
    sight('jr-gallery',(-634.49,294.07,12.73),(-644.87,303.84,13.65),72)
    sight('west-gate',(-407.8,253.04,10.53),(-399.99,267.81,10.86),68)
    sight('west-approach',(-351,282.55,8.98),(-327,277,7.86),66)
    sight('over-jr',(-542,343,236),(-524,292,5),66)
    sight('over-keio',(-191,519,154),(-46,469,6),64)
    write('routes','run,x,y,z',walks)
    write('shots','name,ex,ey,ez,tx,ty,tz,fov',shots)
    write('spots','zh,en,x,y,z,heading',spots)
    write('lights','x,y,z,r,warm,power',lamps)
    write('supports','bridge,bay,local_station,x,y,z,ground,clearance',supports)
    write('profiles','bridge,bay,u,n,h,halfwidth,x,y,z',profiles)
    frame=world
