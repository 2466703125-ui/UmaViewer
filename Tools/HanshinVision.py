"""Outdoor extension for the existing HanshinBlender metre-space builder.
Dimensions of the active LED are published. The door, truss and planting
details are interpretations fitted to the meshes in this viewer.
"""
def vision_screen():
    global frame
    def board(s,t,h):
        return world(139.24280+.92323*s+.384252*t,45.59295-.384252*s+.92323*t,h)
    def begin(name,limit=0):
        global frame
        section('04 Vision | '+name,limit)
        frame=board
    graphite=(0x202933,3);al=(0x788585,3)
    begin('display returns')
    # Housing perimeter is 52.90 x 12.288. Active LEDs are a Unity submesh.
    y=7.95505
    for signum in [-1,1]:
        box(24.82*signum,.039,y,3.24,.13,12.277,graphite)
        box(0,.039,y+signum*5.873,46.4,.128,.554,graphite)
        box(0,.171,y+signum*5.67,46.68,.173,.14,dark)
        box(signum*23.26,.164,y,.121,.16,11.23,dark)
        for j in range(7):
            box(signum*24.83,.12,y+(j-3)*1.724,2.94,.148,1.681,(0x35424b,3))
        box(signum*26.266,.16,y,.052,.166,12.13,al)
    # The native rear wall reaches 14.611 m. Add ledges above the service walk.
    for h in [3.23,8.75,14.62]:
        box(-2,-3.16,h,66.62,1.48,.215,al,2,graphite)
        box(-2,-3.899,h+.072,66.548,.102,.267,steel)
        for z in [.56,1.08]:tube((-35.27,-3.84,h+z),(31.27,-3.84,h+z),.062,steel,0,6)
        for j in range(35):
            x=-35.22+j*66.44/34
            tube((x,-3.84,h+.05),(x,-3.84,h+1.1),.062,steel,0,6)
            if not j%2:
                beam((x,-2.445,h-.77),(x,-3.73,h-.09),.123,.124,dark)
    for j in range(14):
        x=-34.5+j*4.93
        box(x,-2.68,7.07,.18,.38,15.09,al,2)
        box(x,-2.9,7.07,.35,.08,15.053,steel,2)
    # Vented equipment with deep door reveals, kickplates and a gravel plinth.
    for j,x in enumerate([-28,-12,4,20]):
        box(x,-3.13,-.44,4.15,1.34,.86,con,2)
        box(x,-3.128,1.10,3.894,1.17,2.262,(0x7a8b89,3),2)
        box(x,-3.135,2.266,4.108,1.31,.102,steel,2)
        for k in [-1,0,1]:
            q=x+1.27*k
            box(q,-3.737,1.145,1.228,.071,2.086,(0xa1aeaa,3),2)
            box(q-.424,-3.829,1.08,.04,.14,.248,graphite,2)
            box(q,-3.777,1.666,.922,.043,.681,graphite)
            for r in range(9):box(q,-3.829,1.368+r*.074,.93,.075,.037,al)
        lettering('TV  /  E-%02d'%(j+1),(x,-3.778,.63),(0,-1),1.02,.152,ink)
    begin('LED cooling fins and head plates',157)
    for s in [-1,1]:
        for k in range(7):
            z=y+(k-3)*1.724
            for r in range(15):
                box(24.83*s,.232,z+(r-7)*.098,2.64,.132,.04,graphite)
            for a in [-1,1]:
                for b in [-1,1]:tube((s*24.83+1.371*a,.19,z+b*.712),(s*24.83+1.371*a,.232,z+b*.712),.063,al,0,6)
        for k in range(30):
            x=(k-14.5)*1.54
            box(x,.107,y+s*5.886,1.501,.061,.2,(0x263642,3))
    begin('service grating',115)
    for h in [3.23,8.75,14.62]:
        for j in range(114):
            x=-34.98+j*.584
            box(x,-3.18,h+.124,.029,1.38,.035,dark)
        for x in [-30,-20,-10,0,10,20,30]:
            box(x,-3.13,h-.145,1.29,.281,.098,dark)
            box(x,-3.13,h-.208,1.19,.21,.056,lit)
            tube((x,-3.13,h-.163),(x,-2.49,h-.163),.05,dark)
    # Safety cage around the original rear ladder.
    for x in [-19.573,19.573]:
        for s in [-1,1]:tube((x+s*.25,-2.76,3.35),(x+s*.25,-2.76,15.67),.059,steel)
        for k in range(38):tube((x-.25,-2.76,3.35+.295*k),(x+.25,-2.76,3.35+.295*k),.041,al,0,6)
        for k in range(11):
            pts=[(x+.46*cos(a*pi/10),-2.491-.961*sin(a*pi/10),5.08+k*.934) for a in range(11)]
            for m,(a,b) in enumerate(zip(pts,pts[1:])):tube(a,b,.042+.008*(m%2),al,0,6)
    for j in range(13):
        x=-32.035+j*4.93
        for h in [3.23,8.75]:
            r=1 if j%2 else -1
            beam((x-r*2.46,-2.72,h+.1),(x+r*2.46,-2.72,h+5.46),.098+.009*(j%2),.149,dark)
            for k in range(4):box(x,-2.588,h+2.03+.38*k,3.87,.206,.161,(0x617371,3))
    begin('pedestals and conduit',0)
    # Bolt-on feet, conduit drops, depth of the handrail and warning strips.
    for j in range(14):
        x=-34.50+j*4.93
        box(x,-2.788,-.657,.76,.614,.732,(0x9ca097,7),2)
        box(x,-2.815,-.287,.66,.50,.046,dark,2)
        for k in [-1,1]:tube((x+.234*k,-2.963,-.28),(x+.234*k,-2.963,-.205),.073,steel,0,6)
    for j in range(4):
        x=-28+j*16
        for s in [-1,1]:
            for m in range(3):
                u=x+s*(1.378+m*.126)
                tube((u,-3.04,2.286),(u,-3.04,3.171),.079,al)
            box(x+1.5*s,-3.044,2.748,.426,.107,.044,steel)
            box(x+.415*s,-3.812,.356,.644,.068,.177,yellow)
            for k in range(4):
                beam((x+.415*s-.299+k*.139,-3.85,.274),(x+.415*s-.188+k*.139,-3.85,.43),.016,.054,ink)
    # Two channels of high-contrast wayfinding integrated into the unlit wings.
    begin('main return signage',610)
    for s in [-1,1]:
        box(29.39*s,.104,7.936,5.36,.299,11.781,(0x0b3437,0))
        for h in [2.265,13.61]:box(29.39*s,.277,h,5.35,.064,.095,brass)
        for i,name in enumerate('阪神競馬場'):
            lettering(name,(29.39*s,.265,12.12-i*1.969),(0,1),1.78,1.63,light)
        lettering('HANSHIN',(29.39*s,.266,2.935),(0,1),4.12,.505,brass)


