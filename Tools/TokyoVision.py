"""Fuchu west/east Turf Vision, viewing subway and perimeter planting.
Run in the shared metric authoring context of TokyoBlender.py.
"""
import csv
def build_display(x,z,angle,height,width,east):
    global frame
    v=math.radians(angle)
    def facing(a,b,h):return V((x+a*cos(v)-b*sin(v),z+a*sin(v)+b*cos(v),h))
    label='East' if east else 'West'
    section('07 Vision | '+label)
    frame=facing
    steelblue=(0x46555c,3);al=(0xaab4b4,3);rear=(0x2b4a52,3);slate=(0x253032,3)
    length=width+1.85
    # Service building with closed doors, trim and plinth.
    box(0,-1.72,(height+4.88)*.5,length-.15,3.48,height+7.42,rear,2)
    box(0,-1.65,.37,length+.2,3.7,2.75,(0x848884,7),2)
    box(0,-1.69,height, length,3.52,12.42,slate,2)
    for k in [-1,1]:
        box(k*(width/2+.42),.052,height,.84,.11,12.32,steelblue,2)
        box(0,.056,height+k*5.884,width,.106,.56,steelblue,2)
        box(k*(width/2+.36),.111,height,.031,.026,12.26,al)
        box(k*length*.5,-1.72,height,.088,3.65,12.55,al,2)
        for d in np.arange(-3.2,0,.35):
            box(k*(length/2+.044),d,height,.034,.051,12.24,steelblue)
        for j in range(2):
            xx=k*(length*.5-.33-j*1.26)
            tube((xx,-2.48,height+6.25),(xx,-2.48,height+7.33),.06,al)
            box(xx,-2.48,height+7.34,.16,.16,.18,(0xec4d31,9))

    # Retain both panels' existing azimuths. Back art is an original banded landscape.
    box(0,-3.487,height,length-.52,.05,11.74,(0x213f56,3))
    shades=[0x3399a5,0x6fba93,0xd0cf63,0xe6a855,0xdb6855,0x986489]
    for i in range(76):
        a=length*((i+.5)/76-.5);phase=i/76
        mid=height-1.58+1.34*sin(phase*6.28+.6)
        for j,col in enumerate(shades):
            box(a,-3.522,mid+.41*(j-2.5),length/76+.001,.022,.41,(col,0))
    for side in [-1,1]:
        box(side*(length*.5-.14),-3.57,height,.3,.25,12.46,steelblue)
    for h in [height-5.94,height+5.91]:
        box(0,-3.58,h,length,.25,.25,al)
    lettering('東京競馬場',(0,-3.578,height+3.1),(0,-1),width*.74,2.59,light)
    lettering('TOKYO  RACECOURSE',(0,-3.576,height+1.15),(0,-1),width*.68,.75,(0xa4d9ce,0))
    for a in (-length*.35,length*.35):
        box(a,-3.61,.34,2.6,.13,2.86,steelblue,2)
        for d in [-.57,.57]:
            box(a+d,-3.69,.33,1.11,.05,2.65,al)
            box(a+d,-3.731,.85,.69,.06,.51,glass)
            box(a+d*.41,-3.776,.2,.045,.075,.53,slate)
        box(a,-3.86,1.86,2.9,.71,.115,slate,2)
        box(a,-3.98,1.77,1.03,.16,.045,lit)
    section('07 Vision | '+label+' maintenance',205);frame=facing
    for w in (-3.35,-.41):beam((-length*.5,w,height+7.2),(length*.5,w,height+7.2),.054,.06,al)
    for w in (-3.35,-.41):
        beam((-length*.5,w,height+6.75),(length*.5,w,height+6.75),.035,.042,al)
        for xx in np.linspace(-length*.49,length*.49,round(length/2)):
            tube((xx,w,height+6.34),(xx,w,height+7.20),.049,al)
    for xx in np.arange(-length*.5+.7,length*.5-.7,2.68):
        box(xx,-1.51,height+6.41,1.91,1.5,.38,steelblue)
        for j in range(5):box(xx,-2.27,height+6.27+.067*j,1.75,.05,.039,al)
    for xx in np.arange(-length*.5+.16,length*.5-.11,1.62):
        box(xx,.113,height+5.89,.016,.019,.52,slate)
        for h in [height-5.88,height+5.9]:
            for m in [-.16,.16]:tube((xx,.116,h+m),(xx,.154,h+m),.057,al)
    xx=length*.5-1.5
    for j in [-1,1]:
        tube((xx+j*.32,-3.93,-.92),(xx+j*.32,-3.93,height+7.23),.078,al,2)
    for h in np.arange(-.63,height+6.6,.31):tube((xx-.32,-3.93,h),(xx+.32,-3.93,h),.041,al,2)
    for h in np.arange(2.5,height+6.9,.89):
        pts=[(xx+.54*cos(a),-3.9-.70*sin(a),h) for a in np.linspace(0,pi,12)]
        for a,b in zip(pts,pts[1:]):tube(a,b,.039,al,2,5)
    for a in np.linspace(0,pi,5):
        tube((xx+.54*cos(a),-3.9-.7*sin(a),2.5),(xx+.54*cos(a),-3.9-.7*sin(a),height+6.8),.038,al,2,6)

