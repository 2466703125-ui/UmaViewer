"""Kawasaki post-renovation grandstands, metres. Run from the Kawasaki HNG2 build.

The 'x' axis runs along racing direction, with the origin at the Stand 1 kink.
'd' increases *away* from the track. Heights are above the apron. Four public
floors, the second-floor bridge, venue names and seat types follow the operator:
https://www.kawasaki-keiba.jp/info/news/detail.html?did=574
https://www.kawasaki-keiba.jp/guide/beginners/pdf/beginnersgb2024.pdf pp.3-6
https://www.kawasaki-keiba.jp/seat/stand1/  and  /seat/stand2/

Footprint measurements adapted from MLIT Project PLATEAU, Kawasaki 2022
14131 Kawasaki-ku, public bldg 3D Tiles, data55.b3dm (LOD1 in this block).
At (139.709 E, 35.533 N) the front changes from (-37.2,19.5) through
(13.3,30.0) to (72.4,34.4) m east/north. The neighbouring facade extends
from (83.5,36.7) to (145.3,41.1). Model spans and the break are fitted to
these lines. Heights at the roofs are guided by 22.57 and 24.48 m envelopes.
The local apron datum, storey levels, shop bays, stair runs, structural grid,
light spacing and interior partitions are design estimates. No external mesh.
"""
from math import ceil, hypot, pi, sin, cos


