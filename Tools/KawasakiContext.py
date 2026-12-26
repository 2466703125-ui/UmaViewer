"""Kawasaki perimeter and the lower Tama valley, local metres.

build(g) expects the *final* stationing (u=0,n=25 at the finish).
Map reference © OpenStreetMap contributors, ODbL
https://www.openstreetmap.org/copyright
Rail 685082393-6, 991389913; river 27874838; towers 721879453-5;
Fujimi park 187782010, ring 256336551. The river width, station
fittings, grades and secondary street blocks are visual estimates.
https://riverie.kq-mansion.com/page3/   facade transition on floor 13
https://www.keikyu.co.jp/ride/kakueki/KK21.html
https://fujimi-park.com/guide/tennis_court  12 courts after renovation

Near-side solid geometry uses the same HNG2 faces for the local physics
scene. Buildings beyond the physical street railing are scenery.
"""

from math import ceil, cos, hypot, pi, sin
from random import Random


def build(g):
    T, mesh, box, beam, tube, poly, label = (
        g[k] for k in ('T','mesh','box','beam','tube','polygon','lettering'))
    rng = Random(2110103)
    wall = (0xbabbb1, 7)
    lip = (0xd9d9cd, 7)
    stone = (0xb5b7af, 1)
    asphalt = (0x606669, 65)
    turf = (0x70914b, 4)
    dark = (0x354952, 3)
    metal = (0x8a9ea6, 3)
    white = (0xecebe2, 0)
    gold = (0xe9ad46, 0)
    lamps = (0xffe9ba, 9)
    blue = (0x23548c, 3)
    timber = (0x614531, 10)
    roof_colors = (0x6b7278, 0x6d7779, 0x777268, 0x798489, 0x8f877d)
    panels = (0xeae2d5, 0xb6b4ae, 0xbbc3c0, 0xac9888, 0xb4a899, 0xd6c8be,
              0x958883, 0xc8c9c6, 0xc6bba7)

    def layer(s, limit=0):
        g['section']('KCity | ' + s, limit)

    def patch(coords, paint, flag=0):
        pts = [T(v) for v in coords]
        if (pts[1]-pts[0]).cross(pts[2]-pts[0]).z < 0:
            pts.reverse()
        mesh(pts, [tuple(range(len(pts)))], paint, flag)

    def rect(x0,x1,y0,y1,h,c,solid=0):
        patch([(x0,y0,h),(x1,y0,h),(x1,y1,h),(x0,y1,h)],c,solid)

    def ribbon(a,b,w,h,c):
        x,y=a
        u,n=b
        d=hypot(x-u,y-n)
        dx,dy=(y-n)*w/(2*d),(u-x)*w/(2*d)
        patch([(x+dx,y+dy,h),(u+dx,n+dy,h),(u-dx,n-dy,h),(x-dx,y-dy,h)],c)

    # Four non-overlapping strips abut the course plan. All terrain up to
    # and slightly past the guard is standable. No proxy occupies the venue.
    layer('Walkable perimeter')
    for x0,x1,y0,y1 in ((-540,295,-201,-146),(-540,295,268,321),
                        (-540,-481,-146,268),(236,295,-146,268)):
        rect(x0,x1,y0,y1,0,stone,1)
    for a,b in (((-539,-153),(294,-153)),((-539,277),(294,277)),
                ((-491,-200),(-491,320)),((246,-200),(246,320))):
        # The road paint lies over the physically continuous pavement.
        x,y=a;u,n=b
        along = y==n
        h=.009 if along else .016
        ribbon(a,b,10.6,h,asphalt)
        for s in (-1,1):
            dx,dy=(0,4.72*s) if along else (4.72*s,0)
            ribbon((x+dx,y+dy),(u+dx,n+dy),.125,h+.012,white)
        for i in range(1,int(hypot(x-u,y-n)/9)):
            p=(x+9*i,y) if along else (x,y+9*i)
            if min(abs(p[0]+491),abs(p[0]-246))<9 and along:
                continue
            if min(abs(p[1]+153),abs(p[1]-277))<9 and not along:
                continue
            ribbon(p,(p[0]+4,p[1]) if along else (p[0],p[1]+4),.116,h+.011,gold)
    for x in (-462,-274,-96,36,223):
        for y in (-153,277):
            for k in range(10):
                rect(x-2,x+2,y-4.26+k*.9,y-3.84+k*.9,.042,white)
    # The rail follows the railway right-of-way near the station. Each
    # stringer is an actual beam. Fence end posts close the corner joints.
    ring=[(-523,-165),(-269,-165),(-183,-188),(278,-188),
          (278,310),(-523,310),(-523,-165)]
    for j,(a,b) in enumerate(zip(ring,ring[1:])):
        layer('Boundary %02d'%j)
        x,y=a;u,n=b
        cnt=ceil(hypot(x-u,y-n)/3.4)
        for k in range(cnt):
            px,py=x+(u-x)*k/cnt,y+(n-y)*k/cnt
            box(px,py,1.345,.102,.102,2.69,dark,2)
            if not k%4:
                box(px,py,2.698,.118,.118,.053,metal)
        beam((*a,.255),(*b,.255),.21,.51,wall,2)
        for k in range(9):
            h=.625+.245*k
            beam((*a,h),(*b,h),.065,.048 if k<8 else .107,dark,2)

    def tree(x,y,scale,near=False):
        branch = rng.random()*pi
        p=(x,y,scale*.51)
        trunk=scale*rng.uniform(.042,.056)
        tube((x,y,-.025),p,trunk,timber,2 if near else 0,7)
        shade=rng.choice((0x42673b,0x60814e,0x437046,0x536f35,0x70864d))
        if near:
            for k in range(3):
                a=branch+2*pi*k/3
                px,py=x+.17*scale*cos(a),y+.17*scale*sin(a)
                tip=(px,py,.68*scale)
                tube((x,y,scale*.41),tip,trunk*.43,timber,2,6)
                g['crown'](px,py,.69*scale,.215*scale,shade)
        g['crown'](x,y,.79*scale,.29*scale,shade)

    # Crown() has an existing local generator and leaf registry. Isolate
    # both from the rest of the course, including on a repeat bake.
    old_rng, old_crowns = g['rng'],g['crowns']
    g['rng'],g['crowns'] = Random(118041),[]
    layer('Sidewalk trees and lanterns', 570)
    for x in (-501,256):
        for y in range(-126,251,22):
            tree(x,y,rng.uniform(5.2,8.),True)
    for x in range(-468,229,26):
        if not -330<x<-223:
            tree(x,-161.6,rng.uniform(5.1,7.22),True)
        tree(x,285.4,rng.uniform(5.5,8.33),True)
    for k, (x,y) in enumerate([(x,y) for x in range(-453,218,45)
                              for y in (-146.8,269.)] +
                             [(x,y) for y in range(-125,265,44) for x in (-484.,239.)]):
        dx = 2.3 if x==239 else -2.3 if x==-484 else 0
        dy = 0 if dx else (-2.3 if y<0 else 2.3)
        tube((x,y,0),(x,y,6.58),.144,metal,2,8)
        tube((x,y,0),(x,y,.423),.253,dark,2,8)
        tube((x,y,6.42),(x+dx,y+dy,6.8),.117,metal,2,6)
        box(x+dx,y+dy,6.77,.92 if dx else .39,.39 if dx else .92,.125,dark,2)
        box(x+dx,y+dy,6.702,.86 if dx else .34,.34 if dx else .86,.025,lamps)

    def urban(x,y,w,d,h,mode=0):
        top = (rng.choice(roof_colors),3)
        facade = (rng.choice(panels),30)
        box(x,y,h*.5,w,d,h,top,mode,facade)
        if w>16:
            box(x+.13*w,y-.06*d,h+.708,min(7,w*.39),min(8,d*.53),1.42,metal)
        return top

    def streetfront(x,y,w,d,levels,front):
        # front points from building to street. Service doors and glass
        # stay flush with solid closed storefronts.
        h=3.16*levels
        urban(x,y,w,d,h,2)
        dx,dy=front
        length=w if dy else d
        px,py=x+dx*w*.5,y+dy*d*.5
        def bar(z,t,depth,dist,color,width=None,physical=0):
            extent=(length-.32 if width is None else width)*.5
            beam((px+dx*dist-dy*extent,py+dy*dist+dx*extent,z),
                 (px+dx*dist+dy*extent,py+dy*dist-dx*extent,z),depth,t,color,physical)
        bar(1.63,2.82,.057,.025,(0x4a6874,2))
        bar(.213,.426,.114,.056,wall)
        bar(2.71,.31,.117,.103,blue if levels%2 else mint)
        bar(3.12,.17,1.18,.584,lip,physical=2)
        for i in range(ceil(length/3)):
            s=i*3.-length*.5+.16
            box(px+dx*.08+dy*s,py+dy*.08-dx*s,1.55,.127,.127,2.95,metal,2)
        for i in range(1,levels):
            bar(i*3.16+.09,.224,.656,.321,wall)
            bar(i*3.16+.35,.12,.14,.51,dark)
        bar(h,.25,.345,.16,lip)

    mint=(0x427965,3)
    for side in (-1,1):
        x = -514 if side<0 else 267.4
        layer('East frontage' if side<0 else 'West frontage')
        for j in range(12):
            if (j,side) in ((1,-1),(5,1),(9,1)):
                continue
            y=-121+j*33.55
            streetfront(x,y,12.8,rng.uniform(17,28),rng.randint(2,6),(-side,0))
    layer('Asahicho and Fujimi')
    for x,y,w,d,h in [(-193,-176,18,11,4),(-135,-176,25,17,6),
                      (-101,-177,21,12,4),(-64,-178,23,14,3),
                      (-24,-179,17,14,4),(59,-177,20,16,3),
                      (89,-176,16,17,4),(213,-177,43,17,3)]:
        streetfront(x,y,w,d,h,(0,1))
    for x,w,h in ((-324,19,3),(-179,95,5),(-24,21,6),(97,14,4),(166,59,4),(213,21,4)):
        streetfront(x,299, w,17.5,h,(0,-1))

    # Decorative continuation of the flat urban plain. No relief mountains
    # behind the grandstands. The Tama, its green floodplain and its levees
    # bend towards Tokyo Bay to the east.
    layer('Kanto plain')
    for x0,x1,y0,y1 in ((-5350,5350,-5300,-201),(-5350,5350,321,5300),
                         (-5350,-540,-201,321),(295,5350,-201,321)):
        rect(x0,x1,y0,y1,-.026,(0x929488,31))
    river=[(-5300,-1245),(-3000,-1135),(-2040,-915),(-1437,-830),
           (-1121,-699),(-855,-565),(-496,-406),(-198,-360),
           (198,-364),(401,-385),(602,-465),(798,-626),(929,-846),(970,-1088)]
    for (x,y),(u,n) in zip(river,river[1:]):
        for left,right,h0,h1,color in (
                (-312,-93,.03,.03,turf),(-93,-57,.03,.106,(0x99a088,4)),
                (-57,48,.106,.106,(0x476e7c,17)),(48,57,.106,3.86,turf),
                (57,62,3.86,3.86,(0xb3b399,7)),(62,69,3.86,.04,turf)):
            patch([(x,y+left,h0),(u,n+left,h0),(u,n+right,h1),(x,y+right,h1)],color)
    # Continue upstream. The river turns north here, so the cross-section
    # also turns from an n-axis offset to a u-axis offset.
    left=(970.,-1145.);right=(970.,-1040.)
    for x,y in ((891.,-1387.),(700.,-1610.),(388.,-1938.),(466.,-2269.),
                (965.,-3620.),(1098.,-5340.)):
        a,b=(x-53.,y),(x+53.,y)
        patch([(*left,.106),(*right,.106),(*b,.106),(*a,.106)],(0x476e7c,17))
        left,right=a,b

    # Daiichi Keihin across Rokugo Bridge and the two parallel stroke lines.
    layer('Rokugo bridge')
    for a,b in [((145,-194,.73),(112,-290,12.5)),
                ((112,-290,12.5),(83,-438,12.5)),
                ((83,-438,12.5),(14,-731,8.4)),
                ((14,-731,8.4),(-62,-918,.66))]:
        # Avoid crossing the authored strip at the grandstand side.
        x,y,h=a;u,n,k=b
        beam((x,y,h),(u,n,k),20.8,1.46,asphalt)
        for off in (-10.,0.,10.):
            beam((x+off,y,h+1.19),(u+off,n,k+1.19),.22,.93,lip)
        spans=ceil(hypot(x-u,y-n)/54)
        for j in range(spans):
            f=j/spans
            tube((x+(u-x)*f,y+(n-y)*f,-.5),
                 (x+(u-x)*f,y+(n-y)*f,h+(k-h)*f),4.4,wall,0,10)

    # Riverie towers: measured orientation and distinct heights. Dark
    # chamfered bases, cantilevered corners beginning at level thirteen,
    # open rooftop frames and individual balcony edges.
    layer('Riverie triple towers')
    for x,y,h,floors in [(-292.2,-246.1,96.23,29),(-386.,-254.4,95.614,29),
                         (-474.,-258.35,93.316,28)]:
        def pt(u,v,z):
            return (x+u*.76604-v*.64279,y+u*.64279+v*.76604,z)
        def deck(a,b,chamfer,z0,z1,c,side=None):
            r=[(a-chamfer,b),(-a+chamfer,b),(-a,b-chamfer),(-a,-b+chamfer),
               (-a+chamfer,-b),(a-chamfer,-b),(a,-b+chamfer),(a,b-chamfer)]
            poly([pt(u,v,0)[:2] for u,v in r],z0,z1,c,0,side)
        pitch=(h-3.42)/floors
        lower=12*pitch
        deck(16.05,25.05,5.1,-.05,lower,dark,(0x888c91,30))
        deck(16.05,25.05,.52,lower,h-3.42,wall,(0xc2c7cb,30))
        for j in range(floors+1):
            z=.13+j*pitch
            corner=5.36 if j<12 else .64
            deck(17.6,26.6,corner,z-.12,z+.15,lip if j>=12 else wall)
            if not 0<j<floors:
                continue
            for s in (-1,1):
                for wide in (False,True):
                    def edge(p,h):
                        u,v=(17.53*s,p) if wide else (p,26.53*s)
                        return pt(u,v,h)
                    half=(26.45 if wide else 17.45)-corner
                    beam(edge(-half,z+.578),edge(half,z+.578),.12,.83,(0x698093,2))
                    for end in (-half,half):
                        beam(edge(end,z),edge(end,z+pitch),.39,.33,blue)
        for s in (-1,1):
            for v in (-23.,23.):
                beam(pt(14.*s,v,h-3.3),pt(14.*s,v,h-.4),.86,.86,wall)
            beam(pt(-17.,26*s,h-.49),pt(17.,26*s,h-.49),1.92,.94,lip)
            beam(pt(16.*s,-25.,h-.49),pt(16.*s,25.,h-.49),2.03,.94,lip)
        deck(7.4,14.6,.46,h-3.38,h-1.24,metal)
    for x,y,w,d in [(-462,-204,84,24),(-392,-205,27,26),(-220,-239,39,48)]:
        urban(x,y,w,d,13.)
        for z in (2.5,5.8,9.1,12.4):
            box(x,y,z,w+.55,d+.55,.45,wall)

    # Keikyu Daishi line. The curving track remains behind its own rail
    # barrier, including both station platforms. This is a static train.
    layer('Minatocho track')
    line=[(-930,-173.5),(-425,-174.2),(-349,-175),(-321,-176.1),
          (-305,-178),(-285,-181),(-267,-184),(-242,-190.5),(-144,-219),
          (-117,-226),(-85,-241),(-48,-272),(-10,-288),(65,-293),
          (139,-297),(176,-295),(257,-279),(333,-256),(497,-201)]
    for (x,y),(u,n) in zip(line,line[1:]):
        for j in (0,3.7):
            a,b=(x,y+j),(u,n+j)
            ribbon(a,b,3.2,.126,(0x71695e,65))
            for t in (-.72,.72):
                beam((x,y+j+t,.189),(u,n+j+t,.189),.095,.123,metal)
        for f in range(ceil(hypot(u-x,n-y)/31.)):
            t=f/ceil(hypot(u-x,n-y)/31.)
            px,py=x+(u-x)*t,y+(n-y)*t
            tube((px,py-4.5,.0),(px,py-4.5,6.8),.22,metal,0,6)
            beam((px,py-4.5,6.38),(px,py+6.2,6.38),.175,.22,dark)
        for j in (0,3.7):
            beam((x,y+j,5.96),(u,n+j,5.96),.041,.041,dark)
    layer('Minatocho platforms')
    for (x,y),(u,n) in zip(line[3:7],line[4:8]):
        for s in (-1,1):
            off=-3.7 if s<0 else 7.4
            y0,y1=y+off,n+off
            beam((x,y0,.638),(u,y1,.638),3.86,1.29,wall)
            beam((x,y0-s*1.31,1.31),(u,y1-s*1.31,1.31),.34,.05,gold)
            beam((x,y0,4.788),(u,y1,4.788),4.68,.31,metal)
            for j in range(3):
                k=j/3
                p,q=x+(u-x)*k,y0+(y1-y0)*k
                box(p,q,2.95,.19,.19,3.44,white)
            beam((x,y0,4.51),(u,y1,4.51),.096,.091,lamps)
    box(-285.,-180.2,8.46,12.3,28.1,3.78,(0xc4c9c6,7))
    box(-285.,-167.86,3.42,12.3,3.91,6.84,wall)
    box(-285.,-192.25,3.42,12.3,4.1,6.84,wall)
    box(-285.,-165.98,6.26,12.6,.43,3.12,(0x486475,2))
    box(-285.,-166.54,3.68,13.4,1.82,.27,white)
    box(-285.,-165.95,3.18,10.4,.49,1.18,blue)
    label('港町駅',(-285.,-165.69,3.18),(0,1),5.9,.88,white)
    # Station entry shutters are closed at this scenery boundary.
    box(-285.,-166.8,1.41,10.7,1.77,2.81,metal)
    for h in range(13):
        box(-285.,-165.9,.14+h*.196,10.61,.06,.068,dark)
    layer('Railcar detail', 650)
    for i in range(4):
        x=-425.+i*18.36
        y=-170.51-(x+425.)*.0105
        box(x,y,2.45,17.91,2.78,2.98,(0xb52423,2))
        box(x,y,4.,17.54,2.75,.24,metal)
        box(x,y,.838,15.,2.1,.52,dark)
        for s in (-1,1):
            box(x,y+1.395*s,2.82,17.85,.037,1.18,lip)
            for m in range(11):
                xx=x-7.83+1.56*m
                box(xx,y+1.421*s,2.85,1.366,.041,.875,(0x334957,2))
                if m in (1,5,9):
                    box(xx,y+1.453*s,2.24,.052,.056,2.32,metal)
            box(x+s*8.98,y,2.82,.062,2.13,1.14,(0x24363e,2))
            box(x+s*5.63,y,4.3,3.43,1.74,.36,wall)
            for t in (-1,1):
                box(x+s*9.,y+t*.88,1.923,.142,.22,.178,lamps)
                tube((x+s*6.13+t*.97,y-1.16,.58),
                     (x+s*6.13+t*.97,y+1.16,.58),.786,dark,0,10)

    # Fujimi Park's refurbished tennis courts and the separate velodrome
    # across Fujimi-dori. Low buildings preserve the field of view south.
    layer('Fujimi sports park')
    rect(-322,-6,339,424,.051,turf)
    for k in range(12):
        x=-293.+17.02*k
        rect(x-8.46,x+8.46,347.7,382.4,.083,(0x3f7973,4))
        rect(x-5.49,x+5.49,353.16,376.93,.102,(0x437886,4))
        for t in (-5.49,-4.11,4.11,5.49):
            rect(x+t-.062,x+t+.062,353.15,376.95,.131,white)
        for n in (353.15,358.65,371.45,376.95):
            rect(x-5.49,x+5.49,n-.056,n+.056,.134,white)
        box(x,365.05,.599,12.53,.076,1.03,dark)
        box(x,365.05,1.12,12.54,.098,.109,white)
        for n in (347.7,382.4):
            tube((x-8.47,n,0),(x-8.47,n,4.3),.142,dark,0,6)
            beam((x-8.47,n,4.21),(x+8.54,n,4.21),.103,.114,dark)
    for j in range(3):
        for k in range(25):
            y=(337.,404.,417.)[j]
            tree(-307.+k*12.+rng.uniform(-3,3),y+rng.uniform(-3,3),rng.uniform(5,11))
    urban(-197.,399.,34.,10.,5.)
    urban(-29.,380.,29.,48.,9.)
    urban(85.,384.,155.,53.,14.)
    urban(166.,324.,106.,14.,22.4)
    # Oval cycle track with a raised outside strip and cantilevered stands.
    rect(-202,31,451,616,.054,turf)
    for i in range(48):
        def bend(j,f):
            a=pi*j/24
            return (-69+(80-9*f)*cos(a),545+(39-9*f)*sin(a),2.36-2.18*f)
        patch([bend(i,0),bend(i+1,0),bend(i+1,1),bend(i,1)],(0x627988,7))
    for x,y,w,d in ((-69.,473.,121.,31.),(-169.,543.,19.,102.),(30.,546.,17.,99.)):
        urban(x,y,w,d,14.2)
        box(x,y,14.47,w+8,d+8,.643,metal)
    for x in (-147.,9.):
        for y in (492.,601.):
            tube((x,y,.0),(x,y,30.),.769,wall,0,8)
            box(x,y,29.8,9.,1.,3.4,metal)
            box(x,y+(1 if y<545 else -1)*.51,29.8,8.9,.22,3.1,lamps)
    layer('Fujimi park far grounds')
    for x0,x1,y0,y1 in ((-372.,-223.,462.,723.),(63.,231.,462.,593.),
                         (-192.,124.,630.,747.)):
        rect(x0,x1,y0,y1,.043,(0x678554,4))
        for x in range(int(x0+7),int(x1-4),14):
            tree(x,y0+6.,rng.uniform(5.,9.))
    for x,y,w,d,h in ((-267.,484.,55.,47.,17.),(-361.,565.,16.,73.,14.),
                      (-260.,655.,64.,75.,18.),(141.,513.,54.,40.,14.),
                      (177.,565.,65.,27.,23.),(210.,480.,26.,35.,11.),
                      (-11.,651.,32.,55.,12.),(88.,703.,27.,52.,12.)):
        urban(x,y,w,d,h)
    for x in (-485.,-439.,-400.,-208.,-141.,-76.,175.,228.):
        for y in (538.,615.,684.,740.):
            if -220.<x<77. and y<630.:
                continue
            if x>165. and y<585.:
                continue
            urban(x,y,29.,34.,15.8)
    for x in (-85.,45.):
        rect(x-41.,x+41.,661.,705.,.078,(0x528364,4))
        for y in (661.,683.,705.):
            rect(x-41.,x+41.,y-.094,y+.094,.099,white)
    # Outer blocks are grouped in sectors. The row pattern follows the
    # arterial corridors. Facade glazing uses the existing kind-30 shader.
    layer('Street grids')
    for y in (-129.,-57.,14.,86.,165.,232.,313.,395.,487.,578.):
        for x0,x1 in ((-1370.,-531.),(286.,1320.)):
            rect(x0,x1,y-4,y+4,.032,asphalt)
            rect(x0,x1,y-.105,y+.105,.053,white)
    for x in (-1370.,-1230.,-1090.,-950.,-810.,-670.,-530.,286.,421.,556.,691.,826.,961.,1096.,1231.):
        rect(x-6,x+6,-164.,1195.,.046,asphalt)
        rect(x-.133,x+.133,-164.,1195.,.066,gold)
    rect(-530.,285.,425.,444.,.051,asphalt)
    rect(-530.,285.,434.,434.25,.068,white)
    for x in range(-509,271,32):
        tree(x,451.,rng.uniform(6,10))
    for k in range(2):
        layer('Asahicho east' if not k else 'Kawasaki station approach')
        for x in ([-1300.,-1160.,-1020.,-880.,-740.,-600.] if not k
                  else [353.,488.,623.,758.,893.,1028.,1163.]):
            for y0,y1 in zip((-129.,-57.,14.,86.,165.,232.,313.,395.,487.,578.),
                             (-57.,14.,86.,165.,232.,313.,395.,487.,578.,684.)):
                for p in (-1,1):
                    for q in (-1,1):
                        if rng.random()<.16:
                            continue
                        u=x+p*30.+rng.uniform(-6.,6.)
                        n=(y0+y1)*.5+q*(y1-y0)*.222
                        if 270<u<710 and abs(n-(u-240)*1.35-43.)<39.:
                            continue
                        h=rng.choices([3,4,5,6,8,12],[31,30,17,14,6,2])[0]*3.16
                        urban(u,n,rng.uniform(18,43),rng.uniform(13,(y1-y0)*.33),h)
    ribbon((292.,113.),(695.,658.),21.,.103,asphalt)
    ribbon((292.,113.),(695.,658.),.257,.137,white)
    layer('Riverside blocks')
    for x,y,w,d,h in [(-610.,-224.,34.,41.,15.),(-569.,-223.,31.,37.,16.),
                       (-178.,-251.,32.,32.,17.),(225.,-251.,23.,35.,20.)]:
        urban(x,y,w,d,h)
    for i in range(5):
        layer('Skyline %02d'%i)
        for j in range(124):
            # Low silhouettes across the river, denser groups in the
            # station direction. Keep the water and the floodplain open.
            u=-1810.+(j%31)*125.+rng.uniform(-26.,26.)
            n=(815.+(j//31)*130.+rng.uniform(-27.,27.)) if i==0 else (
                -1035.-(j//31)*134.+rng.uniform(-33.,33.) if i==1 else (
                1400.+(j//31)*155.+rng.uniform(-34.,34.) if i==2 else
                -540.+(j%31)*81.+rng.uniform(-12.,12.)))
            if i>=3:
                u=((-1450. if i==3 else 1345.)+(-1 if i==3 else 1)*(j//31)*118.
                   +rng.uniform(-20.,20.))
            if (u>305. and n<-995.) or (i>=3 and n>755.):
                continue
            h=(rng.uniform(39.,103.) if u>800 and 575<n<1500 else rng.uniform(13.,44.))
            urban(u,n,rng.uniform(19.,59.),rng.uniform(15.,48.),h)
    g['rng'],g['crowns'] = old_rng,old_crowns
    g['route']('city-sidewalk',[(251.96,-49.,0),(251.96,0.,0),(251.96,48.,0)])
    g['shot']('city-minatocho',(-223.,-67.,44.),(-393.,-246.,39.),53)
    g['shot']('city-tama',(-27.,129.,228.),(-186.,-222.,18.),51)
