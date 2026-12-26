"""Upper public stands, public lift lobbies and bridges at Tokyo.
Loaded by TokyoStand.py in the same metric authoring space. U east, N north.
Geometry uses native imported ground at H=0.055 in Memorial, H=1.055 in Fuji.
"""
HALL_ACCENTS=((0x086854,3),(0x244961,3),(0x1e4d40,3),(0x713844,3),(0x887338,3),(0x444477,3))
FOYER_GRID=(-303.,-259.,-215.,-173.,-139.,-92.,-67.,-22.5,17.,41.,87.,141.,198.)
# Only the public *types* of spaces have been reconstructed. No brand graphics.
# Longitudinal points come from the measured concourse, not a cadastral survey.
INTERIOR_BAYS=[
    {3:'新聞売場',6:'案内所',8:'ラーメン',9:'うどん',10:'カレー'},
    {0:'カフェ',1:'西食堂',5:'案内所',8:'売店',11:'ショップ',12:'案内所'},
    {2:'案内所',5:'カフェ',9:'休憩室',11:'ロッカー'},
    {1:'とんかつ',4:'日本料理',6:'洋食',8:'中華',12:'ロッカー'},
    {1:'ラウンジ',4:'案内所',6:'カフェ',9:'ロッカー',11:'案内所',12:'ロッカー'},
    {2:'ラウンジ',4:'ロッカー',8:'ラウンジ',10:'ロッカー',11:'喫茶室',12:'ロッカー'}
]
INTERIOR_COUNTERS=[
    {5:'DELI',7:'そば',2:'COFFEE'}, {2:'うどん',3:'和食',7:'COFFEE'},
    {3:'ドリンク',10:'FOOD',12:'COFFEE'}, {0:'DELI',7:'CAFE',9:'そば'},
    {3:'COFFEE',8:'FOOD'}, {1:'カフェ',5:'TEA ROOM'}
]

