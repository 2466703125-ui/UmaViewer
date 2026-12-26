"""Yodo station approach. Metric, no remote assets.
The external deck follows OSM way 318892773. Its connection through the
reconstructed station-side hall is inferred, see KYOTO_YODO.md.
"""
import csv

def build_kyoto_gate(qa):
    global U,N
    U,N=.98836151,.15212339
    g=qa/'Gate';g.mkdir(exist_ok=True)
    pavement=(0xb6b1a3,1);rib=(0xd0c7b3,3);snow=(0xe4e3d8,0)
    forest=(0x123f37,3);umber=(0x553c34,10);al=(0x7e8989,3)
    ash=(0x777977,7);gold=(0xc7924e,3);red=(0x843941,3)
    H=4.94
    grid=[(-306,234),(-306,286),(-224,286),(-224,302.2),
          (-226.4,361.2),(-318.4,422),(-432.8,413.1)]
    pts=[V((x,y,0)) for x,y in grid]
    D=[(b-a).normalized() for a,b in zip(pts,pts[1:])]
    L=[Z.cross(d) for d in D]
    M=[L[0]]+[(a+b)/(1+a.dot(b)) for a,b in zip(L,L[1:])]+[L[-1]]
    def slab(i,l,r,lo,hi,col,mode=0,edge=None):
        corners=[pts[i]+M[i]*l,pts[i+1]+M[i+1]*l,pts[i+1]+M[i+1]*r,pts[i]+M[i]*r]
        polygon([(v.x,v.y) for v in corners],lo,hi,col,mode,edge)
    def sign(center,orient,name,en,w=5.5):
        x,y,z=center
        a,b=orient
        right=V((b,-a,0))
        beam(center-right*(w/2),center+right*(w/2),.18,.85,forest,2)
        tube(center-right*(w/2)-Z*.4,center+right*(w/2)-Z*.4,.065,gold)
        for u in (-.37,.37):
            p=center+right*w*u
            tube(p+Z*.42,p+Z*.94,.058,al)
        lettering(name,(x+a*.101,y+b*.101,z+.12),(a,b),w*.8,.37,lit)
        lettering(en,(x+a*.101,y+b*.101,z-.205),(a,b),w*.69,.166,snow)
        inbound='STATION SIDE' in en or 'KYOTO' in en
        back='京阪電車   淀駅' if inbound else '京都競馬場'
        text='KEIHAN   YODO' if inbound else 'KYOTO   RACECOURSE'
        lettering(back,(x-a*.101,y-b*.101,z+.115),(-a,-b),w*.68,.358,lit)
        lettering(text,(x-a*.101,y-b*.101,z-.205),(-a,-b),w*.634,.153,snow)
    section('04 Yodo | station bridge and covered way')
    for i,(p,q) in enumerate(zip(pts,pts[1:])):
        # Miter the exact same polygon on both sides of each turn.
        slab(i,-4,4,H-.53,H,pavement,1,con)
        slab(i,-4.27,4.27,H+4.04,H+4.25,rib,2,snow)
        slab(i,-.17,.17,H+.003,H+.012,yellow)
        for j in [-1,1]:
            def band(x,r,y,z,c,mode=0):slab(i,j*x-r*.5,j*x+r*.5,H+y,H+z,c,mode)
            band(3.93,.25,-.32,.27,con,2)
            band(3.91,.09,.28,1.04,(0x95a69d,5),2)
            for y in [.28,1.045,1.17]:band(3.90,.087,y,y+.064,al,2)
            band(4.2,.18,3.87,4.29,forest)
            band(4.28,.035,3.95,4.01,gold)
            band(3.92,.32,-.54,-.32,al)
            band(3.62,.042,.002,.006,ash)
            band(1.68,.19,3.96,4.05,dark)
        d=D[i];l=L[i];length=(q-p).length
        for signum in [-1,1]:
            left=p+M[i]*signum*3.9;right=q+M[i+1]*signum*3.9
            for f in np.linspace(0,1,math.ceil((right-left).length/1.74)+1)[:-1]:
                a=left.lerp(right,float(f))
                tube(a+Z*(H+.21),a+Z*(H+1.21),.069,al,2,6)
        for r in np.linspace(4.4,length-4.4,max(2,round(length/6.8))):
            c=p+d*r
            for j in [-1,1]:
                a=c+l*3.78*j
                tube(a+Z*H,a+Z*(H+4.08),.25,forest,2,10)
                tube(a+Z*H,a+Z*(H+.44),.35,al,2,10)
                beam(a+Z*(H+2.79),c+l*2.65*j+Z*(H+3.93),.123,.15,rib)
                for h in (1.22,3.45):tube(a+Z*(H+h),a+Z*(H+h+.065),.27,gold)
                m=c+l*1.68*j+Z*(H+3.87)
                beam(m-d*1.41,m+d*1.41,.26,.133,al)
                beam(m-d*1.27-Z*.076,m+d*1.27-Z*.076,.195,.043,lit)
            beam(c-l*4.11+Z*(H+3.877),c+l*4.11+Z*(H+3.877),.15,.21,rib)
            beam(c-l*3.63+Z*(H+.003),c+l*3.63+Z*(H+.003),.022,.005,ash)
        for f in np.linspace(0,1,math.ceil(length/15)+1)[:-1]:
            c=p.lerp(q,float(f))
            if i==0 and f==0:continue
            tube(c-Z*.25,c+Z*(H-.83),1.15,con,2,14)
            tube(c-Z*.23,c+Z*.44,1.36,ash,2,14)
            for j in [-1,1]:
                beam(c+Z*(H-1.91),c+l*2.81*j+Z*(H-.75),.64,.62,con,2)
            beam(c-l*3.88+Z*(H-.67),c+l*3.88+Z*(H-.67),.84,.58,con,2)
    sign(V((-306,245,H+3.13)),(0,1),'京都競馬場   ステーションサイド','KYOTO RACECOURSE    /    STATION SIDE')
    sign(V((-306,263,H+3.13)),(0,-1),'京阪電車   淀駅   →','KEIHAN    /    YODO STATION')
    sign(V((-224,303,H+3.13)),(0,1),'入場門   京都競馬場','STATION GATE    /    KYOTO')
    # Automatic entry aisles outside the unimpeded central corridor.
    for x in [-227,-225.8,-222.2,-221]:
        box(x,305,H+.477,.33,1.7,.95,al,2)
        box(x,305,H+.96,.335,1.73,.096,dark)
        for y in [304.28,305.72]:
            box(x,y,H+1.027,.24,.24,.05,(0x72d2ae,9))
            box(x,y,H+.78,.27,.32,.065,forest)
    # Low entrance court, station floor and level change to the arrival street.
    section('04 Yodo | Keihan station landing and concourse')
    a,b=pts[-1],D[-1]
    left=L[-1]
    def station(u,n,y=0):return a+b*u+left*n+Z*y
    def deck(u,v,m,n,bottom,top,c,mode=0,side=None):
        poly=[station(x,y) for x,y in [(u,m),(v,m),(v,n),(u,n)]]
        polygon([(e.x,e.y) for e in poly],bottom,top,c,mode,side)
    deck(0,35,-12.5,12.5,H-.82,H,pavement,1,con)
    deck(0,35,-12.7,12.7,H+4.06,H+4.47,con,2,ash)
    deck(.1,34.9,-12.78,12.78,H+4.42,H+4.63,red)
    deck(0,35,-12.5,-12.23,H,9.1,rib,2)
    deck(34.55,35,-12.5,12.5,0,9.1,rib,2)
    for off in [(-12.35,-4),(4,12.35)]:
        deck(0,.23,*off,H,9.06,ash,2)
        deck(.26,1.2,*off,H,5.31,con,2)
    for off in [(0,10),(17,35)]:
        deck(*off,12.3,12.5,H,H+1.14,con,2)
        deck(*off,12.28,12.54,H+1.14,H+1.24,al,2)
    for u in [2,9,18,26,33]:
        for n in [-10.3,10.3]:
            c=station(u,n)
            tube(c-Z*.22,c+Z*(H+4.12),.82,con,2,16)
            tube(c+Z*(H+.18),c+Z*(H+.47),.84,red)
        beam(station(u,-12,8.81),station(u,12,8.81),.35,.42,ash)
        for n in (-6,0,6):beam(station(u,n-1.86,8.545),station(u,n+1.86,8.545),.32,.13,lit)
    deck(.1,13.61,-.17,.17,H+.005,H+.012,yellow)
    deck(13.33,13.67,.17,12.33,H+.005,H+.012,yellow)
    deck(19,34.36,-11,-3,H,H+3.81,(0x566c74,5),2)
    for u in range(20,35,2):
        beam(station(u,-2.95,H),station(u,-2.95,H+3.77),.11,.21,al,2)
    sign(station(3,0,H+3.01),(-b.x,-b.y),'京阪電車   淀駅','KEIHAN   YODO   /   KH 27')
    sign(station(13.5,10,H+3.01),(-left.x,-left.y),'出口    駅前広場','EXIT   /   STATION SQUARE')
    deck(7,20,12.49,34.1,-.92,.059,ash,4)
    flight(station(13.5,26.9,.059),station(13.5,12.5,H),6.98,30,1.85)
    for n in (16,21,26):
        for u in (9.55,17.45):
            c=station(u,n)
            tube(c-Z*.13,c+Z*8.8,.41,con,2,10)
        beam(station(9,n,8.65),station(18,n,8.65),.26,.36,rib)
        beam(station(12.25,n,8.43),station(14.75,n,8.43),.24,.08,lit)
    deck(9,18,12.71,28.35,8.8,9.03,red,2)
    # Paved approaches cover only the gaps where the original limited ground ends.
    section('04 Yodo | open threshold')
    box(-280,382.5,-.573,398,135,1.26,(0x878983,7),4)
    for u in range(-408,-254,11):
        for n in (343,):
            if -329<u<-266 and n>370:continue
            box(u,n,.258,6.42,2.75,.428,con,2)
            box(u,n,.51,6.17,2.54,.16,(0x425f31,18),2)
            race_tree(u,n,.53,rng.uniform(5.7,8.2),rng.choice([1,0,0]))
    # Author both directions against station-side level 2. Foot samples
    # remain in world X,Y,Z, camera eye and target are also in Unity space.
    def world3(p):
        x,z,y=T(p);return tuple(round(v,5) for v in (x,y,z))
    def write(name,header,rows):
        with (g/(name+'.csv')).open('w',newline='',encoding='utf8') as f:
            csv.writer(f).writerows([header,*rows])
    path=[V((-306,231.6,H))]+[p+Z*H for p in pts]+[station(13.5,0,H),station(13.5,12.4,H),station(13.5,19.65,2.5),station(13.5,27.32,.059),station(13.5,31,.059)]
    write('routes',['run','x','y','z'],[('Yodo-station',*world3(p)) for p in path])
    write('spots',['zh','en','x','y','z','heading'],[
        ('淀站','Yodo station',*world3(station(8,0,H)),94.3),
        ('车站入场门','Station gate',*world3((-224,312,H)),188.5)])
    write('shots',['name','ex','ey','ez','tx','ty','tz','fov'],[
        (name,*world3(p),*world3(t),f) for name,p,t,f in [
            ('yodo-platform',station(12,3,6.56),station(1,0,7.38),60),
            ('yodo-gate',(-224,315,6.53),(-224,302,7.06),64),
            ('yodo-span',(-302,336,52),(-289,394,4.6),56),
            ('yodo-way',(-306,260,6.6),(-306,234,6.93),55)]])