def subway(qa):
    global frame
    ang=math.radians(2)
    def un(u,n,h):return V((u*cos(ang)-n*sin(ang),u*sin(ang)+n*cos(ang),h))
    section('08 Underpass | Fuchu stand to central plaza');frame=un
    def quad(a,b,c,d,paint,flag=0):
        mesh([T(a),T(b),T(c),T(d)],[(0,1,2,3)],paint,flag)
    def panel4(x1,x2,n0,n1,h0,h1,paint=tile,flag=1):
        quad((x1,n0,h0),(x2,n0,h0),(x2,n1,h1),(x1,n1,h1),paint,flag)
    # Only the six apron triangles over the upper stair are replaced.
    for x,x2 in [(-.5,-.19),(4.19,7.5)]:
        panel4(x,x2,224.63,229.67,.001,.001)
        panel4(x,x2,229.67,236.335,.001,.431)
    panel4(-.20,4.20,234,236.335,.28,.431)
    panel4(-.20,4.20,224.627,225,0,0)
    warm=(0xd4cfc4,7);border=(0x224f4f,3);pave=(0x9a998e,1)
    for side in [-1,1]:
        x=2+side*2.21
        box(x,229.47,-1.74,.24,9.13,6.38,warm,2)
        box(x,229.47,1.465,.295,9.18,.075,border,2)
        for y in (225.1,229.58,233.81):
            box(x,y,2.38,.24,.24,2.05,steel,2)
    box(2,225.02,.62,4.38,.22,1.2,warm,2)
    box(2,229.43,3.46,5,10.19,.32,light,2)
    for y in np.arange(225,234.8,1.08):
        box(2,y,3.25,4.68,.069,.12,rim)
        box(2,y,3.167,2.64,.102,.063,lit)
    box(2,234.31,2.852,4.67,.19,.84,border,2)
    lettering('馬場内  地下通路',(2,234.414,3.01),(0,1),3.8,.31)
    lettering('INFIELD  •  SUBWAY',(2,234.414,2.668),(0,1),3.62,.173,(0xf6d780,9))
    def flight(n,h,count):
        for i in range(count):
            y=n-(i+.5)*.298;top=h-(i+1)*.165
            box(2,y,top-.136,4.21,.298,.272,pave,1,warm)
            box(2,y-.118,top+.003,4.21,.037,.006,dark)
            if i in [0,count-1]:box(2,y-.093,top+.003,4.21,.014,.006,yellow)
        for x in [.05,3.95]:
            for hh in [.66,.92]:
                tube((x,n,h+hh),(x,n-count*.298,h+hh-count*.165),.053,steel,2)
            for i in range(0,count,4):
                tube((x,n-i*.298,h-i*.165-.18),(x,n-i*.298,h-i*.165+.93),.051,rim,2)
        return n-count*.298,h-count*.165
    n,h=flight(234.,.28,17)
    box(2,n-.625,h-.156,4.21,1.25,.312,tile,1)
    for x in [.05,3.95]:tube((x,n,h+.92),(x,n-1.25,h+.92),.053,steel,2)
    n,h=flight(n-1.25,h,18)
    assert abs(h+5.495)<.01
    for x in [-.21,4.21]:box(x,(n+225)/2,-3.27,.25,225.16-n,5.25,warm,2)
    # Close the stair back but leave the actual opening beneath the track.
    box(2,225.01,-.706,4.37,.24,1.47,warm,2)
    # Join to existing ramp at N=92.75, height -4.13. Constant clear width
    # is carried along the centre line, including the small realignment.
    way=[(-3.21,92.72,-4.122),(-3.21,98,-4.38),(-2.61,111,-5.495),(2.,205,-5.495),(2.,n+.01,h)]
    for idx,((x0,n0,y0),(x1,n1,y1)) in enumerate(zip(way,way[1:])):
        H=2.30 if idx==0 else 2.64 if idx==1 else 3.01
        def c(t,d,h):
            return (x0+(x1-x0)*t+d,n0+(n1-n0)*t,y0+(y1-y0)*t+h)
        def shell(d,w,b,t,col,mode=2):
            corners=[(0,d-w/2),(0,d+w/2),(1,d+w/2),(1,d-w/2)]
            prism([T(c(f,x,b)) for f,x in corners],[T(c(f,x,t)) for f,x in corners],col,mode)
        shell(0,4.3,-.27,0,pave,1)
        shell(0,4.42,H,H+.18,light)
        for k in [-1,1]:
            shell(k*2.178,.20,-.18,H+.14,warm)
            shell(k*2.063,.031,.07,.19,rim)
            shell(k*2.061,.042,1.18,1.3,border)
            shell(k*2.056,.044,1.33,1.35,brass)
            shell(k*1.72,.055,H-.061,H,dark)
            shell(k*1.38,.19,.003,.011,yellow,0)
        length=n1-n0
        for j in range(max(1,round(length/4.8))):
            f=(j+.5)/max(1,round(length/4.8));x,z,b=c(f,0,H)
            box(x,z,b-.044,2.64,.21,.096,rim)
            box(x,z,b-.108,2.48,.166,.034,lit)
            for k in [-1,1]:
                box(x+k*2.038,z,b-H/2,.069,.14,H,steel,2)
                if idx==2 and j%4==2:
                    xx=x+k*1.996
                    box(xx,z,b-1.24,.036,2.98,.76,border)
                    lettering('馬場内   ◀   ▶   スタンド' if k==-1 else 'スタンド   ◀   ▶   馬場内',(xx-k*.021,z,b-1.17),(-k,0),2.57,.25)
                    lettering('INFIELD     /     GRANDSTAND',(xx-k*.021,z,b-1.453),(-k,0),2.43,.118,light)
        if idx and idx<3:
            box(x0,n0,y0+H-.17,4.35,.13,.45,warm,2)
    # Lintel and two jambs seal the sides of the stock ramp opening.
    box(-3.21,92.78,-.9,4.7,.22,1.97,warm,2)
    for x in [-5.21,-1.21]:box(x,92.77,-2.69,.23,.23,3.03,steel,2)
    path=[(1.1,241,.82),(1.8,236,.42),(2,234,.28),(2,n,h)]+list(reversed(way[:-1]))+[(-3.18,86,-4.03),(-3.,76,-2.94),(-3.,65,-2.28),(-3.,57,-2.22)]
    def xyz(p):
        u,v,h=un(*p)
        return (u,h,v)
    with (qa/'Link-routes.csv').open('w',newline='',encoding='utf8') as f:
        out=csv.writer(f);out.writerow(('run','x','y','z'))
        for name,route in [('to-infield',path),('to-stand',path[::-1])]:
            for p in route:out.writerow((name,*xyz(p)))
    with (qa/'Link-shots.csv').open('w',newline='',encoding='utf8') as f:
        out=csv.writer(f);out.writerow('name ex ey ez tx ty tz fov'.split())
        for name,p,t,deg in [('subway-gate',(1,240,2.44),(2,231,1.13),67),('subway-stair',(2,232.1,.97),(2,218,-4),67),('subway-hall',(1.5,200,-3.84),(.0,145,-4.26),66),('subway-exit',(-3.15,98,-2.69),(-3.1,72,-1.85),65)]:
            out.writerow((name,*xyz(p),*xyz(t),deg))

