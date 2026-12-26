"""Wing interiors. Called inside HanshinInteriors to share door furniture,
typography and the same metre-space render/collision authoring primitives.
At U=42.05 and 292.05 the slab cuts match CompleteBuildingFloors.
"""
def build_wings(sofa,table,stool,kiosk,screenbank,pendant,service):
    heights=(0.,5.55,9.260,14.790,20.320,25.850)
    # Heights in the third-floor west approach return to 9.260 at U=267.05.
    shell=(0xe1dbcc,7);limestone=(0xc7bba3,1);tan=(0xbf8e58,10)
    walnut=(0x89542f,10);black=(0x263036,3);frost=(0xe5e8e4,0)
    satin=(0xbab8af,20);edge=(0xd6bc87,3);amber=(0xfbd082,9)
    mint=(0x8bdbbc,9);ocean=(0x183c53,0);forest=(0x1b524a,0)
    leaf=(0x527160,2);blue=(0x355671,2);brick=(0x8e4a3f,2)
    stair_x=(42.05,292.05)
    section('04 Public stand | 2F gallery slab')
    # Keep the existing slab under Information. Recesses follow the original
    # central track-side returns. Do not place a slab across either stairwell.
    def plate(a,b,n,m):
        cuts=[n]+[t for t in (236.81,244,244.43,253) if n<t<m]+[m]
        for q,r in zip(cuts,cuts[1:]):
            polygon([(a,q),(b,q),(b,r),(a,r)],5.23,5.55,limestone,3,con)
    for a,b,front in [(19.1,42.05,231.74),(47.05,145.24,231.74),
                      (145.24,169.68,236.81),(182.17,193.72,236.81),
                      (193.72,292.05,231.74),(297.05,319.9,231.74)]:
        if front>236:
            plate(a,b,front,244.43);plate(a,b,244.43,257.98)
        else:plate(a,b,front,257.98)
    plate(169.68,182.17,236.81,244.43)
    for a in stair_x:
        plate(a,a+5,231.74,244)
        plate(a,a+5,253,257.98)
    for a,b,n in [(19.1,145.24,231.83),(145.24,193.72,236.90),(193.72,319.9,231.83)]:
        # The edge below the original seating bowl is guarded continuously.
        guard((a,n,5.55),(b,n,5.55),1.22,2.2)
        box((a+b)*.5,n,5.77,b-a-.105,.169,.438,walnut,2)
    for u in (145.24,193.72):guard((u,231.83,5.55),(u,236.90,5.55),1.22)
    def stair(x,west):
        section('04 Public stand | '+('W' if west else 'E')+' gallery stairs')
        c=forest if west else ocean
        for i,(h,H) in enumerate(zip(heights,heights[1:])):
            r=13 if i==1 else 17
            mid=(h+H)*.5
            flight((x+1.25,244,h),(x+1.25,250.48,mid),2.49,r)
            flight((x+3.75,250.48,mid),(x+3.75,244,H),2.49,r)
            deck(x+.014,x+4.986,250.48,252.996,mid,limestone,.293)
            for s in (0,1):
                a=x-.101 if not s else x+5.101
                box(a,248.491,mid,.201,8.982,H-h,shell,2)
                for j in range(3):
                    t=(j+.5)/3
                    y=h+(H-h)*.5*(2-t if s else t)
                    u=a+(-1 if s else 1)*.121
                    box(u,244+6.48*t,y+.415,.055,.489,.158,black)
                    box(u+(-1 if s else 1)*.031,244+6.48*t,y+.409,.012,.44,.098,amber)
            box(x+2.5,253.109,mid,5.40,.218,H-h,con,2)
            box(x+2.5,252.956,mid+1.286,4.948,.087,1.338,c,2)
            lettering('%dF   /   %dF'%(i+1,i+2),(x+2.5,252.907,mid+1.355),(0,-1),3.81,.574,lit)
            box(x+2.5,252.881,mid+2.295,4.81,.289,.122,black,2)
            box(x+2.5,252.847,mid+2.222,4.317,.182,.03,lit)
        h=heights[-1]
        for a in (x-.101,x+5.101):box(a,248.491,h+1.77,.201,8.982,3.54,shell,2)
        box(x+2.5,253.109,h+1.77,5.4,.218,3.54,con,2)
        box(x+2.5,248.604,h+3.637,5.43,9.258,.194,shell,2)
        guard((x+.05,244.047,h),(x+2.47,244.047,h))
        guard((x+2.47,244.047,h),(x+2.47,250.45,h))
        guard((x+2.47,250.45,h),(x+4.94,250.45,h))
        for k,h in enumerate(heights,1):
            sign(x+2.5,244.055,h+2.794,5.40,.662,str(k)+'F    階段',('WEST' if west else 'EAST')+'    /    STAIRS',(0,-1),c,True)
            for s in (-1,1):
                u=x+2.5+s*2.44
                box(u,244.152,h+1.208,.104,.156,2.414,satin,2)
                box(u,244.054,h+2.195,.132,.053,.174,mint)
    # Twin recessed elevator landings. Door leaves deliberately remain shut.
    # The door faces, not a box across the entrance, stop the character.
    def elevator(x,h,f,west):
        c=forest if west else ocean
        H=3.167 if f==2 else 3.62
        # Stand-alone stone lining with flush bronze reveals at every corner.
        box(x,250.38,h+H/2,10.92,3.24,H,black,2)
        for s in (-1,1):
            u=x+s*5.37
            box(u,246.316,h+H/2,.222,4.883,H,shell,2)
            box(u-s*.13,246.321,h+.096,.052,4.852,.168,satin,2)
            for k in range(8):
                box(u-s*.132,244.18+k*.607,h+1.314,.042,.588,2.252,tan if k%3 else walnut)
            box(u-s*.148,246.31,h+2.49,.089,4.875,.069,edge)
            box(u-s*.153,246.31,h+2.549,.084,4.869,.036,amber)
            for y in [.723,1.021]:
                tube((u-s*.227,244.21,h+y),(u-s*.227,248.153,h+y),.049,satin,2,10)
                for v in (244.257,246.183,248.09):
                    tube((u-s*.152,v,h+y),(u-s*.224,v,h+y),.036,steel)
        # Raked edge to each leaf, separate jambs, thresholds and indicators.
        for s in (-1,1):
            u=x+s*2.04
            box(u,248.634,h+1.207,1.963,.246,2.394,ink,2)
            for t in (-1,1):
                box(u+t*.443,248.464,h+1.162,.88,.119,2.311,satin,2)
                box(u+t*.879,248.398,h+1.164,.015,.014,2.31,steel)
                box(u+t*.934,248.321,h+1.181,.092,.399,2.362,edge,2)
                box(u+t*.987,248.211,h+1.182,.046,.164,2.336,black,2)
            for k in range(3):
                box(u,248.144+.081*k,h+.006,1.73,.058,.012,satin)
            box(u,248.312,h+2.360,1.776,.369,.084,edge,2)
            box(u,248.333,h+2.778,2.045,.493,.769,walnut,2)
            box(u,248.046,h+2.653,1.063,.102,.371,ink,2)
            lettering(str(f),(u,247.989,h+2.657),(0,-1),.38,.232,amber)
            a=1 if f==1 or (s==1 and f!=6) else -1
            arrow=[(-.113,-.048),(0,.087),(.113,-.048),(.086,-.072),(0,.029),(-.086,-.072)]
            if a==1:arrow.reverse()
            outline=[T((u+.309+du,247.988,h+2.654+a*dy)) for du,dy in arrow]
            mesh(outline,[(0,1,2,3,4,5)],mint)
            box(u,248.062,h+3.046,1.983,.18,.06,amber)
        for a,w in ((0,1.988),(-4.136,2.088),(4.136,2.088)):
            box(x+a,248.438,h+1.578,w,.621,3.156,shell,2)
            box(x+a,248.107,h+.094,w-.015,.049,.165,black)
            for j in range(5):
                box(x+a+(j-2)*(w-.01)/5,248.114,h+1.642,(w-.03)/5,.029,2.898,(0xc8c1ad,7))
        box(x,248.057,h+1.218,.267,.095,.708,satin,2)
        for k in (-1,1):
            tube((x,248.014,h+1.236+k*.132),(x,247.969,h+1.236+k*.132),.096,black,2,16)
            tube((x,247.971,h+1.236+k*.132),(x,247.962,h+1.236+k*.132),.058,amber,0,12)
        for i,(a,b) in enumerate([('6F','GROUP'),('5F','LOUNGE'),('4F','A / B'),('3F','GOURMET'),('2F','GATE'),('1F','MEDIA')]):
            y=h+1.956-i*.193
            box(x-4.11,248.054,y,1.342,.083,.188,c if i==6-f else black)
            lettering(a,(x-4.563,248.008,y),(0,-1),.248,.117,lit)
            lettering(b,(x-3.914,248.008,y),(0,-1),.742,.089,frost)
        lettering(str(f)+'F',(x+4.135,248.082,h+1.771),(0,-1),1.46,.916,c)
        lettering('WEST' if west else 'EAST',(x+4.135,248.081,h+1.023),(0,-1),1.21,.202,c)
        box(x,245.991,h+H-.084,10.497,4.295,.168,shell,2)
        for i in range(35):
            box(x+(i-17)*.29,246.046,h+H-.207,.069,4.173,.082,tan)
        for s in (-1,1):
            box(x,246.06+s*1.607,h+H-.276,10.28,.181,.061,black)
            box(x,246.06+s*1.607,h+H-.31,10.11,.122,.024,lit)
        for a in (-2.39,2.39):
            tube((x+a,244.01,h+2.774),(x+a,244.01,h+H-.131),.047,rim)
        sign(x,244.025,h+2.573,5.24,.515,'エレベーター',('W' if west else 'E')+'    /    ELEVATORS',(0,-1),c,True)
        for a in (-2.04,2.04):
            for j in range(2):
                box(x+a,247.296+j*.16,h+.005,1.72,.065,.01,edge)
            for j in range(8):
                for k in range(2):
                    tube((x+a+(j-3.5)*.207,247.01+k*.127,h-.001),
                         (x+a+(j-3.5)*.207,247.01+k*.127,h+.014),.051,brass,0,7)
    # A moulded pan and a reclined back with a return lip and a shaped shell.
    def smart(u,v,h,c,tray=True):
        box(u,v,h+.063,.417,.422,.126,black,2)
        box(u,v,h+.279,.174,.296,.352,rim,2)
        def cushion(p,depth,height,material,angle):
            a=V((u,v+p,h+height))
            loop=[(-.238,-.264),(.238,-.264),(.301,-.202),(.301,.193),(.245,.254),(-.245,.254),(-.301,.193),(-.301,-.202)]
            R=mathutils.Matrix.Rotation(angle,3,'X')
            def pts(d,k):return [T(a+R@V((x*k,y*k,d))) for x,y in loop]
            rings=[pts(-depth/2,.95),pts(-depth/2+.024,1),pts(depth/2-.026,1),pts(depth/2,.886)]
            sides=[(b+i,b+(i+1)%8,b+(i+1)%8+8,b+i+8) for b in (0,8,16) for i in range(8)]
            mesh(sum(rings,[]),sides+[tuple(reversed(range(8))),tuple(range(24,32))],material,2)
        cushion(0,.108,.458,c,.064);cushion(.262,.118,.763,c,1.41)
        box(u,v+.299,h+.54,.448,.062,.425,black,2)
        box(u-.296,v+.042,h+.59,.036,.113,.339,black,2)
        box(u-.296,v+.03,h+.743,.071,.449,.042,walnut,2)
        if tray:
            box(u+.37,v-.021,h+.421,.059,.118,.694,rim,2)
            box(u+.37,v-.062,h+.765,.198,.482,.039,tan,2)
            tube((u+.37,v-.202,h+.788),(u+.37,v-.202,h+.804),.126,satin,0,12)
            tube((u+.37,v-.202,h+.801),(u+.37,v-.202,h+.806),.100,ink,0,12)
    def cafe(x,h,c,sit):
        # Drop-front oak counter, apron, service opening, menu and display.
        box(x,251.281,h+1.508,8.75,.24,3.016,c,2)
        for s in (-1,1):
            box(x+s*4.242,249.61,h+1.489,.252,3.09,2.978,tan,2)
            for j in range(3):
                box(x+s*(4.31-.08*j),248.024,h+1.438,.049,.176,2.873,walnut)
        box(x,249.517,h+2.993,8.783,3.539,.193,black,2)
        box(x,248.23,h+.491,8.294,.873,.981,c,2)
        box(x,248.18,h+1.032,8.352,1.033,.109,shell,2)
        for i in range(50):box(x+(i-24.5)*.164,247.779,h+.509,.089,.047,.842,tan)
        for a in (-2.62,0,2.62):
            screenbank(x+a,250.964,h+2.056,2.074,-1,0)
            box(x+a,250.855,h+1.246,2.214,.519,.083,satin)
            for j in range(4):
                tube((x+a+(j-1.5)*.41,250.71,h+1.281),(x+a+(j-1.5)*.41,250.71,h+1.446),.219,frost if j%2 else teal)
            pendant(x+a,248.435,h+2.91,h+2.14)
        sign(x,247.634,h+2.781,8.442,.641,'フードコート','DINING HALL' if sit else 'FOOD COURT',(0,-1),c,True)
        for a in (-2.47,2.47):
            table(x+a,245.868,h,2.038)
            if sit:
                for j in (-1,1):
                    for k in (-1,1):stool(x+a+j*.511,245.868+k*.809,h,blue)
            else:
                for j in (-1,1):stool(x+a+j*.507,245.025,h,leaf)
    def bay(x,w,h,k,west,index):
        # Warm indirect side bands and white linear fixtures visible from
        # both ends. In the shallow 2F transition use flush fittings only.
        low=k==2 and x>204 and x<270
        H=2.401 if low else [4.25,3.208,4.11,4.08,4.08,4.36][k-1]
        y=h+H
        box(x,240.77,y,w-.012,6.154,.169,shell,2)
        for s in (-1,1):
            n=240.77+s*2.352
            box(x,n,y-.118,w-.026,.438,.071,black)
            for j in range(4):
                box(x+w*(j-1.5)/4,n,y-.159,w/4-.275,.263,.032,lit)
            if not low:
                box(x,240.77+s*2.861,y-.254,w-.017,.245,.341,walnut,2)
                box(x,240.77+s*2.729,y-.239,w-.051,.037,.099,amber)
            if not low:
                for dx in (-.396,.396):
                    length=([5.23,3.45,5.272,5.28,5.28,7.20][k-1])-H
                    box(x+w*dx,n,y+length*.5,.083,.083,length,rim)
        if not low:
            for j in range(-4,5):box(x,240.77+j*.182,y-.164,w-.024,.063,.161,tan if j%3 else walnut)
        if index%2==1 and not low:
            c=forest if west else ocean
            for t in (-1,1):
                sign(x+t*.088,240.77,h+2.629,4.49,.601,('西ウイング' if west else '東ウイング'),
                    str(k)+'F    /    '+('WEST WING' if west else 'EAST WING'),(t,0),c,True)
                tube((x,240.77+t*1.64,h+2.909),(x,240.77+t*1.64,y-.077),.053,rim)
        if k>1:
            for s in (-1,1):
                box(x,240.77+s*2.785,h+.004,w-.014,.074,.008,edge)
                box(x,240.77+s*2.887,h+.004,w-.014,.125,.008,forest if west else ocean)
    for west in [False,True]:
        x=292.05 if west else 42.05
        stair(x,west)
        u=307.32 if west else 71.06
        c=forest if west else ocean
        fabric=leaf if west else blue
        region='W' if west else 'E'
        x0,x1=(255.55,319.84) if west else (19.17,99.55)
        for k,h in enumerate(heights,1):
            section('04 Public stand | '+region+str(k)+' foyer',144)
            elevator(u,h,k,west)
            # Tile fins and ceiling continue round the landing to the rear passage.
            for v in (256.178,):
                box(u,v,h+2.924,11.10,.327,.126,black,2)
                box(u,v,h+2.853,10.82,.214,.021,lit)
                for a in (-4.94,4.94):tube((u+a,v,h+2.972),(u+a,v,h+(3.387 if k==2 else 5.19)),.055,rim)
            section('04 Public stand | '+region+str(k)+' aisle',183)
            start=267.05 if k==3 and west else x0
            count=round((x1-start)/13)
            pitch=(x1-start)/count
            for i in range(count):bay(start+(i+.5)*pitch,pitch,h,k,west,i)
            # Exposed last structural bay, with wall returns down to the real floor.
            a=x1 if west else x0
            sg=-1 if west else 1
            H=[5.25,3.452,5.288,5.294,5.294,7.25][k-1]
            front=231.74 if k==2 else 229.22
            box(a,(257.98+front)/2,h+H*.5-.021,.238,257.98-front,H+.043,shell,2)
            box(a+sg*.137,240.77,h+1.76,.118,8.21,3.518,c,2)
            lettering(region+str(k),(a+sg*.201,240.77,h+2.087),(sg,0),3.788,1.149,lit)
            lettering('HANSHIN  /  NIGAWA',(a+sg*.201,240.77,h+1.108),(sg,0),4.5,.27,edge)
            for j in (-1,1):
                for q in range(11):
                    box(a+sg*.179,240.77+j*(3.03+.194*q),h+1.568,.147,.075,3.138,tan)
            # Columns on the landside edge of the aisle preserve a 5.5 m lane.
            for j,b in enumerate(([258.98,283.1,300.87,316.25] if west else [27.02,50.51,62.24,78.87,99.05])):
                if k==3 and west and b<267.05:continue
                hh=2.441 if k==2 and 205<b<270 else H
                box(b,243.454,h+hh*.5-.015,.607,.612,hh+.03,shell,2)
                box(b,243.454,h+.103,.668,.669,.239,satin,2)
                box(b,243.454,h+1.684,.637,.64,.748,c)
                lettering('%s%d'%(region,k),(b,243.126,h+1.745),(0,-1),.48,.255,frost)
                box(b,243.454,h+1.332,.659,.658,.034,edge)
            section('04 Public stand | '+region+str(k)+' amenities',112)
            if k in (2,3):
                for centre in ([274.88,288.13,300.56,313.42] if west else [27,39.9,52.8,65.7,78.6,91.5]):
                    # 170 mm access treads follow the viewing plinths. Keep
                    # the standing lane clear on the glazing side.
                    tier=.17 if k==2 else .34
                    # Ends are regular stairs, so use the same physical tread
                    # policy as flight(). Keep the tall fascia collidable.
                    def seat_deck(w,n1,n2,r,col):
                        box(centre,(n1+n2)*.5,h+r-.085,2*w,n2-n1,.17,col,3,con)
                        collision[-2]=2   # rear fascia
                        if n1<233:collision[-4]=2  # front fascia
                    seat_deck(4.843,232.884,235.293,.17,black)
                    if k==3:seat_deck(4.489,232.889,235.288,.34,walnut)
                    seat_deck(4.13,233.978,235.285,tier+.17,walnut)
                    for signum in (-1,1):
                        for m in range(k-1):
                            box(centre+signum*(4.784-.354*m),234.09,h+.173+.17*m,.043,2.294,.006,edge)
                    for r in range(2):
                        for j in range(8):
                            smart(centre+(j-3.5)*1.028,233.386+1.433*r,h+tier+r*.17,fabric if r else (brick if west else blue),not (west and k==3 and r))
                    box(centre,236.79,h+.003,8.948,.074,.006,edge)
                if k==2:
                    for a in ([280.94] if west else [32,57.892,84.15]):
                        cafe(a,h,c,not west)
                else:
                    for a in ([280.94] if west else [57.892,84.15]):
                        service(a,248.63,h,'軽食' if west else 'ドリンク','SNACKS' if west else 'DRINKS',c)
            if k==1:
                if not west:
                    for a in [32,57.892,84.15]:cafe(a,h,c,True)
                else:
                    for a in [280.94]:
                        for i in range(6):kiosk(a+(i-2.5)*1.286,249.11,h,-1)
                        box(a,249.638,h+1.433,8.26,.277,2.923,shell,2)
                        sign(a,249.43,h+2.423,7.46,.647,'発売・払戻','TICKETS',(0,-1),c,True)
            if k in (4,5,6):
                for a in ([280.94] if west else [32,57.892,84.15]):
                    # Open seating pods with a functional path down the middle.
                    box(a,251.539,h+1.469,8.983,.233,2.938,c,2)
                    for t in (-1,1):
                        box(a+t*4.443,248.48,h+1.471,.148,5.865,2.942,tan,2)
                        for j in range(13):
                            box(a+t*4.536,245.61+j*.473,h+1.472,.052,.109,2.949,walnut)
                        bar=a+t*2.44
                        table(bar,248.326,h,2.516)
                        if k==5:
                            for v in (247.451,249.215):
                                for b in (-1,1):stool(bar+b*.635,v,h,brick)
                        else:
                            for b in (-1,1):sofa(bar,248.326+b*1.246,h,-b,fabric if k==4 else brick,2.721)
                        pendant(bar,248.326,h+3.124,h+2.003)
                        box(bar,248.326,h+3.144,3.863,.957,.172,walnut,2)
                    screenbank(a,251.261,h+1.744,3.55,-1,1)
                    box(a,248.371,h+3.358,9.262,6.455,.277,shell,2)
                    for b in (-1,1):
                        box(a,248.371+b*2.647,h+3.185,8.827,.153,.078,amber)
                    sign(a,245.221,h+2.814,6.54,.627,['指定席','ラウンジ','グループ'][k-4],
                         str(k)+'F    /    '+(['A SEATS' if west else 'B SEATS','LOUNGE','GROUP'][k-4]),(0,-1),c,True)
                for a in ([269,280.96,294.05,307.53] if west else [32,44.9,57.8,70.71,83.6,95.5]):
                    for j in (-1,1):
                        b=a+j*2.036
                        sofa(b,235.364,h,-1,fabric if k<6 else brick,3.545)
                        table(b,234.16,h,2.61)
            if k in (1,3,4,5,6) and west:
                a=267.69
                if k==3:a=271.19
                for i in (-1,1):
                    sofa(a+i*1.82,245.92,h,1,fabric,2.841)
                    table(a+i*1.82,247.099,h)
                if k!=3:
                    box(a,250.525,h+1.416,8.881,.291,2.832,walnut,2)
                    for j in (-1,1):screenbank(a+j*2.014,250.251,h+1.702,3.41,-1,1)
            # Rear bypass. Suspended tray and replaceable baffles align with
            # inter-column bays. Leave a continuous 2.3 m aisle behind the stairs.
            section('04 Public stand | '+region+str(k)+' rear gallery',137)
            ra,rb=(267.08,319.661) if west else (30.41,99.46)
            pitch=(rb-ra)/(4 if west else 5)
            ht=[3.69,2.87,3.85,3.817,3.817,3.96][k-1]
            for j in range(4 if west else 5):
                a=ra+pitch*(j+.5)
                cap=h+ht
                box(a,254.699,cap,pitch-.021,2.222,.146,shell,2)
                box(a,254.52,cap-.121,pitch-.048,.417,.102,black,2)
                for q in (-1,1):
                    box(a+q*pitch*.249,254.52,cap-.183,pitch*.465,.221,.038,lit)
                    box(a,254.695+q*1.045,cap-.129,pitch-.056,.089,.116,walnut)
                    tube((a+q*pitch*.413,254.518,cap+.056),(a+q*pitch*.413,254.518,h+H-.04),.042,steel)
                # Frosted balustrade lining, brass kick rail and wayfinding
                # panels along the inside of the existing spandrel.
                if k==1:
                    # A west wing kickplate crossed the exterior doorway.
                    # Terminate it at the jamb, retaining the fixed panel.
                    end=west and j==3
                    box(a-(pitch*.25 if end else 0),257.574,h+.132,
                        pitch*(.5 if end else 1)-.01,.112,.268,black,2)
                for q in (-1,1):
                    if west and k==1 and j==3 and q==1:continue
                    b=a+q*pitch*.231
                    box(b,257.59,h+.539,pitch*.451,.141,.803,tan,2)
                    box(b,257.52,h+.973,pitch*.461,.209,.071,edge,2)
                    for m in range(6):
                        box(b+(m-2.5)*pitch*.071,257.507,h+.548,.048,.024,.765,walnut)
                if j%2==0:
                    box(a,257.394,h+1.883,3.84,.224,1.689,frost,2)
                    box(a,257.265,h+2.489,3.896,.064,.484,c)
                    lettering(str(k)+'F    /    '+('WEST' if west else 'EAST'),(a,257.224,h+2.49),(0,-1),2.562,.286,lit)
                    for m in range(3):
                        y=h+2.024-m*.298
                        lettering(['ELEVATORS','STAIRS','SEATS' if k>1 else 'MEDIA'][m],
                            (a-.672,257.273,y),(0,-1),1.765,.144,ink)
                        target=(u,x+2.5,178)[m]
                        d=1 if a<target else -1
                        line=a+1.105
                        arrow=[(-.35,-.018),(.225,-.018),(.225,-.099),(.366,0),
                               (.225,.099),(.225,.018),(-.35,.018)]
                        if d<0:arrow.reverse()
                        mesh([T((line+d*dx,257.274,y+dy)) for dx,dy in arrow],[(0,1,2,3,4,5,6)],forest)
            # Deep stair return and knee rail. A single exposed back side
            # would read as an undecorated wall from the bypass.
            box(x+2.5,253.282,h+1.403,4.992,.116,2.787,walnut,2)
            for j in range(17):box(x+.202+j*.287,253.371,h+1.421,.077,.064,2.702,tan)
            sign(x+2.5,253.495,h+1.651,3.892,.88,str(k)+'F    階段',region+'    /    STAIRS',(0,1),c,True)
    # Complete low-level spans to the two existing portals. The original
    # track side walls jog in at U153 and U185, keep those bends open.
    for f,h in ((1,0),(2,5.55)):
        section('04 Public stand | '+str(f)+'F inner link',150)
        for i in range(12):
            a=106.05+i*13
            if f==1 and 148<a<188:continue
            if f==2 and 149<a<190:
                box(a,240.126,h+2.781,12.98,5.937,.159,shell,2)
                for v in (238.21,241.58):
                    box(a,v,h+2.663,12.714,.327,.082,black)
                    box(a,v,h+2.61,12.382,.213,.042,lit)
            else:bay(a,13,h,f,a>170,i)
        for x in (107.12,119.09,132.39,144.23,196.43,209.5,222.54,235.52,248.66):
            if f==2 and x>207:
                for t in (-1,1):sofa(x+t*2.167,251.74,h,-1,leaf,3.58)
                continue
            for t in (-1,1):
                kiosk(x+t*1.12,249.48,h,-1)
                sofa(x+t*1.975,246.303,h,-1,blue if x<160 else leaf,3.162)
            box(x,250.01,h+1.362,6.396,.295,2.724,walnut,2)
            screenbank(x,250.302,h+1.741,4.536,1,1)
            sign(x,249.817,h+2.347,6.358,.603,'発売・払戻','TICKETS',(0,-1),forest if x>165 else ocean,True)
    section('04 Public stand | 3F west threshold',180)
    # Constant-height suspended bridge above the existing changing grade.
    box(261.30,240.768,13.505,11.466,6.139,.177,shell,2)
    for v in (238.422,243.112):
        box(261.3,v,13.34,11.442,.381,.157,black)
        box(261.3,v,13.245,11.099,.19,.041,lit)