def public_interiors(qa,part,unity,windows,stairs,fuji,memo):
    import csv
    out=Path(qa)/'Interior'
    out.mkdir(exist_ok=True)
    def save(filename,header,rows):
        with (out/filename).open('w',newline='',encoding='utf8') as f:
            w=csv.writer(f)
            w.writerow(header.split(','))
            w.writerows(rows)
    lights=[];lift_rows=[];paths={};shots=[];spots=[]
    def lamp(u,n,h,r=6.4,warm=.47,power=.76):
        lights.append((*unity((u,n,h)),r,warm,power))
    def route(key,pts):
        assert 'hall-'+key not in paths and len(pts)>1
        paths['hall-'+key]=[unity(p) for p in pts]
    def shot(key,p,q,fov=58):
        shots.append(('hall-'+key,*unity(p),*unity(q),fov))
    def spot(cn,en,p,yaw):spots.append((cn,en,*unity(p),yaw))
    pearl=(0xe9e5db,0);oak=(0xb4845e,10);cherry=(0x7e4f35,10);ebony=(0x49362e,10)
    bronze=(0xab844f,3);champagne=(0xd7c8a8,3);silver=(0xbbc6c5,3);coal=(0x283337,3)
    stone=(0xd7c5aa,7);porcelain=(0xf2ecdb,1);green=(0x086854,3);jadegreen=(0x1e4d40,3)
    petrol=(0x244961,3);burgundy=(0x713844,3);olive=(0x92804c,3);indigo=(0x444477,3)
    amber=(0xe3b042,12);blue=(0x2c6992,9);frost=(0xe2f1f3,9);warmled=(0xffe2a6,9)
    floorpaint=HALL_ACCENTS
    def quad(a,b,c,d,col):mesh([T(v) for v in [a,b,c,d]],[(0,1,2,3)],col)
    def runner(u,n,h,w,d,col):
        # Flush inlays use a single upward face, outside the walkable layer.
        quad((u-w/2,n-d/2,h),(u+w/2,n-d/2,h),(u+w/2,n+d/2,h),(u-w/2,n+d/2,h),col)
    def facing(u,n,h,w,t,col):
        quad((u-w/2,n,h-t/2),(u+w/2,n,h-t/2),(u+w/2,n,h+t/2),(u-w/2,n,h+t/2),col)
    def badge(label,u,n,h,width,height,color=lit,side=-1):
        lettering(label,(u,n,h),(0,side),width,height,color)
    def slab(a,b,s,t,z0,z1,col,flag=2):
        assert b>a and t>s and z1>z0
        box((a+b)/2,(s+t)/2,(z0+z1)/2,b-a,t-s,z1-z0,col,flag)
    def lift(bank,level,h,top):
        # Existing two-bay lobby. Left leaf animation lives in the Player.
        # Leave 1820 x 2460 mm, preserving the full floor and no hidden walls.
        x=stairs[bank]+6.9
        u=x-1.21
        second=x+1.21
        v=280.23
        tone=petrol if bank==5 else jadegreen
        panel=champagne if level>=4 else silver
        label='B1' if level==-1 else str(level)
        lift_rows.append((bank,level,*unity((u,v,h)),round(u,3),v,278.675))
        # South wall, two jambs, lintel and three external faces of the cabin.
        slab(x-2.61,u-1.02,278.81,281.8,h,top,stone)
        slab(u+1.02,x+2.61,278.81,281.8,h,top,stone)
        slab(x-2.61,x+2.61,281.8,284.33,h,top,stone)
        slab(u-1.02,u+1.02,278.81,281.8,h+2.515,top,pearl)
        for d in (-1,1):
            box(u+d*.965,278.727,h+1.23,.11,.304,2.46,panel,2)
            box(u+d*1.081,278.746,h+1.265,.122,.145,2.53,coal,2)
            # The neighbouring immobile doors have a centre seam and reveals.
            box(second+d*.464,278.517,h+1.227,.919,.102,2.454,panel,2)
            box(second+d*.951,278.559,h+1.231,.067,.207,2.462,coal,2)
            box(second+d*.025,278.461,h+1.211,.017,.018,2.415,rim)
            box(second+d*.507,278.462,h+.127,.804,.021,.198,rim)
            # Shaft return, satin skirting and contrasting floor indicator.
            box(x+d*2.458,278.729,h+1.324,.276,.237,2.648,tone,2)
            box(x+d*2.458,278.595,h+.145,.304,.053,.29,bronze)
            box(x+d*2.458,278.596,h+2.14,.145,.032,.41,lit)
            for j in [0,1]:
                box(x+d*2.62,281.64,h+.22+j*1.17,.056,5.277,.135,bronze if j else coal,2)
            # Internal satin wall panels and actual grasp rails.
            box(u+d*1.015,280.32,h+1.25,.014,2.873,2.487,pearl)
            box(u+d*.993,280.32,h+.468,.031,2.9,.929,cherry,2)
            tube((u+d*.929,279.13,h+.915),(u+d*.929,281.46,h+.915),.042,panel,2)
            for n in [279.21,281.38]:
                tube((u+d*.929,n,h+.914),(u+d*.99,n,h+.914),.039,bronze)
            for n in [279.47,280.31,281.16]:
                box(u+d*1.001,n,h+1.70,.018,.026,1.51,rim)
            box(u+d*.711,280.315,h+2.479,.137,2.57,.044,lit)
            box(u+d*.911,280.315,h+2.491,.16,2.77,.028,tone)
        box(u,278.717,h+2.492,2.113,.308,.064,coal,2)
        # Sliding leaves extend to +/-1.856 around u. Both recesses are
        # screened on the lobby side. The west edge ends at stair+3.789 m.
        box(u-1.415,278.543,h+1.233,.97,.078,2.466,tone,2)
        box(u-1.415,278.774,h+1.25,.968,.068,2.50,stone,2)
        box(u-1.882,278.655,h+1.229,.038,.287,2.458,panel,2)
        box(u+1.335,278.547,h+1.228,.826,.078,2.456,tone,2)
        box(second,278.601,h+1.267,2.09,.056,2.534,coal,2)
        box(second,278.666,h+2.5,2.064,.323,.088,panel,2)
        # Existing slab carries the tread, a metal sill makes its edge explicit.
        runner(u,278.72,h+.006,1.81,.31,panel)
        runner(u,278.69,h+.009,1.799,.016,coal)
        runner(u,280.32,h+.005,1.94,2.87,(0x938571,1))
        runner(u,280.32,h+.008,1.79,2.72,(0xd6cbb7,1))
        box(u,281.747,h+1.236,2.02,.107,2.47,cherry,2)
        box(u,281.674,h+1.64,1.754,.065,1.313,panel,2)
        box(u,281.63,h+1.638,1.669,.037,1.222,(0x829aa1,5))
        tube((u-.88,281.586,h+.915),(u+.88,281.586,h+.915),.044,bronze,2)
        for d in [-1,1]:tube((u+d*.736,281.59,h+.915),(u+d*.736,281.71,h+.915),.032,bronze)
        box(u,280.326,h+2.493,1.045,2.397,.048,frost)
        # Illuminated steel operating panel mounted on the right return.
        box(u+.988,279.307,h+1.373,.072,.401,1.528,coal,2)
        box(u+.945,279.307,h+1.906,.022,.297,.182,ink)
        lettering(label,(u+.931,279.307,h+1.906),(-1,0),.16,.11,lit)
        for j in range(-1 if bank==5 else 0,6):
            key=-1 if j<0 else j+1
            n=279.307+(.084 if j%2 else -.084);z=h+1.22+(j//2)*.117
            tube((u+.928,n,z),(u+.966,n,z),.072,lit if key==level else panel,0,8)
        for j in range(5):box(u+.949,279.307,h+1.604+.021*j,.019,.177,.008,rim)
        box(x,278.484,h+1.262,.291,.123,2.524,satin_brush,2)
        box(x,278.392,h+1.272,.192,.072,.532,coal,2)
        for z in [1.18,1.348]:
            tube((x,278.338,h+z),(x,278.378,h+z),.096,lit if z==1.348 else panel,0,10)
        box(x-.245,278.641,h+2.809,5.729,.396,.521,tone,2)
        box(u-1.141,278.477,h+1.71,.128,.072,1.377,lit)
        box(u-1.778,278.477,h+1.71,.128,.072,1.377,bronze)
        box(u-1.451,278.493,h+1.252,.418,.054,.508,panel)
        badge(label,u-1.451,278.454,h+1.252,.337,.247,ink)
        box(x,278.432,h+2.57,5.213,.033,.041,bronze)
        for a in (u,second):
            box(a,278.406,h+2.829,.761,.088,.325,coal)
            badge(label,a,278.348,h+2.826,.331,.207,warmled)
            facing(a+.23,278.346,h+2.828,.072,.104,lit)
        # Edge lights over both landing doors and directional fluting overhead.
        box(x,278.517,h+3.121,5.562,.932,.126,panel,2)
        box(x,278.278,h+3.041,5.348,.279,.046,warmled)
        for d in [-1,1]:
            box(x+d*2.314,278.234,(h+3.19+top)/2,.082,.077,top-h-3.169,bronze)
        for n in (277.61,277.79):
            runner(u,n,h+.008,1.944,.102,amber)
        lamp(u,280.23,h+2.437,4.0,.38,.84)
        lamp(x,278.10,h+3.013,4.5,.68,.65)
        if bank in (1,5):
            for n in (275.75,277.23):
                runner(u,n,h+.007,.09,1.36,amber)
        # Number plate on the adjacent pier, clear of the automatic door.
        box(x+2.49,278.592,h+1.752,.394,.072,.48,petrol)
        badge(label+'F',x+2.49,278.547,h+1.751,.316,.213,lit)
    satin_brush=(0x9faca9,3)

    # Generic food-court menu boards. Item names are representative only.
    dishes={'ラーメン':['醤油','味噌','塩'],
            'うどん':['きつね','月見','肉うどん'],
            'カレー':['ビーフ','カツ','チキン'],
            '西食堂':['定食','親子丼','焼きそば'],
            'とんかつ':['ロース','ヒレ','カツ丼'],
            '日本料理':['天ぷら','寿司','海鮮丼'],
            '洋食':['オムライス','パスタ','ハンバーグ'],
            '中華':['餃子','炒飯','麻婆豆腐']}
    def feature_bay(x,i,j,h,top,title):
        # A walk-in public zone, a staffed service zone and a rear service face.
        # There is no bounding box across either of the two public thresholds.
        lock=title=='ロッカー'
        info=title=='案内所'
        shop=title in ('売店','ショップ','新聞売場')
        cafe=title in ('喫茶室','カフェ','ラウンジ','休憩室')
        trim=petrol if x>115 else floorpaint[i]
        walnut=cherry if i==3 or cafe else oak
        cap=min(top-.09,h+3.65)
        height=top-h
        # Glazing between piers, top transom and side return to inside counter.
        box(x,286.07,h+height/2,13.25,.243,height,stone if not lock else pearl,2)
        box(x,286.237,h+.21,13.25,.123,.413,coal,2)
        box(x,286.206,h+2.866,13.245,.139,.182,trim)
        for d in [-1,1]:
            e=x+d*6.54
            box(e,283.294,h+height/2,.173,5.295,height,stone,2)
            box(e,280.465,h+1.676,.394,.403,3.357,trim,2)
            box(e,280.443,h+.258,.531,.568,.512,coal,2)
            box(e,280.234,h+1.914,.113,.063,1.367,brass)
            box(x+d*6.305,283.067,h+.091,.224,5.21,.177,coal,2)
            box(x+d*4.972,280.46,h+.487,2.759,.251,.966,walnut,2)
            box(x+d*4.972,280.46,h+1.8,2.759,.108,1.66,glass,2)
            box(x+d*3.565,280.46,h+1.363,.116,.265,2.719,bronze,2)
            for dz in [1.,2.609]:
                box(x+d*4.97,280.459,h+dz,2.737,.244,.079,bronze)
            # Permanent silk-screen lettering and wayfinding on the windows.
            if not lock:
                subtitle=('GUIDE' if d<0 else 'MAP') if info else ('GOODS' if d<0 else 'SHOP') if shop else (
                    ('CAFE' if d<0 else 'REST') if cafe else ('ORDER' if d<0 else 'PICK UP'))
                xx=x+d*4.974
                facing(xx,280.395,h+1.818,1.89,.551,trim)
                badge(subtitle,xx,280.386,h+1.828,1.719,.212,lit)
                for dz in [1.389,2.248]:
                    facing(xx,280.392,h+dz,2.494,.027,champagne)
            # Internal bench or a merchandise case, with actual footprint.
            if not lock:
                a=x+d*5.779
                box(a,282.543,h+.534 if shop else h+.21,.709,3.275,1.062 if shop else .41,walnut,2)
                if shop:
                    for z in (1.10,1.54,1.98):
                        box(a,282.537,h+z,.813,3.392,.079,champagne,2)
                        for k in range(7):
                            box(a-.042*d,281.21+.436*k,h+z+.187,.516,.248,.284,
                                [green,amber,pearl,burgundy,petrol][(k+round(z*10))%5],2)
                else:
                    box(a,282.541,h+.443,.78,3.34,.079,trim,2)
                    box(a+d*.328,282.54,h+.716,.155,3.26,.535,trim,2)
        box(x,280.428,h+2.979,13.464,.594,.654,trim,2)
        box(x,280.089,h+2.704,13.533,.111,.093,panel_bead)
        box(x,280.04,h+3.355,13.578,1.25,.145,cherry,2)
        box(x,279.761,h+3.263,12.336,.146,.052,warmled)
        box(x,280.529,(h+3.428+top)/2,13.264,.21,top-(h+3.428),stone,2)
        for m in [-4.35,0.,4.35]:
            box(x+m,283.251,cap,3.947,5.116,.117,pearl if i<4 else oak,2)
            for k in [-1,1]:
                box(x+m+k*.931,283.174,cap-.082,.233,3.817,.077,frost if lock else warmled)
        badge(title,x,280.117,h+3.009,7.5,.427)
        # Compartment IDs at the rear walk. Cash machines retain their own numbering.
        box(x,286.236,h+1.615,6.654,.118,1.697,trim,2)
        box(x,286.306,h+1.656,6.44,.05,1.52,ink)
        for d,c0 in enumerate([green,olive,blue,burgundy]):
            xx=x-2.36+d*1.573
            box(xx,286.356,h+2.17,1.303,.052,.198,c0)
            for n in range(3):
                box(xx-.112,286.36,h+1.872-.276*n,.778+.104*(d+n)% .29,.056,.08,pearl)
                box(xx+.542,286.36,h+1.872-.276*n,.112,.056,.088,amber)
        runner(x,282.85,h+.004,12.204,5.654,(0xa78973,10) if cafe else porcelain)
        runner(x,280.306,h+.008,7.04,.208,trim)
        lamp(x,280.,h+3.159,5.2,.31 if lock else .79,.87)
        for d in [-1,1]:lamp(x+d*3.91,283.62,cap-.142,4.73,.36 if lock else .68,.72)
        if lock:
            # A public locker room with 4 banks and a central access column.
            for m in [-4.458,-1.486,1.486,4.458]:
                a=x+m
                box(a,285.458,h+1.184,2.895,.817,2.368,coal,2)
                for k in range(5):
                    u=a+(k-2)*.56
                    for row in range(3):
                        z=h+.547+row*.693
                        facing(u,285.043,z,.526,.654,[silver,pearl,champagne][(k+i)%3])
                        facing(u-.164,285.038,z+.132,.069,.179,rim)
                        facing(u+.169,285.037,z+.256,.132,.074,trim)
                box(a,284.995,h+2.247,2.798,.118,.191,trim)
                badge('ABCD'[round(m/2.972+1.5)],a,284.925,h+2.247,1.6,.139)
            box(x,282.695,h+.251,4.233,.799,.485,stone,2)
            box(x,282.695,h+.512,4.314,.84,.098,oak,2)
            for d in (-1,1):
                box(x+4.466*d,282.579,h+.287,.677,2.61,.574,oak,2)
        else:
            # Open shop interior. A real U counter has a recessed operating area.
            bar=3.379 if info else 4.456
            box(x,283.89,h+.446,bar*2,.798,.89,walnut,2)
            box(x,283.879,h+.984,bar*2+.148,.974,.13,pearl,2)
            for k in range(11):
                box(x+.169*bar*(k-5),283.455,h+.469,.047,.094,.811,bronze)
            for d in (-1,1):
                box(x+d*(bar-.9),283.8,h+1.108,.782,.42,.122,ink,2)
                box(x+d*(bar-.9),283.931,h+1.339,.664,.136,.386,coal,2)
                facing(x+d*(bar-.9),283.852,h+1.335,.61,.334,blue)
            if info:
                box(x,285.783,h+1.866,9.575,.277,2.34,trim,2)
                badge('INFORMATION',x,285.618,h+2.15,7.3,.563)
                box(x,285.625,h+1.71,6.149,.072,.039,brass)
                for k in [-1,0,1]:
                    box(x+k*.927,283.79,h+1.209,.546,.398,.302,silver)
                    for q in range(4):box(x+k*.927,283.75+.065*q,h+1.325+.046*q,.489,.042,.21,pearl)
            elif cafe or shop:
                shelf=3.65 if cafe else 5.57
                box(x,285.75,h+1.502,shelf*2,.244,2.657,walnut,2)
                for row in range(3):
                    z=h+.947+row*.54
                    box(x,285.42,z,shelf*2,.496,.094,champagne,2)
                    for k in range(14):
                        u=x+shelf*(k-6.5)/7.35
                        box(u,285.41,z+.22,.319,.302,.339,[cream_vase,amber,trim,cherry,pearl][(k+row)%5])
            else:
                for s,m in enumerate([-3.46,0.,3.46]):
                    u=x+m
                    box(u,285.8,h+1.981,3.399,.263,1.471,coal,2)
                    icon=(trim,burgundy,olive)[s]
                    facing(u,285.655,h+2.501,3.215,.317,icon)
                    badge(('MENU','SIDE','DRINK')[s],u,285.649,h+2.502,2.767,.174)
                    food=(dishes[title],['ライス','卵','サラダ'],['TEA','COFFEE','SODA'])[s]
                    for row,item in enumerate(food):
                        z=h+2.15-row*.334
                        badge(item,u,285.653,z,2.01,.171,porcelain)
                        for t in (-1,1):
                            facing(u+t*1.267,285.656,z,.328,.036,brass)
                for k in range(10):
                    a=x-3.492+.776*k
                    box(a,281.351,h+2.548,.705,.051,.863,burgundy if i==3 else jadegreen)
                    box(a,281.318,h+2.38,.367,.021,.039,brass)
                    if k in (1,8):
                        badge('食',a,281.314,h+2.612,.401,.251)
                beam((x-3.941,281.35,h+2.98),(x+3.941,281.35,h+2.98),.084,.08,bronze)
                for d in [-1,1]:beam((x+d*3.788,281.35,h+2.97),(x+d*3.788,281.35,cap),.064,.064,bronze)
        # Food courts have open group tables out in front of the counters.
        if (i,j) in [(0,8),(0,9),(0,10),(1,0),(1,1),(3,1),(3,4),(3,6),(3,8),(4,1),(5,11)]:
            for side in [-1,1]:
                a=x+side*4.551
                for d in [-1,1]:
                    tube((a+d*.86,278.16,h),(a+d*.86,278.16,h+.745),.164,coal,2)
                box(a,278.16,h+.769,2.68,.818,.082,oak,2)
                for d in [-1,1]:
                    n=278.16+d*.835
                    box(a,n,h+.45,2.44,.433,.107,trim,2)
                    for m in [-1,1]:box(a+m*.817,n,h+.231,.133,.437,.462,coal,2)
                box(a,278.16,h+.935,.307,.24,.243,porcelain,2)
    panel_bead=(0xc59c63,3)
    cream_vase=(0xf8ecbd,0)

    def gallery(i,a,b,h,top,is_mem):
        # Layered raceway lights, slotted return ducts, tactile strips and
        # fascia. Long stripes are cut at service walls, courts and escalations.
        tint=petrol if is_mem else floorpaint[i]
        is_high=i>=4
        trim=oak if is_high else pearl
        warm=.77 if is_high else .46
        length=b-a;mid=(a+b)*.5
        for n in (273.13,276.06,290.48,293.11):
            runner(mid,n,h+.007,length-.035,.128,tint)
            runner(mid,n+.137,h+.008,length-.035,.028,bronze)
            box(mid,n,top-.207,length-.022,.281,.406,trim)
            box(mid,n,top-.444,length-.024,.186,.082,tint)
        for n in [274.93,275.11]:
            runner(mid,n,h+.008,length-.04,.069,amber)
        for n in [273.621,275.51,290.866,292.912]:
            box(mid,n,top-.048,length-.032,.033,.105,coal)
        count=round(length/7.716)
        for r in range(count):
            x=a+(r+.5)*length/count
            for n in (274.43,291.745):
                lamp(x,n,top-.404,7.2 if i>=2 else 5.6,warm,.92 if i>=2 else .77)
                # Narrow coffer trims. Drop ends don't infringe the entry signs.
                box(x,n,top-.117,.16,2.179,.241,trim)
                box(x-.627,n-.743,top-.072,.751,.287,.15,coal)
                for j in (0,1):
                    box(x-.627,n-.808+.113*j,top-.157,.699,.034,.022,rim)
            if r%2==0 and i>=4:
                runner(x,273.308,h+.008,.12,.177,bronze)
                runner(x,276.239,h+.008,.12,.155,bronze)
        # Entrance valances for the segregated seating areas. Keep the native
        # stepped aisle widths, wheelchair rows and portals completely open.
        if not is_mem:
            openings=[-264.5,-184.5,-104.5,-24.5,55.5]
        else:
            openings=[169.85]
        for idx,x in enumerate(openings):
            y=271.57
            if i==0:
                z=top-.15
                if not is_mem:
                    for n in [251.35,259.3,266.32]:
                        lamp(x,n,top-.19,5.12,.48,.79)
                        for d in (-1,1):
                            runner(x+d*3.395,n,h+.007,.124,6.95,tint)
                else:
                    for n in (251.5,259.5,266.5):
                        box(x,n,z,4.48,.31,.33,pearl)
                        box(x,n,z-.19,4.087,.18,.069,lit)
                        lamp(x,n,z-.19,5.4,.39,.73)
            if i==1 and not is_mem:
                for n in (264.5,268.64):
                    if n>267.1:
                        box(x,n,top-.113,5.192,.343,.216,lit)
                        lamp(x,n,top-.193,5.2,.54,.76)
            thick=.665
            key=('MEMORIAL 60' if is_mem else 'FUJI VIEW')
            if i>=4:key='S   /   RESERVED' if is_mem else ['C','A','A','B','B'][idx]+'   /   RESERVED'
            elif i: key='SMART SEAT' if not is_mem or i>1 else '自由席'
            else:key='馬場' if is_mem else 'TRACK'
            # Seat-side identification faces the main avenue.
            box(x,y,h+3.143,5.422,.168,thick,tint,2)
            box(x,y+.094,h+2.854,5.377,.068,.035,brass)
            badge(key,x,y+.093,h+3.18,3.974,.285,lit,1)
            badge(str(i+1)+'F',x,y-.093,h+3.153,2.81,.307,lit)
            for d in [-1,1]:
                box(x+d*2.36,y,(h+3.46+top)/2,.071,.071,top-h-3.438,bronze)
                box(x+d*2.314,y+.095,h+3.171,.24,.062,.249,lit)
        # Back-glazed corridor, paired benches, sectional display pavilions.
        bench=[133.5,156.5,189.5,205.25] if is_mem else [-298.,-269.,-215.,-162.,-119.,-85.,-63.,26.,48.,88.]
        for k,x in enumerate(bench):
            runner(x,294.686,h+.004,5.04,1.716,(0x998166,1))
            box(x,294.937,h+.389,4.52,.81,.146,oak,2)
            for d in (-1,1):
                box(x+d*1.607,294.928,h+.162,.155,.755,.316,coal,2)
            box(x,295.26,h+.679,4.505,.133,.438,tint,2)
            for d in (-1,0,1):
                box(x+d*1.483,294.907,h+.516,1.436,.571,.122,trim,2)
            if k%2==0:
                a=x+3.66
                box(a,294.868,h+.415,1.75,.821,.84,stone,2)
                box(a,294.861,h+.876,1.837,.842,.085,bronze,2)
                for m in range(3):
                    u=a+.523*(m-1)
                    tube((u,294.83,h+.92),(u,294.875,h+1.17+.089*(m%2)),.488,
                         [(0x5c7b49,4),(0x42633e,4),(0x608151,4)][m],0,7)
            if i>3:
                # Oak ribs over the rear seats pick up warm light from the cove.
                for j in range(-2,3):
                    box(x+j*.76,294.415,top-.19,.177,2.407,.389,cherry)
                box(x,294.423,top-.422,3.604,.093,.064,warmled)
                lamp(x,294.424,top-.47,6.6,.81,.58)
        # The main service wall markings are continuous between ticket bays, but
        # end before each stair opening. Avoid the 3F balcony rail completely.
        bays=[(j,x) for j,x in enumerate(FOYER_GRID) if (x>115)==is_mem]
        for j,x in bays:
            if i==0 and is_mem:continue
            if j in INTERIOR_BAYS[i]:continue
            lamp(x,281.33,h+2.739,5.84,warm,.79)
            lamp(x,286.806,h+2.788,4.83,.33,.62)
            for d in [-1,1]:
                xx=x+d*6.138
                box(xx,281.554,h+1.849,.091,.233,1.766,tint,2)
                box(xx,281.431,h+2.148,.106,.063,.722,lit)
            if j in INTERIOR_COUNTERS[i]:
                for k in range(10):
                    u=x+(k-4.5)*1.018
                    box(u,281.331,h+1.303,.386,.25,.415,walnut_alt)
                    tube((u,281.339,h+1.51),(u,281.339,h+1.714),.133,pearl)
            else:
                for k in range(-3,4):
                    u=x+k*1.585
                    facing(u,281.482,h+1.446,.868,.104,lit)
                    for s in (-1,1):
                        facing(u+s*.18,281.482,h+1.241,.271,.088,amber if s>0 else pearl)
                        facing(u+s*.198,281.829,h+2.256,.221,.062,lit)
                    box(u,281.808,h+.956,.67,.125,.15,ink,2)
                    box(u,281.739,h+.962,.537,.057,.078,rim)
                    box(u,281.369,h+.312,.857,.059,.318,stone)
        if is_mem and i==0:
            for x in (141.,198.):
                lamp(x,277.423,h+3.09,5.7,.49,.83)
        # Warm, vivid lighting under the East and West Hall timber returns.
        if not is_mem and i==1:
            for j,x in enumerate((-238.,-3.)):
                for d in [-1,1]:
                    for n in (280.45,287.1):
                        lamp(x+d*5.5,n,fuji[3]-.94,8.98,.72,.84)
                    for n in (280.9,286.94):
                        lamp(x+d*9.18,n,h+4.317,6.64,.66,.88)
                    for v in range(4):
                        u=x+d*(9.955-.099*v)
                        beam((u,280.588,h+5.69-v*.163),(u,287.388,h+5.69-v*.163),
                             .109,.107,oak if j==0 else bronze)
                    for n in (280.421,287.404):
                        box(x+d*9.889,n,h+3.055,.179,.266,4.456,oak if j==0 else green,2)
                        for a in (-1,1):
                            box(x+d*9.719,n+a*.064,h+3.051,.201,.056,1.716,warmled)
                # Ribs rise above the existing compass and double-height clock.
                for e in [-1,1]:
                    for dx in range(-8,9):
                        if abs(dx)<5:continue
                        u=x+dx
                        box(u,283.82+e*5.587,h+4.5,.383,.37,.745,cherry)
        if not is_mem and i>0:
            # Every gallery crossing has its own frame, handrails, soffits,
            # toe strips and floor identification over the glazed link.
            for d in (272.5,276.34,288.191):
                box(113.,d,top-.219,18.986,.383,.431,pearl)
                box(113.,d,top-.449,18.821,.174,.047,warmled)
                runner(113.,d,h+.007,18.996,.139,tint)
                for x in (107.,113.,119.):lamp(x,d,top-.505,6.92,.57,.75)
            for n in (271.467,289.207):
                for j in range(4):
                    x=105.926+4.688*j
                    tube((x-2.26,n,h+.993),(x+2.26,n,h+.993),.077,bronze,2)
                    for dx in (-1.915,1.915):
                        tube((x+dx,n,h+.491),(x+dx,n,h+.995),.05,coal,2)
            for x in (104.2,121.8):
                box(x,274.46,h+3.071,.254,5.643,.625,petrol,2)
                for d in (-1,1):
                    lettering('MEMORIAL 60' if d<0 else 'FUJI VIEW',(x+d*.143,274.46,h+3.089),(d,0),4.317,.334,lit)
                    box(x,274.46+d*2.319,(top+h+3.384)/2,.068,.088,top-h-3.356,bronze)
    walnut_alt=(0x74432c,10)

    for i in range(6):
        part(1,'Interior %dF lift cars and sealed returns'%(i+1))
        for bank in range(len(stairs)):
            hh=memo if bank==5 else fuji
            lift(bank,i+1,hh[i],hh[i+1]-.36)
            lamp(stairs[bank],277.088,hh[i]+3.256,5.02,.43,.62)
            if i<5:
                lamp(stairs[bank],285.98,(hh[i]+hh[i+1])/2+2.694,4.74,.39,.72)
        for is_mem,a,b,hh in [(False,-311.29,103.42,fuji),(True,122.58,217.04,memo)]:
            label='Memorial' if is_mem else 'Fuji'
            h=hh[i];top=hh[i+1]-(.36 if i!=5 else .43)
            part(2,'%s avenue fittings %dF'%(label,i+1),225)
            gallery(i,a,b,h,top,is_mem)
            part(2,'%s retail rooms %dF'%(label,i+1),204)
            for j,title in INTERIOR_BAYS[i].items():
                x=FOYER_GRID[j]
                if (x>115)!=is_mem:continue
                feature_bay(x,i,j,h,top,title)
    part(1,'Memorial basement lift car')
    lift(5,-1,-4.195,-.82)
    # Actual walking targets: all 12 concourses, each tier crossing, rear
    # windows and local retail circulation. Each route starts on one slab.
    for i in range(6):
        h=fuji[i]
        for is_mem in (False,True):
            ends=(127.,212.) if is_mem else (-310.46,96.7)
            H=memo[i] if is_mem else h
            key=('m' if is_mem else 'f')+str(i+1)
            start,end=ends
            q=[(start,274.55,H)]
            for j,title in INTERIOR_BAYS[i].items():
                x=FOYER_GRID[j]
                if (x>115)!=is_mem:continue
                z=281.334 if title=='ロッカー' else 282.169
                q.extend([(x,274.55,H),(x,z,H),(x+.905,z,H),(x+.905,274.55,H)])
            q.extend([(end,274.55,H),(end,291.793,H),(start,291.793,H),(start,274.55,H)])
            route('avenue-'+key,q)
        if i>0:
            route('bridge-'+str(i+1),[(91.,274.55,h),(130.,274.55,h),(130.,288.186,h),
                                      (96.7,288.186,h),(96.7,274.55,h)])
        for indexes,prefix in [([0,1,2,3,4], 'f'),([5], 'm')]:
            q=[]
            for bank in indexes:
                x=stairs[bank]+5.69
                H=memo[i] if bank==5 else h
                q.extend([(x,274.55,H),(x,276.75,H),(x,280.23,H),(x,276.75,H),(x,274.55,H)])
            route('lift-'+prefix+str(i+1),q)
    route('lift-b1',[(177.69,n,-4.195) for n in [274.55,276.75,280.23,276.75,274.55]])
    # The central concourse opens directly onto the public Keio deck.
    part(1,'Keio entrance 2F covered arcade')
    h=fuji[1]
    route('keio-entry',[(-48.,n,h) for n in (302.1,296.0,291.78,284.6,274.55)])
    shot('keio-entry',(-48.74,302.10,h+1.65),(-48.,291.7,h+2.06),69)
    shot('keio-exit',(-47.42,289.28,h+1.61),(-48.,302.1,h+2.10),69)
    for y in (296.8,301.70,306.99):
        for d in [-1,1]:
            a=-48.+d*4.689
            box(a,y,h+1.967,.222,.241,3.938,pearl,2)
            box(a,y,h+.333,.349,.368,.669,petrol,2)
            beam((a,y,h+2.99),(a-d*1.082,y,h+3.885),.152,.147,pearl)
        beam((-52.79,y,h+3.876),(-43.21,y,h+3.876),.182,.245,pearl)
    for d in (-1,1):
        box(-48.+2.58*d,301.79,h+4.026,5.16,11.465,.118,pearl,2)
        box(-48.+5.15*d,301.79,h+4.046,.177,11.455,.271,green,2)
        for n in (299.16,304.52):
            box(-48.+d*1.84,n,h+3.877,.274,3.081,.238,coal)
            box(-48.+d*1.84,n,h+3.727,.205,2.998,.083,lit)
        runner(-48.+d*4.26,301.77,h+.007,.177,11.484,green)
    runner(-50.465,291.315,h+.01,.309,32.362,amber)
    for y in (298.98,304.45):
        lamp(-48.,y,h+3.661,5.75,.41,.86)
    box(-47.06,295.956,h+2.838,8.801,.365,.946,petrol,2)
    badge('京王線   府中競馬正門前駅',-47.06,295.763,h+2.939,7.603,.362)
    badge('KEIO   /   MAIN GATE',-47.06,295.762,h+2.57,6.62,.182,pearl)
    badge('スタンド   /   2F',-47.06,296.14,h+2.921,6.02,.399,lit,1)
    badge('FUJI VIEW STAND',-47.06,296.141,h+2.583,6.5,.149,pearl,1)
    # West and East atrium crossings feed back to upper-level landings.
    for x,name in [(-238.,'west'),(-3.,'east')]:
        h=fuji[1]
        route(name,[(x,274.55,h),(x,283.84,h),(x-7.,283.84,h),(x-7.,291.72,h),(x+7.,291.72,h),
                    (x+7.,283.84,h),(x+7.,274.55,h)])
    for x,h,t in [(17.,fuji[0],'ramen'),(-259.,fuji[1],'court'),(-215.,fuji[2],'info'),
                  (-139.,fuji[3],'dining'),(-259.,fuji[4],'lounge'),(141.,memo[5],'cafe')]:
        shot(t,(x-3.5,274.874,h+1.601),(x+.31,282.428,h+1.746),65)
    shot('fuji-west',(-301.25,274.18,6.895),(-261.,275.26,7.41),64)
    shot('fuji-east',(-5.72,274.18,10.995),(11.,275.26,11.31),69)
    shot('court-inside',(17.48,280.86,2.687),(16.8,284.42,2.867),85)
    shot('counter',(-89.,277.211,2.65),(-94.,282.73,2.882),69)
    shot('kiosk',(-175.7,278.22,6.875),(-174.53,281.65,6.818),63)
    shot('rear',(-117.92,291.712,17.12),(-95.41,292.4,17.21),67)
    shot('locker',(198.,279.85,29.04),(198.,285.65,28.92),72)
    shot('lift-car',(-193.31,278.975,6.879),(-193.019,281.62,6.63),78)
    shot('lift-calls',(-191.9,275.06,6.839),(-192.01,278.707,6.986),70)
    shot('memorial-lift',(174.738,274.994,23.104),(178.31,278.842,23.283),68)
    shot('memorial-lobby',(185.66,274.133,29.24),(144.,274.19,29.76),63)
    shot('bridge',(105.8,275.662,23.06),(122.87,274.885,23.775),61)
    shot('m60-entry',(154.315,274.18,1.742),(166.441,275.033,2.112),63)
    shot('loft',(-170.,275.171,29.196),(-187.,271.24,29.121),69)
    spot('东侧美食区','East food court',(17.,276.09,fuji[0]),358)
    spot('富士电梯厅','Fuji lifts',(-192.1,275.41,fuji[1]),358)
    spot('纪念六楼','Memorial 6F',(198.,275.27,memo[5]),358)
    save('shots.csv','name,ex,ey,ez,tx,ty,tz,fov',shots)
    save('routes.csv','run,x,y,z',([k,*p] for k,pts in paths.items() for p in pts))
    save('spots.csv','zh,en,x,y,z,heading',spots)
    save('lifts.csv','bank,floor,x,y,z,u,n,doorN',lift_rows)
    save('lights.csv','x,y,z,r,warm,power',lights)
    print('Interior routes, shots, lifts, light groups',len(paths),len(shots),len(lift_rows),len(lights),flush=True)