def build(g, du=38.5, dn=-18.):
    """Build both stands, leaving the public path underneath the bridge open."""
    box, beam, prism, text, T = (g[k] for k in ('box','beam','prism','lettering','T'))
    section, route, shot, spot = (g[k] for k in ('section','route','shot','spot'))
    concrete=(0xb4b5b2,7)
    pearl=(0xedeee8,0)
    stone=(0xd6d3c7,1)
    tiles=(0xe4decc,1)
    soffit=(0xc2c7c5,7)
    alloy=(0xa7b6be,3)
    frame=(0x34464f,3)
    midnight=(0x192934,3)
    bronze=(0xa27b49,3)
    gold=(0xeeb339,12)
    vermilion=(0xd65323,2)
    mahogany=(0x80492f,10)
    teak=(0xb9895b,10)
    indigo=(0x183451,3)
    teal=(0x166456,3)
    clear=(0x91b9c6,5)
    navy=(0x385978,2)
    wine=(0x7c3941,2)
    cream=(0xffeeca,9)
    white=(0xe5f2ff,9)
    pixel=(0x4d93af,9)
    # Origin and yaw may change during native-course survey. All support,
    # glass, camera and route data use the exact same transformation.
    def at(x,d,h):
        return du+x, dn-d+max(x,0.)*.132, h

    def path(name, pts):
        assert all(hypot(q[0]-p[0],q[1]-p[1])>.4 for p,q in zip(pts,pts[1:])),name
        route(name,[at(*p) for p in pts])

    def slab(a,b,d,e,z,t,c,flag=2,edge=None):
        assert a<b and d<e and z<t,(a,b,d,e,z,t)
        if a<0<b:
            slab(a,0,d,e,z,t,c,flag,edge)
            slab(0,b,d,e,z,t,c,flag,edge)
        elif b<=0:
            box(*at((a+b)*.5,(d+e)*.5,(z+t)*.5),b-a,e-d,t-z,c,flag,edge)
        else:
            # A sheared east-west section preserves the real corner with a
            # continuous top and underside across the mitre at x=0.
            def cap(h):
                return [T(at(u,v,h)) for u,v in ((a,e),(b,e),(b,d),(a,d))]
            prism(cap(z),cap(t),c,flag,edge)

    def bar(a,b,w,h,c,k=2,n=4):
        if a[0]*b[0]<0:
            f=a[0]/(a[0]-b[0])
            m=(0,a[1]+f*(b[1]-a[1]),a[2]+f*(b[2]-a[2]))
            bar(a,m,w,h,c,k,n)
            bar(m,b,w,h,c,k,n)
        else:
            beam(at(*a),at(*b),w,h,c,k,n)

    def deck(a,b,d,e,h,col=tiles,th=.31):
        # Support top and solid underside. There is no wall across a tread.
        slab(a,b,d,e,h-th,h,col,3,soffit)

    def paint(a,b,d,e,h,col):
        # Paint has one visible face. A closed, millimetre-thick box made
        # its underside and edges shimmer across the floor at grazing angles.
        if a<0<b:
            paint(a,0,d,e,h,col)
            paint(0,b,d,e,h,col)
        else:
            g['mesh']([T(at(x,y,h+.007)) for x,y in ((a,e),(b,e),(b,d),(a,d))],
                      [(0,1,2,3)],col,0)

    def line(a,b,d,h,col=gold,w=.06):
        paint(a,b,d-w/2,d+w/2,h,col)

    def mark(x,d,h,w,t,txt,ink=white,sign=1):
        normal=(-.132*sign if x>0 else 0,sign)
        text(txt,at(x,d,h),normal,w,t,ink)

    def signboard(x,d,h,w,title,sub,tint=indigo,sign=1):
        slab(x-w/2,x+w/2,d-.08,d+.08,h-.405,h+.405,tint)
        slab(x-w/2+.012,x+w/2-.012,d-sign*.083-.004,d-sign*.083+.004,h-.383,h-.34,gold,0)
        mark(x,d-sign*.094,h+.123,w*.91,.34,title,white,sign)
        if sub:
            mark(x,d-sign*.094,h-.187,w*.90,.155,sub,cream,sign)

    def rail(a,b,height=1.1,col=alloy,pitch=1.78,embed=.02):
        # Actual handrails and uprights. Avoid a continuous collider through
        # the gap below the lower rail or across the ends of a passage.
        length=hypot(b[0]-a[0],b[1]-a[1])
        count=max(1,ceil(length/pitch))
        for i in range(count+1):
            x,d,h=(a[j]+(b[j]-a[j])*i/count for j in range(3))
            bar((x,d,h-embed),(x,d,h+height),.065,.065,col)
        for dz,w in ((.2,.034),(.56,.04),(height,.072)):
            bar((a[0],a[1],a[2]+dz),(b[0],b[1],b[2]+dz),w,w,col)

    windows=[]
    def curtain(a,b,d,h,t,gap=2.55):
        # The glazing is exported as a separate transparent HNG2 group.
        if a<0<b:
            curtain(a,0,d,h,t,gap)
            curtain(0,b,d,h,t,gap)
            return
        count=ceil((b-a)/gap)
        # Use the exact endpoints at the mitre. Rounding a jamb a fraction
        # beyond x=0 would split off a zero-width collider in slab().
        for i in range(count+1):
            left=a+(b-a-.092)*i/count
            slab(left,b if i==count else left+.092,d-.089,d+.089,h,t,alloy)
        for z in (h+.047,t-.047):
            slab(a+.09,b-.09,d-.079,d+.079,z-.046,z+.046,frame)
        if g.get('standGlass'):
            windows.append((a+.09,b-.09,d-.019,d+.019,h+.096,t-.096))
        else:
            rail((a,d,h),(b,d,h))
            slab(a+.09,b-.09,d-.02,d+.02,t-.48,t-.1,clear)

    def facade(a,b,d,h,t,doors,col=indigo,back=False):
        edge=a
        for x,width in sorted(doors):
            l,r=x-width*.5,x+width*.5
            assert l>edge and r<b
            # Butt the glazing and lintel against the door jambs. Leave
            # the original clear opening between the two projecting feet.
            curtain(edge,l-.127,d,h,t)
            for u in (l,r):
                slab(u-.127,u+.127,d-.18,d+.18,h+.29,t,col)
                slab(u-.147,u+.147,d-.19,d+.19,h,h+.29,alloy)
            slab(l+.127,r-.127,d-.174,d+.174,h+2.97,t,pearl)
            slab(l+.127,r-.127,d-.185,d+.185,h+2.82,h+2.97,col)
            slab(x-.42,x+.42,d-.201,d+.201,h+3.015,h+3.24,(0x40ae72,9),0)
            line(l+.12,r-.12,d+(.38 if back else -.38),h,gold,.14)
            edge=r+.127
        curtain(edge,b,d,h,t)

    # The top rear gallery used to stop 2.52 m above the visible landing.
    # Reserve a full-width flight within the existing footprint. Even the
    # narrower stand keeps 1.40 m behind the top step, clear of the windows.
    rearEdge,run,steps=31.15,.28,15
    rearTop=rearEdge+steps*run
    halfWidth=2.70
    def outside_wells(a,b,cores):
        for x in cores:
            yield a,x-halfWidth
            a=x+halfWidth
        yield a,b

    def rear_flight(x,middle,high,stand):
        # Both lane centres line up with the two existing flights. The
        # landing stays flat for the full 2.40 m and allows turning across.
        for j in range(steps):
            d=rearEdge+run*j
            h=middle+(high-middle)*(j+1)/steps
            deck(x-halfWidth,x+halfWidth,d-.018,d+run,h,stone,.30)
            line(x-2.51,x+2.51,d-.009,h,alloy,.017)
            line(x-2.51,x+2.51,d+.041,h,frame,.044)
            line(x-2.51,x+2.51,d+.088,h,gold,.025)
        for side in (-1,1):
            # Close the exposed cross-section of the 4F slab. Its lower
            # edge and the lowest tread clear the 3F cross aisle below.
            u=x+side*(halfWidth-.046)
            slab(u-.058,u+.058,rearEdge,rearTop,middle-.31,high-.012,pearl)
            u=x+side*2.545
            rail((u,rearEdge+.075,middle+.12),(u,rearTop,high+.01),.94,alloy,1.43)
            u=x+side*(halfWidth+.035)
            rail((u,23.55,high),(u,rearTop,high),1.10,alloy,1.53)
        # Keep navigation signs at ceiling height, out of the stair lane.
        signboard(x,rearTop+.20,high+3.46,4.4,'階段    3F','STAIRS    /    STAND '+str(stand),
                  teal if stand==2 else indigo,-1)
        roofBase=(21.17 if stand==1 else 21.87)-.31
        for u in (x-1.82,x+1.82):
            bar((u,rearTop+.20,high+3.86),(u,rearTop+.20,roofBase),.04,.04,alloy,0)

    def stairs(x,h,level,stand):
        """Two 15-tread runs with a 2.40 m landing and separate return."""
        side=halfWidth
        start,end,rear=23.5,28.75,rearEdge
        high=h+5.04
        middle=h+2.52
        # Recess the stair lining into the wall, retaining the exterior
        # and the full-width landing. Leave room for coats beside each rail.
        crown=high-.012 if level==2 else high
        for sign in (-1,1):
            u=x+sign*(side+.045)
            slab(u-.056,u+.056,start+.18,rear,h,crown,pearl)
            u=x+sign*(side+.053)
            slab(u-.064,u+.064,start,start+.18,h,crown,indigo)
        # The highest return opens onto the new flight. Keep the backing
        # wall below it instead of running a wall through the runner.
        slab(x-side,x+side,rear,rear+.15,h,middle-.13 if level==2 else high-.31,concrete)
        deck(x-side,x+side,end,rear,middle,stone)
        for direction,base,p0,sgn in ((1,h,start,-1),(-1,middle,end,1)):
            centre=x+sgn*1.35
            for j in range(15):
                a=p0+j*.35*direction
                b=a+.35*direction
                z=base+(j+1)*.168
                # Project the visible anti-slip nose 18 mm. The support and
                # underside share the lip, removing an ambiguous flush edge
                # between upper and lower treads on the return flights.
                lip=a-direction*.018
                deck(centre-1.345,centre+1.345,min(lip,b),max(lip,b),z,stone,.30)
                line(centre-1.18,centre+1.18,lip+direction*.009,z,alloy,.017)
                line(centre-1.18,centre+1.18,a+direction*.045,z,frame,.044)
                line(centre-1.18,centre+1.18,a+direction*.094,z,gold,.025)
            for u in (centre-1.29,centre+1.29):
                rail((u,p0+direction*.048,base+.12),(u,p0+direction*5.25,base+2.53),.94,alloy,1.44,embed=.065)
        # Protect the low underside of the return. A visible recessed panel
        # and wall stop the 1F approach, without an invisible stair volume.
        if level==0:
            slab(x+.04,x+side-.011,start,start+.12,h,middle-.04,pearl)
            slab(x+.12,x+side-.17,start-.04,start,h+.16,h+2.19,indigo)
            mark(x+1.35,start-.056,h+1.58,2,.36,'1F')
            mark(x+1.35,start-.056,h+.85,1.98,.17,'GRANDSTAND  '+str(stand),cream)
        if level==2:
            rail((x-side,start,high),(x,start,high))
            rear_flight(x,middle,high,stand)
        else:
            mark(x,rear-.015,middle+1.56,3.92,.48,
                 str(level+1)+'F    /    '+str(level+2)+'F',indigo)
            for u in (x-1.49,x+1.49):
                slab(u-.84,u+.84,rear-.123,rear-.004,middle+2.013,middle+2.09,cream,0)
        signboard(x,start-.42,h+3.79,5.1,'階段    '+str(level+2)+'F',
                  'STAIRS    /    STAND '+str(stand),teal if stand==2 else indigo)
        for u in (x-2.16,x+2.16):
            bar((u,start-.42,h+4.17),(u,start-.42,high-.3),.039,.039,alloy,0)

    def climb(x,floors):
        a,b=x-1.35,x+1.35
        pts=[(a,20,.034)]
        for level in range(floors):
            h=.034+5.04*level
            if level:
                pts.append((a,20,h))
            pts.extend(((a,23.12,h),(a,29.88,h+2.52),(b,29.88,h+2.52),
                        (b,23.12,h+5.04),(b,20,h+5.04)))
        return pts

    def seats(a,b,d,h,count,palette,monitor=False,desk=False,stool=False):
        """One shell per chair. Aisles between blocks stay clear down to the slab."""
        pitch=min((b-a-.12)/count,.78 if desk else .625)
        assert pitch>.437,(a,b,count,pitch)
        start=(a+b-pitch*count)/2
        finish=start+pitch*count
        if not desk:
            slab(start+.12,finish-.12,d-.078,d+.078,h+.293,h+.386,frame)
            supports=max(2,ceil((finish-start)/2.1)+1)
            for j in range(supports):
                x=start+.244+(finish-start-.488)*j/(supports-1)
                slab(x-.043,x+.043,d-.089,d+.089,h,h+.304,alloy)
        else:
            surface=teak if monitor else pearl
            slab(start,finish,d-1.02,d-.676,h+.702,h+.765,surface,2,frame)
            for j in range(0,count,2):
                x=start+(j+.5)*pitch
                slab(x-.058,x+.058,d-.914,d-.73,h,h+.703,alloy)
        # Construct in local d,h and reverse d for winding in x,n,h.
        for j in range(count):
            x=start+(j+.5)*pitch
            w=min(pitch*.445,.254 if desk else .231)
            c=palette[(j+int(d*10)+int(a*3))%len(palette)]
            if stool:
                slab(x-w,x+w,d-.189,d+.189,h+.374,h+.457,c)
                continue
            if desk:
                slab(x-.058,x+.058,d-.063,d+.063,h,h+.39,frame)
                slab(x-.203,x+.203,d-.139,d+.139,h,h+.039,alloy)
                if monitor:
                    slab(x-.178,x+.178,d-.915,d-.813,h+.757,h+1.003,midnight)
                    slab(x-.161,x+.161,d-.813,d-.806,h+.775,h+.985,pixel,0)
            profile=((-.21,.397),(.124,.397),(.226,.845),(.17,.879),(.072,.474),(-.209,.478))
            # Positive (d,h) is clockwise when seen from the +x side.
            def cap(u):
                return [T(at(u,d+v,h+z)) for v,z in reversed(profile)]
            prism(cap(x-w),cap(x+w),c,2)

    def terrace(a,b,front,back,top,aisles,rows,counts,palette,desk=False,monitor=False,aisleDepth=1.6):
        """Terraced rows and their independent intermediate aisle treads."""
        pitch=(back-front)/rows
        assert len(aisles)==len(counts)+1
        rise=.28
        bottom=top-rise*rows
        for i,((centre,half),(next_centre,next_half)) in enumerate(zip(aisles,aisles[1:])):
            l,r=centre+half,next_centre-next_half
            assert l<r
            for j in range(rows):
                d=front+pitch*j
                z=bottom+(j+1)*rise
                deck(l,r,d,d+pitch,z,stone,.42)
                seats(l,r,d+pitch-.288,z,counts[i],palette,monitor,desk)
        for x,half in aisles:
            l,r=max(a,x-half),min(b,x+half)
            for j in range(2*rows):
                d=front+j*pitch/2
                z=bottom+(j+1)*rise/2
                deck(l,r,d,d+pitch/2,z,stone,.335)
                line(l+.048,r-.048,d+.058,z,frame,.05)
                line(l+.048,r-.048,d+.114,z,gold,.031)
        deck(a,b,front-aisleDepth,front,bottom,stone)
        return bottom

    def sideguard(a,b,d,z,top,colour,jamb=0.):
        slab(a,b,d,d+.152,z,z+.352,pearl)
        slab(a+.012,b-.012,d-.053,d+.043,z+.027,z+.188,colour)
        if jamb:
            curtain(a+jamb,b-jamb,d+.079,z+.352,top)
        else:
            rail((a+.07,d+.085,z+.353),(b-.07,d+.085,z+.353),.817,alloy)
        slab(a+.012,b-.012,d-.089,d+.16,z-.29,z-.004,concrete)
        slab(a+.024,b-.024,d-.129,d+.175,z-.15,z-.046,frame,0)

    # Public floors, portals, superstructure. The rear stair wells are real
    # openings in each floor plate, on both sides of the second-floor bridge.
    one=(-59.3,51.2,37.,(-41.,31.),(-50.,-24.,0.,20.,42.))
    two=(-132.5,-70.5,55.5,(-113.,-87.),(-120.,-101.5,-82.))
    floors=[.034+5.04*k for k in range(4)]
    orange=((0xee7621,2),(0xf17e22,2),(0xde5e19,2),vermilion)
    green=((0x44866d,2),(0x43846e,2),(0x589573,2),(0x408667,2))
    ocean=(navy,(0x466984,2),(0x375674,2))
    maroon=(wine,(0x94424b,2),(0x743339,2))
    totals={}

    def concourse(stand,spec):
        a,b,back,cores,doors=spec
        theme=indigo if stand==1 else teal
        gate=9.65 if stand==1 else 11.84
        ceiling=21.17 if stand==1 else 21.87
        zone='K0'+str(stand)+' | '
        section(zone+'Entries and stairs')
        deck(a,b,.05 if stand==1 else 1.5,back,floors[0],stone,.087)
        if stand==1:
            # First floor setbacks leave the public apron open to the finish.
            for x in (-55.,-46.,-35.,-13.,-5.,7.,15.,28.,37.,47.):
                slab(x-.235,x+.235,.72,1.165,floors[0],3.085,pearl)
                slab(x-.296,x+.296,.665,1.22,floors[0],.357,frame)
                slab(x-.42,x+.42,.59,1.29,2.748,3.085,soffit)
            for i,x in enumerate((-37.,-12.,11.,34.)):
                signboard(x,.78,2.67,6.45,'川崎競馬場' if i==1 else '１号スタンド',
                          'KAWASAKI KEIBA    /    GRANDSTAND 1',theme)
        for k,h in enumerate(floors):
            high=(h+5.04 if k<3 else ceiling)-.31
            col=tiles if k!=2 else stone
            if k:
                deck(a,b,17.5,23.5,h,col)
                limit=rearTop if k==3 else rearEdge
                for left,right in outside_wells(a,b,cores):
                    deck(left,right,23.5,limit,h,col)
                deck(a,b,limit,back,h,col)
            for x in cores:
                if k<3:
                    stairs(x,h,k,stand)
            # Spines remain clear, both under the lanterns and behind the
            # stair cores. Ground and 2F have direct side exits.
            for u in (a,b):
                d0=(gate if k==0 else 17.5)
                slab(u-.10,u+.10,22.59 if k<2 else d0,back,h,high,pearl)
                if k==0:
                    slab(u-.10,u+.10,gate,17.5,h,high,pearl)
                if k==1:
                    bridge_end=(stand==1 and u==a) or (stand==2 and u==b)
                    if not bridge_end:
                        slab(u-.10,u+.10,17.5,22.59,h,high,pearl)
                    else:
                        slab(u-.125,u+.125,17.5,22.59,h+3.31,high,pearl)
            bands=((17.83,.104,theme),(18.245,.043,gold),(21.742,.043,gold),
                   (22.15,.104,theme),(32.28,.104,theme))
            if k==0:
                facade(a,b,gate,h,high,[(x,4.45) for x in doors],theme)
                facade(a,b,back,h,high,[(x,4.97) for x in doors],theme,True)
                # Crosswise bands own every junction. The entrance
                # lines end at their edges, with no overlapping paint.
                for x in doors:
                    for offset in (-1.36,1.36):
                        u=x+offset
                        start=gate+.8
                        for d,width,_ in bands:
                            paint(u-.057,u+.057,start,d-width/2,h,theme)
                            start=d+width/2
                        paint(u-.057,u+.057,start,back-.64,h,theme)
                for x in doors:
                    signboard(x,back+.27,h+3.48,4.63,
                              ('パドック' if stand==1 else 'ロジータホール'),
                              'PADDOCK' if stand==1 else 'ROSITA HALL',theme,-1)
            else:
                slab(a,b,back-.08,back+.08,h+.069,h+.64,pearl)
                curtain(a,b,back,h+.64,high-.52,2.18 if stand==1 else 2.83)
                slab(a,b,back-.16,back+.16,high-.52,high,pearl)
                slab(a,b,back+.16,back+.236,high-.42,high-.245,theme)
                slab(a,b,back-.246,back+.244,h-.31,h+.069,soffit)
                if k==1 and stand==1:
                    mark(-13,back+.25,high-.22,18.6,.37,'KAWASAKI   KEIBA',white,-1)
            for d,width,colour in bands:
                spans=outside_wells(a+.24,b-.24,cores) if k==3 and d>rearEdge else [(a+.24,b-.24)]
                for left,right in spans:
                    line(left,right,d,h,colour,width)
            # Structural grid stays out of every access aisle.
            columns=((-54,-46,-35,-29,-18,-12,-6,6,14,25,36,46) if stand==1
                     else (-128,-108,-95,-76))
            for x in columns:
                for d in ((16.77,32.33) if stand==1 else (16.77,32.33,46.48)):
                    slab(x-.215,x+.215,d-.24,d+.24,h,high,pearl)
                    slab(x-.246,x+.246,d-.267,d+.267,h,h+.286,frame)
                    slab(x-.224,x+.224,d-.247,d+.247,h+1.43,h+1.68,theme)
                    slab(x-.265,x+.265,d-.29,d+.29,high-.345,high,alloy)
                    if d<18:
                        mark(x,d+.253,h+1.55,.32,.158,str(k+1)+'F',white,-1)
            for d in (17.,23.,31.53):
                spans=outside_wells(a,b,cores) if k==2 and d>rearEdge else [(a,b)]
                for left,right in spans:
                    slab(left,right,d-.17,d+.17,high-.28,high,soffit)
                    slab(left,right,d-.202,d+.202,high-.301,high-.28,alloy,0)

        section(zone+'Interior strip lighting',116)
        for k,h in enumerate(floors):
            y=(h+5.04 if k<3 else ceiling)-.38
            for d in (14.,18.98,21.02,33.87,*((39.6,46.,52.42) if stand==2 else ())):
                count=ceil((b-a)/5.7)
                for j in range(count):
                    x=a+(j+.5)*(b-a)/count
                    if k==2 and rearEdge<d<rearTop and any(abs(x-c)<halfWidth+1.82 for c in cores):
                        continue
                    slab(x-1.82,x+1.82,d-.15,d+.15,y-.093,y+.06,frame,0)
                    slab(x-1.76,x+1.76,d-.115,d+.115,y-.114,y-.09,
                         cream if k==2 else white,0)


    def bank_one():
        a,b=one[:2]
        section('K01 | Orange terrace')
        # The two 2F banks have six tiers and different seat pitches on
        # either side of the finish. Main stair axes face the public doors.
        gaps=[a,-50,-41,-33,-24,-16,-8,0,6.7,13.35,20,27.3,34.65,42,b]
        aisle=[(x,.84 if i<=7 else .77) for i,x in enumerate(gaps)]
        counts=[12,12,12,12,12,12,12,9,9,9,10,10,10,10]
        # Allow room for a turn with long hair on the first row. Extend
        # the walkable slab together with its guard and end returns.
        lip=-.16
        bottom=terrace(a,b,1.6,8.62,floors[1],aisle,6,counts,orange,aisleDepth=1.6-lip)
        totals['1-2F']=sum(counts)*6
        sideguard(a,b,lip,bottom,0,indigo)
        deck(a,b,8.62,17.5,floors[1],stone)
        for u in (a,b):
            rail((u,lip,bottom),(u,1.6,bottom))
            rail((u,1.6,bottom),(u,8.62,floors[1]))
            slab(u-.1,u+.1,8.62,17.5,floors[1],floors[2]-.31,pearl)
        facade(a,b,11.42,floors[1],floors[2]-.31,[(x,4.12) for x in one[-1]],indigo)
        for i,x in enumerate((-55.,-46.,-35.,-13.,-5.,7.,15.,28.,37.,47.)):
            slab(x-.18,x+.18,9.64,10.02,floors[1],floors[2]-.3,pearl)
            slab(x-.193,x+.193,9.62,10.04,6.48,6.88,indigo)
            mark(x,9.608,6.68,.317,.186,str(i+1))
        section('K01 | Kentucky lounge')
        h=floors[2]
        deck(a,b,5.67,17.5,h,teak)
        sideguard(a,b,5.67,h,0,bronze)
        facade(a,b,11.81,h,floors[3]-.857,[(x,3.6) for x in one[-1]],bronze)
        for u in (a,b):
            rail((u,5.67,h),(u,11.81,h))
            slab(u-.1,u+.1,11.81,17.5,h,floors[3]-.857,pearl)
        for x in (-55.,-46.,-38.,-30.,-17.,-10.,-5.,6.,12.,26.,33.,38.,47.):
            # Outdoor high tables on the timber terrace.
            slab(x-1.71,x+1.71,6.48,7.04,h+.89,h+.979,mahogany)
            for u in (x-1.35,x+1.35):
                slab(u-.066,u+.066,6.69,6.83,h,h+.912,alloy)
            for u in (x-1.08,x-.36,x+.36,x+1.08):
                slab(u-.067,u+.067,7.4,7.54,h,h+.559,frame)
                slab(u-.21,u+.21,7.28,7.665,h+.55,h+.64,wine)
        for i,d in enumerate((6.39,11.29)):
            line(a+.15,b-.15,d,h,bronze,.115)
        signboard(9.5,11.5,h+3.095,12.,'ケンタッキーラウンジ','KENTUCKY LOUNGE',indigo)
        section('K01 | B seats')
        gaps=(a,-50,-41,-33,-24,-16,-8,0,10,20,31,42,b)
        counts=(7,7,7,7,7,7,7,7,7,7,7,6)
        assert sum(counts)*4==332
        h=floors[3]
        bottom=terrace(a,b,7.49,14.93,h,[(x,.84) for x in gaps],4,counts,ocean,True)
        totals['1-4F-B']=sum(counts)*4
        sideguard(a,b,5.89,bottom,20.86,indigo,.105)
        deck(a,b,14.93,17.5,h,stone)
        for u in (a,b):
            slab(u-.105,u+.105,5.89,17.5,bottom,20.86,pearl)
        for x in (-40.,-14.,12.,31.):
            signboard(x,16.08,h+3.35,8.16,'特別観覧席  B','RESERVED    /    4F',indigo,-1)

    def bank_two():
        a,b=two[:2]
        section('K02 | Fold-up apron seats')
        # Ground-level bays have two level cross passages in addition to
        # wide access lanes at all three entrances. Stair edges are separate
        # from the seat shells and stop at the real last riser.
        h=floors[0]
        bays=((-131.1,-122.76),(-117.2,-111.4),(-109.8,-104.22),
              (-98.78,-93.2),(-91.6,-84.8),(-79.2,-71.97))
        total=0
        for j,(l,r) in enumerate(bays):
            count=(12,8,8,8,10,10)[j]
            total+=7*count
            for row in range(7):
                d=2.014+row*1.02
                z=h+.153*(row+1)
                deck(l,r,d,d+1.02,z,stone,.153*(row+1))
                seats(l+.63,r-.62,d+.684,z,count,(midnight,indigo,frame))
                for u,v in ((l,l+.645),(r-.645,r)):
                    line(u+.05,v-.05,d+.075,z,pearl,.068)
            slab(l,r,9.154,9.26,h,h+1.18,concrete)
            rail((l,9.225,h+1.18),(r,9.225,h+1.18),.8)
        totals['2-1F']=total
        section('K02 | Sky boxes')
        h=floors[1]
        deck(a,b,8.2,17.5,h,stone)
        sideguard(a,b,8.2,h,0,teal)
        # Ten four-seat boxes and two eight-seat boxes. The entrances
        # between the pair of banks are left open at the centre.
        for side in (-1,1):
            for j in range(6):
                x=-101.5+side*(4.22+4.66*j)
                people=8 if j==5 else 4
                w=3.94
                for u in (x-w*.5,x+w*.5):
                    slab(u-.034,u+.034,8.49,11.93,h,h+.962,teak)
                    slab(u-.051,u+.051,8.47,11.95,h+.961,h+1.006,pearl)
                slab(x-1.69,x+1.69,8.89,9.39,h+.715,h+.789,pearl)
                for u in (x-1.36,x+1.36):
                    slab(u-.06,u+.06,9.05,9.21,h,h+.721,frame)
                seats(x-1.72,x+1.72,9.86,h,4,(teal,green[0]))
                if people==8:
                    seats(x-1.72,x+1.72,11.29,h,4,(teal,green[0]))
        totals['2-2F-sky']=56
        facade(a,b,12.53,h,floors[2]-.987,[(-101.5,3.44),(-130.67,2.51),(-72.33,2.51)],teal)
        for u in (a,b):
            rail((u,8.2,h),(u,12.53,h))
            slab(u-.1,u+.1,12.53,17.5,h,floors[2]-.987,pearl)
        aisle=(-130.,-123.,-116.,-109.,-101.5,-94.,-87.,-80.,-73.)
        counts=(10,10,10,8,8,10,10,10)
        for j in range(2):
            z=h+j*.137
            for k,(l,r) in enumerate(zip(aisle,aisle[1:])):
                l+=1.09 if l!=-101.5 else 1.77
                r-=1.09 if r!=-101.5 else 1.77
                if j:
                    deck(l,r,14.86,16.,z,stone,.136)
                seats(l,r,14.52+1.18*j,z,counts[k],green)
        assert 2*sum(counts)==152
        totals['2-2F']=sum(counts)*2
        for k,counts in ((2,(4,5,5,5,5,5,5,4)),(3,(5,6,6,6,6,6,5,5))):
            h=floors[k]
            section('K02 | '+'SA'[k-2]+' seats')
            levels=(-132.5,-124.75,-117.,-109.25,-101.5,-93.75,-86.,-78.25,-70.5)
            front=9.53+(k-2)*.76
            bottom=terrace(a,b,front,17.5,h,[(x,.94) for x in levels],4,
                             counts,maroon if k==2 else ocean,True,k==2)
            totals['2-'+str(k+1)+'F']=sum(counts)*4
            assert sum(counts)*4==(152 if k==2 else 180)
            top=(floors[3]-.31 if k==2 else 21.56)
            sideguard(a,b,front-1.6,bottom,top,indigo,.16)
            for u in (a,b):
                slab(u-.16,u+.16,front-1.6,17.512,bottom,top,pearl)
            for x in (-117.,-86.):
                signboard(x,17.18,h+3.31,7.35,'特別観覧席  '+'SA'[k-2],
                          'RESERVED    /    '+str(k+1)+'F',indigo,-1)

    def interiors(stand,spec):
        a,b,back,cores,doors=spec
        name='K0'+str(stand)+' | '
        zone=indigo if stand==1 else teal
        section(name+'Shop bays and information counters',123)
        # A shop island has a recessed opening at the front and a continuous
        # wall at the back. Doors along both sides lead to the rear windows.
        store_x=((-55.,-33.,-15.,8.,26.,36.) if stand==1 else (-126.,-107.,-94.,-76.))
        labels=(
            (('案内所','新聞','売店','投票所','売店','給茶'),
             ('そば','ラーメン','万券通り','焼きそば','おでん','茶屋'),
             ('貴賓室','受付','バー','ラウンジ','受付','カフェ'),
             ('投票所','食堂','カフェ','給茶','売店','投票所')),
            (('案内所','売店','投票所','給茶'),
             ('うどん','カレー','ラーメン','食堂'),
             ('給茶','カフェ','売店','投票所'),
             ('給茶','ブース席','カフェ','投票所')))[stand-1]
        for k,h in enumerate(floors):
            for i,x in enumerate(store_x):
                w=min(3.22,min(abs(x-u)-3.21 for u in cores),min(abs(x-u)-2.22 for u in doors))
                if w<1.16:
                    continue
                tone=(zone,mahogany,teal,indigo,wine)[(i+2*k)%5]
                slab(x-w,x+w,27.17,27.45,h,h+3.17,stone)
                # Each jamb ends at the rear wall. The counter fills
                # only the space between them, so no side or front skin
                # competes with another colour on exactly the same plane.
                for u in (x-w+.094,x+w-.094):
                    slab(u-.094,u+.094,23.85,27.17,h,h+3.041,mahogany if k==1 else alloy)
                slab(x-w+.188,x+w-.188,23.85,24.46,h,h+1.054,tone)
                slab(x-w-.096,x+w+.096,23.62,24.58,h+1.054,h+1.15,teak)
                slab(x-w-.12,x+w+.12,23.38,27.46,h+2.78,h+3.13,stone)
                for j in range(2):
                    slab(x-w+.25,x+w-.25,24.59+j*1.92,24.76+j*1.92,h+2.707,h+2.784,cream,0)
                signboard(x,23.264,h+2.867,2*w+.16,labels[k][i],
                          'KAWASAKI   /   '+str(k+1)+'F',tone)
                # Monitor plinth, fascia, pendant lamps and menu slats.
                for j in (-1,0,1):
                    u=x+j*w*.58
                    slab(u-.48,u+.48,26.97,27.17,h+1.53,h+2.43,midnight)
                    slab(u-.429,u+.429,26.946,26.97,h+1.58,h+2.37,pearl if k==1 else pixel,0)
                    for r in range(4):
                        z=h+1.687+.137*r
                        slab(u-.363,u+.212,26.92,26.946,z,z+.036,tone,0)
                    if k==1 and stand==1:
                        bar((u,23.716,h+2.99),(u,23.716,h+2.142),.034,.034,midnight,0)
                        bar((u,23.716,h+2.013),(u,23.716,h+2.373),.238,.238,
                            (0xd6542c,9),0,10)
                        for dz in (1.988,2.373):
                            bar((u,23.716,h+dz),(u,23.716,h+dz+.026),.182,.182,midnight,0,8)
                slab(x-.4,x+.4,24.09,24.36,h+1.149,h+1.57,midnight)
                slab(x-.344,x+.344,24.074,24.09,h+1.201,h+1.494,pixel,0)
            for x in cores:
                # Recessed static lift doors. The public route uses the adjacent
                # staircase. No moving lift or operating control is implied.
                side=-1 if x<0 and stand==1 else 1
                if stand==2:
                    side=-1 if x==-113 else 1
                u=x+4.126*side
                if any(abs(u-q)<2.09 for q in doors):
                    continue
                slab(u-1.24,u+1.24,27.9,31.12,h,h+3.396,soffit)
                for s in (-1,1):
                    c=u+.467*s
                    slab(c-.456,c+.456,27.807,27.905,h,h+2.456,alloy)
                    slab(u+1.067*s-.084,u+1.067*s+.084,27.769,27.922,h,h+2.617,zone)
                slab(u-.367,u+.367,27.796,27.901,h+2.649,h+3.028,midnight)
                mark(u,27.759,h+2.826,.59,.24,str(k+1)+'F',cream)

        if stand==1:
            return
        section(name+'Rosita hall and food court')
        # Rear space behind the shorter stand. Its hall and food court are
        # distinct from the Shōwa-style concessions in the other building.
        for k,h in enumerate(floors):
            if k==0:
                slab(-110.74,-92.26,48.26,52.08,h,h+.165,teak,3)
                # The first shallow step carries the two screens and their centre aisle.
                for x in (-106.05,-96.95):
                    slab(x-3.27,x+3.27,51.94,52.17,h+.175,h+3.79,indigo)
                    slab(x-3.05,x+3.05,51.875,51.94,h+.381,h+3.6,frame)
                    slab(x-2.896,x+2.896,51.855,51.875,h+.513,h+3.48,pixel,0)
                    mark(x,51.817,h+2.13,5.092,.72,'R O S I T A',white)
                signboard(-101.5,52.36,h+3.923,16.947,'ロジータホール','ROSITA   HALL',teal)
                for x in (-110.73,-92.27):
                    slab(x-.22,x+.22,48.37,52.05,h,h+3.773,mahogany)
                for d in (40.,41.35,42.7,44.05):
                    for x in (-106.8,-96.2):
                        seats(x-2.43,x+2.43,d,h,7,green)
            else:
                for j,x in enumerate((-126.,-112.2,-92.6,-76.)):
                    for d in (39.6,44.76,50.11):
                        slab(x-1.36,x+1.36,d-.55,d+.55,h+.73,h+.812,teak)
                        for u in (x-.981,x+.981):
                            slab(u-.059,u+.059,d-.12,d+.12,h,h+.74,frame)
                        for side in (-1,1):
                            v=d+.878*side
                            slab(x-1.156,x+1.156,v-.178,v+.178,h+.398,h+.487,
                                 green[j%3] if k==1 else wine)
                            for u in (x-.827,x+.827):
                                slab(u-.083,u+.083,v-.089,v+.089,h,h+.4,alloy)
                if k==1:
                    signboard(-101.5,46.5,h+3.66,8.4,'フードコート','FOOD   COURT',teal)
                    for u in (-105,-98):
                        bar((u,46.5,h+4.04),(u,46.5,h+4.75),.04,.04,alloy)
                if k==3:
                    for u in (-109.5,-95.5):
                        slab(u-2.1,u+2.1,50.2,53.5,h,h+.086,green[2],3)
                        for d in (50.2,53.5):
                            slab(u-2.13,u+2.13,d-.05,d+.05,h,h+.987,teak)

    def roof(stand,spec):
        a,b,back,cores,doors=spec
        y=21.17 if stand==1 else 21.87
        edge=-1.12 if stand==1 else 6.05
        cap=22.57 if stand==1 else 24.48
        zone='K0'+str(stand)+' | '
        section(zone+'Cantilever roof and control room')
        slab(a-.23,b+.23,edge,back+.4,y-.31,y,soffit,2,pearl)
        # Double fascia, recessed dark band and lower lip form the silhouette.
        for dz,z1,front,rear,c in ((-.327,.59,-.1,.123,pearl),
                                   (.48,.59,-.186,-.1,frame),
                                   (-.376,-.327,-.259,.123,alloy),
                                   (-.327,-.241,-.259,-.1,alloy),
                                   (.59,.73,-.174,.123,pearl)):
            slab(a-.33,b+.33,edge+front,edge+rear,y+dz,y+z1,c)
        for x in (a,b):
            slab(x-.278,x+.278,edge,back+.45,y-.38,y+.567,pearl)
            slab(x-.298,x+.298,edge,back+.47,y+.48,y+.622,alloy)
        # Stockier second building receives the elevated service loft.
        left,right=(a+12,b-9) if stand==1 else (a+5,b-8)
        front=14.35 if stand==1 else 11.25
        slab(left,right,front,back-6.8,y,cap,concrete)
        slab(left-.31,right+.31,front-.18,back-6.55,cap-.02,cap+.092,pearl)
        slab(left+.286,right-.286,front-.087,front,y+.25,cap-.27,midnight)
        cells=ceil((right-left)/2.64)
        for i in range(cells):
            x=left+.386+i*(right-left-.68)/cells
            w=(right-left-.68)/cells
            slab(x,x+w-.154,front-.134,front-.087,y+.31,cap-.347,clear,0)
        bays=ceil((b-a)/6.7)
        for j in range(bays+1):
            x=a+.33+j*(b-a-.66)/bays
            bar((x,edge+.36,y-.394),(x,front+.14,y-.49),.22,.287,pearl)
            bar((x,edge+1.103,y-.583),(x,front+.14,y-.679),.131,.105,alloy)
            slab(x-.052,x+.052,edge+.463,back+.23,y,y+.082,alloy,0)
        # LED racks mounted high over each stand, facing down toward the sand.
        section(zone+'Sparking light racks')
        racks=9 if stand==1 else 5
        for j in range(racks):
            x=a+(j+.5)*(b-a)/racks
            for u in (x-1.69,x+1.69):
                bar((u,edge+.54,y),(u,edge+.49,y+2.33),.139,.139,frame)
                bar((u,edge+.49,y+2.19),(u,edge+2.49,y+.04),.091,.091,alloy)
            for dz in (1.018,1.568,2.119):
                bar((x-2.04,edge+.42,y+dz),(x+2.04,edge+.42,y+dz),.113,.109,frame)
                for k in range(7):
                    u=x+(k-3)*.563
                    bar((u,edge+.42,y+dz),(u,edge+.016,y+dz-.103),.498,.431,midnight)
                    bar((u,edge+.017,y+dz-.103),(u,edge-.019,y+dz-.114),.415,.354,white,0)
        for x in cores:
            slab(x-2.74,x+2.74,back-5.14,back-1.78,y,y+1.19,alloy)
            for i in range(10):
                slab(x-2.65,x+2.65,back-1.786,back-1.742,y+.068+.103*i,y+.109+.103*i,frame,0)

    def bridge():
        a,b=two[1],one[0]
        h=floors[1]
        section('K02 | Second floor link')
        deck(a,b,17.5,22.59,h,stone,.368)
        for d in (17.595,22.483):
            sideguard(a,b,d-.076,h,0,teal)
            for x in (a+.364,(a+b)/2,b-.364):
                slab(x-.102,x+.102,d-.101,d+.101,h,h+3.313,alloy)
            bar((a,d,h+3.188),(b,d,h+3.188),.249,.228,frame)
        slab(a,b,17.34,22.75,h+3.31,h+3.514,pearl)
        for j in range(8):
            x=a+(b-a)*(j+.5)/8
            bar((x,17.379,h+3.239),(x,22.698,h+3.239),.114,.142,soffit)
            if j%2==0:
                bar((x,18.813,h+3.151),(x,21.168,h+3.151),.202,.053,white,0)
        for x,sign in ((a+.364,1),(b-.364,-1)):
            bar((x,17.747,h+2.905),(x,22.359,h+2.905),.083,.497,indigo)
            text('１号スタンド' if sign<0 else '２号スタンド',at(x+sign*.051,20,h+2.906),
                 (sign,0),4.23,.314,white)
        for d in (18.245,21.742):
            line(a,b,d,h,gold,.043)

    for number,spec in enumerate((one,two),1):
        concourse(number,spec)
        interiors(number,spec)
        roof(number,spec)
    bank_one()
    bank_two()
    bridge()
    if windows:
        section('K03 | Glass sky suites and walkways')
        for rect in windows:
            slab(*rect,clear)
    print('KAWASAKI_STANDS fixed seated places',totals,sum(totals.values()))

    # All plans are traversed forward and in reverse by the production walker.
    # At the second floor the two routes take the open central door and finish
    # by the front rail. Each upper-floor path uses all six physical flights.
    h0,h1,h2,h3=floors
    for stand,entry,core in ((1,-24.,-41.),(2,-101.5,-113.)):
        d=(-3. if stand==1 else -1.8)
        approach=[(entry,d,0.),(entry,20,h0)]
        arrival=climb(core,1)
        terrace_steps=([(entry,20,h1),(entry,9.32,h1),(entry,.77,h1-1.68)] if stand==1
                       else [(entry,20,h1),(entry,9.01,h1)])
        path('stand%d-terrace'%stand,approach+arrival+terrace_steps)
    for stand,entry,core,aisle,d in ((1,20.,31.,20.,6.74),(2,-82.,-87.,-101.5,9.52)):
        approach=[(entry,-1.75,0.),(entry,20.,h0)]
        path('stand%d-4f'%stand,approach+climb(core,3)+[(aisle,20.,h3),(aisle,d,h3-1.12)])
    # Approach from the gallery as well as from the previous switchback.
    # Preserve a through route on 3F under the flight and behind it on 4F.
    for stand,spec in enumerate((one,two),1):
        for i,x in enumerate(spec[3]):
            name='rear-%d-%d-'%(stand,i+1)
            u=x-1.35
            path(name+'descent',[(u,36.03,h3),(u,29.93,h2+2.52),(u,22.85,h2)])
            for label,h,d in [('below',h2,32.65),('gallery',h3,36.03)]:
                path(name+label,[(x-3.53,d,h),(x+3.53,d,h)])
    path('stand-link',[(-24.,.77,h1-1.68),(-24.,9.32,h1),(-24.,20.,h1),
                       (-57.,20.,h1),(-72.,20.,h1),(-101.5,20.,h1),(-101.5,9.01,h1)])
    path('stand-paddock',[(0.,-1.8,0.),(0.,15.,h0),(0.,34.24,h0),(0.,38.4,0.)])
    path('stand-rosita',[(-101.5,-1.8,0.),(-101.5,20.,h0),(-101.5,33.,h0),(-101.5,46.,h0)])
    path('stand-kentucky',[(-24.,20.,h0)]+climb(-41.,2)+[(-24.,20.,h2),(-24.,6.97,h2)])
    path('stand-food',[(-101.5,13.48,h1),(-101.5,35.,h1),(-101.5,52.88,h1)])
    for name,eye,aim,fov in (
        ('stand1-orange',(-33.,9.44,h1+1.62),(-12.,-.24,2.67),62),
        ('stand2-sky',(-101.5,11.46,h1+1.64),(-119.,6.97,h1-.094),62),
        ('stand2-S',(-101.5,15.08,h2+1.49),(-89.,9.15,h2+.28),59),
        ('stand1-lane',(-41.,18.43,h1+1.6),(-7.5,24.,h1+1.33),66),
        ('stand-link',(-72.,20.,h1+1.65),(-54.,20.,h1+1.49),64),
        ('stand1-front',(-107.,-84.,13.),(-11.,6.,9.),59),
        ('stand-paddock',(-18.,34.3,h3+1.47),(2.,57.,1.),62),
        ('stand-twin',(82.,-91.,42.),(-33.,12.,10.),60),
        ('stand-rosita',(-101.5,36.,1.67),(-101.5,52.,1.71),60)):
        shot(name,at(*eye),at(*aim),fov)
    for label,eye,aim in (
        ('一号看台',(-24.,.77,h1-1.68),(-38.,-17.,.3)),
        ('二楼连廊',(-64.,20.,h1),(-52.,20.,h1)),
        ('二号看台',(-101.5,9.2,h1),(-86.,-28.,.3)),
        ('特别观览席',(20.,6.74,h3-1.12),(-21.,-20.,0.))):
        spot(label,at(*eye),at(*aim))
