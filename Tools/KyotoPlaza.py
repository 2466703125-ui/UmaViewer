"""Autumn park district and Keihan approach, metric model.
Park program from JRA's 27 September 2025 reopening notice. Interpretive
section and details. OpenStreetMap contributors, ODbL 1.0, see KYOTO_YODO.md.
"""
import csv
def build_kyoto_plaza(qa):
    global U,N
    U,N=.98836151,.15212339
    qa=qa/'Plaza';qa.mkdir(exist_ok=True)
    olive=(0x859b4c,13); sap=(0x405d35,18);moss=(0x587635,18)
    cream=(0xe9e5d9,0);warm=(0xb18c60,10);brown=(0x694a38,10)
    clay=(0xb78464,7);haze=(0x74797a,7);latte=(0xcdb696,1)
    pine=(0x194d47,3);signal=(0x873b3c,3)
    def rect(x,n,w,d,h,c,flag=0):box(x,n,h-.035,w,d,.07,c,flag)
    def bench(x,n,h):
        for sign in (-1,1):
            box(x+sign*1.18,n,h+.216,.15,.62,.435,rim,2)
        for j in range(5):box(x,n+(j-2)*.127,h+.44,2.99,.116,.083,warm,2)
        for sign in (-1,1):
            tube((x+sign*1.12,n+.25,h+.43),(x+sign*1.12,n+.364,h+.92),.066,steel,2,6)
        for i in range(3):box(x,n+.266+.032*i,h+.605+.122*i,2.98,.08,.107,warm,2)
    def roundel(x,n,r,lo,hi,c,mode=1):
        polygon([(x+r*cos(t),n+r*sin(t)) for t in np.arange(48)*pi/24],lo,hi,c,mode)
    # A covered timber rest area wraps the pair of low white play domes.
    # These have physical skins but no amusement-ride behaviour.
    section('04 Kyoto | Komorebi terrace')
    cx,cy=-363.,290.
    def polar(r,t,h):return V((cx+r*cos(t),cy+r*sin(t),h))
    box(-404.,275.,-.436,102,80,1.,(0xb9ad95,1),4)
    roundel(cx,cy,31,.05,.152,olive)
    roundel(cx,cy,17.8,.142,.179,(0xcdb68b,7))
    for x,r,h in [(-370.,7.8,2.28),(-355.6,6.27,1.87)]:
        for m in range(10):
            ring=[]
            for j in range(2):
                t=(m+j)*pi/20
                ring.append([T((x+cos(a)*r*cos(t),cy+sin(a)*r*cos(t),.179+h*sin(t))) for a in np.arange(48)*pi/24])
            for a in range(48):
                b=(a+1)%48
                if m==9:
                    mesh([ring[0][a],ring[0][b],T((x,cy,.179+h))],[(0,1,2)],cream,1)
                else:mesh([ring[0][a],ring[0][b],ring[1][b],ring[1][a]],[(0,1,2,3)],cream,1)
    def terrace(a,b,r,R,lo,hi,c,mode=0,side=None):
        prism([T(polar(i,t,lo)) for i,t in [(r,a),(R,a),(R,b),(r,b)]],
              [T(polar(i,t,hi)) for i,t in [(r,a),(R,a),(R,b),(r,b)]],c,mode,side)
    for i in range(72):
        a=i*pi/36;b=a+pi/36
        terrace(a,b,18.45,26.5,.146,.227,warm,3,brown)
        if i%18 in (16,17,0,1):continue
        terrace(a,b,17.78,27.35,4.49,4.73,(0x966a43,10),2)
        terrace(a,b,27.28,27.57,4.47,4.89,pine,2)
        terrace(a,b,17.75,17.95,4.45,4.82,brown)
        for u in (18.64,22.48,26.19):
            beam(polar(u,a,4.367),polar(u,b,4.367),.21,.27,brown)
        for j in range(5):
            t=a+(b-a)*j/5
            beam(polar(17.88,t,4.48),polar(27.34,t,4.48),.146,.183,warm)
        if i%3==0:
            for r in (19.25,25.92):
                p=polar(r,a,0)
                tube(p+Z*.21,p+Z*4.49,.3,warm,2,10)
                tube(p+Z*.21,p+Z*.55,.36,steel,2,10)
                for k in (-1,1):beam(p+Z*3.05,polar(r+1.26*k,a,4.35),.164,.182,brown)
            beam(polar(21.67,a,4.21),polar(23.38,a,4.21),.164,.062,lit)
            for r in (20.1,25.1):
                p=polar(r,a+.045,0)
                for s in (-1,1):box(p.x+s*.78,p.y,.421,.13,.55,.422,rim,2)
                box(p.x,p.y,.673,2.15,.554,.096,warm,2)
    for angle in np.arange(18)*pi/9+.09:
        if abs(sin(angle))<.23 or abs(cos(angle))<.23:continue
        r=polar(29.1,angle,.14)
        race_tree(*r,rng.uniform(5.3,7.76),rng.choice([0,1]))
    # Open lawn, family shelters and a small enclosed horse presentation ring.
    section('04 Kyoto | Hidamari gardens')
    rect(-418,274,60,68,.117,olive,4)
    for r,w in [(18,3),(16,3)]:
        roundel(-422,275,r,.111,.12+(.16 if r==16 else .015),latte,4)
    for k in range(44):
        if k in (0,1,2,42,43):continue
        def post(i,h):
            return V((-422+16.9*cos(i*pi/22),275+16.9*sin(i*pi/22),h))
        tube(post(k,.116),post(k,1.48),.136,cream,2,8)
        for h in (.52,.935,1.37):
            beam(post(k,h),post(k+1,h),.097,.154,cream,2)
    for n in [243,304]:
        for x in [-446,-434,-422,-410,-398]:
            race_tree(x,n,.12,rng.uniform(6,9),0)
            bench(x,n-2.1,.118)
    for x,z in [(-402,254),(-414,317),(-330,267),(-326,306),(-92,321)]:
        box(x,z,1.48,3.6,.182,1.39,pine,2)
        for side in (-1,1):
            tube((x+1.51*side,z,.04),(x+1.51*side,z,2.28),.105,steel,2)
            lettering('陽だまり広場' if x<-386 else '木もれびテラス',(x,z+.105*side,1.68),(0,side),2.81,.396,cream)
            lettering('HIDAMARI' if x<-386 else 'KOMOREBI TERRACE',(x,z+.105*side,1.12),(0,side),2.43,.179,brass)
    # Gardened pedestrian spine. Keep both lift cores, south ramp and
    # Kyo-Han access ways clear of trunks and retaining walls.
    section('04 Kyoto | garden walks')
    for u in (-286,-250,-186,-155,-113):
        for n in (328,354,373):
            rect(u,n,23,11,.119,olive,4)
            for j in (-1,1):
                race_tree(u+j*8.4,n,.12,rng.uniform(5.7,8.34),0 if n!=354 else 1)
                box(u+j*7.93,n,.39,5.2,2.61,.557,moss,2)
            bench(u,n+2.4,.119)
            bench(u,n-2.4,.119)
            beam((u-5.8,n-5.2,.121),(u+5.8,n-5.2,.121),.181,.05,cream)
    for x in (-198,-147,-99):
        for n in (333,354,377):
            tube((x,n,.045),(x,n,5.1),.117,rim,2,8)
            tube((x,n,5.1),(x,n,5.22),1.31,dark,0,10)
            tube((x,n,5.018),(x,n,5.103),.961,lit,0,10)
    # Actual viaduct alignment simplified from the Kyoto lines. Paired
    # ballasted tracks run ABOVE the pedestrian bridge and station landing.
    section('04 Kyoto | Yodo viaduct and bridge')
    line=[(-477,393.3),(-433,400.6),(-393.3,408),(-334,417),(-275,422.1),(-234,424.4),(-203,424.1),(-169.5,422.3),(-139,417.7),(-107,412),(-82,405.4)]
    pts=[V((x,y,0)) for x,y in line]
    for i,(p,q) in enumerate(zip(pts,pts[1:])):
        d=(q-p).normalized();left=Z.cross(d);length=(q-p).length
        beam(p-d*.55+Z*10.62,q+d*.55+Z*10.62,13.4,1.54,con,2)
        for s in (-1,1):
            for shift,thick,h,z,c in [(6.45,.28,1.64,12.22,rim),(3,4.2,.14,11.46,haze),
                 (3-.717,.086,.156,11.6,steel),(3+.717,.086,.156,11.6,steel)]:
                a=p+left*shift*s+Z*z
                beam(a-d*.165,a+d*(length+.165),thick,h,c,2 if shift==6.45 else 0)
            for z in (15.45,16.09):
                beam(p+left*3*s+Z*z,q+left*3*s+Z*z,.037,.035,dark)
        for j in range(max(1,round(length/20))):
            c=p.lerp(q,j/max(1,round(length/20)))
            # Span pedestrian headroom instead of sinking support piers
            # into the upper pedestrian deck at N~420.
            beam(c-left*9.6+Z*9.63,c+left*9.6+Z*9.63,1.35,.87,con,2)
            for s in (-1,1):
                pole=c+left*5.91*s
                tube(pole+Z*11.5,pole+Z*16.6,.151,rim)
                beam(pole+Z*16.5,c+left*1.14*s+Z*16.5,.085,.106,steel)
                side=c+left*8.8*s
                if c.x< -424 or -347<c.x< -271 or (s>0 and c.x< -344):continue
                box(side.x,side.y,4.6,1.44,1.72,9.72,con,2)
    section('04 Kyoto | Yodo line approaches')
    for coords in [[(-477,393.3,11.45),(-523,393,10.92),(-613,383,6.32),(-690,375,2.82),(-750,366,-.15)],
                   [(-82,405.4,11.45),(-50,398,10.86),(-16,388,9.21),(21,375,7.82),(51,362,6.94),(83,345,5.49),(118,327,3.12),(200,282,-.27)]]:
        vs=list(map(V,coords))
        for p,q in zip(vs,vs[1:]):
            d=(q-p).normalized();l=Z.cross(d).normalized()
            beam(p-Z*.78-d*.4,q-Z*.78+d*.4,13.38,1.42,con,2)
            for s in (-1,1):
                beam(p+l*6.45*s+Z*.71,q+l*6.45*s+Z*.71,.27,1.63,rim,2)
                beam(p+l*3*s,q+l*3*s,4.2,.18,haze)
                for j in (-1,1):
                    beam(p+l*(3*s+.71*j)+Z*.15,q+l*(3*s+.71*j)+Z*.15,.091,.15,steel)
            for i in range(round((q-p).length/16)):
                v=p.lerp(q,i/round((q-p).length/16))
                beam(v-l*5.8-Z*1.67,v+l*5.8-Z*1.67,1.62,.66,con,2)
                for s in (-1,1):
                    a=v+l*s*4.79
                    beam(a-Z*1.76,V((a.x,a.y,-6.2)),1.29,1.25,con,2)
    section('04 Kyoto | rail deck detailing',245)
    for p,q in zip(pts,pts[1:]):
        d=(q-p).normalized();left=Z.cross(d)
        for t in np.arange(.16,(q-p).length,.71):
            a=p+d*t+Z*11.55
            for s in (-1,1):
                beam(a+left*(3*s-1.06),a+left*(3*s+1.06),.164,.11,(0x83786a,7))
    section('04 Kyoto | transit apron')
    # Lower pickup bays with paired rows of waiting shelters, bollards and
    # inset drainage grates. No barrier across the through path at N=332.
    for n,d in ((364,13.5),(392,10.6),(433,7.1)):
        rect(-351,n,198,d,.072,(0x4f5455,7),4)
        for x in range(-446,-254,7):rect(x,n,3.12,.143,.078,cream)
        for s in (-1,1):rect(-351,n+s*(d/2-.43),196,.114,.079,cream)
    for x0,x1,n in [(-431,-354,374),(-370,-312,387)]:
        for x in np.arange(x0,x1-3,6.15):
            box(x,n,3.49,6.17,4.26,.194,cream,2)
            box(x,n-2.088,3.44,6.15,.108,.23,pine)
            for sign in (-1,1):
                column(x-2.96,n+sign*1.81,.059,3.42,.146,steel)
            bench(x,n+.5,.057)
            box(x,n,3.368,1.31,.14,.065,lit)
    def unity(p):
        x,z,y=T(p);return tuple(round(v,5) for v in (x,y,z))
    def write(name,header,rows):
        with (qa/(name+'.csv')).open('w',newline='',encoding='utf8') as f:
            csv.writer(f).writerows([header,*rows])
    paths={
        'Garden-walk':[(-308,313,.14),(-308,337,.057),(-204,337,.057),(-103,337,.057)],
        'South-bays':[(-441,334,.057),(-441,381,.057),(-403,381,.057),(-381,381,.057)]}
    # Route around the equipment on the annular plank deck, away from play surfaces.
    paths['Hidamari']=[(-311,290,.14),(-332,290,.14),(-340.65,290,.227)]+[polar(22.35,i*pi/36,.227) for i in range(1,37)]+[(-395,290,.117)]
    write('routes',['run','x','y','z'],[(r,*unity(p)) for r,pts in paths.items() for p in pts])
    write('shots',['name','ex','ey','ez','tx','ty','tz','fov'],[
        (name,*unity(p),*unity(t),f) for name,p,t,f in [
        ('komorebi',(-380,277,1.72),(-369,283,1.66),60),
        ('hidamari',(-462,274,31),(-370,294,2.4),55),
        ('park',(-320,333,8),(-346,309,2),62),
        ('railway',(-258,382,20),(-364,421,10),54)]])
    write('spots',['zh','en','x','y','z','heading'],[
        ('阳光广场','Hidamari',*unity((-340.65,290,.227)),278.75),
        ('林荫露台','Komorebi',*unity((-363,312.35,.227)),188.75)])