def vision_rear():
    # Same 24 bay axes and open portals as HanshinArchitecture.Rear.
    w=314.7/24
    ceramic=(0xb0a594,24);terra=(0x976b50,24);green=(0x145347,3)
    section('04 Vision | rear arcade')
    for k in range(25):
        u=12+k*w
        if 11<=k<=19:continue
        # Piers sit on the public paving and touch the native rear columns.
        post=.97 if k in (0,1,5,9,20,23,24) else .68
        # The service bay has a flush plinth. Keep the original shallow
        # pier and clear width along the diagonal approach at grade.
        foot=4.35 if k==7 else -.002
        box(u,258.748,(32.848+foot)*.5,post,.64,32.848-foot,ceramic,2)
        box(u,259.027,18.68,post*.69,.216,27.64,terra)
        if k!=7:
            box(u,258.812,.321,post+.177,.811,.643,dark,2)
            tube((u,259.203,.039),(u,259.203,4.43),.132,steel,2)
            beam((u,259.203,4.41),(u,258.64,4.79),.131,.143,steel,2)
            for z in [.762,2.37,3.91]:tube((u,259.204,z-.059),(u,259.204,z+.059),.17,rim,2)
        for j in range(1,6):
            h=j*5.55
            box(u,258.88,h-.11,post+.168,.785,.323,steel)
            beam((u,259.062,h+1.9),(u,260.58,h+.035),.119,.141,steel)
    # Shorter rain hoods, sill baffles and projecting ceramic returns.
    for k in range(24):
        u=12+(k+.5)*w
        clear=k<10 or k>=20
        for j in range(1,6):
            if not clear and j<5:continue
            h=j*5.55
            box(u,258.778,h+.738,w-.89,.514,.526,ceramic)
            box(u,259.017,h+.469,w-.85,.136,.119,green)
            box(u,259.574,h-.04,w-.13,1.92,.112,steel)
            box(u,260.523,h-.117,w-.196,.14,.3,green)
            box(u,260.607,h-.13,w-.231,.036,.034,brass)
            for dx in [-.33,0,.33]:
                beam((u+w*dx,258.61,h-.474),(u+w*dx,260.553,h-.154),.123,.124,rim)
            if clear:
                for m in range(1,7):
                    x=u+(m-3.5)*((w-.54)/7)
                    box(x,258.831,h+2.938,.089,.498,3.716,steel)
                for m in [-1,1]:
                    box(u+m*3.27,258.72,h+4.377,5.821,.295,.568,(0x395251 if (j+k)%3 else 0x334443,3))
        if not clear:continue
        entrance=k in [0,23]
        # The through doors remain open. All other doors are service leaves
        # matching the existing closed bay walls. No new blocker across entries.
        if entrance:
            for x in [u-5.19,u+5.19]:
                column(x,262.26,0,4.23,.524,green)
                beam((x,262.26,3.21),(x,263.83,4.25),.149,.206,steel,2)
                beam((x,262.26,3.21),(x,260.43,4.25),.162,.206,steel,2)
            box(u,261.207,4.328,12.64,5.49,.243,(0x84928e,3),2)
            for i in range(7):
                x=u+(i-3)*1.92
                box(x,261.204,4.189,1.885,5.299,.044,(0xb89a74,10))
                box(x,261.193,4.135,.088,3.85,.076,lit)
            sign(u,264,4.279,12.79,1.045,'東 入 口' if k==0 else '西 入 口',
                'EAST    /    GRANDSTAND' if k==0 else 'WEST    /    GRANDSTAND',solid=True)
            for s in [-1,1]:
                box(u+s*3.97,264.874,.009,.28,11.956,.018,yellow)
                for j in range(6):box(u+s*3.97,269.23+j*.238,.023,.317,.073,.015,brass)
        elif k==6:
            # Shoulder of the transom laps the left pier. The two louvre
            # frames return into the service wall at n=258.43.
            box(u,258.658,3.929,w-.524,.195,.635,terra,2)
            for s in [-1,1]:
                box(u+3.93*s,258.476,3.333,3.954,.241,.908,dark,2)
                for i in range(6):
                    box(u+3.93*s,258.611,3.014+.081*i,3.72,.208,.044,steel)
        else:
            box(u,258.658,3.929,w-1.117,.195,.635,terra)
            for sg in [-1,1]:
                x=u+sg*4.05
                box(x,258.567,1.888,3.723,.277,2.351,dark,2)
                box(x,258.723,1.916,3.53,.063,2.102,glass,2)
                box(x,258.778,.721,3.89,.451,.108,con,2)
                box(x,258.77,2.508,3.573,.052,.055,steel)
                for sx in [-1,1]:
                    box(x+sx*.62,258.762,1.874,.045,.061,2.152,steel)
                box(x,258.91,3.216,3.966,1.42,.112,green,2)
                box(x,259.343,3.146,2.96,.091,.046,lit)
                for m in [-1,1]:
                    beam((x+m*1.753,258.545,3.88),(x+m*1.753,259.52,3.226),.055,.05,steel)
        # Roof maintenance penthouse screens interrupt the long skyline.
        if k in [1,6,9,20,22]:
            box(u,256.87,34.28,w-1.442,3.494,1.997,(0x74746b,3))
            box(u,256.89,35.348,w-1.195,3.69,.191,con)
            for m in range(6):box(u,258.694,33.73+.226*m,w-2.17,.172,.128,dark)
    box(169.35,259.031,33.227,315.95,.364,.563,green)
    box(169.35,259.225,33.044,315.744,.067,.063,brass)
    for u in [76.6,287.47]:
        box(u,259.659,30.984,40.85,1.273,3.909,(0x0f403d,3))
        for sx in [-1,1]:box(u+sx*20,259.031,30.986,.35,1.19,3.856,green)
        lettering('阪 神 競 馬 場',(u,260.314,31.469),(0,1),35.38,2.105,lit)
        lettering('H A N S H I N     R A C E C O U R S E',(u,260.315,29.747),(0,1),32.86,.642,light)
    section('04 Vision | arcade fittings',153)
    for k in list(range(1,10))+list(range(20,23)):
        if k==6:continue
        u=12+(k+.5)*w
        for q in [-1,1]:
            box(u+.29*q,258.585,1.378,.031,.225,.63,steel)
            for h in [1.079,1.676]:box(u+.29*q,258.58,h,.048,.22,.046,rim)
            x=u+4.05*q
            for j in range(6):
                box(x,258.77,2.567+j*.069,3.403,.073,.032,rim)
            for j in range(3):
                for z in [1.283,1.524,1.765]:
                    box(x+(j-1)*1.194,258.757,z,.944,.018,.037,(0x7b9897,3))
        # Small numbered ticket/spectator information panels break up
        # the repeated service bays without masking the door opening.
        title=['ご案内','スタンド','パドック','指定席'][k%4]
        for s in [1,-1]:
            x=u+4.05*s
            ink2=(0x245251,0) if s<0 else (0x244361,0)
            box(x,258.827,1.812,1.28,.128,1.348,ink2,2)
            box(x,258.9,2.232,1.238,.042,.379,teal if s<0 else dark)
            lettering(title if s<0 else '場内案内',(x,258.93,2.23),(0,1),1.07,.202,lit)
            lettering(('INFORMATION','GRANDSTAND','PADDOCK','RESERVED')[k%4] if s<0 else 'FLOOR    GUIDE',
                      (x,258.908,1.918),(0,1),1.039,.086,light)
            for j in range(4):
                box(x+.378,258.901,1.722-j*.129,.197,.023,.066,brass)
                box(x-.144,258.904,1.722-j*.129,.646-.06*(j%2),.023,.032,light)
        box(u+2.075,258.475,1.69,.691,.134,.241,light,2)
        lettering('S - %02d'%(k+1),(u+2.075,258.55,1.69),(0,1),.516,.119,ink)
        for j in range(7):
            box(u+(j-3)*1.636,258.779,3.921,.037,.05,.621,dark)
        for sg in [-1,1]:
            box(u+sg*2.013,259.371,4.678,3.232,.267,.121,rim)
            box(u+sg*2.013,259.371,4.599,3.075,.21,.045,lit)
            for j in [-1,1]:tube((u+sg*2.013+j*1.28,259.371,4.714),(u+sg*2.013+j*1.28,259.371,5.468),.045,dark)


