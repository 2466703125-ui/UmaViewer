"""Fitted public interiors. Executed by HanshinBlender after the podium is built.
Coordinates are U (west), N (landside), Y (elevation), all in metres.
"""
def build_interiors():
    ivory=(0xe9e2ce,0);bronze=(0x8e714b,3);charcoal=(0x243336,7)
    oak=(0xbf905f,10);ash=(0x895e3f,10);navy=(0x234459,2);pine=(0x23574d,2)
    velvet=(0x803e3b,2);wine=(0x773531,0);porcelain=(0xd5c9b1,1)
    cream=(0xffdb98,9);screen=(0x163545,7);melon=(0x88bb92,9)
    heights=[8.308,14.790,20.320,25.850]
    def canopy(x,n,h,w,d,panels=True):
        # Dropped soffit. Closely spaced blade lights align with the joints.
        box(x,n,h,w,d,.19,(0xd3cdbc,7))
        for j in range(1,ceil(w/2.25)):
            u=x-w*.5+j*2.25
            if u<x+w*.5:box(u,n,h-.105,.022,d-.02,.024,rim)
        for cross in (-.28,.28):
            m=n+d*cross
            box(x,m,h-.143,w-.064,.34,.095,dark)
            for i in range(int(w//3)):
                a=x-w/2+1.5+3*i
                box(a,m,h-.2,2.76,.21,.041,lit)
        if panels:
            for j in range(9):
                box(x,n+(j-4)*.135,h-.171,w-.072,.073,.151,oak if j%3 else ash)
    def pier(x,n,h,H,level,color,number):
        box(x,n,h+H/2,.80,.80,H-.294,con,2)
        box(x,n,h+.136,.87,.87,.272,dark,2)
        box(x,n,h+1.75,.838,.838,.77,color)
        for side in [-1,1]:
            lettering(str(level)+'F',(x,n+.423*side,h+1.88),(0,side),.62,.34,ivory)
            lettering(number,(x,n+.424*side,h+1.54),(0,side),.58,.17,ivory)
        for y in (1.33,2.197):box(x,n,h+y,.856,.856,.046,brass)
        box(x,n,h+H-.157,1.07,1.07,.294,charcoal)
    def screenbank(x,n,h,w,face=-1,style=0):
        # Housings, shallow sun hood, status lights and independent display rows.
        box(x,n,h,w,.171,w*.605,dark,2)
        box(x,n+.093*face,h,w-.111,.023,w*.553,screen)
        box(x,n+.126*face,h+w*.299,w+.065,.18,.041,rim)
        if style==0:
            for j in range(5):
                y=h+(.123-j*.071)*w
                box(x-.368*w,n+.11*face,y,.103*w,.013,.056*w,[cream,melon,ivory,velvet,teal][j])
                for m in range(4):
                    box(x+(-.238+m*.17)*w,n+.112*face,y,w*(.07+((m+2*j)%4)*.016),.013,.015*w,lit if m<2 else cream)
            for j in range(3):box(x+(-.31+.316*j)*w,n+.113*face,h+.208*w,w*.26,.014,w*.034,jade if j==1 else light)
        else:
            def point(k):
                t=k*2*pi/26
                return (x+.368*w*cos(t),n+face*.122,h+.138*w*sin(t))
            # One continuous watertight ring with shared mitered corners.
            outer=[point(j) for j in range(26)]
            inner=[(x+.966*(p[0]-x),p[1],h+.948*(p[2]-h)) for p in outer]
            pts=outer+inner
            pts=pts+[(px,py-.021*face,pz) for px,py,pz in pts]
            strips=[]
            for a in range(26):
                b=(a+1)%26
                strips.extend([(a,b,b+26,a+26),(a+52,a+78,b+78,b+52),
                               (b,a,a+52,b+52),(a+26,b+26,b+78,a+78)])
            if face>0:strips=[tuple(reversed(f)) for f in strips]
            mesh([T(p) for p in pts],strips,melon)
            lettering("HANSHIN",(x,n+face*.125,h),(0,face),w*.46,.115*w,ivory)
        box(x+.411*w,n+.095*face,h-.289*w,.068,.022,.015,melon)
    def stool(x,n,h,c):
        tube((x,n,h),(x,n,h+.052),.465,dark,2,12)
        tube((x,n,h+.037),(x,n,h+.505),.095,steel,2)
        tube((x,n,h+.46),(x,n,h+.558),.485,c,2,12)
    def sofa(x,n,h,face,c,w=2.35):
        box(x,n,h+.155,w-.17,.70,.31,dark,2)
        box(x,n,h+.365,w,.82,.19,c,2)
        box(x,n-.362*face,h+.72,w-.009,.16,.69,c,2)
        for j in range(3):
            u=x+w*(j-1)/3
            box(u,n+.053*face,h+.485,w/3-.021,.655,.108,c,2)
            box(u,n-.257*face,h+.772,w/3-.024,.151,.467,c,2)
        for k in (-1,1):
            box(x+k*(w*.5-.053),n,h+.576,.113,.835,.354,ash,2)
    def table(x,n,h,w=1.86):
        for s in (-1,1):
            box(x+s*w*.31,n,h+.392,.093,.53,.632,rim,2)
            box(x+s*w*.31,n,h+.039,.213,.67,.078,dark,2)
        box(x,n,h+.735,w,.823,.09,oak,2)
        box(x,n,h+.793,w-.07,.76,.031,ivory,2)
        box(x+w*.27,n,h+.904,.154,.125,.189,teak)
        box(x+w*.27,n,h+1.009,.127,.011,.062,ivory)
    def kiosk(x,n,h,face):
        box(x,n,h+.585,.86,.726,1.17,(0x536568,3),2)
        box(x,n,h+1.375,.84,.612,.695,ivory,2)
        box(x,n+face*.321,h+1.39,.71,.045,.494,screen)
        for i in range(4):
            for j in range(3):
                box(x+(i-1.5)*.154,n+face*.346,h+1.24+j*.124,.138,.009,.101,[teal,ivory,melon,jade][(j+2*i)%4])
        box(x,n+face*.395,h+1.03,.847,.238,.088,dark,2)
        box(x,n+face*.368,h+.792,.39,.032,.066,brass)
        box(x,n+face*.37,h+.65,.62,.036,.156,ink)
        box(x,n,h+1.738,.852,.62,.04,teal)
    def pendant(x,n,top,y):
        tube((x,n,y+.135),(x,n,top),.023,dark)
        tube((x,n,y),(x,n,y+.205),.38,bronze,0,12)
        tube((x,n,y-.027),(x,n,y+.001),.315,cream,0,12)
    section('04 Public stand | media street')
    # 1F. Recesses in the existing pair of portals leave the stair mouths clear.
    for x in (161.2,175.9):
        for n in (252.9,257.15):
            box(x,n,4.386,10.85,.244,.275,dark)
            box(x,n,4.227,10.59,.196,.059,lit)
            for k in (-1,1):tube((x+k*4.97,n,4.5),(x+k*4.97,n,4.95),.058,rim)
    for x in (164.91,175.16):
        box(x,256.44,1.984,4.04,.72,3.952,charcoal,2)
        for k in (-1,1):
            box(x+k*1.93,256.44,2.16,.23,.83,4.32,oak,2)
            screenbank(x+k*.902,256.905,2.299,1.715,1,k==1)
            screenbank(x+k*.902,255.975,2.299,1.715,-1)
        box(x,256.44,1.086,3.91,1.19,.089,steel,2)
        box(x,256.44,3.372,3.799,.798,.473,teal)
        lettering("MEDIA STREET",(x,256.85,3.37),(0,1),3.42,.286,ivory)
    for x in (161.0,176.0):
        for k in (-1,1):tube((x+k*2.63,254.52,4.18),(x+k*2.63,254.52,4.937),.052,steel)
        sign(x,254.52,3.772,6.82,.937,"メディアストリート" if x<170 else "中央コンコース","1F   /   MEDIA STREET" if x<170 else "1F   /   TRACKSIDE")
        sign(x,254.31,3.772,6.82,.937,"パドック    正門","PADDOCK   /   MAIN GATE",(0,-1))
    for x in (157.32,158.12,180.83,181.70):
        box(x,254.04,.01,.042,8.09,.018,yellow)
    # 2F public services open into a room behind the reconstructed rear bay.
    section('04 Public stand | main gate hall')
    deck(169.68,182.17,244.43,258.555,5.55,porcelain,.277)
    for a,b in ((169.685,174.30),(177.55,182.165)):
        box((a+b)/2,244.55,7.295,b-a,.227,3.51,con,2)
    for a in (174.343,177.507):
        box(a,244.55,6.827,.144,.302,2.554,teak,2)
    box(175.925,244.55,8.528,3.25,.229,.952,con,2)
    sign(175.925,244.349,8.436,3.621,.601,'正門','MAIN GATE',(0,-1),ink,True)
    for x in (169.77,182.06):
        box(x,251.313,7.295,.191,13.299,3.51,con,2)
        for j in range(14):
            box(x+(1 if x<180 else -1)*.13,244.96+j*.96,6.124,.112,.942,1.127,oak,2)
    for x in (171.02,180.83):
        box(x,258.265,7.218,2.686,.449,3.35,charcoal,2)
        for k in range(10):
            box(x+(k-4.5)*.248,258.516,7.162,.083,.10,3.241,oak)
    canopy(175.915,251.21,8.792,12.05,13.31,False)
    for x in (171.48,180.34):
        for j in range(4):kiosk(x+(j-1.5)*.953,245.58,5.55,1)
    sign(175.915,244.756,8.416,3.556,.59,"東西ウイング","WINGS",(0,1),ink,True)
    for n in (249.68,252.66,255.64):
        sofa(180.29,n,5.55,1 if n<252 else -1,navy,2.62)
    box(171.405,252.35,6.04,1.055,5.25,.98,oak,2)
    box(171.405,252.35,6.596,1.23,5.41,.14,ivory,2)
    for j in range(4):
        n=250.55+1.19*j
        box(171.33,n,6.879,.195,.542,.429,dark,2)
        box(171.43,n,6.91,.017,.49,.32,glass)
        pendant(171.32,n,8.695,7.947)
    sign(175.925,258.641,8.411,7.15,.78,'ご案内    /    2F','INFORMATION    /    SERVICES',col=ink)
    for x in (171.39,180.46):lettering('2F',(x,258.619,7.392),(0,1),1.73,.844,lit)
    for j in range(3):
        for x in (179.7,186.35,193.0,200.1,207.2,214.3):
            n=267.16+j*4.48
            table(x,n,5.55)
            for side in (-1,1):
                for k in (-1,1):stool(x+.59*k,n+.909*side,5.55,navy if j%2 else pine)
    # Preserve the lower apron behind the native panel and return the
    # dropped ceiling over the newly framed opening.
    box(173.992,255.368,4.798,8.277,.31,1.096,con,2)
    box(177.63,248.923,4.89,.33,13.001,1.067,con,2)
    box(173.99,255.379,8.63,8.292,.318,.69,con,2)
    for u in (172.35,179.47):
        box(u,255.539,6.946,.185,.396,2.79,teak,2)
    # 3F link over the central gate. Edge balustrades sit on slab edges.
    section('04 Public stand | cross hall')
    deck(157.05,182.05,235.56,254.962,9.260,porcelain,.289)
    for n in [235.619,254.9]:guard((157.05,n,9.26),(182.05,n,9.26))
    for u in (161.957,177.116):
        box(u,236.719,11.542,.394,2.237,4.598,con,2)
        box(u,242.367,11.545,.46,.744,4.606,con,2)
        box(u,239.915,13.147,.49,4.271,1.203,con,2)
        box(u,239.915,12.483,.545,4.364,.164,navy,2)
        box(u,239.915,12.388,.48,3.676,.035,lit)
        for n in (237.797,242.015):
            box(u,n,10.861,.483,.137,3.205,teak,2)
    # Solid blades on both sides of each stairwell. Handrails and landing
    # plates are independent. Two mirrored cores keep both wings connected.
    for west,x in [(False,122.05),(True,232.05)]:
        section('04 Public stand | '+('west' if west else 'east')+' return stairs')
        floors=heights[:] if west else [9.260]+heights[1:]
        for j,(h,H) in enumerate(zip(floors,floors[1:])):
            m=(h+H)*.5
            t=19 if H-h>6 else 17
            flight((x+1.25,244,h),(x+1.25,250.48,m),2.49,t)
            flight((x+3.75,250.48,m),(x+3.75,244,H),2.49,t)
            deck(x+.012,x+4.988,250.48,252.991,m,tile,.316)
            for k in (0,1):
                u=x+k*5+(.096 if k else -.096)
                box(u,248.54,m,.191,8.963,H-h,con,2)
                for n in (245.45,248.48,251.49):
                    for s in (-1,1):
                        hh=h+.718+(n-244)*.405
                        if s<0:hh=H+.718-(n-244)*.405
                        if k==(1 if s<0 else 0):
                            box(u+(.121 if k==0 else -.121),n,hh,.063,.386,.155,lit)
            box(x+2.5,253.122,m,5.395,.201,H-h,con,2)
            box(x+2.5,252.979,m+1.643,4.91,.108,1.47,pine if west else navy,2)
            lettering(str(j+3)+'F    /    '+str(j+4)+'F',(x+2.5,252.922,m+1.708),(0,-1),3.78,.576,lit)
            box(x+2.5,252.911,m+2.564,4.668,.234,.105,brass)
            box(x+2.5,252.834,m+2.503,4.118,.12,.037,cream)
        for u in [x-.098,x+5.098]:
            box(u,248.54,heights[-1]+1.27,.19,8.963,2.54,con,2)
        box(x+2.5,253.122,heights[-1]+1.27,5.395,.201,2.54,con,2)
        guard((x+.088,244.052,heights[-1]),(x+2.465,244.052,heights[-1]))
        guard((x+2.465,244.052,heights[-1]),(x+2.465,250.48,heights[-1]))
        guard((x+2.465,250.48,heights[-1]),(x+4.932,250.48,heights[-1]))
        for j,h in enumerate(floors):
            box(x+2.5,244.23,h+2.9,5.37,.29,.817,dark,2)
            sign(x+2.5,244.019,h+2.922,5.18,.73,str(j+3)+'F   階段','WEST   /   STAIRS' if west else 'EAST   /   STAIRS',(0,-1),col=jade if west else navy)
            if j>0:
                for k in [.124,4.882]:
                    box(x+k,244.26,h+2.124,.175,.237,.13,cream)
                    box(x+(.054 if k<1 else 4.946),244.26,h+2.124,.142,.265,.166,rim)
    # Level-specific retail, seating and public wayfinding.
    def service(x,n,h,title,subtitle,color):
        box(x,n+1.74,h+1.638,7.8,.287,3.28,charcoal,2)
        for k in (-1,1):
            box(x+k*3.77,n+.762,h+1.648,.243,2.25,3.295,ash,2)
            box(x+k*3.55,n-.246,h+1.613,.611,.145,3.224,ink,2)
            for j in range(5):
                box(x+k*(3.32+j*.112),n-.342,h+1.604,.073,.18,3.208,oak,2)
        box(x,n+.742,h+3.361,8.097,2.61,.256,ash,2)
        box(x,n-.342,h+1.015,6.491,.78,.108,porcelain,2)
        box(x,n-.28,h+.483,6.314,.584,.965,color,2)
        for j in range(45):
            box(x+(j-22)*.137,n-.589,h+.506,.073,.043,.866,oak)
        for u in [-2.21,0,2.21]:
            for j in range(2):
                box(x+u,n+1.438,h+1.014+j*.544,1.924,.317,.054,steel)
                for q in range(6):
                    xx=x+u+(q-2.5)*.257
                    tube((xx,n+1.38,h+1.041+j*.544),(xx,n+1.38,h+1.18+j*.544),.147,ivory if q%2 else jade,0,7)
            box(x+u,n+1.59,h+2.351,1.31,.145,.769,rim)
            screenbank(x+u,n+1.476,h+2.351,1.976,-1)
            pendant(x+u,n-.212,h+3.26,h+2.279)
        for u in (-2.45,2.45):
            box(x+u,n-.36,h+1.275,.381,.246,.412,dark,2)
            box(x+u,n-.493,h+1.312,.338,.034,.216,glass)
        sign(x,n-.62,h+3.286,8.19,.91,title,subtitle,(0,-1),color)
    def room(x,n,h,w,colour):
        for k in (-1,1):
            box(x+k*w/2,n,h+1.46,.174,7.392,2.92,con,2)
            box(x+k*w/2,n,h+2.93,.198,7.407,.095,bronze,2)
            for j in range(7):
                box(x+k*(w/2-.102),n-2.98+j*.943,h+.663,.093,.889,1.314,oak)
        box(x,n+3.53,h+1.46,w-.174,.215,2.92,colour,2)
        screenbank(x,n+3.318,h+1.803,3.164,-1)
        canopy(x,n,h+3.149,w,7.42,False)
        for k in (-1,1):
            sofa(x+k*1.709,n-1.723,h,1,colour,2.44)
            table(x+k*1.709,n-.468,h,2.16)
            sofa(x+k*1.709,n+.908,h,-1,colour,2.44)
    def reserved(x,n,h,c):
        nonlocal seat_number
        seat_number+=1
        box(x,n,h+.733,.97,.591,.055,oak,2)
        for side in (-1,1):
            box(x+side*.439,n,h+.366,.052,.51,.732,rim,2)
            box(x+side*.434,n+.084,h+.735,.048,.707,.318,c,2)
        box(x,n+.024,h+.946,.47,.11,.349,dark,2)
        box(x,n+.012,h+.772,.236,.095,.071,rim,2)
        box(x,n+.082,h+.964,.409,.013,.272,screen)
        for i in range(3):
            box(x-.115+i*.114,n+.091,h+1.03,.092,.008,.041,teal if i else melon)
            box(x-.117+i*.112,n+.092,h+.947,.078,.009,.016,ivory)
        box(x,n+.195,h+.774,.293,.14,.033,rim)
        for idx in range(4):box(x+(idx-1.5)*.066,n+.203,h+.794,.052,.078,.012,ink)
        box(x-.376,n+.191,h+.769,.088,.099,.017,ink)
        # Fixed padded seat. Rounded cushion, a raked curved back and a
        # separate dark rear shell. All solids are the visible surfaces.
        def padded(u,v,width,depth,base,top,lean,colour):
            points=[]
            radius=min(.087,depth*.413)
            for i,(sx,sy) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]):
                for j in range(4):
                    a=(i+j/3)*pi/2
                    points.append((sx*(width/2-radius)+radius*cos(a),sy*(depth/2-radius)+radius*sin(a)))
            def ring(y,scale):
                return [T((u+dx*scale,v+dv*scale+lean*(y-base)/(top-base),y)) for dx,dv in points]
            a=ring(base,.926);b=ring(base+.024,1);c1=ring(top-.024,1);d=ring(top,.925)
            sides=[(q+i,q+(i+1)%16,q+(i+1)%16+16,q+i+16)
                   for q in (0,16,32) for i in range(16)]
            mesh(a+b+c1+d,sides+[tuple(range(15,-1,-1)),tuple(range(48,64))],colour,2)
        box(x,n+.91,h+.218,.267,.312,.436,rim,2)
        box(x,n+.901,h+.052,.374,.406,.102,dark,2)
        padded(x,n+.88,.616,.581,h+.401,h+.563,0,c)
        padded(x,n+1.137,.596,.137,h+.478,h+1.165,.091,c)
        padded(x,n+1.203,.554,.062,h+.514,h+1.126,.091,dark)
        # Rear insert, rail and brushed seat number tag.
        box(x,n+1.304,h+1.009,.173,.036,.084,brass)
        lettering(str(seat_number).zfill(3),(x,n+1.324,h+1.008),(0,1),.138,.054,ink)
        for s in (-1,1):
            box(x+s*.29,n+.949,h+.57,.046,.061,.303,rim,2)
            box(x+s*.29,n+.848,h+.721,.057,.344,.046,teak,2)
    for lev,z in enumerate(heights,3):
        seat_number=0
        section('04 Public stand | '+str(lev)+'F concourse',164)
        for i in range(12):
            x=106.05+i*13
            h=z if lev!=3 else (8.308 if x>217 else 9.26)
            soffit=13.55 if lev==3 else h+4.193
            canopy(x,240.74,soffit,12.987,6.43)
            for a in (-5.55,5.55):
                for b in (-2.838,2.838):
                    box(x+a,240.74+b,(soffit+heights[lev-2]-.2)*.5 if lev<6 else 31.35,
                        .071,.071,(heights[lev-2]-.2-soffit) if lev<6 else 2.772,rim)
            if i in (1,3,6,8,10) and lev!=3:
                pier(x+(1.1 if i==1 else 4.71),243.284,h,4.105,lev,navy if x<165 else pine,str(i+8).zfill(2))
            elif lev==3 and i in (1,3,6,10):
                pier(x+(1.1 if i==1 else 4.71),243.284,h,soffit-h-.093,lev,navy if x<165 else pine,str(i+8).zfill(2))
            if i in (0,4,7,10):
                arr={3:('グルメストリート','GOURMET STREET'),4:('指定席    A   /   B','RESERVED SEATS'),5:('指定席フロア','RESERVED SEATS'),6:('グループルーム','GROUP ROOMS')}
                txt,sub=arr[lev]
                yy=h+3.011
                for t in (-1,1):
                    tube((x,240.74+t*2.18,yy+.41),(x,240.74+t*2.18,soffit-.07),.057,steel)
                    sign(x+t*.094,240.74,yy,5.1,.94,txt,str(lev)+'F   /   '+sub,(t,0),navy if x<170 else jade,solid=True)
        for u in [102.68,108.25,149.9,154.79,186.36,191.19,247.86,252.98]:
            if lev==3 and u>210:continue
            h=z if lev!=3 else 9.26
            sofa(u,236.12,h,1,pine if u>175 else navy,3.177)
        # Interrupted edge bands at the long concourse and rear viewing windows.
        for x,w,H in ([(153.5,107.0,9.26),(237.05,39.9,8.308)] if lev==3 else [(178,155.85,z)]):
            for n in (237.833,243.46):
                box(x,n,H+.006,w,.112,.011,bronze)
                box(x,n-.124,H+.006,w,.076,.011,jade if lev%2 else navy)
        if lev==3:
            for j,(txt,sub) in enumerate([('うどん','UDON'),('珈琲','COFFEE'),('カレー','CURRY'),('お食事','DINING')]):
                x=135+9*j if j<2 else 170.8+9*j
                service(x,246.87,9.26,txt,sub,[navy,wine,jade,ink][j])
                for k in (-1,1):
                    table(x+1.734*k,252.64,9.26,2.05)
                    for m in (-1,1):stool(x+1.734*k+m*.56,251.807,9.26,velvet)
            service(245.42,247.72,8.308,'お弁当','BENTO',wine)
            service(221.43,247.44,8.308,'カフェ','CAFE',pine)
            for x in (111.67,117.76,200.42):
                screenbank(x,254.31,11.412,2.47,-1,1)
                box(x,254.527,10.793,2.587,.281,3.066,teak,2)
        if lev==4:
            for x in (132,140.24,148.48,187,195.24,203.48,211.72,219.96):
                room(x,248.89,z,7.88,pine if x>162 else navy)
            for x in (108.2,116.4,167,176.1,245.85):
                for i in range(6):
                    for n in (246.1,248.52,250.94):reserved(x+(i-2.5)*1.12,n,z,navy if x<161 else pine)
        if lev==5:
            for x in (107.8,116.53,132,140.7,149.4,158.1):
                for i in range(6):
                    for n in (246.1,248.52,250.94):reserved(x+(i-2.5)*1.19,n,z,velvet)
            for x in (189.25,199.07,208.89,218.71,246.19):
                room(x,248.89,z,9.5,velvet)
            for x in (166.95,175.33):
                service(x,247.12,z,'ご案内','INFORMATION',ink)
        if lev==6:
            for idx,x in enumerate([106.1,115.95,133.18,143.03,152.88,162.73,172.58,182.43,192.28]):
                room(x,248.89,z,9.64,navy if idx%2 else velvet)
                kiosk(x-3.95,251.479,z,-1)
                lettering('6'+str(idx+1).zfill(2),(x-4.81,245.173,z+1.6),(0,-1),.169,.245,lit)
            for x in (208.74,220.05,245.6):
                for n in [246.77,251.76]:
                    for s in (-1,1):sofa(x+s*2.33,n,z,-1,velvet,3.28)
                    table(x,n-1.36,z,2.11)
    # 1F and 2F amenities, physical counters and dispensers.
    section('04 Public stand | perimeter services')
    for x in (189.08,197.43,205.78,214.13):
        service(x,274,0,'フードコート','FOOD COURT',navy)
    for x in (177.75,185.74,193.73,209.7,217.69):
        for i in [-1,1]:
            table(x+i*1.62,268.94,0)
            for k in (-1,1):
                for s in (-1,1):stool(x+i*1.62+k*.49,268.94+s*.865,0,pine)
    for x in (169.74,174.36,177.8):
        for n in (269.24,274.27):
            screenbank(x,n,2.902,2.41,1,1)
            screenbank(x,n-.25,2.902,2.41,-1)
            for s in (-1,1):tube((x+s*.844,n-.127,4.83),(x+s*.844,n-.127,5.26),.052,rim)
            box(x,n-.127,3.401,2.53,.104,2.96,charcoal,2)
    build_wings(sofa,table,stool,kiosk,screenbank,pendant,service)