def plant_perimeter(qa):
    # Ground at the trunk from a ray against the original playable surface.
    from mathutils.bvhtree import BVHTree
    src=qa/'Survey'
    field=np.vstack([np.loadtxt(src/(n+'-triangles.csv'),skiprows=1,delimiter=',')[:,1:].reshape(-1,5)[:,[0,2,1]] for n in ('base_lm00','base_lm01')])
    bvh=BVHTree.FromPolygons(field.tolist(),np.arange(len(field)).reshape(-1,3).tolist(),all_triangles=True)
    trees={}
    for r in csv.DictReader((src/'mesh-inventory.csv').open(encoding='utf-8-sig')):
        if not r['name'].startswith('tree') or r['active']!='True': continue
        x,h,z,width,H=[float(r[n]) for n in ('centerx','centery','centerz','sizex','sizey')]
        hit=bvh.ray_cast((x,z,21),(0,0,-1))[0]
        base=h-.5*H
        y=float(hit.z) if hit is not None else base
        for key in [(math.floor(x/148),math.floor(z/148))]:
            trees.setdefault(key,[]).append((x,z,y,H,1 if width<H*.8 or r['name'].startswith('treeB') else 0))
    rng.seed(1000610)
    for (i,k),items in sorted(trees.items()):
        section('05 Garden | Perimeter %d %d'%(i,k),0,True)
        crowns.clear()
        for x,z,y,H,species in items:race_tree(x,z,y,H*.925,species)
        # Torn leaf fringes on the nearer side of each crown, detail range only.
        section('05 Garden | Perimeter %d %d leaf tips'%(i,k),78,True)
        for pts,ix,w in crowns[::6]:leafwork(pts,ix,w)
    print('FUCHU_TREES',sum(map(len,trees.values())),flush=True)

def build_tokyo_vision(qa):
    build_display(-90.41872,86.61323,6,7.6,66.4,False)
    build_display(129.90335,98.096,2,8,26.4,True)
    subway(qa)
    plant_perimeter(qa)