def race_tree(x,y,z,h,kind):
    # Broad zelkova, columnar deciduous and lower, spreading cherry forms.
    diameter=h*.04
    palettes=[[0x496339,0x668546,0x435e35,0x78974c],
              [0x34533f,0x3e6447,0x5a8550,0x507045],
              [0xc78b95,0xecc5be,0xffe3d4,0xe9bfb7]]
    bark=(0x605143 if kind!=1 else 0x64584b,25)
    tube((x,y,z-.187),(x,y,z+h*.59),diameter,bark,2,9)
    for j in range(4):
        a=j*pi*.5+h
        tube((x+.54*diameter*cos(a),y+.54*diameter*sin(a),z-.094),
             (x,y,z+diameter*1.77),.41*diameter,bark,0,6)
    reach=h*[.255,.139,.322][kind]
    for k in range(12):
        a=k*2.4+h
        fraction=k/11
        r=reach*(.77+.24*cos(3*a))*sqrt(1-fraction)
        top=z+h*(.49+fraction*.471+rng.uniform(-.035,.07))
        if kind==2:top-=.085*h
        tx=x+cos(a)*r;ty=y+sin(a)*r
        start=(x,y,z+min(.58,.31+fraction*.385)*h)
        fork=(x+.52*(tx-x),y+.42*(ty-y),start[2]*.47+top*.53)
        tube(start,fork,diameter*.431,bark,0,6)
        tube(fork,(tx,ty,top),diameter*.201,bark,0,5)
        width=reach*rng.uniform(.436,.765)
        crown(tx,ty,top,width,rng.choice(palettes[kind]))
        if kind==2:
            for j in range(4):
                az=a+j*1.54
                s=width*rng.uniform(.58,.89)
                crown(tx+s*cos(az),ty+s*sin(az),top+width*rng.uniform(-.51,.65),width*.525,rng.choice(palettes[kind]))
        if k%2==0:
            side=(tx-r*.49*sin(a),ty+r*.49*cos(a),top+.052*h)
            tube(fork,side,diameter*.173,bark,0,5)
            crown(*side,width*.65,rng.choice(palettes[kind]))
