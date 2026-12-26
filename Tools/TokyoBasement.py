"""Memorial 60 B1 in Tokyo's metric (u,n,h) system.
Called from TokyoBlender in the same authoring environment as TokyoStand.py.
The aisle holes at 141 and 198 are left in the 1F slab by TokyoStand.
"""
def build_basement(qa):
    import csv
    global frame
    folder=Path(qa)/'Basement'
    folder.mkdir(parents=True,exist_ok=True)
    c,s=cos(pi/90),sin(pi/90)
    b=-4.195
    top=.055
    mid=(b+top)*.5
    soffit=-.82
    H=soffit-b
    tea=(0x265c52,3); pine=(0x0e4f55,3);navy=(0x18364a,3)
    amber=(0xedb935,12); warm=(0xffedc6,9); lamp=(0xfffbef,9)
    burgundy=(0x893527,0); ceramic=(0xefe8d3,0); buff=(0xddc9a4,7)
    pale=(0xe1d9c2,1); pearl=(0xdad7c5,1); red=(0xaa4430,0)
    white=(0xecebdc,0); plaster=(0xd9d7c7,7); smoke=(0x434346,3)
    aluminium=(0xa3a7a1,3); melamine=(0xa97249,10); mahogany=(0x70412e,10)
    graphite=(0x272d35,3);bluestone=(0x405763,1);greige=(0x8e8374,7)
    screen=(0x273d49,5);cream=(0xe9dac3,7)
    lights=[]; paths={}; snaps=[];marks=[]
    centres=[132,141,150,159,168]
    def site(u,n,h):return V((u*c-n*s,u*s+n*c,h))
    def point(u,n,h):
        x,z,y=site(u,n,h)
        return tuple(round(a,6) for a in (x,y,z))
    def chunk(name,dist=0,entry=False):
        global frame
        section(('01 Tokyo | 1F access ' if entry else '10 Tokyo | B1 ')+name,dist,True)
        frame=site
    def lum(u,n,h,r=5.1,temp=.27,power=.58):
        lights.append([*point(u,n,h),r,temp,power])
    def write(file,fields,content):
        with (folder/(file+'.csv')).open('w',encoding='utf-8',newline='') as o:
            w=csv.writer(o)
            w.writerow(fields.split(','))
            w.writerows(content)
    def run(name,pts):
        paths['shop-'+name]=[point(*p) for p in pts]
    def shot(name,eye,at,fov=60):
        snaps.append(('shop-'+name,*point(*eye),*point(*at),fov))
    def marker(zh,en,u,n,yaw):
        marks.append((zh,en,*point(u,n,b),yaw))
    def surround(a,bx,n,m,level,color,th=.24):
        box((a+bx)*.5,(n+m)*.5,level-th*.5,bx-a,m-n,th,color,1,con)
    def wall(x,y,w,d,color=plaster):
        box(x,y,b+H*.5,w,d,H,color,2)
    def wall_face(x,y,w,d):
        box(x,y,b+.097,w+.037,d+.037,.194,greige,2)
        box(x,y,b+.97,w+.033,d+.033,.041,brass)
        box(x,y,b+1.61,w+.022,d+.022,.095,buff)
    def pendant(x,n,width,txt,sub):
        sign(x,n,b+2.77,width,.665,txt,sub,(0,-1),pine,True)
        for signum in (-1,1):
            box(x+signum*width*.38,n,soffit-.135,.042,.042,.271,aluminium)
    def spot(x,y,z):
        tube((x,y,z),(x,y,z+.039),.202,graphite,0,12)
        tube((x,y,z-.014),(x,y,z+.002),.157,warm,0,12)
    def stepwell(x):
        # Clear, open two-flight public stair. The first landing is shared.
        chunk('%d'%x,0,True)
        flight((x-1.895,278.,b),(x-1.895,283.75,mid),3.63,12)
        flight((x+1.895,283.75,mid),(x+1.895,278.,top),3.63,12)
        surround(x-3.75,x+3.75,283.75,286.51,mid,pearl,.36)
        guard((x-3.62,286.38,mid),(x+3.62,286.38,mid),1.03,1.8,steel)
        for side in [-1,1]:
            u=x+side*3.62
            guard((u,283.75,mid),(u,286.38,mid),1.02,1.48,steel)
            # Wall faces line the shaft from lower floor to 1F slab soffit.
            u=x+side*3.877
            box(u,282.275,(b+top-.36)*.5,.197,8.55,top-.36-b,plaster,2)
            guard((u,278.,top),(u,286.65,top),1.12,1.49,pine)
            box(u,282.27,top+.047,.157,8.495,.094,rim,2)
            for n in [278.72,280.19,281.68,283.16,284.63,286.13]:
                box(x+side*3.773,n,mid-.93,.012,.018,2.319,greige)
            for n in (280.,285.):
                z=mid+(.68 if n==285. else .42)
                box(x+side*3.741,n,z,.087,.72,.22,steel)
                box(x+side*3.682,n,z,.038,.61,.15,lamp)
                lum(x+side*3.48,n,z,4.2,.37,.46)
        box(x,286.66,(b+top-.36)*.5,7.945,.222,top-.36-b,plaster,2)
        guard((x-3.875,286.65,top),(x+3.875,286.65,top),1.12,1.49,pine)
        guard((x-3.875,277.87,top),(x+.09,277.87,top),1.12,1.49,pine)
        box(x-1.9,277.86,top+.059,3.93,.163,.118,rim,2)
        # Solid infills close only the blind low-headroom underside.
        box(x-1.895,280.865,b+.08,3.609,5.705,.157,con)
        box(x+1.895,278.11,b+1.28,3.619,.202,2.56,cream,2)
        box(x+1.895,277.99,b+.665,3.62,.052,1.342,greige,2)
        box(x+1.895,278.11,(soffit+b+2.56)*.5,3.619,.201,H-2.56,cream,2)
        box(x,282.255,b+.91,.127,8.472,1.82,buff,2)
        box(x+1.901,277.936,b+1.803,2.88,.065,.81,pine,2)
        lettering('B1    /    FOOD  PLAZA',(x+1.901,277.898,b+1.803),(0,-1),2.54,.272,lamp)
        box(x,286.506,mid+1.415,6.17,.062,.59,navy,2)
        lettering('1F       /       B1',(x,286.47,mid+1.41),(0,-1),5.8,.371,lamp)
        # Drop-free headroom to both the 1F and B1 arrival signs.
        sign(x,277.49,top+3.08,7.2,.694,'地下 1 階    /    食堂・映像ホール','B1     FOOD   PLAZA     /     VIDEO   HALL',(0,-1),pine,True)
        for u in (x-2.91,x+2.91):
            box(u,277.49,top+4.15,.055,.062,1.44,steel)
        pendant(x-1.895,277.37,3.43,'1 階  スタンド','1F   GRANDSTAND')
        for u,hgt in ((x+1.895,top),(x-1.895,b)):
            box(u,277.58,hgt+.006,3.267,.305,.012,amber)
            for i in range(19):
                box(u+(i-9)*.16,277.58,hgt+.014,.039,.206,.006,yellow)
        shot('well-'+str(int(x)),(x+1.895,275.71,top+1.51),(x+.8,284.,mid+.728),64)

    # The usable footprint is confined to Memorial 60. Reinforced roof below 1F.
    chunk('Public shell')
    surround(126.,213.,247.,290.,b,pearl)
    for n in [246.881,290.119]:
        wall(169.5,n,87,.238)
        wall_face(169.5,n,87,.238)
    for x in [125.881,213.119]:
        wall(x,268.5,.238,43)
        wall_face(x,268.5,.238,43)
    def ceiling(l,r,n,m):
        box((l+r)/2,(n+m)/2,soffit+.113,r-l,m-n,.226,(0xe2ddce,7),2)
    ceiling(126,213,247,278)
    ceiling(126,213,286.55,290)
    for l,r in [(126,137.22),(144.78,194.22),(201.78,213)]:
        ceiling(l,r,278,286.55)
    for x in [141.,198.]:stepwell(x)

    # A mostly clear cross-aisle joins both stairs, the elevator and two video doors.
    chunk('Arcade')
    for n in (257.8,269.35,271.8,277.19,288.48):
        l=126.04;r=212.96 if n>=271 else 181.6
        box((l+r)/2,n,b+.0027,r-l,.171,.0054,bluestone)
        box((l+r)/2,n-.129,b+.0027,r-l,.039,.0054,brass)
    # Tactile path, flush enough to roll luggage across it.
    box(167.61,274.55,b+.004,57.,.309,.008,amber)
    for xx in (139.105,177.69,196.105):
        box(xx,275.944,b+.004,.308,2.471,.008,amber)
        for dx in [-.086,0,.086]:box(xx+dx,275.94,b+.012,.038,2.448,.008,yellow)
    for dz in [-.086,0,.086]:box(167.61,274.55+dz,b+.012,56.995,.035,.008,yellow)
    for u in [130.15,145.58,154.56,163.60,172.58,181.38,191.86,202.82,210.76]:
        for n in ([258.84,270.61] if u<180 else [270.61]):
            if u==181.38:continue
            column(u,n,b,soffit,.61,ceramic)
            for level,d,col in [(.37,.12,tea),(1.98,.50,tea),(2.318,.078,brass)]:
                tube((u,n,b+level),(u,n,b+level+d),.653,col,2,16)
            if u<180:
                lettering(str(round((u-130.15)/9)+45),(u,n-.335,b+2.174),(0,-1),.363,.202,white)
    # Service cabinets, tactile direction maps and push-bar doors at the rear.
    for x in [130.1,150.1,166.26,187.7,206.9]:
        box(x,289.84,b+1.19,2.43,.243,2.38,smoke,2)
        for d in [-1,1]:
            xx=x+d*.58
            box(xx,289.688,b+1.15,1.136,.066,2.299,(0x829594,3),2)
            box(xx,289.64,b+.936,1.001,.048,.085,steel,2)
            box(xx,289.622,b+1.68,.116,.028,.451,screen)
        box(x,289.761,b+2.661,.794,.217,.259,tea,2)
        lettering('EXIT',(x,289.641,b+2.66),(0,-1),.728,.176,lamp)
    for x in [131.,151.7,188.8,207.8]:
        box(x,281.94,b+.499,3.8,.899,.157,melamine,2)
        for dx in [-1.54,-.5,.5,1.54]:
            box(x+dx,281.94,b+.218,.116,.69,.436,steel,2)
    for x in (153.3,188.7):
        pendant(x,277.23,6.6,'ファストフードプラザ     映像ホール','FOOD    /    B1    /    VIDEO HALL')

    # Shallow recessed linear fixtures, tile joints, air returns and emergency devices.
    chunk('Ceiling panels and light troughs',108)
    for n in np.arange(248.,278.,1.2):
        box(169.5,n,soffit-.006,86.96,.015,.012,(0x998d73,7))
    for u in np.arange(126.45,213.,1.2):
        box(u,262.46,soffit-.009,.013,30.9,.018,(0xa9a292,7))
    for i,n in enumerate((249.92,255.99,261.45,267.65,273.87,281.54,287.98)):
        for j,x in enumerate(np.arange(129.,213.,6)):
            if n==281.54 and (136<x<146 or 175<x<183 or 193<x<203):continue
            if x>=181 and n<270:continue
            box(x,n,soffit-.059,3.284,.702,.091,aluminium)
            for off in (-.156,.156):
                box(x,n+off,soffit-.115,3.14,.188,.029,lamp)
            for off in [-1.08,-.54,0,.54,1.08]:
                box(x+off,n,soffit-.132,.018,.609,.011,aluminium)
            if (i+j)%2==0:
                box(x+1.93,n+1.04,soffit-.041,.54,.58,.056,smoke)
                for k in range(6):box(x+1.93,n+.794+k*.097,soffit-.079,.52,.018,.029,steel)
            if (i+j)%4==0:
                tube((x-1.13,n-.75,soffit-.111),(x-1.13,n-.75,soffit),.131,aluminium,0,8)
            lum(x,n,soffit-.154,5.21,.38 if i<4 else .22,.61)

    # Five concession types identified in the JRA B1 plan. Create deep serveries with
    # working recesses behind the counter, menu boxes, equipment and a return hatch.
    stalls=[
        ('よし野','もつ煮　おでん','MOTSU  /  ODEN',burgundy,tea,['もつ煮込','おでん','ごはん']),
        ('キャロットおざわ','お弁当　そば','BENTO  /  SOBA',(0xc37638,0),tea,['かけそば','天ぷら','お弁当']),
        ('ハロンボウ','カレー　ラーメン','CURRY  /  RAMEN',(0x976529,0),mahogany,['カレー','カツカレー','ラーメン']),
        ('吉野家','牛丼','BEEF  BOWL',(0xc65b25,0),pine,['牛丼','みそ汁','お茶']),
        ('ハロンボウ','ドリンク','DRINKS  /  COFFEE',(0x2c6a72,0),navy,['コーヒー','ソーダ','紅茶'])]
    chunk('Five food counters')
    wall(150,247.279,45,.524,ceramic)
    for x in np.arange(127.5,173.1,9.0):
        wall(x,250.56,.343,6.859,cream)
        box(x,253.915,b+.617,.506,.191,1.234,greige,2)
        for dx in (-.157,.157):
            box(x+dx,254.003,b+1.956,.042,.047,1.383,brass)
        box(x,254.031,b+2.97,.382,.068,.794,greige,2)
    for j,(title,kind,en,accent,col,menu) in enumerate(stalls):
        x=centres[j]
        # Body, metallic bar edge and inset kick plate.
        box(x,253.117,b+.126,8.458,.799,.252,graphite,2)
        box(x,253.173,b+.568,8.554,.844,.788,accent,2)
        box(x,253.209,b+1.024,8.622,1.116,.124,ceramic,2)
        box(x,253.776,b+.989,8.587,.039,.06,steel,2)
        for k in range(26):
            box(x-4.103+k*.328,253.600,b+.573,.052,.042,.751,col)
        box(x,253.63,b+.267,8.552,.054,.053,brass)
        # Hatch for trays and change. All visible closed flanks are solid.
        box(x-3.634,253.134,b+1.819,1.23,.772,1.46,aluminium,2)
        box(x-3.634,253.521,b+1.728,1.04,.069,.71,ink,2)
        for z in [1.35,1.68,2.06]:
            box(x-3.634,253.57,b+z,1.077,.24,.057,steel,2)
        lettering('返却口',(x-3.63,253.551,b+2.303),(0,1),.904,.209,ink)
        box(x+3.783,253.13,b+1.789,.927,.732,1.401,col,2)
        box(x+3.783,253.534,b+1.804,.843,.084,1.188,ceramic,2)
        lettering(str(62+j),(x+3.782,253.58,b+2.123),(0,1),.561,.275,col)
        for k in range(3):
            box(x+3.783,253.582,b+1.828-.14*k,.557,.019,.05,col)
        # Light box, service numbers and individual fascia graphics.
        box(x,253.183,b+2.909,8.64,1.315,.921,accent,2)
        box(x,253.849,b+2.896,8.481,.038,.717,col,2)
        for dh in (2.50,3.29):
            box(x,253.884,b+dh,8.544,.064,.041,brass)
        lettering(title,(x+.1,253.876,b+2.955),(0,1),4.97,.447,lamp)
        lettering(en,(x+.106,253.878,b+2.642),(0,1),4.,.112,ceramic)
        lettering(kind,(x-2.94,253.875,b+2.885),(0,1),2.16,.258,lamp)
        box(x,253.16,b+2.422,5.939,.356,.057,warm)
        lum(x,253.93,b+2.388,4.22,.81,.87)
        for k in (-2.17,0,2.17):
            box(x+k,252.765,b+2.147,2.134,.159,.529,ceramic,2)
            box(x+k,252.853,b+2.147,2.036,.03,.442,(0xf6e2b1,9))
            lettering(menu[int(round(k/2.17))+1],(x+k,252.878,b+2.15),(0,1),1.776,.255,ink)
            # Keep the inside fully modeled behind the service slot.
            box(x+k,248.02,b+.477,2.12,.896,.953,steel,2)
            box(x+k,248.046,b+1.001,2.158,.957,.094,aluminium,2)
            for dx in (-.487,.487):
                box(x+k+dx,248.485,b+.494,.897,.032,.797,rim)
                box(x+k+dx,248.529,b+.78,.422,.039,.031,steel)
            box(x+k,247.809,b+2.65,2.076,.561,.703,aluminium,2)
            for h in (2.224,2.056):box(x+k,247.981,b+h,2.014,.123,.042,steel)
        box(x-3.616,248.434,b+1.301,1.102,1.588,2.611,rim,2)
        box(x-3.616,249.244,b+1.422,1.043,.045,1.958,steel,2)
        for i in range(5):box(x-3.615,249.264,b+.175+.045*i,.918,.018,.012,ink)
        box(x+3.61,248.301,b+1.266,1.194,1.476,2.532,col,2)
        for k in range(4):
            box(x+3.6,249.068,b+.573+.46*k,1.082,.162,.32,cream)
        # Different worktops, pots, counter displays, notes and small fittings.
        for k in (-2.3,1.987):
            box(x+k,253.112,b+1.164,.552,.492,.156,graphite,2)
            box(x+k,253.029,b+1.419,.468,.087,.359,ink,2)
            box(x+k,253.079,b+1.425,.406,.018,.263,screen)
            for z in range(3):box(x+k-.021,253.091,b+1.363+z*.052,.249,.013,.012,lamp)
        for k in range(4):
            box(x-.613,253.195,b+1.101+k*.037,.535,.394,.026,burgundy)
        # Loose objects stay inside the blocked countertop, clear of the tray hatch.
        z=b+1.086
        if j==1:
            for dx in (.214,.603,.992):
                for k in range(3):
                    box(x+dx,253.144,z+.042+.086*k,.351,.266,.081,mahogany)
                    box(x+dx,253.144,z+.077+.086*k,.361,.276,.017,red)
                    box(x+dx,253.144,z+.087+.086*k,.066,.277,.006,cream)
        elif j==4:
            for dx in (.316,.556,.796,1.036):
                for k in range(6):
                    tube((x+dx,253.222,z+.035*k),(x+dx,253.222,z+.035*k+.124),.148,cream if k%2 else white,0,10)
                    tube((x+dx,253.222,z+.035*k+.115),(x+dx,253.222,z+.035*k+.125),.166,white,0,10)
        else:
            for k in range(3+j):
                xx=x+.363+k*.164
                h=.219+.038*(k%2)
                tube((xx,253.12,z),(xx,253.12,z+h),.138,(mahogany,burgundy,ceramic)[k%3],0,10)
                tube((xx,253.12,z+h),(xx,253.12,z+h+.035),.086,red if j!=2 else tea,0,10)
                tube((xx,253.12,z+.066),(xx,253.12,z+.146),.142,ceramic,0,10)
        if j in (0,1,2):
            for dx in (-1.95,-.55,.88,2.21):
                zh=b+1.055
                tube((x+dx,248.13,zh),(x+dx,248.13,zh+.395),.629,rim,0,12)
                tube((x+dx,248.13,zh+.395),(x+dx,248.13,zh+.436),.664,aluminium,0,12)
                tube((x+dx,248.13,zh+.437),(x+dx,248.13,zh+.499),.139,ink,0,8)
                for d in (-.336,.336):box(x+dx+d,248.13,zh+.294,.122,.169,.047,ink)
        else:
            for k in range(7):
                xx=x-2.501+.786*k
                for h in range(5):
                    tube((xx,248.1,b+1.054+.069*h),(xx,248.1,b+1.161+.069*h),.221,white,0,10)
        shot('counter-'+str(j+62),(x+2.57,260.12,b+1.57),(x,253.35,b+1.773),54)
        for side in (-1,1):
            spot(x+side*2.51,254.277,soffit-.051)
    # Recessed self-service tea dispensers, drip trays, paper cups and sorting bins.
    wall(177.117,249.002,8.625,4.002,ceramic)
    box(177.126,251.069,b+2.626,8.432,.286,.731,tea,2)
    lettering('給 茶 コ ー ナ ー',(177.125,251.226,b+2.631),(0,1),5.243,.365,lamp)
    for x in (174.2,175.76,177.32):
        box(x,251.515,b+1.09,1.48,1.006,2.174,white,2)
        box(x,252.044,b+1.19,1.26,.104,.651,rim,2)
        box(x,252.103,b+1.173,.968,.029,.489,graphite,2)
        box(x,252.149,b+.91,1.285,.349,.046,aluminium,2)
        box(x,252.063,b+1.764,1.194,.107,.223,tea,2)
        for i in (-1,0,1):
            box(x+i*.301,252.163,b+1.412,.093,.112,.151,steel)
            tube((x+i*.3,252.123,b+1.762),(x+i*.3,252.149,b+1.762),.117,lamp,0,12)
    for k,name in enumerate(('紙','ビン','缶')):
        xx=178.978+k*.87
        box(xx,251.564,b+.545,.821,1.01,1.082,rim,2)
        box(xx,251.579,b+1.096,.85,1.014,.092,aluminium,2)
        box(xx,252.077,b+.839,.574,.055,.206,ink,2)
        lettering(name,(xx,252.078,b+.478),(0,1),.507,.246,white)
    lum(177.1,252.66,b+2.931,4.2,.223,.511)

    # Standing dining is the dominant layout, with two low seated bays.
    chunk('Dining tables and stools')
    def table(u,n,seated):
        h=.748 if seated else 1.068
        box(u,n,b+h-.041,4.72,.882,.082,melamine,2)
        box(u,n,b+h-.104,4.58,.753,.045,dark,2)
        for dx in (-1.871,0,1.871):
            x=u+dx
            tube((x,n,b+.023),(x,n,b+h-.08),.114,steel,2)
            box(x,n,b+.042,.32,.709,.084,graphite,2)
        for dn in (-.302,.302):
            beam((u-1.892,n+dn,b+.225),(u+1.892,n+dn,b+.225),.055,.055,rim,2)
        for dx in (-1.3,1.3):
            box(u+dx,n,b+h+.025,.499,.169,.05,mahogany)
            for i,col in enumerate((burgundy,white,tea)):
                tube((u+dx-.132+.132*i,n,b+h+.05),(u+dx-.132+.132*i,n,b+h+.184),.084,col)
        if seated:
            for side in (-1,1):
                for j in range(5):
                    x=u+(j-2)*.911
                    y=n+side*.836
                    tube((x,y,b+.025),(x,y,b+.423),.096,steel,2)
                    tube((x,y,b),(x,y,b+.052),.351,rim,2,12)
                    tube((x,y,b+.418),(x,y,b+.49),.415,tea,2,12)
    for i,x in enumerate(centres):
        for n in (260.83,265.183,269.617):table(x,n,(i in [0,4] and n==269.617))
    for x in [130.15,145.58,154.56,163.60,172.58]:
        for n in [258.84,270.61]:
            for d in (-1,1):
                box(x,n+d*.336,b+2.689,1.496,.154,.931,graphite,2)
                box(x,n+d*.424,b+2.691,1.421,.028,.793,screen)
                for k in range(4):
                    height=b+2.464+.149*k
                    box(x,n+d*.442,height,1.269,.011,.01,(0x82a386,9))
                    box(x+.47,n+d*.444,height+.051,.217,.012,.045,([warm,yellow,tea,red])[k])
                    box(x-.21,n+d*.443,height+.043,.588-.102*k,.013,.034,ceramic)
    shot('aisle',(128.18,256.75,b+1.675),(156.725,253.62,b+1.654),67)
    shot('tea',(177.594,255.336,b+1.603),(177.33,252.,b+1.406),68)
    shot('tables',(137.12,271.223,b+1.573),(152.02,257.526,b+1.515),63)

    # Video hall. The centre picture surface is added by the Player at n=248.315.
    # Raised blue-seat tiers have matching walkable treads and two side aisles.
    chunk('Video room')
    wall(181.821,257.907,.257,21.814,cream)
    for l,r in ((181.693,184.),(189.,205.),(210.,213.)):
        wall((l+r)*.5,268.7,r-l,.295,cream)
        wall_face((l+r)*.5,268.7,r-l,.295)
    for x in (186.5,207.5):
        box(x,268.7,b+2.955,5.,.395,.84,navy,2)
        lettering('映 像 ホ ー ル',(x,268.906,b+3.037),(0,1),4.01,.337,lamp)
        lettering('VIDEO   HALL',(x,268.904,b+2.746),(0,1),3.12,.137,ceramic)
        for dx in (-2.41,2.41):
            box(x+dx,268.70,b+1.282,.17,.405,2.561,aluminium,2)
        box(x,268.482,b+2.86,1.079,.094,.365,pine,2)
        lettering('EXIT',(x,268.423,b+2.855),(0,-1),.952,.225,lamp)
        lum(x,267.99,b+2.93,4.,.262,.515)
    wall(197.5,247.46,31.061,.917,mahogany)
    for k in range(49):
        box(182.31+k*.632,247.935,b+H*.5,.046,.098,H-.012,brass)
    for x in (187.5,197.,206.5):
        sw=7.2 if x==197. else 5.64
        sh=2.32 if x==197. else 1.966
        box(x,248.106,-2.295,sw+.19,.295,sh+.201,graphite,2)
        box(x,248.275,-2.295,sw,.05,sh,screen,2)
        box(x,248.293,-2.295-sh*.5-.039,sw-.081,.025,.022,rim)
        if x!=197.:
            lettering('TOKYO   /   RACE   INFO',(x,248.313,-1.661),(0,1),sw-.555,.322,warm)
            for k,t in enumerate(('TURF     2 083.1 m','DIRT     1 899.0 m','LEFT   /   A COURSE')):
                height=-2.068-k*.367
                box(x,248.31,height-.172,sw-.574,.009,.019,brass)
                lettering(t,(x,248.321,height),(0,1),sw-1.045,.214,lamp)
        lum(x,248.547,-2.218,4.581,.017,.627)
    for side in (182.044,212.908):
        for j in range(15):
            box(side,248.785+1.268*j,b+1.66,.171,1.188,3.208,mahogany,2)
            box(side,248.785+1.268*j,b+.341,.203,1.172,.148,brass)
    blue=(0x3766a1,2);cobalt=(0x204980,2)
    # Flat entrance at 267.2, six treads ascending southward from the aisle,
    # then six more descending to the screen. All rises are 0.129 m.
    for j in range(11):
        n=255.3+j*1.056
        h=b+.129*min(j+1,11-j)
        box(197.5,n,(b+h)*.5,30.539,1.056,h-b,bluestone,3,greige)
        for x,w in [(184.6,3.15),(197.,2.65),(209.4,3.15)]:
            box(x,n+(.484 if j>5 else -.484),h+.004,w,.037,.008,brass)
        if j>5:continue
        for bank in (191.075,202.925):
            for k in range(12):
                x=bank+(k-5.5)*.677
                box(x,n-.067,h+.395,.573,.49,.136,blue,2)
                box(x,n+.168,h+.735,.57,.145,.715,cobalt,2)
                box(x,n+.079,h+.845,.529,.079,.414,blue)
                # Small enamel seat ID backing and upholstery welt.
                box(x+.169,n+.244,h+.997,.146,.009,.051,greige)
                box(x,n+.0355,h+.913,.517,.011,.012,cobalt)
                box(x,n,h+.179,.265,.279,.359,graphite,2)
                box(x+.313,n,h+.541,.054,.408,.214,graphite,2)
                box(x+.313,n,h+.666,.069,.424,.051,melamine,2)
    for n in (250.02,255.325,260.621,265.90):
        for u in (185.7,191.25,197.,202.75,208.3):
            lum(u,n,soffit-.122,5.13,.52,.353)
            for x in (u-1.38,u,u+1.38):spot(x,n,soffit-.045)
    for u in (184.61,197.,209.39):
        for off in [-.164,.164]:
            box(u+off,257.946,soffit-.045,.056,19.561,.041,warm)
    shot('cinema',(197.,264.26,b+1.937),(197.,248.3,-2.33),66)
    shot('blue-seats',(184.8,252.233,b+1.604),(196.885,260.,b+1.119),61)
    shot('entrance',(198.60,276.29,b+1.55),(196.61,268.531,b+1.613),61)
    shot('lift',(183.220,273.6,b+1.579),(178.9,278.62,b+1.34),55)


    # JRA locates Baby / Child Room East on the course side at pillar 50.
    # Exterior location and public programme are known, interior layout is estimated.
    chunk('Family alcove at east end')
    aqua=(0x6ca89a,0); coral=(0xc67860,0); birch=(0xc5a679,10)
    wall(179.28,255.946,4.78,.148,cream)
    wall(179.28,269.838,4.78,.148,cream)
    for n1,n2 in [(255.869,265.87),(268.258,269.915)]:
        wall(176.849,(n1+n2)/2,.191,n2-n1,cream)
        box(176.711,(n1+n2)/2,b+.494,.106,n2-n1,.978,aqua,2)
        box(176.689,(n1+n2)/2,b+1.046,.151,n2-n1,.133,birch,2)
    box(176.849,267.064,b+2.919,.227,2.388,.912,cream,2)
    box(176.731,267.064,b+2.887,.144,2.923,.704,tea,2)
    lettering('ベビー・チャイルドルーム',(176.646,267.064,b+2.98),(-1,0),2.699,.222,lamp)
    lettering('BABY  /  CHILD   EAST',(176.646,267.064,b+2.718),(-1,0),2.565,.146,lamp)
    for n in [265.811,268.316]:
        box(176.862,n,b+1.233,.266,.141,2.466,aqua,2)
    for j in range(14):
        box(176.716,256.35+j*.648,b+1.85+.19*sin(j*.583),.082,.394,.414,(aqua,coral,birch)[j%3])
    for i in range(3):
        n=260.437+i*1.365
        box(181.09,n,b+.452,.991,1.183,.904,birch,2)
        box(181.061,n,b+.959,.928,1.114,.111,ceramic,2)
        for d in (-.548,.548):
            box(181.082,n+d,b+1.047,.981,.056,.24,aqua,2)
        box(180.583,n,b+.489,.038,.958,.531,white,2)
        box(180.542,n,b+.675,.041,.342,.039,steel)
    for j in range(2):
        n=260.89+1.827*j
        box(177.426,n,b+.443,.734,1.68,.886,birch,2)
        box(177.417,n,b+.898,.849,1.765,.093,white,2)
        box(177.38,n,b+.945,.517,1.034,.024,aluminium)
        box(177.002,n,b+1.55,.071,1.532,.913,glass,2)
        tube((177.121,n,b+.952),(177.121,n,b+1.288),.053,steel)
        tube((177.121,n,b+1.288),(177.423,n,b+1.288),.054,steel)
    # Two closed privacy cubicles behind pleated screens.
    for j in range(2):
        x=178.099+2.353*j
        for i in range(17):
            box(x+(i-8)*.137,259.06+i%2*.04,b+1.264,.139,.064,2.433,aqua if i%2==0 else tea,2)
        box(x,259.17,b+2.516,2.333,.16,.076,aluminium,2)
    box(181.098,267.056,b+.212,.959,3.996,.424,birch,2)
    box(181.386,267.056,b+.757,.366,4.021,.764,aqua,2)
    for j in range(4):
        box(180.902,265.585+.975*j,b+.489,.655,.961,.124,(aqua,coral)[j%2],2)
    box(178.383,269.442,b+.557,2.581,.525,1.114,birch,2)
    for j in range(16):
        box(177.293+.138*j,269.32,b+1.262,.124,.232,.295+.081*sin(j*.75),(coral,aqua,white,amber)[j%4])
    for n in [260.89,267.02]:
        box(179.409,n,soffit-.139,1.215,.548,.056,warm)
        lum(179.409,n,soffit-.18,4.51,.53,.541)
    shot('family',(179.655,267.918,b+1.511),(179.112,261.37,b+1.193),65)

    # The video hall frontage doubles as a wayfinding wall.
    chunk('Video frontage')
    for x in np.arange(189.132,205.,.536):
        box(x,268.897,b+1.677,.042,.124,3.324,mahogany,2)
    box(197.,268.977,b+1.949,11.81,.146,1.953,navy,2)
    for n in (-1,1):
        box(197.,269.065,b+1.943+n*.857,11.678,.063,.058,brass)
        for i in range(4):
            x=197.+n*(4.73+.258*i)
            box(x,269.077,b+1.913,.111,.051,1.123-i*.174,steel)
    lettering('映 像 ホ ー ル',(197.,269.061,b+2.09),(0,1),7.815,.657,lamp)
    lettering('MEMORIAL  60    /    VIDEO  HALL',(197.,269.061,b+1.442),(0,1),8.404,.253,ceramic)
    for x in (192.433,197.,201.567):spot(x,269.577,soffit-.041)

    def stairs(x):
        return [(x+1.895,274.55,top),(x+1.895,277.67,top),(x+1.895,283.94,mid),
                (x+1.895,285.03,mid),(x-1.895,285.03,mid),(x-1.895,283.94,mid),
                (x-1.895,277.69,b),(x-1.895,276.41,b),(x-1.895,274.55,b)]
    trans=[(169.85,274.55,top)]+stairs(141.)+stairs(198.)[::-1]+[(169.85,274.55,top)]
    run('west-east',trans)
    run('east-west',trans[::-1])
    def flat(seq):return [(x,n,b) for x,n in seq]
    # Approach all five counters, weave through the dining bays and tea area.
    queue=[(139.105,274.55),(137.,274.55),(137.,256.1)]
    for x in centres:
        queue.extend(((x,256.1),(x,254.785),(x,256.1)))
    queue.extend(((176.,256.1),(176.,253.593),(179.75,253.593),(175.33,253.593),(175.33,274.55),(177.69,274.55)))
    run('concessions',flat(queue))
    run('family',flat([(177.69,274.55),(175.311,274.55),(175.311,267.064),(179.209,267.064),
                       (179.209,259.96),(179.209,267.064),(175.311,267.064),(175.311,274.55)]))
    run('tables',flat([(139.105,274.55),(136.215,274.55),(136.215,263.171),(175.3,263.171),
                       (175.3,267.354),(127.456,267.354),(127.456,274.55),(139.105,274.55)]))
    run('north',flat([(139.105,274.55),(134.,274.55),(134.,288.),(203.84,288.),
                      (203.84,274.55),(196.105,274.55)]))
    def tiers(x,north):
        seq=[(x,253.78,b)]
        for j in range(11):
            seq.append((x,255.3+j*1.056,b+.129*min(j+1,11-j)))
        seq.append((x,267.,b))
        return seq if north else seq[::-1]
    line=flat([(196.105,274.55),(186.5,274.55),(186.5,267.34)])+tiers(184.6,False)
    line+=tiers(197.,True)+tiers(209.4,False)+flat([(209.4,251.01),(197.,251.01),(197.,253.78)])
    line+=tiers(197.,True)[1:]+flat([(207.5,267.152),(207.5,274.55),(196.105,274.55)])
    run('theatre',line)
    marker('地下美食街','B1 Food Plaza',145.4,256.8,172)
    marker('映像大厅','Video Hall',197.,266.99,178)
    write('routes','run,x,y,z',([k,*v] for k,row in paths.items() for v in row))
    write('shots','name,ex,ey,ez,tx,ty,tz,fov',snaps)
    write('spots','zh,en,x,y,z,heading',marks)
    write('lights','x,y,z,r,warm,power',lights)
    print('TOKYO_B1',len(paths),'routes',len(snaps),'views',len(lights),'lights',flush=True)
