"""Kawasaki infield. Imported by the metric HNG2 writer, no external meshes.

Coordinates use the survey frame (u west by south 4 degrees, n south by east,
origin 139.7094 E 35.53324 N). The caller places this frame at the course datum.
Layout reference https://www.kawasaki-keiba.jp/guide/park/family/
Play areas and connecting paths checked against OpenStreetMap contributors
(ODbL), ways 1465458871, 1465458874, 1465458875, 1465458872.
Uchibabaan spans 21 m and stands 5 m. Internal bays, seats, canopy and
access grades are reconstructions. BBQ equipment stays idle on race days.
"""

from math import ceil, cos, pi, sin
from random import Random


def build(g):
    T, box, beam, tube, prism, mesh, label = (
        g[k] for k in ('T', 'box', 'beam', 'tube', 'prism', 'mesh', 'lettering'))
    route, shot, spot = g['route'], g['shot'], g['spot']
    rng = Random(20260302)

    def layer(name, limit=0):
        g['section']('KPark | ' + name, limit)

    def strip(points, depth, color, solid=2):
        # Counterclockwise walking side. The shell follows the sloping roof,
        # bridge or play deck, including its underside.
        cap = [T(p) for p in points]
        if (cap[1] - cap[0]).cross(cap[2] - cap[0]).z < 0:
            cap.reverse()
        base = [p.copy() for p in cap]
        for p in base:
            p.z -= depth
        prism(base, cap, color, solid)

    def barrier(a, b, dia, paint, solid=2, sides=7):
        tube(a, b, dia, paint, solid, sides)

    def runs(points, dia, paint, solid=2, sides=7):
        for a, b in zip(points, points[1:]):
            barrier(a, b, dia, paint, solid, sides)

    def plate(profile, n, depth, color, solid=2):
        # Extrude a counter-clockwise x/height profile from +n to -n.
        if sum(x*z2-z*x2 for (x, z), (x2, z2) in
               zip(profile, profile[1:] + profile[:1])) < 0:
            profile = profile[::-1]
        prism([T((x, n+depth*.5, z)) for x, z in profile],
              [T((x, n-depth*.5, z)) for x, z in profile], color, solid)

    chalk = (0xf1eee2, 0)
    ink = (0x223438, 3)
    zinc = (0x96a8ae, 3)
    rail = (0x1466a8, 3)
    mint = (0x368967, 3)
    pad = (0x638d52, 26)
    dark = (0x2c5e46, 3)
    concrete = (0xb9b9ae, 7)
    sand = (0xd0ad79, 4)
    yellow = (0xffbb29, 2)
    scarlet = (0xce3c27, 2)
    red = (0xf1592a, 2)
    cyan = (0x1684c0, 2)
    orange = (0xf39020, 2)
    wood = (0xa87545, 10)
    burnt = (0x79472b, 10)

    # Raised apron beside the inner rail. The front and ends have distinct
    # load-bearing faces. The rear is open to four full-width shallow steps.
    layer('Exciting Zone')
    x0, x1, front, rear, height = -82., -16., 35.8, 40.8, .60
    xc, length = (x0+x1)*.5, x1-x0
    # The green end caps and fascia own these three outside faces. Keep the
    # full tread and rear riser, without drawing concrete through the trim.
    corners = [(x0, front), (x1, front), (x1, rear), (x0, rear)]
    mesh([T((x, n, h)) for h in (0., height) for x, n in corners],
         [(3, 2, 1, 0), (4, 5, 6, 7), (2, 3, 7, 6)],
         [concrete, pad, concrete], [0, 1, 0])
    box(xc, front+.045, .302, length-.18, .09, .61, mint, 2)
    for x in (x0+.045, x1-.045):
        box(x, (front+rear+.008)*.5, .302, .09, rear-front+.008, .61, mint, 2)
    for row in range(3):
        h = height - .15*(row+1)
        n = rear + (row+.5)*.48
        box(xc, n, h*.5, length, .48, h, pad, 4, dark)
        box(xc, n+.211, h+.005, length-.06, .045, .009, (0xd0d99c, 0))
    for k in range(34):
        x = x0+.1+(length-.2)*k/33
        barrier((x, front+.12, height), (x, front+.12, 1.66), .084, ink)
        box(x, front+.12, height+.04, .16, .16, .08, zinc, 2)
    for z, d, paint in ((.77, .042, ink), (1.05, .04, ink), (1.38, .04, ink),
                        (1.67, .104, rail)):
        barrier((x0+.1, front+.12, z), (x1-.1, front+.12, z), d, paint)
        for x in (x0+.1, x1-.1):
            barrier((x, front+.12, z), (x, rear-.07, z), d, paint)
    for x in (x0+.1, x1-.1):
        for y in (front+1.68, front+3.28, rear-.07):
            barrier((x, y, height), (x, y, 1.67), .078, ink)
    layer('Apron mesh and bays', 105)
    for k in range(1, 330):
        x = x0+.1+(length-.2)*k/330
        if k % 10:
            barrier((x, front+.12, .78), (x, front+.12, 1.38), .012, ink, 2, 5)
    for k in range(12):
        x = x0+(k+.5)*length/12
        box(x, front-.006, .314, 5.45, .012, .544, (0x368260, 2))
        box(x, rear-.035, height+.004, 5.32, .036, .007, (0xcedb98, 0))
        for s in (-1, 1):
            box(x+2.65*s, front-.018, .29, .039, .018, .54, dark)
    label('EXCITING   ZONE', (xc, front-.032, .308), (0, -1), 4.9, .30, chalk)
    route('park-apron', [(-49., 47., 0), (-49., 42.48, 0),
                         (-49., 40.3, .60), (-49., 37.24, .60),
                         (-34., 37.24, .60)])
    spot('内栏观赛台', (-49., 37.32, .6), (-30., 8., 1.8))
    shot('park-apron', (-64., 39.5, 2.19), (-39., 25., 1.7), 59)

    # Square play structure. Each stanchion, slab, guard panel and slide is
    # its own solid. The space below each high bridge stays open to runners.
    layer('Uchibabaan')
    xmid = -97.0
    box(xmid, 69., .005, 15.4, 23.4, .038, sand, 4)
    for x in (-104.669, -89.331):
        box(x, 69., .028, .08, 23.38, .022, burnt)
    for n in (57.331, 80.669):
        box(xmid, n, .028, 15.18, .08, .022, burnt)
    for j, x in enumerate((-99.6, -94.4)):
        for k in range(7):
            y = 60.+k*2.95
            h = 4.86 if (j+k) % 3 else 4.36
            for u in (x-1.38, x+1.38):
                barrier((u, y, -.025), (u, y, h), .122, cyan, 2, 8)
                barrier((u, y, .03), (u, y, .18), .18, ink, 2, 8)
                barrier((u, y, h-.035), (u, y, h+.08), .16, yellow, 2, 8)
        for k in range(6):
            y = 61.475+k*2.95
            top = 3.37 if (j+k) % 3 else 2.38
            color = (orange, cyan, red, yellow)[(j+3*k) % 4]
            box(x, y, top-.082, 2.79, 2.95, .164, color, 1, burnt)
            outer = x+(-1 if not j else 1)*1.38
            box(outer, y, top+.502, .096, 2.77, 1.006, color, 2)
            box(outer, y, top+.056, .12, 2.77, .083, yellow)
            # Framed blue portholes against the orange panel.
            if k % 2 == j:
                sign = -1 if not j else 1
                a = outer+sign*.042
                barrier((a, y, top+.53), (a+sign*.10, y, top+.53),
                        .736, chalk, 2, 16)
                barrier((a+sign*.10, y, top+.53), (a+sign*.16, y, top+.53),
                        .624, (0x506c7a, 5), 2, 16)
            # A child-scale lower bay and an open passage alternating.
            if (k+j) % 2:
                box(x, y, 1.06, 2.79, 2.95, .17, cyan, 2, burnt)
                box(outer, y, 1.55, .09, 2.77, .78, yellow, 2)
            for z in (.29, 1.96, top+1.06):
                for u in (x-1.38, x+1.38):
                    barrier((u, y-1.47, z), (u, y+1.47, z), .062, color)
        for y in (60., 77.7):
            for z in (1.97, 3.30, 4.31):
                barrier((x-1.38, y, z), (x+1.38, y, z), .085, orange)
    for y in (64.425, 73.275):
        box(xmid, y, 2.89, 2.43, 2.92, .155, orange, 1, dark)
        for n in (y-1.42, y+1.42):
            for h in (3.17, 3.94):
                barrier((xmid-1.22, n, h), (xmid+1.22, n, h), .058, yellow)
            for i in range(10):
                u = xmid-1.14+i*.253
                barrier((u, n, 2.95), (u, n, 3.94), .031, red)
    # Wire panels are real ropes, not a collision plane across the holes.
    layer('Uchibabaan climbing nets', 145)
    for j, x in enumerate((-99.6, -94.4)):
        for k in range(6):
            y0 = 60.+k*2.95
            if not (k+j) % 2:
                continue
            for i in range(10):
                yy = y0+.15+i*.293
                barrier((x, yy, .03), (x-1.26+2.52*j, yy, 1.96),
                        .031, red, 2, 5)
            for i in range(8):
                h = .03+1.93*i/7
                u = x+(-1.26+2.52*j)*i/7
                barrier((u, y0+.15, h), (u, y0+2.787, h), .026, yellow, 2, 5)
        for y in (60., 77.7):
            for i in range(1, 9):
                u = x-1.38+i*.3067
                barrier((u, y, 1.98), (u, y, 4.3), .035, yellow, 2, 5)
            for i in range(1, 7):
                z = 1.98+i*.33
                barrier((x-1.38, y, z), (x+1.38, y, z), .031, yellow, 2, 5)
    layer('Slides and rope ladder')
    def slide(x, y, direction, high, span, width, paint):
        curve = []
        for j in range(13):
            f = j/12
            z = .255 + (high-.255)*(.5+.5*cos(f*pi))
            curve.append((y+direction*f*span, z))
        for (y0,h0), (y1,h1) in zip(curve, curve[1:]):
            strip([(x-width, y0, h0), (x+width, y0, h0),
                   (x+width, y1, h1), (x-width, y1, h1)], .094, paint)
            for u in (x-width, x+width):
                beam((u, y0, h0+.08), (u, y1, h1+.08), .107, .29, paint, 2)
                barrier((u, y0, h0+.23), (u, y1, h1+.23), .105, paint)
        for y, h in (curve[5], curve[-2]):
            for u in (x-width+.05, x+width-.05):
                barrier((u, y, .012), (u, y, h-.066), .082, zinc)
    for j, start, stage, side in ((0, 62.84, 2.38, -1), (1, 74.86, 2.38, 1)):
        x, yy = xmid+5.28*side, start-.80*side
        box(xmid+5.00*side, yy, stage-.075, 2.04, 1.60, .15, orange, 1)
        for y in (start, start-1.6*side):
            barrier((xmid+6.02*side, y, .02), (xmid+6.02*side, y, stage+.82),
                    .096, rail)
        for h in (.35, .81):
            barrier((xmid+6.02*side, start, stage+h),
                    (xmid+6.02*side, start-1.6*side, stage+h), .076, yellow)
            barrier((xmid+4.02*side, start-1.6*side, stage+h),
                    (xmid+6.02*side, start-1.6*side, stage+h), .076, yellow)
        slide(x, start, side, stage, 4.49, .58, red if not j else yellow)
    for j, x in enumerate((-102.5, -91.5)):
        y = 66.6 if not j else 69.55
        far = -103.74 if not j else -90.26
        near = -100.98 if not j else -93.02
        strip([(near,y-1.2,2.42),(near,y+1.2,2.42),
               (far,y+1.2,.055),(far,y-1.2,.055)], .102, cyan)
        for i in range(1, 8):
            t = i/8
            u, z = near*(1-t)+far*t, 2.42*(1-t)+.055*t
            for s in (-1, 1):
                v = y+s*(.39+.22*sin(i*1.62))
                barrier((u,v,z), (u,v,z+.13), .192, orange if i%2 else red)
    route('park-mesh-bridge', [(xmid, 54., 0), (xmid, 59., .024),
                               (xmid, 64.425, .024), (xmid, 73.275, .024),
                               (xmid, 79.4, .024), (xmid, 83., 0)])
    shot('park-grid', (-82.3, 53.8, 3.65), (-97., 65.9, 2.1), 51)

    # The Horse Rider is an activity bridge with a timber horse silhouette.
    # Its bridle and saddle stand proud of the side rails. The legs frame
    # a full-height opening beneath the body.
    layer('Horse Rider')
    n = 62.2
    box(34., n, .004, 58.3, 15.36, .036, sand, 4)
    box(30., n, 2.43, 15.65, 3.10, .20, burnt, 1)
    for x in (23.9, 36.1):
        for s in (-1, 1):
            u = x-30.
            foot = x+u*.52
            knee = x+u*.24
            y = n+s*1.45
            beam((foot, y, .21), (knee, y, 1.32), .39, .47, wood, 2)
            beam((knee, y, 1.32), (x, y, 2.67), .43, .52, wood, 2)
            box(foot, y, .145, .94, .51, .29, ink, 2)
            box(x, y, 1.33, .19, .18, 2.66, dark, 2)
    profile = [(35.9, 2.58), (37.9, 2.72), (39.7, 4.04),
               (41.56, 3.85), (42.27, 4.18), (42.25, 4.75),
               (40.16, 5.59), (39.77, 6.37), (39.53, 6.29),
               (39.41, 5.65), (38.88, 5.62), (38.47, 6.18),
               (38.24, 6.10), (38.29, 5.48), (37.21, 4.43),
               (36.04, 3.94)]
    plate(profile, n, 2.67, (0xab6231, 10))
    for s in (-1, 1):
        y = n+1.44*s
        for x in (22.28, 25.16, 28.04, 30.92, 33.80, 36.68):
            barrier((x,y,2.47), (x,y,3.95), .122, mint)
        for z in (2.71, 3.34, 3.96):
            barrier((22.28,y,z), (36.68,y,z), .082, dark)
        for k in range(50):
            x = 22.37+k*.289
            box(x, y, 3.32, .193, .092, 1.06, burnt if k % 5 == 0 else wood, 2)
        saddle = [(26.64, 2.78), (27.10, 2.55), (32.6, 2.55),
                  (33.17, 2.78), (33.50, 3.99), (26.32, 3.99)]
        plate(saddle, y+.098*s, .064, mint)
        for z in (2.68, 3.88):
            barrier((27.17, y+.138*s, z), (32.62, y+.138*s, z), .06, chalk, 0)
        label('1', (29.86, y+.142*s, 3.31), (0, s), 1.24, .97, chalk)
        # Projected eye, muzzle, reins and cheek strap.
        y = n+1.335*s
        for x, z, d, paint, t in ((39.75,5.06,.432,chalk,.036),
                                   (39.80,5.09,.286,ink,.055),
                                   (39.85,5.15,.088,chalk,.073),
                                   (41.91,4.41,.144,ink,.044)):
            barrier((x,y,z), (x,y+s*t,z), d, paint, 0, 12)
        for a,b in (((39.21,5.53),(39.61,4.04)), ((41.45,5.04),(41.12,3.98)),
                    ((41.27,4.13),(39.63,4.23)), ((39.59,4.23),(36.5,3.16))):
            beam((a[0],y+s*.08,a[1]), (b[0],y+s*.08,b[1]), .092,.136,scarlet,2)
        barrier((39.58, y+s*.102, 4.22), (39.58, y+s*.177, 4.22),
                .275, yellow, 0, 12)
    for i in range(8):
        x, z = 36.5+i*.23, 4.18+i*.185
        beam((x,n-1.22,z), (x,n+1.22,z), .31, .36, burnt, 2)
    # Green woven tunnel tail. Segmented hoops and open side nets.
    layer('Horse Rider tail and access', 200)
    for k in range(23):
        x = 12.55+k*.442
        base = .342+2.18*k/22
        if k % 2 == 0:
            ring = [(x,n+.90*cos(i*pi/6),base+.87+.90*sin(i*pi/6)) for i in range(13)]
            runs(ring, .07, scarlet if k % 4 else chalk, 2, 6)
        if k % 5 == 0 or k == 22:
            for y in (n-.38, n+.38):
                barrier((x,y,.022), (x,y,base+.136), .078, mint, 2, 6)
    for i in range(12):
        dy=.90*cos(i*pi/6)
        dz=.87+.90*sin(i*pi/6)
        barrier((12.55, n+dy, .342+dz), (22.274, n+dy, 2.522+dz),
                .027, yellow, 2, 6)
    strip([(12.55,n-.37,.362), (22.27,n-.37,2.542),
           (22.27,n+.37,2.542), (12.55,n+.37,.362)], .065, red)
    slide(24.9, n-1.54, -1, 2.526, 5.56, .793, burnt)
    slide(35.22, n+1.54, 1, 2.526, 5.16, .765, red)
    # Saddle approach at the side, without closing the main passage.
    strip([(37.72, n+.22, 2.37), (42.16, n+.22, .042),
           (42.16, n+1.36, .042), (37.72, n+1.36, 2.37)], .09, yellow)
    for i in range(11):
        x = 38.0+.36*i
        z = 2.4-(x-37.72)*2.328/4.44
        beam((x,n+.23,z), (x,n+1.36,z), .097, .056, burnt, 2)
    # Low spring ponies beside the larger play apparatus.
    for k, x in enumerate((47., 51., 55., 59.)):
        y = 60.7 if k % 2 else 64.7
        barrel = (scarlet, wood, orange, cyan)[k]
        barrier((x,y,.02), (x,y,.56), .148, ink)
        for j in range(4):
            barrier((x,y,.083+j*.099), (x,y,.125+j*.099), .232, zinc, 2, 9)
        shape = [(x-.59,.46), (x+.46,.46), (x+.57,.87),
                 (x+.83,.87), (x+.83,1.03), (x+.38,1.22), (x+.18,.70),
                 (x-.39,.70), (x-.52,.86), (x-.7,.77)]
        plate(shape, y, .22, barrel)
        box(x-.09, y, .727, .47, .32, .059, dark, 2)
        barrier((x+.36,y-.272,.934), (x+.36,y+.272,.934), .064, ink)
        for s in (-1,1):
            barrier((x+.492,y+.11*s,1.084), (x+.492,y+.13*s,1.084), .071, ink, 0)
    route('park-horse', [(30., 51., 0), (30., 56., .022), (30., 62.2, .022),
                         (30., 68., .022), (30., 70.68, 0)])
    shot('park-horse', (44.1, 45.3, 2.53), (30., 61., 2.61), 50)
    spot('木马游园区', (43.2, 53.5, 0), (31., 62., 2.65))

    # Low paving edge, individual bench slats, and a clipped green hedge
    # separating the public walk from the play pads. Clear gaps coincide
    # with the gravel accesses at either end and beneath the horse bridge.
    layer('Garden seating')
    for a,b in ((6.2,20.), (21.25,27.65), (32.15,44.), (46.,62.)):
        box((a+b)/2,71.43,.156,b-a,.85,.32,concrete,2)
        box((a+b)/2,71.43,.527,b-a-.108,.744,.473,(0x416d35,26),2)
        for x in (a+.11,b-.11):
            box(x,71.43,.288,.14,.92,.112,concrete,2)
    for x in (9., 17., 39., 50., 58.):
        for z in range(5):
            box(x,70.2+z*.095,.449,2.73,.086,.065,wood,2)
        for u in (x-1.14,x+1.14):
            box(u,70.39,.216,.102,.384,.432,dark,2)
    # Short dense boxwood fans, seeded independently from the course trees.
    layer('Boxwood leaves', 76)
    for a,b in ((6.2,20.), (21.25,27.65), (32.15,44.), (46.,62.)):
        for k in range(ceil((b-a)*26)):
            x = rng.uniform(a+.06,b-.06)
            y = rng.uniform(71.08,71.78)
            z = rng.uniform(.776,.879)
            angle = rng.uniform(0,pi)
            color = (rng.choice((0x427334,0x60873d,0x739443,0x4c7938)),18)
            for q in (angle,angle+pi*.5):
                dx, dy = .122*cos(q),.122*sin(q)
                pts = [T((x-dx,y-dy,.743)),T((x+dx,y+dy,.743)),
                       T((x+.79*dx-.43*dy,y+.79*dy+.43*dx,z)),
                       T((x-.79*dx-.43*dy,y-.79*dy+.43*dx,z))]
                mesh(pts, [(0,1,2,3)], color)

    # Race-day picnic shelter. The orange-edged membrane remains open at
    # the sides. A central aisle crosses the whole bay between the tables.
    layer('Picnic shade')
    center = 94.8
    box(-60., center, .005, 31., 14.5, .036, (0xabac9b, 7), 4)
    canvas = (0xf5ecdb, 11)
    binding = (0xe47126, 11)
    for k in range(4):
        x = -71.25+7.5*k
        base_h, ridge_h = 2.82, 4.28
        for s in (-1,1):
            far = center+s*6.46
            near = center+s*2.78
            strip([(x-3.73,far,base_h), (x+3.73,far,base_h),
                   (x,near,ridge_h)], .056, canvas)
            strip([(x+3.73*s, center-6.46, base_h),
                   (x+3.73*s, center+6.46, base_h),
                   (x, center+2.78, ridge_h),
                   (x, center-2.78, ridge_h)], .056, canvas)
            box(x, far, 2.695, 7.46, .067, .25, canvas, 2)
            box(x, far, 2.594, 7.49, .081, .056, binding)
            for u in (x-3.73, x+3.73):
                barrier((u, far, base_h+.007), (x, near, ridge_h+.009), .048, chalk, 0)
            if (s, k) in ((-1,0),(1,3)):
                box(x+s*3.73, center, 2.695, .055, 12.86, .25, canvas, 2)
                box(x+s*3.73, center, 2.594, .073, 12.86, .055, binding)
        barrier((x, center-2.79, ridge_h-.05), (x, center+2.79, ridge_h-.05), .136,zinc)
        for y in (center-2.78,center+2.78):
            for s in (-1,1):
                barrier((x+3.72*s,y,2.77), (x,y,4.204), .084,zinc)
    for k in range(5):
        x = -75.+7.5*k
        for y in (center-6.38, center-2.78, center+2.78, center+6.38):
            barrier((x,y,.022), (x,y,2.8), .115, chalk)
            barrier((x,y,.024), (x,y,.208), .242, zinc)
            barrier((x,y,2.48), (x,y,2.7), .148, binding)
        beam((x,center-6.43,2.762), (x,center+6.43,2.762), .128, .116, zinc, 2)
    layer('Picnic tables', 215)
    for k in range(8):
        x = -73.125+3.75*k
        for j,y in enumerate((91.06,98.54)):
            box(x,y,.774,2.04,.78,.063,(0xe1d0ae,10),2)
            box(x,y,.71,2.06,.795,.067,zinc,2)
            for s in (-1,1):
                for off in (-.8,.8):
                    beam((x+off,y+s*.31,.021),(x+off,y+s*.31,.69),.05,.05,zinc,2)
                for off in (-.61,0,.61):
                    u = x+off
                    paint = (red, mint, orange, rail)[(k+j+int(off*2.1)) % 4]
                    box(u, y+s*.87, .448, .477,.442,.045,paint,2)
                    beam((u-.231, y+1.106*s, .749), (u+.231, y+1.106*s, .749),
                         .052, .232, paint, 2)
                    for d in (-.222,.222):
                        barrier((u+d, y+s*.69, .024), (u+d,y+1.11*s,.838),.032,zinc,2,5)
                        barrier((u+d, y+s*1.08,.024), (u+d,y+s*.693,.442),.032,zinc,2,5)
    layer('Picnic lettering', 105)
    box(-71.25, center-6.544, 2.588, 4.41,.063,.413,mint,2)
    label('バーベキュー広場', (-71.25,center-6.581,2.588), (0,-1),3.86,.268,chalk)
    route('park-picnic', [(-79., center, 0), (-74., center, .023),
                          (-60., center, .023), (-46., center, .023),
                          (-42., center, 0)])
    shot('park-picnic', (-79.,86.1,2.1), (-66.,93.8,1.86), 54)