def vision_groves(grove):
    # The holes are intentional. Measured spurs, original trees, existing
    # structures and any point lacking lateral support are all excluded.
    for index in range(0,len(grove),10):
        patch=grove[index:index+10]
        section('05 Garden | course grove %03d'%index,880,True)
        crowns.clear()
        for i,x,n,h,size in patch:
            form=2 if 677<i<824 and i%12!=1 else (1 if (i//4)%5<2 else 0)
            race_tree(x,n,h,size,form)
        section('05 Garden | trackside twigs %03d'%index,66,True)
        # Sparse outer whorls cast long silhouettes without field-wide cards.
        for tip in crowns[1::6]:leafwork(*tip)

def blossom_tips(patches,seed):
    """Short fruit spurs and flared, five-petal clusters on actual branches."""
    rr=random.Random(seed)
    flowers=[0xdca6ac,0xeecace,0xf2d0ca,0xf9dfda,0xe8b0bc,0xeac6ca]
    for pts,ix,w in patches:
        hub=(pts[0]+pts[-1])*.5
        for j in range(14):
            f=rr.choice(ix)
            end=pts[f[0]].lerp(pts[f[1]],rr.random()).lerp(pts[f[2]],rr.random()*.6)
            ray=(end-hub).normalized()
            right=ray.cross(Z).normalized()
            up=right.cross(ray).normalized()
            tip=end+ray*rr.uniform(.052,.213)
            start=hub.lerp(end,.63)
            # Tapered crossed planes meet at the twig tip.
            mesh([start-right*.009,tip+up*.004,start+right*.009,start-up*.011,tip,start+up*.011],
                 [(0,1,2),(3,4,5)],(0x634735,10))
            for index in range(4):
                a=j+index*2.39996
                d=ray*.46+right*cos(a)+up*sin(a)
                leaf=end.lerp(tip,index/3)
                p=leaf+d*rr.uniform(.042,.09)
                axis=(p-leaf).normalized()
                t=axis.cross(ray).normalized()
                n=axis.cross(t).normalized()
                size=rr.uniform(.035,.07)
                mesh([leaf-t*.005,p,leaf+t*.005],[(0,1,2)],(0x896149,10))
                verts=[p]
                for v in range(10):
                    angle=v*pi/5+a
                    r=size*(1. if v%2==0 else .582)
                    verts.append(p+axis*r*.36+(t*cos(angle)+n*sin(angle))*r)
                mesh(verts,[(0,1+k,1+(k+1)%10) for k in range(10)],(rr.choice(flowers),19))
                if index%2:
                    stem=leaf-d*.018
                    mesh([stem,stem+n*.022+t*.038,stem+t*.133+ray*.029,stem-n*.022+t*.076],
                         [(0,1,2),(0,2,3)],(rr.choice([0x465c30,0x567139,0x80513a]),19))

def vision_courts():
    # Two landscaped promenades and low flower drifts inside the paddock.
    # Keep the long axial strip and all gate openings unobstructed.
    for number,(x,n) in enumerate([(48,285),(47,308),(67,322),(108,290),(106,324),
                                     (142,340),(287,297),(307,300),(325,320),(327,281)]):
        section('05 Garden | court %02d'%number)
        crowns.clear()
        def ellipse(rx,ry):
            return [(x+rx*cos(k*pi/12),n+ry*sin(k*pi/12)) for k in range(24)]
        polygon(ellipse(5.65,2.53),-.048,.366,(0x947667,24),2)
        polygon(ellipse(5.72,2.596),.346,.486,(0xcdc7b7,7),2)
        polygon(ellipse(5.31,2.192),.473,.522,(0x493d2f,6),2)
        for k in [-1,1]:
            race_tree(x+k*2.66,n,.505,rng.uniform(6.2,8.5),2 if number%4==0 else (1 if k==1 else 0))
        tips=crowns.copy()
        for j in range(30):
            a=j*pi/15
            xx=x+4.42*cos(a);nn=n+1.53*sin(a)
            crown(xx,nn,.642,rng.uniform(.462,.674),rng.choice([0x46673b,0x688741,0x5c813e]))
        section('05 Garden | flowering court %02d'%number,61)
        for v in crowns[::2]:leafwork(*v)
        if number%4==0:blossom_tips(tips,213+number)
        for j in range(245):
            a=rng.uniform(0,2*pi)
            u=x+4.811*cos(a);v=n+1.795*sin(a)
            flower_cluster(u,v,rng.uniform(1.034,1.342),.49,number+j//54)
    section('05 Garden | parade ring parterres')
    crowns.clear()
    for side in [-1,1]:
        def lens(w):
            return [(204+x,304+side*(5.61-.013*x*x+direction*w))
                     for direction in [1,-1] for x in range(-14*direction,15*direction,direction)]
        polygon(lens(.92),.021,.278,(0x8e8876,7),2)
        polygon(lens(.84),.255,.323,(0x57422e,6),2)
        for j in range(68):
            t=(j-33.5)*.399
            crown(204+t,304+side*(5.61-.013*t*t),.417,.49,0x456835 if j%2 else 0x6d8949)
    section('05 Garden | parade leaves',88)
    for v in crowns:leafwork(*v)
    for s in [-1,1]:
        for j in range(532):
            x=rng.uniform(-13.85,13.85)
            n=304+s*(5.61-.013*x*x+rng.choice([-.55,.55])+rng.uniform(-.164,.164))
            flower_cluster(204+x,n,rng.uniform(.631,.862),.302,int(.26*(x+15)))
    section('04 Vision | promenade lanterns')
    for x in [39,62,84,106,128,282,303,325]:
        for n in [278.95,337.67]:
            if 119<x<140 and n>330:continue
            tube((x,n,-.02),(x,n,.48),.413,con,2,12)
            tube((x,n,.43),(x,n,4.751),.144,jade,2)
            tube((x,n,3.36),(x,n,3.537),.173,brass)
            box(x,n,4.752,2.365,.371,.102,dark)
            for s in [-1,1]:
                beam((x,n,4.139),(x+.692*s,n,4.69),.077+.004*s,.081,dark)
                box(x+.788*s,n,4.68,.678,.249,.06,lit)
            # Cantilever blades clear of head height.
            box(x+.47,n,2.966,.811,.084,.779,jade,2)
            lettering('P  %02d'%(1+round(x/22)),(x+.47,n+.047,2.968),(0,1),.68,.372,light)
def flower_cluster(x,n,h,z,k):
    p=frame(x,n,h)
    tube((x,n,z),(x,n,h+.007),.016,(0x556832,4),0,4)
    for j in range(3):
        a=h*12+k*7+j*2.39996
        q=p-Z*(.11+.086*j)
        ray=V((cos(a),sin(a),.23))
        side=V((-ray.y,ray.x,0))
        mesh([q,q+ray*.101+side*.042,q+ray*.181+Z*.046,q+ray*.081-side*.045],
             [(0,1,2),(0,2,3)],([0x477534,0x749932,0x5e822c][j],19))
    c=([0xe9cfd4,0xfff4e5,0xd27b60,0xcca252,0xc06783][k%5],0)
    for l in range(5):
        a=l*pi*.4+h
        ray=V((cos(a),sin(a),rng.uniform(.206,.63)))
        t=V((-ray.y,ray.x,0))*.038
        mesh([p,p+ray*.044+t,p+ray*.083,p+ray*.044-t],[(0,1,2),(0,2,3)],c)
    tube((x,n,h-.004),(x,n,h+.024),.034,(0xd9a03c,0),0,5)
def build_vision(grove):
    rng.seed(27009)
    vision_screen()
    vision_rear()
    vision_courts()
    vision_groves(grove)
