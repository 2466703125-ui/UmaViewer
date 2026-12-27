"""Kyoto, autumn 2025.  Metric grandstand and parade court, HNG2 authoring.
Load after HanshinBlender.py in a fresh Blender authoring dictionary.
Visual, walkable and blocking surfaces share the same source polygons.
See KYOTO_STAND.md for survey datum, seat allocation and reconstructions.
"""


def build_kyoto_stand(qa):
    import csv
    global frame
    initial_frame = frame
    out = Path(qa) / 'Stand'
    out.mkdir(parents=True, exist_ok=True)
    routes, shots, covers, seats, spots, windows = {}, [], [], [], [], []
    palette = random.Random(20251026)

    # Local +u points towards the winning post. +n goes towards the paddock.
    # Local h=0 is the public concourse, not the track altitude.
    ang = 8.75*pi/180
    ct, st = cos(ang), sin(ang)

    def site(u,n,h):
        return V(((u-153.)*ct+(n+171.)*st,
                  -(u-153.)*st+(n+171.)*ct,
                  h+.14))

    def group(label, distance=0, idx=1):
        global frame
        section('%02d Kyoto | %s' % (idx, label), distance, True)
        frame = site

    def unity(p):
        x, z, y = site(*p)
        return tuple(round(v, 5) for v in (x, y, z))

    def view(name, eye, target, angle=58):
        shots.append([name, *unity(eye), *unity(target), angle])

    def route(name, path):
        assert name not in routes and len(path) > 1
        routes[name] = [unity(p) for p in path]

    def shelter(a, b, l, r, h, z):
        # Approximate the rotated footprint with a staircase of narrow
        # horizontal sections. Do not shade the full world bounding box.
        assert b > a and r > l and z > h
        count = max(1, ceil((b - a) / 5))
        for j in range(count):
            near = a + j * (b-a) / count
            far = a + (j+1) * (b-a) / count
            vs = [site(x, n, h) for x in (near, far) for n in (l, r)]
            covers.append([round(f(v[i] for v in vs), 4)
                           for i in (0, 1) for f in (min, max)] +
                          [round(vs[0][2], 4), round(site(a, l, z)[2], 4)])

    def table(filename, header, rows):
        with (out / filename).open('w', newline='', encoding='utf-8') as f:
            writer = csv.writer(f)
            writer.writerow(header.split(','))
            writer.writerows(rows)

    # HNG2 surface identifiers are shared with the previous viewer.
    plaster = (0xeee9dc, 0)
    pearl, ivory = (0xf2f2e8, 3), (0xdad8cb, 7)
    tile_p, tile_s = (0xbfb7a9, 1), (0xbbbcc0, 1)
    concrete, limestone = (0xa5a79e, 7), (0xc7bca8, 7)
    steel_g, gun, graphite = (0xa5b0b3, 3), (0x516066, 3), (0x202d34, 3)
    dark_teal, sea, plum = (0x124849, 3), (0x257978, 3), (0x704550, 3)
    bronze, ochre = (0xb79b65, 3), (0xe0b34e, 12)
    green, hedge = (0x688941, 18), (0x3d6a38, 18)
    parquet, hinoki, walnut = (0xb68e5c, 10), (0xd2ae78, 10), (0x82563c, 10)
    seat_g = [(rgb, 2) for rgb in (0x285b4b, 0x326451, 0x395f54, 0x2e6252)]
    seat_s = [(rgb, 2) for rgb in (0x3e7094, 0x476c94, 0x4c7295, 0x396790)]
    seat_a = [(rgb, 2) for rgb in (0x7b6351, 0x6c5845, 0x795f48)]
    seat_b = [(rgb, 2) for rgb in (0x887454, 0x8e7959, 0x8c765c)]
    g_glass, s_glass = (0x6a969e, 5), (0x60808f, 5)
    warm, lamp = (0xffedc2, 9), (0xfff9df, 9)
    slate, water = (0x35454c, 4), (0x4c7080, 4)
    floor_h = (0., 4.8, 9.6, 15.84, 21.30, 26.76, 32.22)
    rise2, rise3 = floor_h[1:3]
    front2, start3, front3 = 13.40, 17.40, 27.66
    # b, e, end wall, stair centres and tunnel axes. Units metres.
    goal = (6., 231., 65., (34., 152.), (58., 105.5, 175.))
    station = (-197., -6., 63., (-171., -67.), (-153., -96., -49.))
    floors = (goal, station)
    stair0, stair1, return_n = 40., 46.45, 49.40
    footway = 36.40
    rear_walk = 54.60

    def slab(a, b, l, r, h, c=tile_p, th=.36, mode=1, edge=ivory):
        assert b-a > .001 and r-l > .001 and th > .001, (a,b,l,r,h,th)
        box((a+b)/2, (l+r)/2, h-th*.5, b-a, r-l, th, c, mode, edge)

    def railing(p, q, height=1.09, col=steel_g, span=1.95, mode=2):
        # Keep the upper and lower bars, posts and real gaps as separate solids.
        a, b = V(p), V(q)
        m = max(1, ceil((b-a).length/span))
        for i in range(m+1):
            v = a.lerp(b, i/m)
            key = tuple(round(k, 3) for k in v)
            if key not in uprights:
                uprights.add(key)
                beam(v-Z*.015, v+Z*height, .066, .066, col, mode)
        for d, w in ((.24, .042), (.66, .041), (height, .075)):
            beam(a+Z*d, b+Z*d, w, w, col, mode, 6 if d == height else 4)

    uprights = set()

    def glazing(a, b, n, lo, hi, w=3.25, color=g_glass, opaque=False):
        # Glazed barriers go to a separate transparent HNG2 group.
        if b-a < .20:
            return
        if opaque:
            box((a+b)/2, n, (lo+hi)/2, b-a, .095, hi-lo, color, 2)
        else:
            # Bed the lite inside the sill and head. Its end faces must not
            # coincide with the aluminium rails or the storey above it.
            windows.append(((a+b)/2, n, (lo+hi)/2, b-a-.046, .066, hi-lo-.26, color))
        for h in (lo+.09, hi-.09):
            box((a+b)/2, n, h, b-a, .19, .18, gun, 2)
        m = max(1, ceil((b-a)/w))
        for i in range(m+1):
            x = a+.048+i*(b-a-.096)/m
            box(x, n, (lo+hi)/2, .094, .17, hi-lo-.36, steel_g, 2)

    def openings(a, b, gates, half):
        start = a
        for x in sorted(gates):
            assert start < x-half and x+half < b, (a,b,gates)
            yield start, x-half
            start = x+half
        yield start, b

    def placard(x, n, z, width, title, english, facing, color=dark_teal, size=.82):
        sign(x, n, z, width, size, title, english, (0,facing), color, True)

    def mould(a, b, profile, tint):
        # Extrusion of the real inclined chair back, not one block per row.
        prism([site(a, n, z) for n, z in profile],
              [site(b, n, z) for n, z in profile], tint, 2)

    def seat_run(label, level, a, b, n, z, row, count, colors,
                 desk=False, screen=False, pair=False):
        pitch = min((b-a-.24)/count, .80 if desk else .70)
        assert pitch >= .49, (label, level, a, b, row, count, pitch)
        length = count*pitch
        x0 = (a+b-length)/2
        seats.append([label, level, row, count, round(x0,3),
                      round(n,3), round(z,3), round(pitch,4)])
        box((a+b)/2, n, z+.323, length-.14, .104, .10, gun, 2)
        mounts = max(1, ceil((length-.40)/2.4))
        for i in range(mounts+1):
            x = x0+.2+(length-.40)*i/mounts
            box(x, n, z+.145, .09, .117, .29, steel_g, 2)
        if desk:
            box((a+b)/2, n-.737, z+.705, length-.03, .39, .083, parquet, 2, walnut)
        for i in range(count):
            x = x0+pitch*(i+.5)
            w = min(.258 if desk else .226, pitch*.427)
            tint = palette.choice(colors)
            mould(x-w, x+w,
                  [(n-.221,z+.373), (n+.136,z+.373), (n+.215,z+.854),
                   (n+.138,z+.872), (n+.068,z+.467), (n-.20,z+.456)], tint)
            if desk:
                box(x+w, n, z+.609, .057, .267, .054, graphite, 2)
                box(x+w, n+.065, z+.488, .043, .067, .202, gun, 2)
                if i % 2 == 0:
                    box(x, n-.736, z+.33, .077, .115, .675, gun, 2)
                if screen:
                    box(x, n-.854, z+.926, .41, .055, .242, graphite, 2)
                    box(x, n-.824, z+.933, .362, .012, .197, (0x427986,9))
                if pair and i+1 < count:
                    box(x+pitch*.5, n-.691, z+.871, .041, .535, .45, walnut, 2)
            elif i % 2 == 0:
                # Shared outer armrest and cup recess for the green seat pairs.
                box(x+w, n-.016, z+.594, .111, .298, .049, steel_g, 2)
                box(x+w, n+.071, z+.487, .052, .089, .184, gun, 2)
                mesh([site(x+w+.036*cos(k*pi/3), n-.092+.036*sin(k*pi/3),
                           z+.623) for k in range(6)], [(0,1,2,3,4,5)], graphite)

    def allocate(total, i, count):
        return round(total*(i+1)/count)-round(total*i/count)

    def terrace(tier, level, a, b, n0, z0, z1, rows, pitch, blocks,
                total, colors, desk=False, screen=False):
        aisle = 2.5
        width = (b-a-(blocks+1)*aisle)/blocks
        assert width >= 5
        rise = (z1-z0)/rows
        part_count = ceil(rise/.179)
        assert .105 < rise/part_count < .18
        floor = z0 - (.32 if desk else .02)
        high_n = n0+rows*pitch
        group('%s %dF banks %.1f' % (tier, level, a))
        for j in range(blocks):
            left = a+aisle+j*(width+aisle)
            for i in range(rows):
                z = z0+(i+1)*rise
                n = n0+i*pitch
                slab(left, left+width, n, n+pitch, z, concrete, z-floor)
        for j in range(blocks+1):
            left = a+j*(width+aisle)
            for i in range(rows*part_count):
                end = n0+(i+1)*pitch/part_count
                z = z0+(i+1)*rise/part_count
                slab(left, left+aisle, end-pitch/part_count-(.022 if i==0 else 0), end, z,
                     ivory, z-floor, 3)
                box(left+.5*aisle, end-pitch/part_count+.065, z+.005,
                    aisle-.20, .049, .011, bronze if desk else ochre)
            # Stainless anti-slip threshold, lapping both sides of the
            # butt joint across the last tread and the cross-aisle.
            slab(left,left+aisle,high_n-.048,high_n+.048,z1+.007,gun,.024,4)
            if j in (0,blocks):
                x = left+(.08 if j == 0 else aisle-.08)
                railing((x, n0, z0+.1), (x,high_n,z1+.1), .92)
            elif desk:
                x = left+.5*aisle
                railing((x, n0, z0+.08), (x,high_n,z1+.08), .88)
        if not desk:
            # The far corners retain a full depth cheek alongside the foot-only treads.
            for x in (a+.02,b-.02):
                mould(x-.04,x+.04,[(n0,floor),(high_n,floor),
                                     (high_n,z1+.09),(n0,z0+.09)], ivory)
        group('%s %dF chairs %.1f' % (tier, level, a), 380)
        for row in range(rows):
            z = z0+(row+1)*rise
            n = n0+(row+1)*pitch-.304
            for j in range(blocks):
                q = allocate(total, row*blocks+j, rows*blocks)
                left = a+aisle+j*(width+aisle)
                seat_run(tier, level, left, left+width, n, z, row+1, q,
                         colors, desk, screen, screen)
        return high_n

    def open_seats(hall):
        a,b,rear,stairs,gates = hall
        G = hall == goal
        # Ticket blocks run in the opposite direction to the horses. The 2F
        # circulation strip physically interrupts the grade of the open bowl.
        if G:
            spans = [(17.,54.,'Smart B',2,447,402),
                     (62.,101.,'Smart B',2,447,402),
                     (110.,171.,'Smart A',4,692,622),
                     (179.,211.,'Smart C',2,286,258)]
        else:
            spans = [(-191.,-157.,'Free S',2,382,344),
                     (-149.,-100.,'Free S',3,560,504),
                     (-92.,-53.,'Free S',2,442,398),
                     (-45.,-12.,'Free S',2,368,331)]
        for l,r,title,m,low,high in spans:
            colors = seat_g if G else seat_s
            assert abs(terrace(title,1,l,r,2.,0.,rise2,10,1.14,m,low,colors)-front2)<.001
            assert abs(terrace(title,2,l,r,start3,rise2,rise3,9,1.14,m,high,colors)-front3)<.001
        group(('Goal' if G else 'Station')+' open portals')
        # Deck noses close only the drops. Stairs at every seating bay are open.
        gaps = [(a,spans[0][0])] + [(f[1],g[0]) for f,g in zip(spans,spans[1:])] + [(spans[-1][1],b)]
        for n,h in ((front2,rise2),(front3,rise3)):
            for l,r in gaps:
                railing((l,n+.11,h),(r,n+.11,h))
            for x in gates:
                placard(x,n-.105,h-.58,5.1,'ゴールサイド' if G else 'ステーションサイド',
                        ('GOAL SIDE' if G else 'STATION SIDE')+'    /    '+str(1 if n==front2 else 2)+'F',
                        -1, dark_teal if G else gun)
                for signum in (-1,1):
                    box(x+3.31*signum, n+2.03, h-2.50, .62, .74, 4.60, ivory, 2)
                for dn in (.73,2.48):
                    box(x,n+dn,h-.453,3.48,.22,.145,gun,2)
                    box(x,n+dn,h-.529,3.27,.16,.028,lamp)
        # Retain sightlines towards the rail. No front columns through either bowl.
        for l,r,_,m,*_ in spans:
            for j in range(m):
                w = (r-l-2.50*(m+1))/m
                x = l+2.5+j*(w+2.5)
                railing((x,1.80,0),(x+w,1.80,0),.82,gun)
                railing((x,start3-.16,rise2),(x+w,start3-.16,rise2),.89,gun)
        # Open wheelchair platforms in the cross-aisle beyond the chair banks.
        if G:
            for n,h,qty,x0 in ((front2+.32,rise2,4,212.1),(front3+.32,rise3,8,212.1)):
                for j in range(qty):
                    x = x0+j*1.56
                    box(x,n+.7,h+.006,1.39,1.34,.012,(0x547e89,4))
                    box(x,n+.093,h+.019,1.25,.06,.018,pearl)

    def gallery(hall):
        a,b,rear,stairs,gates = hall
        G = hall == goal
        # Rows rise from the bonded glass to the public concourse. Reserved
        # desks have no monitors in the Goal Side. Station desks have dividers.
        for level, count, start, end, rows, name, chairs, tv in (
            ((4,586,18.,103.,7,'Reserved B',seat_b,False),
             (4,576,103.,218.,7,'Reserved A',seat_a,False)) if G else
            ((5,904,-190.,-17.,7,'Private fifth',seat_b,True),
             (6,404,-190.,-29.,4,'Private sixth',seat_a,True))):
            h = floor_h[level-1]
            low = h-rows*.29
            pitch = 1.72
            face = 8.80 if G else 13.20
            n = face+2.
            blocks = 7 if G else 12
            back = terrace(name,level,start,end,n,low,h,rows,pitch,blocks,
                            count,chairs,True,tv)
            group(name+' lobby and sills')
            slab(start,end,face,n,low,water,.32)
            # The station's sixth tier starts four rows below its concourse.
            # Stop the fifth tier at the underside of this slab.
            soffit = floor_h[5]-4*.29-.32 if level == 5 else floor_h[level]-.36
            glazing(start,end,face+.11,low,soffit-.015,2.75,
                    g_glass if G else s_glass)
            box((start+end)/2,face+.24,low+.25,end-start,.28,.50,ivory,2)
            box((start+end)/2,face+.43,low+.532,end-start,.12,.075,walnut,2)
            # Steel channel beneath each continuous glass sill.
            for z,d,c in ((low-.35,.45,pearl),(low-.64,.13,gun)):
                box((start+end)/2,face-.09,z,end-start,.47,d,c,2)
            # Full-height cheek walls outside, avoiding any step at the landing.
            for x in (start,end):
                if G and x == 103.:
                    continue
                top = soffit+.016
                box(x,(face+back)/2,(top+low)/2,.14,back-face,top-low,ivory,2)
            for x in [start+(end-start)*(i+.5)/blocks for i in range(blocks)]:
                box(x,face+3.4,soffit-.26,3.6,.16,.144,gun)
                box(x,face+3.4,soffit-.34,3.4,.13,.035,lamp)


    def stair_path(x,level):
        # Traverse both left and right flights of a dog-leg staircase. Each
        # stair and the landing are cut completely through the floor above.
        h,k = floor_h[level:level+2]
        m = (h+k)/2
        return [(x-1.65,footway,h),(x-1.65,stair0,h),
                (x-1.65,stair1,m),(x-1.65,47.90,m),
                (x+1.65,47.90,m),(x+1.65,stair1,m),
                (x+1.65,stair0,k),(x+1.65,footway,k)]

    def stair_case(x,level,last):
        h = floor_h[level]
        if level < last:
            k = floor_h[level+1]
            path = stair_path(x,level)
            step_count = 15 if level < 2 else 17
            # Project the first tread 48 mm past the slab seam. On this
            # rotated deck an exactly coincident edge can lose the foot ray
            # at world X=29.48 m due to float32 interpolation.
            flight((x-1.65,stair0-.048,h),path[2],3.30,step_count)
            flight(path[5],path[6],3.30,step_count)
            slab(x-3.30,x+3.30,stair1,return_n,(h+k)/2)
            railing((x-3.2,return_n-.08,(h+k)/2),(x+3.2,return_n-.08,(h+k)/2))
            for s in (-1,1):
                railing((x+s*3.20,stair1,(h+k)/2),(x+s*3.20,return_n-.08,(h+k)/2))
            box(x,47.50,(h+k)/2-.47,3.22,.215,.19,gun)
            box(x,47.50,(h+k)/2-.58,3.07,.161,.061,lamp)
        for s in (-1,1):
            railing((x+3.34*s,stair0,h),(x+3.34*s,return_n+.09,h))
        railing((x-3.34,return_n+.09,h),(x+3.34,return_n+.09,h))
        if level == last:
            railing((x-3.34,stair0+.04,h),(x,stair0+.04,h))
        if level == 0:
            railing((x,stair0+.04,h),(x+3.34,stair0+.04,h))

    def call_lobby(x,h,k,level):
        # Closed lift landings; the walkable floor remains in front of the
        # threshold. Circulation between levels is via the adjacent stairs.
        n=40.3
        # Keep the shaft head inside the 360 mm slab. Its former cap
        # shared the upper storey's walking plane.
        box(x,n+2.14,(h+k-.20)/2,7.25,4.27,k-h-.20,concrete,2)
        box(x,n+.02,(h+k)/2,7.30,.15,k-h-.1,parquet,2)
        for s in (-1,1):
            cx=x+1.85*s
            box(cx,n-.102,h+1.235,2.03,.15,2.47,graphite,2)
            for j in (-1,1):
                box(cx+j*.437,n-.194,h+1.137,.849,.068,2.274,steel_g,2)
                box(cx+j*.952,n-.238,h+1.19,.094,.087,2.38,bronze,2)
            box(cx,n-.25,h+2.492,.73,.07,.316,graphite,2)
            lettering(str(level)+'F',(cx,n-.291,h+2.492),(0,-1),.54,.186,warm)
            box(cx,n-.235,h+.018,1.79,.19,.036,steel_g)
        box(x,n-.145,h+1.226,.3,.114,.65,graphite,2)
        for dz in (.138,-.138):
            tube((x,n-.206,h+1.229+dz),(x,n-.24,h+1.229+dz),.111,lamp,0,10)
        for j in range(13):
            box(x+(j-6)*.52,n-.334,h+.008,.487,.36,.016,ochre)
        placard(x,n-.19,h+3.114,4.45,'エレベーター','ELEVATORS    /    '+str(level)+'F',-1,gun,.653)
        # Thin brass floor marker with a paired downlight at each landing.
        for s in (-1,1):
            box(x+3.49*s,n-.122,(h+k)/2,.084,.105,k-h-.18,bronze)
            box(x+s*1.74,n-1.41,k-.503,1.95,.18,.118,lamp)

    def retail(x,n,h,k,i,diner):
        col = (sea,plum,gun,dark_teal)[i%4]
        # Counters, plinths and side cabinets have real depth. The open
        # till recess is visible from the hall on both oblique approaches.
        box(x,n+1.98,(h+k-.20)/2,8.18,1.43,k-h-.20,ivory,2)
        for s in (-1,1):
            box(x+s*3.91,n+.336,h+1.59,.34,1.99,3.18,parquet,2)
        box(x,n-.34,h+.517,7.58,.596,1.034,walnut,2)
        box(x,n-.394,h+1.036,7.77,.774,.117,ivory,2)
        box(x,n-.664,h+.211,7.63,.104,.321,gun,2)
        box(x,n+.229,h+3.05,8.25,1.94,.51,col,2)
        box(x,n-.752,h+2.85,8.17,.048,.047,bronze)
        box(x,n-.745,h+3.32,8.29,.083,.088,gun,2)
        if diner:
            labels = (('カフェ','COFFEE'),('うどん','UDON'),('お食事','DINING'),
                      ('焼き鳥','YAKITORI'))
            jpname,latin_name=labels[i%len(labels)]
            lettering(jpname+'   /   '+latin_name,(x,n-.773,h+3.08),(0,-1),6.6,.278,lamp)
        else:
            lettering('UMACA    /    '+str(i+1).zfill(2),(x,n-.773,h+3.08),(0,-1),6.6,.304,lamp)
        for j in range(4):
            u=x+(j-1.5)*1.75
            box(u,n+1.157,h+2.06,1.59,.221,.896,graphite,2)
            box(u,n+1.039,h+2.06,1.48,.025,.781,(0x32464d,9))
            for step in range(4):
                thick=.07 if step==0 else .033
                box(u-.04*step,n+1.021,h+2.296-.156*step,1.2-.08*step,.009,thick,
                    (0xe8bc72,9) if not step else (0x86a9a8,9))
            box(u,n-.362,h+1.222,.42,.114,.298,gun,2)
            box(u,n-.43,h+1.227,.368,.029,.225,(0x48777b,9))
            box(u,n+.144,h+2.77,.326,.473,.074,lamp)

    def end_rail(x,n0,n1,h,links):
        if links:
            railing((x,n0,h),(x,33.,h))
            railing((x,39.8,h),(x,n1,h))
        else:
            railing((x,n0,h),(x,n1,h))

    def public_storey(hall,i):
        a,b,rear,stairs,gates=hall
        G=hall==goal
        last=3 if G else 6
        h=floor_h[i]
        k=floor_h[i+1] if i < 6 else 37.78
        l=(0.,front2,front3,22.84 if G else 18.4,27.24,22.08,20.8)[i]
        area = 'Goal' if G else 'Station'
        group('%s %dF circulation'%(area,i+1))
        matp = (tile_p if G else tile_s) if i<3 else (water if G else slate)
        if i:
            slab(a,b,l,stair0,h,matp)
            for left,right in openings(a,b,stairs,3.30):
                slab(left,right,stair0,return_n,h,matp)
            slab(a,b,return_n,rear,h,matp)
            # The upper connections lie only in the central 2F/3F side openings.
            end_rail(a+.08,l,rear,h,G and i in (1,2))
            end_rail(b-.08,l,rear,h,(not G) and i in (1,2))
        for x in stairs:
            stair_case(x,i,last)
        # Pressure and fascia bars over the open entrance. Main mullions do
        # not cross the bodies of either the stairs or the glazed entrance.
        if i < 3:
            for x in gates:
                placard(x,31.36,h+3.16,5.72,
                        'パドック' if G else 'ステーションゲート',
                        'PADDOCK' if G else 'STATION GATE',-1,dark_teal if G else gun)
                placard(x,31.60,h+3.16,5.72,'馬場','TRACK   /   '+str(i+1)+'F',1,gun)
                for s in (-1,1):
                    box(x+s*2.2,31.46,(h+k+3.32)*.5,.046,.061,k-h-3.72,gun)
        if not G and i==3:
            # Station-Side 4F has a continuous public apron under the suites.
            railing((a+.08,l+.11,h),(b-.08,l+.11,h),1.17)
            for l1,r1 in openings(a,b,gates,3.40):
                glazing(l1,r1,23.,h,h+3.65,3.1,s_glass)
        if (G and i==3) or (not G and i in (4,5)):
            away,near = (18.,218.) if G else (-190.,-17. if i==4 else -29.)
            for x1,x2 in ((a,away),(near,b)):
                railing((x1,l+.105,h),(x2,l+.105,h),1.19)
        if not G and i==6:
            railing((a+.08,l+.11,h),(b-.08,l+.11,h),1.19)
        # Alternate clear lanes through the station doors and paddock terrace.
        cuts = list(gates) if i < 2 else ([] if not G else [58.,121.,175.])
        if i==1 and G:
            cuts=[58.,105.5,121.,175.]
        half = 4.0 if not G and i==1 else 3.4
        for left,right in openings(a,b,cuts,half):
            glazing(left,right,rear-.18,h+.36,k-.36,3.41,g_glass if G else s_glass)
            box((left+right)/2,rear-.18,h+.20,right-left,.29,.40,ivory,2)
        for x in cuts:
            if i and not ((G and x==121.) or (not G and i==1 and x in (-153.,-96.))):
                if not G: # balcony rails only where no external connection exists
                    railing((x-half,rear-.12,h),(x+half,rear-.12,h),1.14)
            for s in (-1,1):
                box(x+s*(half+.11),rear-.186,(h+k-.20)/2,.22,.55,k-h-.20,gun,2)
            box(x,rear-.17,k-.488,2*half+.5,.614,.349,graphite,2)
            box(x,rear-.17,k-.681,2*half-.06,.351,.054,lamp)
            if not i or (i==1 and not G and x==-153.):
                placard(x,rear+.235,h+3.19,5.21,'ゴールサイド' if G else 'ステーションサイド',
                        ('GOAL SIDE' if G else 'STATION SIDE')+'   /   '+str(i+1)+'F',1)
        # The 25 m main cantilever has no posts in the audience sightline.
        dims = 19 if G else 18
        for j in range(dims+1):
            x=a+4+(b-a-8)*j/dims
            if not G and j == 9:
                x += 2.60  # keep the centre entrance to the Komami suites open
            if min(abs(x-g) for g in gates) < 4.4 or min(abs(x-v) for v in stairs)<4.5:
                continue
            for n in (33.8,51.48):
                column(x,n,h,k-.29,.604 if G else .677,ivory)
                box(x,n-.322,h+2.32,.513,.081,.75,dark_teal if G else gun,2)
                lettering(str(dims-j+1),(x,n-.367,h+2.32),(0,-1),.445,.287,lamp)
        if i < 3:
            # Glass aisle flanks plus the permanently open gangways.
            for x1,x2 in openings(a,b,gates,3.6):
                if i<2:
                    glazing(x1,x2,29.28,h,k-.36,3.51,g_glass if G else s_glass)
                else:
                    glazing(x1,x2,30.88,h,k-.36,3.51,g_glass if G else s_glass)
        group('%s %dF counters and lifts'%(area,i+1),180)
        for x in stairs:
            call_lobby(x+10,h,k,i+1)
        bays = [(20.,75.,90.,143.,189.,208.),(-184.,-135.,-115.,-76.,-32.,-16.)][not G]
        for j,x in enumerate(bays):
            retail(x,58.,h,k,j,not i or ((j+i)%3==1))
        # Reveals, shadow lines and recessed luminaires. Kept clear of the
        # foot solver as they have no relief in the usable walking envelope.
        group('%s %dF wayfinding and ceiling'%(area,i+1),175)
        for n in (footway,rear_walk):
            box((a+b)/2,n,k-.465,b-a-.15,.58,.205,gun)
            for j in range(22):
                x=a+(b-a)*(j+.5)/22
                box(x,n,k-.593,4.33,.272,.086,lamp)
                for side in (-1,1):
                    box(x,n+side*.199,k-.59,4.52,.044,.069,bronze)
            if i<3:
                box((a+b)/2,n+.89,h+.006,b-a-.14,.314,.012,ochre)
                box((a+b)/2,n+1.116,h+.005,b-a-.14,.05,.011,gun)
        for j in range(19):
            x=a+(b-a)*(j+.5)/19
            if min(abs(x-v) for v in stairs) > 4.3:
                box(x,45.6,k-.491,.23,14.91,.187,pearl)
                for n in (40.9,46.12,50.57):
                    box(x,n,k-.603,.185,2.30,.081,lamp)
            for n in (32.2,56.25,60.52):
                box(x,n,k-.483,3.22,.129,.127,warm)
        for x in stairs:
            for s in (-1,1):
                placard(x+1.66*s,39.05,h+3.047,3.132,
                        '上り階段' if s<0 and i<last else ('下り階段' if s>0 and i>0 else '階段'),
                        str(i+1)+'F    /    STAIRS',-1,plum,.626)
                box(x+1.66*s,39.06,(h+k+3.16)/2,.054,.069,k-h-3.56,gun)

    def wrap(u,n,bottom,top,w=1.0):
        box(u,n,(bottom+top)/2,w*.64,.84,top-bottom,ivory,2)
        for h in (bottom+.15,top-.15):
            box(u,n,h,w*.81,1.06,.30,steel_g,2)

    def canopy():
        # Two different facades meet at the gables. The glazing and long
        # aluminium eaves face the course. The lattice is on the paddock side.
        group('Goal chamfered sunshades')
        a,b,rear,_,_=goal
        for level,face,left,right in ((4,8.80,18.,218.),(5,6.6,12.,225.),(6,5.60,8.,229.)):
            z0 = (13.81 if level == 4 else floor_h[level-1])
            z1 = floor_h[level]
            if level > 4:
                # Private levels use continuous closed perimeter panes, not
                # a fictitious public staircase to the hospitality rooms.
                slab(left,right,face,rear,z0,slate,.53,2)
                glazing(left+.42,right-.42,face+3.68,z0,z1-.48,2.4,g_glass,True)
                glazing(left+.42,right-.42,59.42,z0,z1-.48,3.3,g_glass,True)
                railing((left+.15,face+.19,z0),(right-.15,face+.19,z0),1.16)
                railing((left+.15,rear-.19,z0),(right-.15,rear-.19,z0),1.16)
                for j in range(23):
                    x=left+(right-left)*(j+.5)/23
                    wrap(x,face+3.44,z0,z1-.36)
                    box(x,face+2.73,z1-.72,3.81,.21,.067,warm)
                for x in (left+.22,right-.22):
                    # Both ends follow the actual setback of this storey. The
                    # former fixed-width return extended beyond the slab nose.
                    box(x,(face+rear)/2,(z0+z1-.20)/2,.44,rear-face,z1-z0-.20,pearl,2)
            # Main fascia lip, shadow reveal, return panel and bevel at both ends.
            mould(left,right,[(face-1.09,z0-.96),(face+1.4,z0-1.16),
                             (face+1.4,z0-.43),(face+.36,z0-.06),(face+.36,z0+.34),(face-1.38,z0+.34)],pearl)
            box((left+right)/2,face-1.41,z0+.195,right-left,.064,.043,steel_g)
            box((left+right)/2,face-.18,z0-1.157,right-left,.44,.079,gun)
            for j in range(47):
                x=left+(right-left)*(j+.5)/47
                box(x,face-1.29,z0+.009,.023,.194,.454,steel_g)
                beam((x,face+.94,z0-1.24),(x,33.8,z0-.464),.133,.348,pearl,2)
        # A set-back operations floor above the long horizontal decks.
        slab(6.,231.,3.05,65.,32.22,pearl,.96,2)
        box(118.5,3.91,31.156,225.,2.182,.412,gun,2)
        box(118.5,2.66,31.924,225.,.63,.961,pearl,2)
        box(118.5,3.626,31.034,224.68,.159,.253,gun,2)
        box(118.5,39.12,34.348,182.,32.9,4.255,ivory,2)
        glazing(27.5,209.5,22.58,32.48,36.15,2.4,s_glass,True)
        slab(24.,213.,20.75,57.30,36.92,ivory,.48,2)
        for j in range(14):
            x=31.+j*13.45
            box(x,45.,37.55,7.31,4.11,1.27,gun,2)
            for k in range(7):
                box(x,42.896,37.062+k*.139,7.1,.22,.057,steel_g)
            box(x,45.,38.247,7.51,4.29,.158,pearl)
        for x in (42.,101.,144.,193.):
            tube((x,26.18,36.9),(x,26.18,40.36),.108,steel_g,2)
            box(x,26.25,39.91,1.16,.423,.639,graphite,2)
            box(x,25.989,39.91,1.044,.12,.544,lamp)
        group('Paddock timber and steel diamond eaves')
        # 18 m clear cantilever beyond n=65. Three rows of six-metre
        # diamonds are explicitly meshed along the soffit, with steel nodes.
        slab(6.,231.,65.,83.,32.22,pearl,.61,2)
        box(118.50,82.754,31.506,225.,.61,.48,pearl,2)
        box(118.50,82.412,31.331,224.82,.204,.293,gun)
        box(118.50,73.98,31.522,224.75,17.69,.195,walnut)
        for j in range(38):
            x=6.+225.*j/37
            box(x,73.96,31.278,.196,17.90,.366,graphite)
            if j==37:
                continue
            for row in range(3):
                n=65.24+row*5.78
                for f in (0,1):
                    beam((x,n+f*5.78,31.25),(x+225./37,n+(1-f)*5.78,31.25),
                         .358,.425,hinoki,2)
                box(x,n,31.167,.536,.502,.395,gun)
                box(x+112.5/37,n+2.89,31.011,.306,.31,.12,warm)
        # A straight structural spine holds a curved planted edge and a clear lane.
        for i in (1,2,3):
            h=floor_h[i]
            def curved(x):
                return 65.0+3.5+(4-i)*1.55+1.43*cos((x-107.)*.044)
            prev=None
            for j in range(46):
                x=6.+j*5.
                n=curved(x)
                if prev:
                    u,v=prev
                    polygon([(u,65.),(x,65.),(x,n),(u,v)],h-.424,h,parquet,1,ivory)
                    edge_z = h-.405 if i==1 and u>=116. and x<=126. else h-.134
                    beam((u,v,edge_z),(x,n,edge_z),.302,.519,pearl,2)
                    if not (i==1 and u>=116 and x<=126):
                        beam((u,v-.52,h+.323),(x,n-.52,h+.323),.92,.647,ivory,2)
                        beam((u,v-.52,h+.77),(x,n-.52,h+.77),.83,.408,hedge,2)
                        railing((u,v-.99,h),(x,n-.99,h),1.11,steel_g)
                        for m in (1,2,3,4):
                            t=m/5.
                            p=(u+5.*t,v+(n-v)*t-.405,h+.92)
                            tube(p,(p[0]+.055,p[1]+.045,h+palette.uniform(.993,1.20)),
                                 palette.uniform(.288,.51),palette.choice((green,hedge)),0,6)
                prev=x,n
            for x in (6.,231.):
                railing((x,65.,h),(x,curved(x),h))
            if i==1:
                ring_n = 103.-27.
                for l,r in ((116.,121.),(121.,126.)):
                    top=[site(x,n,h) for x,n in ((l,curved(l)),(r,curved(r)),(r,ring_n),(l,ring_n))]
                    if max(curved(l),curved(r)) >= ring_n:
                        raise ValueError('Paddock bridge folded')
                    prism([v-Z*.424 for v in top],top,parquet,1,ivory)
                for x in (116.,126.):
                    railing((x,curved(x),h),(x,ring_n,h))
        # 2F clock mounted against the adjoining doors, recalling the old mochi tree.
        x,n,h=133.,65.82,7.49
        tube((x,64.97,h),(x,n,h),2.09,walnut,2,32)
        tube((x,n,h),(x,n+.154,h),1.793,plaster,2,32)
        for i in range(12):
            p=2*pi*i/12
            beam((x+.68*sin(p),n+.17,h+.68*cos(p)),(x+.84*sin(p),n+.17,h+.84*cos(p)),.031,.031,graphite)
        for dx,dz in ((.213,.602),(-.404,.153)):
            beam((x,n+.21,h),(x+dx,n+.21,h+dz),.065,.064,graphite)
        tube((x,n+.195,h),(x,n+.244,h),.134,bronze,0,8)

    def station_crown():
        group('Station terraces and curved metal crown')
        a,b,rear,_,_=station
        # This is the refitted Station Side, with a distinct silver long-span roof.
        # Turn each fascia back at its own gallery wall. The two set-back
        # suites have different spans and cannot carry full-width trim.
        for n,z,l,r in ((18.4,15.84,a,b),(13.2,19.27,-190.,-17.),
                        (13.2,25.60,-190.,-29.),(20.8,32.22,a,b)):
            box((l+r)/2,n-.29,z-.38,r-l,1.604,.82,pearl,2)
            box((l+r)/2,n-.95,z-.785,r-l,.22,.165,gun,2)
        slab(a,b,9.85,rear,37.78,pearl,.51,2)
        for band in range(18):
            x0=a+band*(b-a)/18
            x1=a+(band+1)*(b-a)/18
            crown=lambda x: 38.98+3.87*sin(pi*(x-a)/(b-a))
            roof = [site(x,n,z) for x,n,z in (
                (x0,8.48,crown(x0)),(x1,8.48,crown(x1)),(x1,64.43,38.03),(x0,64.43,38.03))]
            prism([p-Z*.38 for p in roof],roof,pearl,2)
            beam((x0,8.5,crown(x0)-.33),(x1,8.5,crown(x1)-.33),1.11,.94,steel_g,2)
            beam((x0,8.5,37.93),(x1,8.5,37.93),1.11,.46,gun,2)
            beam((x0,8.5,37.93),(x1,8.5,crown(x1)-.31),.245,.243,pearl)
            beam((x0,8.5,crown(x0)-.31),(x1,8.5,37.93),.245,.243,pearl)
            beam((x0,8.48,crown(x0)-.03),(x0,64.,37.96),.191,.168,steel_g)
            for n in (14.,61.):
                box((x0+x1)/2,n,37.178,4.32,.329,.191,lamp)
        group('Station 7F Komami terrace')
        # Nineteen small and two double rooms, with glass partitions, an
        # individual monitor, front door to a terrace and a rear hall opening.
        x=-193.
        unit=183./23
        for i in range(21):
            w = unit*(2 if i in (0,20) else 1)
            m=x+w/2
            h=floor_h[6]
            for a1 in ([x,x+w] if i==20 else [x]):
                box(a1,28.84,h+1.76,.148,8.88,3.52,parquet,2)
                box(a1,28.84,h+3.58,.245,8.90,.136,gun,2)
            for l,r in ((x+.074,m-1.15),(m+1.15,x+w-.074)):
                glazing(l,r,24.49,h,h+3.55,2.1)
            box(m,33.21,h+3.34,w-.12,.216,.407,walnut,2)
            lettering(str(i+1).zfill(2),(m,33.33,h+3.34),(0,1),.50,.236,lamp)
            for s in (-1,1):
                cx=m+s*(w/2-1.03)
                box(cx,29.42,h+.213,1.171,3.54,.267,walnut,2)
                for j in range(4):
                    box(cx,28.139+j*.856,h+.399,.949,.834,.176,plum,2)
                    box(cx+s*.469,28.139+j*.856,h+.759,.214,.837,.657,plum,2)
                for edge in (-1,1):
                    box(cx,29.42+edge*1.762,h+.566,1.156,.114,.491,plum,2)
                box(cx-s*1.22,29.38,h+.704,1.073,2.76,.083,hinoki,2)
                for edge in (-1,1):
                    box(cx-s*1.22,29.38+edge*.891,h+.327,.139,.132,.655,gun,2)
                box(cx,29.48,h+3.446,1.91,4.23,.231,parquet,2)
                box(cx,29.49,h+3.318,1.76,.448,.058,lamp)
                for j in range(11):
                    box(cx+s*.902,27.61+j*.387,h+1.811,.074,.106,3.59,hinoki,2)
            box(x+.165,27.10,h+1.68,.175,1.64,1.02,graphite,2)
            box(x+.26,27.10,h+1.68,.02,1.49,.85,(0x436d75,9))
            x+=w


    def bridges():
        group('Transfer decks and west ramp',0,2)
        for i in (1,2):
            h=floor_h[i]
            slab(-6.,6.,33.,39.8,h,tile_s,.41)
            for n in (33.1,39.7):
                railing((-6.,n,h),(6.,n,h))
                box(0,n,h-.073,12.,.211,.51,pearl,2)
            box(0,36.41,h-.521,11.93,.243,.118,lamp)
        slab(-6.,6.,32.4,40.4,14.47,pearl,.34,2)
        for x in (-4.75,4.75):
            for n in (33.,39.8):
                column(x,n,0.,14.21,.48,pearl)
        # 2F access to a public exterior ramp. This does not replace the
        # station bridge at u=-153. Offset the descending leg from the return.
        h=rise2
        slab(-100.,-92.,63.,68.,h)
        slab(-133.,-92.,68.,72.5,h)
        slab(-133.,-127.,72.5,80.5,h)
        for p,q in [((-100.,63.),(-100.,68.)),((-92.,63.),(-92.,72.5)),
                    ((-133.,68.),(-100.,68.)),((-133.,68.),(-133.,80.5)),
                    ((-133.,80.5),(-127.,80.5)),((-127.,72.5),(-92.,72.5)),
                    ((-127.,72.5),(-127.,75.5))]:
            railing((*p,h),(*q,h))
        for x in (-130.,-120.,-109.,-96.):
            column(x,70.22,0.,h-.31,.62,ivory)
            box(x,70.22,h-.49,1.91,4.35,.31,steel_g,2)
        for x,z,u,k in ramp:
            top=[site(x,75.5,z),site(u,75.5,k),site(u,80.5,k),site(x,80.5,z)]
            bottom=[site(x,75.5,-.16),site(u,75.5,-.16),site(u,80.5,-.16),site(x,80.5,-.16)]
            prism(bottom,top,tile_s,1,ivory)
            for n in (75.55,80.45):
                railing((x,n,z),(u,n,k),1.04)
                beam((x,n,z+.069),(u,n,k+.069),.113,.141,steel_g,2)
            if z!=k:
                for j in range(28):
                    t=(j+.5)/28
                    box(x+t*(u-x),78.,z+(k-z)*t+.004,.041,4.5,.009,gun)
        placard(-96.,65.683,h+2.96,5.22,'スロープ','RAMP  /  1F',1,gun)
        for x in (-99.25,-92.75):
            box(x,64.465,h+3.234,.078,2.593,.082,gun)
        shelter(-6,6,32.4,40.4,-.5,14.47)
        shelter(-133,-92,68.,72.5,-.5,h-.035)
        shelter(-100,-92,63.,68.,-.5,h-.035)

    ramp=[(-127.,4.8,-110.,3.2),(-110.,3.2,-108.,3.2),(-108.,3.2,-91.,1.6),
          (-91.,1.6,-89.,1.6),(-89.,1.6,-72.,0.)]

    # Published 140 m walking line. The distribution into two straights and
    # semicircles follows the new oval form. Their radius remains an estimate.
    pc,pn,rad=121.,103.,14.25
    half_len=(140.-2*pi*rad)/4
    arc=28

    def race_ring():
        # Parametric offsets keep both rails, court edging, public deck and
        # lower ring concentric. Store both straight-end points exactly.
        line=[]
        for side in (1,-1):
            for d in (-half_len,-9.,-5.,0.,5.,9.):
                line.append((pc+side*d,pn,0.,-side))
            for j in range(arc):
                t=pi*j/arc-pi/2
                line.append((pc+side*half_len,pn,side*cos(t),side*sin(t)))
        return line

    def polar(p,r,h=0.):
        x,n,u,v=p
        return x+r*u,n+r*v,h

    def parade():
        track=race_ring()
        npts=len(track)
        ring2=rise2
        def band(s,t,inner,outer,lo,hi,c,mode=1,edge=ivory):
            poly=[polar(s,inner),polar(s,outer),polar(t,outer),polar(t,inner)]
            bottom=[site(x,y,lo) for x,y,_ in poly]
            top=[site(x,y,hi) for x,y,_ in poly]
            prism(bottom,top,c,mode,edge)
        group('Parade 140 m walking line',0,2)
        polygon([polar(p,10.80)[:2] for p in track],-.08,.052,
                (0x74a14b,4),1,concrete)
        for j,s in enumerate(track):
            t=track[(j+1)%npts]
            band(s,t,10.80,10.98,-.02,.079,plaster)
            band(s,t,10.98,17.52,-.048,.039,(0xb87352,6))
            band(s,t,17.52,17.93,-.025,.073,concrete)
            band(s,t,17.93,20.87,-.025,.044,(0xa49e90,1))
            if s[3]==t[3]==1. and abs((s[0]+t[0])*.5-pc)<5.:
                continue
            for r in (11.00,17.78):
                railing(polar(s,r,.045),polar(t,r,.045),1.11 if r>15 else .91,
                        plaster if r<15 else gun,1.81)
            band(s,t,18.14,18.80,.047,.41,limestone,2)
            band(s,t,18.20,18.73,.395,.654,hedge,2)
        # Planted island and raised parade display. The turf is walkable at
        # the rear gate. No 1980s tree has been placed at its centre.
        for j in range(13):
            dx=(j-6)*1.86
            for s in (-1,1):
                box(pc+dx,pn+s*6.67,.13,1.85,.67,.175,
                    (0x979a3e,18) if j%2 else (0xad7773,18),2)
        box(pc,pn,.223,19.16,1.54,.34,ivory,2)
        box(pc,pn,1.051,18.81,.492,1.36,dark_teal,2)
        for s in (-1,1):
            lettering('京都競馬場',(pc,pn+s*.261,1.253),(0,s),14.22,.708,lamp)
            lettering('KYOTO   RACECOURSE',(pc,pn+s*.261,.662),(0,s),12.42,.289,warm)
        group('Two storey paddock ring',0,2)
        for j,s in enumerate(track):
            t=track[(j+1)%npts]
            band(s,t,22.,27.,ring2-.49,ring2,parquet,1,ivory)
            band(s,t,21.91,22.24,ring2-.365,ring2+.216,pearl,2)
            band(s,t,21.87,22.,ring2-.463,ring2-.297,gun,2)
            railing(polar(s,22.19,ring2),polar(t,22.19,ring2),1.104)
            if not (s[3]==t[3]==-1. and abs((s[0]+t[0])*.5-pc)<5.):
                railing(polar(s,26.86,ring2),polar(t,26.86,ring2),1.105)
            if j%3==0:
                x,n,_=polar(s,24.91)
                column(x,n,0.,ring2-.412,.601,pearl)
                beam((x,n,ring2-1.194),polar(s,22.31,ring2-.511),.22,.23,steel_g,2)
                beam((x,n,ring2-1.194),polar(s,26.76,ring2-.511),.22,.23,steel_g,2)
            beam(polar(s,22.55,ring2-.568),polar(t,22.55,ring2-.568),.104,.111,gun)
            beam(polar(s,22.55,ring2-.635),polar(t,22.55,ring2-.635),.082,.065,warm)
            # Shade only the deck, preserving the open centre.
            vs=[site(*polar(k,r)) for k in (s,t) for r in (22.,27.)]
            covers.append([round(f(v[i] for v in vs),4) for i in (0,1)
                           for f in (min,max)] + [-.44,round(site(0,0,ring2-.03)[2],4)])
        for x in (114.,128.):
            column(x,77.45,0.,ring2-.41,.57,pearl)
        placard(121.,76.38,3.458,8.42,'パドックリング','PADDOCK RING',-1)
        for x in (117.72,124.28):
            box(x,76.41,4.095,.076,.093,.518,gun,2)

    def tuft(x,n,h,w,d,t,col):
        # Two uneven whorls and recessed tip for a compact irregular crown.
        pts=[site(x,n,h-.47*t)]
        base=palette.random()*pi
        for j in range(2):
            for i in range(6):
                a=base+i*pi/3+j*.36
                l=palette.uniform(.35,.59)
                pts.append(site(x+w*l*cos(a),n+d*l*sin(a),
                                h+t*(.32*j-.13+palette.uniform(-.08,.08))))
        pts.append(site(x+.08*w,n-.075*d,h+.53*t))
        faces=[]
        for i in range(6):
            j=(i+1)%6
            faces.extend(((0,j+1,i+1),(i+1,j+1,j+7,i+7),(i+7,j+7,13)))
        mesh(pts,faces,col)

    def smalltree(x,n,h,factor):
        v=palette.uniform(-.23,.23)
        top=(x+v,n,h+2.43*factor)
        tube((x,n,h-.06),top,.15*factor,walnut,2,7)
        for j in range(5):
            angle=j*2.4
            u=x+cos(angle)*.81*factor
            p=n+sin(angle)*.72*factor
            z=h+factor*(2.30+j*.352)
            beam((x+v*.72,n,h+factor*1.72),(u,p,z),.084,.084,walnut)
            tuft(u,p,z,1.95*factor,1.81*factor,1.9*factor,
                 palette.choice(((0x598240,18),(0x6e8a44,18),(0x5e7837,18),(0x46632f,18))))

    def blossom(x,n,h,tint):
        # Small wind-varied clumps on the public side of the raised beds.
        for _ in range(6):
            u=x+palette.uniform(-.32,.32)
            v=n+palette.uniform(-.19,.19)
            z=h+palette.uniform(.025,.155)
            tube((u,v,z-.065),(u+.022,v+.016,z),.118,tint,0,5)

    def bench(x,n,h):
        # Parallel slats with end cheeks, frame, and two narrow side arms.
        for dx in (-1.28,1.28):
            box(x+dx,n,h+.206,.16,.52,.412,gun,2)
            box(x+dx,n+.243,h+.56,.075,.083,.582,gun,2)
            box(x+dx,n+.041,h+.609,.071,.453,.069,steel_g,2)
        for i in range(4):
            box(x,n-.21+i*.144,h+.421,3.02,.137,.065,parquet,2)
        for i in range(3):
            box(x,n+.241+i*.019,h+.58+i*.115,3.02,.074,.106,parquet,2)

    def plaza():
        group('Pocket gardens and tree grilles',0,2)
        for x,n in [(-181.,89.),(-119.,94.),(-95.,94.),(-42.,86.),(-14.,86.),
                    (-33.,131.),(-12.,131.),(27.,89.),(44.,89.),(19.,125.),
                    (46.,125.),(67.,104.),(190.,90.),(213.,90.),(190.,129.),(213.,129.)]:
            # Keep all three bridge corridors and public door axes unobstructed.
            polygon([(x-5.5,n-1.45),(x+5.5,n-1.45),(x+6.4,n),(x+5.5,n+1.45),
                     (x-5.5,n+1.45),(x-6.4,n)],-.025,.353,limestone,2)
            polygon([(x-5.38,n-1.27),(x+5.38,n-1.27),(x+6.13,n),(x+5.38,n+1.27),
                     (x-5.38,n+1.27),(x-6.13,n)],.351,.395,green,2)
            for s in (-1,1):
                smalltree(x+s*3.41,n,.386,palette.uniform(1.19,1.93))
                bench(x+s*2.98,n-2.18,0.)
            for i in range(17):
                tuft(x-4.8+i*.595,n-.76,.60,.91,.77,.68,palette.choice((green,hedge)))
            for i in range(10):
                blossom(x-4.5+i,n-.965,.75,(0xefd086 if (i//3)%2 else 0xca796d,0))
            u=x+5.07
            tube((u,n,.31),(u,n,4.60),.131,gun,2)
            tube((u,n,4.37),(u,n,4.62),.51,warm,2)
            tube((u,n,4.62),(u,n,4.69),.77,gun,2)
        group('Paddock annuals and terrace planting',215,2)
        for i in range(52):
            for s in (-1,1):
                x=pc+(i-25.5)*.445
                n=pn+s*6.66
                tuft(x,n,.255,.66,.68,.50,palette.choice((green,hedge)))
                blossom(x,n,.418,palette.choice(((0xe88c78,0),(0xffedc0,0),(0xb54163,0))))
        for i in (1,2,3):
            h=floor_h[i]
            for j in range(44):
                x=8.64+j*5.
                if i==1 and 115.<x<127.:
                    continue
                n=65.+3.5+(4-i)*1.55+1.43*cos((x-107.)*.044)
                if j%3==i%3:
                    smalltree(x,n-.50,h+.70,palette.uniform(.51,.72))
                for u in (-1.95,-.95,.14,1.23,2.1):
                    tuft(x+u,n-.48,h+1.02,.98,.79,palette.uniform(.43,.87),
                         palette.choice((green,hedge,(0x62813c,18))))
                if (j+i)%2==0:
                    blossom(x-.99,n-.23,h+1.225,(0xe6a373,0))

    def counters():
        # Organize the central concourses around islands. Leave a through
        # spine around each island as well as unobstructed radial entrances.
        for G in (True,False):
            group(('Goal' if G else 'Station')+' slatted ceilings and ticket islands',170,2)
            xs=(18.,74.,94.,139.,194.,214.) if G else (-185.,-128.,-108.,-85.,-27.,-13.)
            for i in range(4):
                h,k=floor_h[i:i+2]
                for j,x in enumerate(xs):
                    n=45.15
                    if (j+i)%3==0:
                        bench(x-1.83,n+2.27,h)
                        bench(x+1.83,n+2.27,h)
                        box(x,n+.30,h+.282,7.27,1.37,.564,ivory,2)
                        for u in range(-3,4):
                            tuft(x+u,n+.30,h+.821,1.47,1.39,1.04,palette.choice((hedge,green)))
                        continue
                    box(x,n,h+.21,7.39,1.36,.42,graphite,2)
                    box(x,n,h+.953,7.16,1.24,1.196,parquet,2)
                    box(x,n,h+1.063,7.33,1.75,.095,plaster,2)
                    box(x,n,h+1.878,7.46,1.31,.48,dark_teal if G else gun,2)
                    for dx in (-3.54,3.54):
                        box(x+dx,n,h+1.44,.159,1.31,1.08,gun,2)
                    lettering('UMACA',(x,n-.668,h+1.89),(0,-1),3.76,.273,lamp)
                    for p in range(7):
                        u=x+(p-3)*.97
                        for side in (-1,1):
                            box(u,n+side*.64,h+1.401,.83,.17,.577,graphite,2)
                            box(u,n+side*.734,h+1.428,.595,.027,.378,(0x5f9497,9))
                            box(u,n+side*.664,h+.736,.69,.158,.348,gun,2)
                            box(u,n+side*.75,h+.773,.351,.046,.059,graphite,2)
                    for s in range(11):
                        box(x,n+(s-5)*.278,k-.588,8.16,.139,.335,hinoki)
                    for s in (-1,1):
                        box(x,n+1.81*s,k-.692,7.82,.25,.152,warm)
        # Shared 6F lounge behind the Station terrace. The published count is
        # eleven five-person and eleven four-person tables, both with sofas.
        group('Station Horseshoe lounge',145,2)
        h=floor_h[5]
        for i in range(22):
            x=-181.+i*7.64
            n=28.0
            qty=5 if i<11 else 4
            tube((x,n,h),(x,n,h+.67),.20,gun,2)
            tube((x,n,h+.669),(x,n,h+.763),1.83,parquet,2,16)
            for j in range(qty):
                th=2*pi*j/qty
                dx,dn=cos(th),sin(th)
                cx=x+dx*1.516
                cn=n+dn*1.516
                beam((cx-.47*dn,cn+.47*dx,h+.24),(cx+.47*dn,cn-.47*dx,h+.24),
                     .743,.482,plum,2)
                beam((cx+.32*dx-.47*dn,cn+.32*dn+.47*dx,h+.697),
                     (cx+.32*dx+.47*dn,cn+.32*dn-.47*dx,h+.697),.136,.47,plum,2)

    def finish_panels():
        group('Mullions cornices and roof channels')
        # No light leak over the Station rooms. Both head closures sit
        # below the upper terraces, which still have their own guardrails.
        slab(-190.,-29.,13.2,20.8,32.22,pearl,.46,2)
        slab(-29.,-17.,13.2,22.08,26.76,pearl,1.47,2)
        for z in (25.6,32.22):
            for x in (-190.,-29.):
                box(x,17.0,z-.607,.21,7.56,1.2,pearl,2)
        # Sloped soffit skins meet the truss in the shadow behind the lip.
        for face,left,right,z0 in ((8.8,18.,218.,13.81),(6.6,12.,225.,21.3),(5.6,8.,229.,26.76)):
            mould(left-.01,right+.01,[(face+.92,z0-1.192),(33.80,z0-.393),
                             (33.8,z0-.31),(face+.92,z0-.48)],ivory)
            for n in (face+2.31,face+6.36):
                h=z0-1.303+(n-face-.94)*.024
                box((left+right)/2,n,h,right-left,.14,.096,warm,2)
        for x in (6.35,230.65):
            for n in (31.86,58.74):
                wrap(x,n,0.,31.53,1.57)
        for x in (-196.64,-6.36):
            for n in (30.62,58.74):
                wrap(x,n,0.,37.53,1.57)
        for j in range(40):
            x=8.31+(j*5.62)
            box(x,43.4,32.26,.129,78.14,.119,steel_g)
            if not j%2:
                box(x,9.45,32.39,2.52,4.16,.295,steel_g)
                for k in range(9):
                    box(x,7.766+.415*k,32.55,2.36,.128,.099,gun)
        for j in range(11):
            x=12.+21.2*j
            if 88.<x<146.:
                continue
            for k in range(9):
                box(x+.421*k,65.132,26.336,.194,.63,10.473,pearl,2)
        for x in (99.,116.,137.):
            box(x,61.48,24.15,.47,4.48,2.21,gun,2)
        box(118.5,64.34,24.08,55.,1.75,4.534,plaster,2)
        lettering('KYOTO   RACECOURSE',(118.5,65.24,24.19),(0,1),45.,1.96,dark_teal)
        for side in (-1,1):
            box(118.5,65.221,24.08+side*1.83,54.73,.14,.128,bronze)
        group('Upper daylight screens',235)
        for j in range(34):
            x=12.75+6.224*j
            if 88.<x<146.:
                continue
            for u in range(7):
                box(x+.334*u,63.90,26.60,.157,.294,10.61,hinoki)
        # Floor to ceiling line of the glazed front, and perforated slatted
        # baffles at two heights along the entrance to the reserved gallery.
        for i in range(6):
            box(118.,10.62+i*.33,20.541,199.3,.126,.32,parquet)

    def roof_services():
        # Roof plant arrangement is a visual reconstruction. Every side of
        # the stepped Goal roof has its own channel. Follow the actual skin
        # of the Station roof with a varying pitched curb and flashing.
        zinc, lead = (0x9ca9a8,3),(0x4b5b5f,3)
        slate_g = (0x72868a,3)

        def plantroom(x,n,h,w,d,rise):
            box(x,n,h+.034,w+.64,d+.57,.65,lead,2)
            box(x,n,h+rise*.5,w,d,rise,ivory,2)
            box(x,n,h+rise+.084,w+.39,d+.36,.22,zinc,2)
            for signum in (-1,1):
                dn=n+signum*(d*.5+.038)
                box(x+.18*w,dn,h+rise*.535,w*.49,.106,rise*.593,graphite)
                for j in range(11):
                    box(x+.18*w,dn+signum*.074,h+rise*(.263+.054*j),
                        w*.502,.147,.058,zinc)
                box(x-w*.239,dn,h+1.155,1.26,.104,2.240,gun)
                box(x-w*.239,dn+signum*.094,h+1.134,1.125,.089,2.158,zinc)
            for u in (-.23,.23):
                cx=x+u*w
                tube((cx,n,h+rise+.11),(cx,n,h+rise+.537),1.526,gun,2,12)
                tube((cx,n,h+rise+.519),(cx,n,h+rise+.619),1.794,lead,2,12)
                for i in range(6):
                    a=i*pi/3
                    beam((cx,n,h+rise+.66),(cx+.77*cos(a),n+.77*sin(a),h+rise+.66),
                         .071,.046,steel_g)
            return h+rise+.7

        def lantern(x,n,h,w,d):
            box(x,n,h-.033,w+.56,d+.45,.725,lead,2)
            box(x,n,h+.377,w+.33,d+.18,.25,zinc)
            # Two pitched lights meet beneath a zinc ridge cap.
            for side in (-1,1):
                beam((x,n,h+.894),(x,n+side*d*.5,h+.465),w,.14,g_glass,2)
                for i in range(7):
                    u=x+(i/6-.5)*w
                    beam((u,n,h+.971),(u,n+side*d*.5,h+.54),.097,.197,pearl)
            box(x,n,h+.989,w+.127,.178,.152,steel_g)

        group('Goal gutters roof lights and maintenance')
        for lo,hi,front,rear,h in ((6.,231.,3.05,83.,32.22),(24.,213.,20.75,57.30,36.92)):
            for n in (front+.55,rear-.55):
                box((lo+hi)/2,n,h+.046,hi-lo-.335,.746,.139,lead)
                for signum in (-1,1):
                    box((lo+hi)/2,n+signum*.381,h+.096,hi-lo-.252,.122,.217,zinc)
            for x in (lo+.29,hi-.29):
                box(x,(front+rear)/2,h+.176,.342,rear-front,.359,zinc,2)
        for n in (31.25,51.76):
            box(118.5,n,36.969,182.,1.71,.129,slate_g,2)
            for side in (-1,1):
                box(118.5,n+side*.843,37.044,182.,.099,.073,plaster)
            for j in range(90):
                box(29.5+2*j,n,37.046,.042,1.574,.031,gun)
        for x in (42.,84.,131.,176.,200.):
            box(x,41.515,36.971,1.57,18.73,.111,lead,2)
        for x in (39.,93.,159.,196.):
            plantroom(x,37.55,36.92,10.81,5.61,2.84)
        for j in range(10):
            lantern(17.50+j*22.3,69.,32.22,11.56,3.77)
            for n in (63.72,75.18):
                box(17.5+j*22.3,n,32.27,22.16,1.29,.127,slate_g)
        for j in range(9):
            lantern(30.45+j*22.,26.54,36.92,12.25,3.116)
        group('Station crown pitched service plant')
        def roof(x,n):
            # Interpolate the same 18 control ordinates used by the arch.
            f=(x+197.)*18./191.
            m=max(0,min(17,int(f)))
            shape=sin(pi*m/18)*(m+1-f)+sin(pi*(m+1)/18)*(f-m)
            return 38.03+(.95+3.87*shape)*(64.43-n)/(64.43-8.48)
        for j in range(18):
            l=-197.+j*191./18
            r=l+191./18
            m=(l+r)/2
            for n in (9.90,30.43,49.55,62.32):
                gutter=n in (9.90,62.32)
                w=.74 if gutter else 1.71
                h=.063 if gutter else .116
                beam((l,n,roof(l,n)+h),(r,n,roof(r,n)+h),w,.284,
                     lead if gutter else zinc,2)
                for d in (-.46*w,.46*w):
                    beam((l,n+d,roof(l,n)+h+.164),(r,n+d,roof(r,n)+h+.164),
                         .108,.106,pearl)
            # Independent curbs run down the fall into the rear boxed gutter.
            for dx in (-3.83,0.,3.83):
                x=m+dx
                beam((x,10.32,roof(x,10.32)),(x,61.85,roof(x,61.85)),.119,.211,zinc)
            if j in (1,5,6,11,12,16):
                plantroom(m,43.34,roof(m,43.34),8.24,5.87,2.369)
            elif j%2==0:
                lantern(m,39.73,roof(m,39.73),7.31,3.54)
            if j%3!=2:
                lantern(m,20.,roof(m,20.),6.84,2.50)
            # A segmented transverse plant walk with supported guardrail posts.
            if j in (2,7,10,15):
                beam((m,30.4,roof(m,30.4)+.074),(m,61.9,roof(m,61.9)+.074),
                     1.41,.236,slate_g,2)
                for signum in (-1,1):
                    x=m+signum*.631
                    railing((x,31.26,roof(x,31.26)+.056),
                            (x,61.31,roof(x,61.31)+.056),.92,gun,2.38)

    def paths():
        # These are ordered world-space control points, never teleport steps.
        for prefix,hall in (('Goal',goal),('Station',station)):
            a,b,rear,stairs,gates=hall
            for i,x in enumerate(gates):
                route(prefix+'-gate-'+str(i+1),[(x,-1.6,0),(x,30.0,0),
                     (x,54.6,0),(x,rear+1.40,0)])
            for pos,x in zip(('west','east'),stairs):
                path=[]
                for i in range(3 if hall==goal else 6):
                    path.extend(stair_path(x,i))
                if hall==station:
                    path.extend([(-101.50,footway,floor_h[6]),(-101.50,24.,floor_h[6])])
                route(prefix+'-'+pos+'-stairs',path)
            x=18.25 if hall==goal else -189.75
            route(prefix+'-bank',[(x,-.7,0.),(x,2.,0.),(x,front2,rise2),
                       (x,start3,rise2),(x,front3,rise3),(x,29.52,rise3)])
        for i in (1,2):
            h=floor_h[i]
            route('Link-'+str(i+1)+'F',[(-185.,footway,h),(0.,footway,h),(217.,footway,h)])
        route('Garden-ramp',[(-96.,54.6,rise2),(-96.,70.1,rise2),(-130.,70.1,rise2),
              (-130.,78.,rise2),(-127.,78.,rise2)]+[(x,78.,k) for _,_,x,k in ramp]+[(-68.,78.,0.)])
        points=race_ring()
        points=points[3:]+points[:4]
        route('Paddock-ring',[(pc,54.60,rise2),(pc,76.,rise2)]
              +[polar(p,24.5,rise2) for p in points]+[(pc,76.,rise2),(pc,54.60,rise2)])
        first=race_ring()
        first=first[37:]+first[:38]
        route('Parade-line',[(pc,137.,0.)]+[polar(p,rad,.039) for p in first]+[(pc,137.,0.)])
        route('Station-bridge-mouth',[(-153.,35.,rise2),(-153.,54.60,rise2),(-153.,62.70,rise2)])
        view('Goal-glass',(62.,-69.,7.),(154.,26.,15.),56)
        view('Goal-seats',(48.6,-6.30,2.51),(58.,12.7,4.53),55)
        view('Reserved-A',(166.,24.5,17.32),(160.,6.9,13.95),67)
        view('Goal-2F',(83.,36.23,6.37),(115.,39.80,6.82),68)
        view('Station-7F',(-101.55,33.90,33.91),(-102.35,26.70,33.18),62)
        view('Station-crown',(-71.,-52.,8.),(-122.,28.,23.),59)
        view('Station-stairs',(-170.94,35.5,1.57),(-171.,47.45,2.80),64)
        view('Ring-detail',(120.,127.56,6.41),(125.,82.,10.30),68)
        view('Paddock-open',(110.,140.,16.),(130.,65.,10.07),65)
        view('Paddock-eaves',(73.,75.,10.94),(124.,76.,23.92),64)
        view('South-terraces',(256.,147.,48.),(115.,62.,13.46),60)
        view('West-ramp',(-63.,85.,2.16),(-102.,76.,3.45),60)
        view('Roof-service',(96.,-3.,119.),(-34.,54.,35.),60)
        view('Public-stands',(-64.,-126.,112.),(15.,38.,15.),69)
        for zh,en,p,heading in [
               ('终点侧入口','Goal Side',(58.,-1.50,0.),0.),
               ('绿色观赛席','Smart seats',(31.,15.,rise2),180.),
               ('四楼指定席','A and B seats',(162.,24.67,floor_h[3]),180.),
               ('终点侧楼梯','Goal stairs',(34.,36.47,0.),0.),
               ('亮相环廊','Paddock ring',(pc,127.48,rise2),180.),
               ('亮相场','Parade court',(pc,122.54,.044),180.),
               ('木格大檐','Timber canopy',(96.,70.,rise3),90.),
               ('车站侧入口','Station Side',(-96.,-1.50,0.),0.),
               ('车站侧电梯厅','Lift lobby',(-57.,36.4,rise2),0.),
               ('车站侧七楼','Komami terrace',(-101.50,22.33,floor_h[6]),180.),
               ('站桥入口','Station bridge',(-153.,60.,rise2),0.),
               ('室外缓坡','Public ramp',(-71.,78.,0.),-90.),
               ('三楼连桥','Third floor link',(0.,36.35,rise3),90.)]:
            spots.append([zh,en,*unity(p),(heading+8.75)%360])

    group('Ground plaza')
    slab(-200.,234.,-3.,144.,0.,tile_p,.34)
    # Expansion bands, guiding lines and raised lettering.
    group('Concourse joints and approach lines',175)
    for x in range(-199,232,9):
        box(x,69.,.005,.035,143.89,.011,gun)
    for n in (-1.96,67.,86.,107.,135.,142.):
        box(17.,n,.004,433.95,.056,.009,steel_g)
    for hall in floors:
        open_seats(hall)
        gallery(hall)
        for i in range(4 if hall==goal else 7):
            public_storey(hall,i)
    canopy()
    station_crown()
    bridges()
    parade()
    counters()
    plaza()
    finish_panels()
    roof_services()
    group('Glass public viewing and doors',0,3)
    for pane in windows:
        box(*pane,2)
    shelter(6.,231.,3.05,83.,-.5,32.22)
    shelter(-197.,-6.,9.85,64.,-.5,37.8)
    paths()
    table('spots.csv','zh,en,x,y,z,heading',spots)
    table('seating.csv','zone,floor,row,seats,u0,n,h,pitch',seats)
    table('routes.csv','run,x,y,z',([name,*p] for name,points in routes.items() for p in points))
    table('shots.csv','name,ex,ey,ez,tx,ty,tz,fov',shots)
    table('cover.csv','xmin,xmax,zmin,zmax,ymin,ymax',covers)
    print('KYOTO_STANDS',len(routes),'runs,',sum(r[3] for r in seats),
          'individual shells,',len(windows),'windows,',len(covers),'shelter zones')
    frame=initial_frame
