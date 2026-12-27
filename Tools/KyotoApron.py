"""Kyoto stand returns and public apron. Load with KyotoBlender.py.

The edge grades match the local paving survey. End screens, beams and the
drainage detail are interpretations, referenced to the KyotoStand floor grid.
"""


def build_kyoto_apron(qa):
    import csv
    global frame
    initial_frame = frame
    a = 8.75*pi/180
    ct, st = cos(a), sin(a)
    stone, panel = (0xc5bdac, 7), (0xe4e2d7, 0)
    alloy, dark = (0xa3aeb0, 3), (0x47585f, 3)
    zinc, bronze = (0x72848a, 3), (0xb5996b, 3)
    porcelain, granite = (0xbfb7a9, 1), (0x928f84, 7)
    warm = (0xffedc2, 9)
    glass = []

    # KyotoStand coordinates. The top of the 1F slab is 140 mm above turf.
    def site(x, n, h):
        return V(((x-153)*ct+(n+171)*st, (n+171)*ct-(x-153)*st, h+.14))

    def group(title, distance=0, prefix='01'):
        global frame
        section(prefix+' Kyoto | '+title, distance, True)
        frame = site

    def rect(l, r, front, rear, lo, hi, paint, collision=2):
        assert l < r and front < rear and lo < hi
        box((l+r)/2, (front+rear)/2, (lo+hi)/2, r-l, rear-front, hi-lo,
            paint, collision)

    # A shallow outward fall is mitred through the four corners. Give each
    # joint a narrow walkable cap, so the rotated slab never relies on
    # exactly coincident edge hits. Do not extend over the finish yard rail.
    def apron():
        group('Apron graded paving and thresholds', prefix='02')
        # Each vertex pairs the existing slab rim with the outer paving rim.
        # Local 1F corners correspond to U=-353/81 and N=168/315.
        corners = [
            (-200., -3., -203.6, -5., -.108),
            # Native base_lm01 754/755, 619 mm strip at +50 mm. Give the
            # rim a small tolerance on both sides of the surveyed footprint
            # and feather the rise into the adjacent two metres of paving.
            (-35.45, -3., -35.45, -5., -.108),
            (-34.44, -3., -34.44, -5., -.090),
            (-33.67, -3., -33.67, -5., -.090),
            (-32.66, -3., -32.66, -5., -.108),
            (191., -3., 191., -5., -.108),
            (195., -3., 195., -3.43, -.065),
            (206., -3., 206., -3.43, -.065),
            (210., -3., 210., -5., -.065),
            (234., -3., 237.6, -5., -.065),
            (234., 12., 237.6, 12., -.065),
            (234., 28., 239., 28., -.065),
            (234., 65., 239., 65., -.065),
            (234., 77., 237.6, 77., -.097),
            (234., 144., 237.6, 146.6, -.097),
            (74., 144., 74., 146.6, -.065),
            (-200., 144., -203.6, 146.6, -.065),
            (-200., 66., -203.6, 66., -.065),
            # Native 768/769 sit at +100 mm on the station concourse.
            # x is interpolated along the original 1:5 splayed perimeter.
            (-200., 61.20, -204.56, 61.20, -.065),
            (-200., 60.18, -204.764, 60.18, -.040),
            (-200., 59.42, -204.916, 59.42, -.040),
            (-200., 59., -205., 59., -.047),
            (-200., 58.34, -205., 58.34, -.065),
            (-200., 28., -205., 28., -.065),
            (-200., 17., -203.6, 17., -.065),
            (-200., 3., -203.6, 3., -.065),
        ]
        # Splitting into planar triangles avoids a twisted four-point face
        # where the crossfall changes beside the entrance or the lawn.
        for p, q in zip(corners, corners[1:]+corners[:1]):
            def rim(v, t):
                x,n,u,r,h = v
                return site(x+(u-x)*t, n+(r-n)*t, h*t)
            for t, s, colour in ((0., .85, porcelain), (.85, 1., granite)):
                l, r, b, c = rim(p,t), rim(p,s), rim(q,s), rim(q,t)
                for tri in ((l,r,b), (l,b,c)):
                    assert (tri[1]-tri[0]).cross(tri[2]-tri[0]).z > 0.
                    prism([v-Z*.38 for v in tri], list(tri), colour, 3, stone)
        for x in (-200., 234.):
            box(x, 70.5, -.009, .18, 147.18, .034, zinc, 4)
            for d in (-.046, .046):
                box(x+d, 70.5, .009, .025, 147.18, .005, dark)
        for n in (-3., 144.):
            box(17., n, -.009, 433.82, .18, .034, zinc, 4)
            for d in (-.046, .046):
                box(17., n+d, .009, 433.82, .025, .005, dark)

    # The terminal columns carry the leading edge of each open floor. Keep
    # them behind the rail and outside both the chair banks and the aisles.
    def balcony(x, side, goal):
        tint = (0x195854, 3) if goal else (0x466379, 3)
        root = x-side*.72
        last = 31.86 if goal else 30.62
        for n, h in ((14.45,4.8), (28.53,9.6)):
            column(root, n, 0., h-.31, .54, panel)
            for signum in (-1,1):
                beam((root,n,h-1.59), (root,n+signum*.87,h-.51),
                     .266, .27, zinc, 2)
            # The lower deck already has a perimeter handrail. Finish its
            # outside face, without adding another collider across the path.
            front = 13.40 if h==4.8 else 27.66
            box(x+side*.038, (front+last)/2, h-.239, .17, last-front, .51, panel, 2)
            box(x+side*.131, (front+last)/2, h-.36, .055, last-front, .11, tint, 2)
            box(root, (front+last)/2, h-.532, .56, last-front, .384, stone, 2)
            for d in (-.48, .48):
                box(root+d, (front+last)/2, h-.42, .105, last-front-.46, .145, alloy)
        # Carry the terminal bay into the adjoining seating cheek or
        # concourse, leaving the full mouth of every entrance open.
        bank = (211. if side>0 else 17.) if goal else (-12. if side>0 else -191.)
        left, right = sorted((x, bank))
        for front, h in ((13.4,4.8), (27.66,9.6)):
            rect(left,right,front-.098,front+.07,h-.57,h-.016,panel)
            rect(left,right,front-.124,front-.08,h-.48,h-.36,tint)
            rect(left,right,front+.68,front+1.45,h-.73,h-.344,stone)
            box((left+right)/2, front+1.06, h-.752, right-left-.68, .094, .054, warm)
            if right-left>9.:
                column((left+right)/2,front+1.05,0.,h-.71,.49,panel)

    def facade(x, side, goal, inner):
        # Floor edges, wind screens, jambs and service spandrels. The two
        # ground entrances are open, as are the 2F/3F transfer decks.
        tint = (0x205857,3) if goal else (0x38536b,3)
        pane = (0x6a969e,5) if goal else (0x60808f,5)
        rear = 65. if goal else 63.
        levels = (0.,4.8,9.6,15.84,21.3,26.76,32.22,37.78)
        for i in range(4 if goal else 7):
            h, k = levels[i:i+2]
            front = (29.28,29.28,30.88,23.,27.24,22.08,20.8)[i]
            if goal and i==3:
                front = 22.84
            # On the Goal side the private floors recede in plan. A closed
            # return soffit covers the last public floor at both shoulders.
            if goal and i==3:
                inset = x-side*6.
                rect(*sorted((x,inset)),front,rear,k-.53,k-.025,panel)
                box(x-side*3.,front+.18,k-.65,6.,.48,.36,zinc,2)
            ranges = [(front,rear)]
            if not i:
                ranges = [(front,33.),(39.8,51.44),(57.56,rear)]
                for n, width in ((36.4,6.8),(54.5,6.12)):
                    box(x,n,3.789,.51,width,.88,tint,2)
                    box(x+side*.26,n,3.477,.04,width,.064,bronze)
                    lettering('GOAL SIDE' if goal else 'STATION SIDE',
                              (x+side*.266,n,3.866),(side,0),width-.81,.337,warm)
                    box(x,n,4.36,.29,width,.31,panel,2)
            elif inner and i in (1,2):
                ranges = [(front,33.),(39.8,rear)]
                box(x,36.4,k-.484,.43,6.84,.39,alloy,2)
            for start, stop in ranges:
                mid, span = (start+stop)/2, stop-start
                edge = x+side*.094
                box(edge,mid,h+.38,.275,span,.76,stone,2)
                box(edge,mid,h+.795,.31,span,.089,alloy,2)
                box(edge,mid,k-.716,.276,span,1.04,panel,2)
                box(edge+side*.136,mid,k-1.088,.075,span,.134,tint,2)
                low, high = h+.829,k-1.207
                count = ceil(span/2.78)
                glass.append((edge,mid,(low+high)/2,.079,span,high-low,pane))
                for j in range(count+1):
                    n = start+.072+(span-.144)*j/count
                    box(edge,n,(low+high)/2,.294,.126,high-low+.017,dark,2)
                    box(edge+side*.162,n,(low+high)/2,.049,.081,high-low+.035,alloy)
                if span>8.:
                    box(edge,mid,high-.49,.227,span,.096,zinc,2)
            box(x+side*.099,(front+rear)/2,k-.202,.309,rear-front,.422,panel,2)
            box(x+side*.261,(front+rear)/2,k-.363,.062,rear-front,.078,dark,2)
        # Return the upper side wall into the existing crown sheet, including
        # its pitch. At the back the sheet already intersects the ceiling.
        if not goal:
            profile = [(8.54,37.53),(64.33,37.53),(64.33,37.98),(8.54,38.93)]
            # The flashing laps the roof and the crown slab. Keep its
            # outer face proud of both aluminium end caps to avoid z-fighting.
            l, r = sorted((x+side*.018, x-side*.25))
            prism([site(l,n,h) for n,h in profile],
                  [site(r,n,h) for n,h in profile],panel,2)

    def paths():
        routes = {
            'Apron-front-strip': [(-34.055, -6.6, -0.09), (-34.055, -3.38, -0.017)],
            'Apron-front-across': [(-36.35, -4.9, -0.103), (-31.76, -4.9, -0.103)],
            'Apron-station-strip': [(-206.5, 59.798, -0.04), (-201.0, 59.798, -0.008)],
            'Apron-station-across': [(-204.42, 58.1, -0.057), (-204.42, 61.0, -0.063)],
            'Apron-goal': [(238.,36.4,-.06),(220.,36.4,0.)],
            'Apron-station': [(-204.,36.4,-.06),(-179.,36.4,0.)],
            'Apron-smart': [(93.,-4.76,-.095),(93.,-.83,0.),(68.,-.83,0.)],
            'Apron-east-corner': [(236.7,-4.5,-.05),(233.,-.8,0.),(213.,-.8,0.)],
            'Apron-west-corner': [(-202.7,-4.5,-.08),(-199.,-.8,0.),(-185.,-.8,0.)],
            'Apron-under-east': [(236.,21.,-.04),(209.,21.,0.)],
            'Apron-under-west': [(-202.,21.,-.04),(-181.,21.,0.)],
            'Apron-link': [(-10.,36.4,4.8),(11.,36.4,4.8)],
            'Apron-goal-deck': [(228.,15.71,4.8),(207.,15.71,4.8)],
        }
        folder = Path(qa)/'Apron'
        folder.mkdir(exist_ok=True)
        with (folder/'routes.csv').open('w',encoding='utf8',newline='') as stream:
            writer = csv.writer(stream)
            writer.writerow(('run','x','y','z'))
            for run, points in routes.items():
                for p in points:
                    x,z,y = site(*p)
                    writer.writerow((run, round(x,5), round(y,5), round(z,5)))
        print('KYOTO_APRON',len(routes),'routes',len(glass),'screens')

    apron()
    for x,side,goal,inner in ((231.,1,True,False),(6.,-1,True,True),
                                (-197.,-1,False,False),(-6.,1,False,True)):
        group('End returns '+str(int(x)))
        balcony(x,side,goal)
        facade(x,side,goal,inner)
    group('Glass end screens',prefix='03')
    for pane in glass:
        box(*pane,2)
    paths()
    frame = initial_frame
