"""Track-facing additions for the post-renovation Hanshin stand.
Called in HanshinBlender's geometry context. All endpoints are in course space.
The apron, four return ramps, three sunken galleries and existing partition
blocks keep their original walk meshes. New physical pieces are tagged 2.
"""
def build_front():
    R=random.Random(20250301)
    navy=(0x164061,3);inkblue=(0x102d42,0);moss=(0x19513e,0)
    bone=(0xe0ddd0,7);stone=(0x9c9d95,7);pale=(0xb8bfbd,7)
    pearl=(0xe6e6dc,3);brown=(0x694535,10);rub=(0x334543,0)
    alloy=(0x85928e,3);bronze=(0xbd9764,3);strip=(0xffe6b0,9)
    def unit(a,b):
        return V((b[0]-a[0],b[1]-a[1],0)).normalized()
    def perp(x):return V((-x.y,x.x,0))
    def cub(p,x,w,d,h,k,phys=0):
        p=V(p);u=x*(w*.5);v=perp(x)*(d*.5);z=Z*(h*.5)
        q=[p-u-v,p+u-v,p+u+v,p-u+v]
        prism([T(i-z) for i in q],[T(i+z) for i in q],k,phys)
    def label(t,p,x,w,h,k=light):
        lettering(t,p,(x.y,-x.x),w,h,k)
    def mix(a,b,t):return a+(b-a)*t
    def rail(a,b,d,style=pearl,solid=2):
        tube(a,b,d,style,solid,10)
    def pane(a,b,out,k):
        # Side cladding is formed from four measured corners. Both edges
        # track the slope, including the split grade in the centre.
        a,b,c,d=a[0],a[1],b[1],b[0]
        q=[a,b,c,d]
        if (b-a).cross(d-a).dot(out)<0:q.reverse()
        prism([T(i) for i in q],[T(i+out) for i in q],k)
    # Each group has its own deterministic planting pattern. Opaque bent
    # leaf blades, cupped corollas and shadowed heart, no camera-facing cards.
    beds=[]
    def planter(a,b,w,clr=stone,feet=False):
        a,b=V(a),V(b);x=unit(a,b);n=perp(x)
        for signum in [-1,1]:
            v=n*signum*(w*.5-.026)
            beam(a+v+Z*.095,b+v+Z*.095,.053,.215,clr,2)
            beam(a+v-x*.009+Z*.205,b+v+x*.009+Z*.205,.067,.034,pearl)
        for p in [a,b]:
            beam(p-n*(w*.5-.054)+Z*.09,p+n*(w*.5-.054)+Z*.09,.053,.201,clr,2)
        beam(a+x*.012+Z*.06,b-x*.012+Z*.06,w-.064,.16,(0x493c2b,0),2)
        if feet:
            for t in (.09,.91):cub(mix(a,b,t)-Z*.08,x,.19,w-.08,.166,alloy,2)
        beam(a+x*.04+Z*.216,b-x*.04+Z*.216,w-.09,.165,(0x395d30,18))
        beds.append((a,b,w))
    def petals(lo,hi,theme):
        palette=[[(0xe2a145,19),(0xefe9cd,19),(0xd44a57,19)],
                 [(0xcc4674,19),(0xf2dfda,19),(0xb13352,19)],
                 [(0xebdfbd,19),(0x7772be,19),(0xe4b737,19)]][theme]
        greens=[(0x215332,18),(0x498034,18),(0x577a32,18),(0x28492b,18)]
        for a,b,w in beds[lo:hi]:
            axis=unit(a,b);n=perp(axis);m=int((b-a).length*9)
            for j in range(m):
                for row in range(3):
                    p=mix(a,b,(j+R.uniform(.13,.87))/m)+n*(row+R.uniform(-.3,.3))*(w*.27)+Z*R.uniform(.232,.283)
                    turn=R.random()*pi
                    for i in range(4):
                        q=turn+i*1.571+R.random()*.26;d=V((cos(q),sin(q),0));s=perp(d)*.035
                        tip=p+d*R.uniform(.085,.157)+Z*R.uniform(.017,.124)
                        mid=mix(p,tip,.53)+Z*.033
                        mesh([T(v) for v in [p,mid+s,tip,mid-s,mid+Z*.014]],[(0,4,1),(1,4,2),(2,4,3),(3,4,0)],R.choice(greens))
                    if R.random()<.22:continue
                    k=palette[(j//11+row+theme)%3 if R.random()<.88 else R.randrange(3)]
                    q=p+Z*R.uniform(.065,.139)
                    pts=[q-Z*.051,q+Z*.012]
                    ix=[]
                    for i in range(8):
                        d=turn+i*pi*.25
                        pts.append(q+V((cos(d),sin(d),0))*R.uniform(.033,.054)+Z*(.018 if i%2==0 else .002))
                        f,g=2+i,2+(i+1)%8
                        ix.extend([(0,g,f),(1,f,g)])
                    mesh([T(v) for v in pts],ix,k)
                    # Root each cupped flower through its rosette into the soil.
                    tube(p-Z*.032,q-Z*.033,.011,greens[2],0,4)
    # Outer shoulder, inner cheek and door corner of each descending
    # passage. Coordinates measured on base04 (apron and roof heights differ).
    chutes=[
      [((145.8007,213.0608,1.3673),(145.3531,236.3462,4.1899),(147.1313,213.086,1.3673),(146.7098,234.9926,4.1899)),
       ((154.8243,213.2343,1.3673),(154.3765,236.5197,4.1899),(153.4886,213.2086,1.3673),(153.0671,235.1153,4.1899))],
      [((161.4789,213.3627,1.3673),(161.0312,236.6481,4.1899),(163.0103,213.392,1.3673),(162.5889,235.2986,3.9547)),
       ((176.4137,213.0267,1.2628),(177.346,236.281,4.1899),(174.8834,213.1252,1.2628),(175.7283,235.0037,3.9547))],
      [((183.0545,212.5995,1.1919),(184.5997,235.8662,4.1899),(184.4583,212.5105,1.1919),(185.914,234.3994,3.9401)),
       ((192.0242,212.0222,1.1919),(193.5694,235.2889,4.1899),(190.6843,212.1081,1.1919),(192.142,233.9989,3.9401))]]
    # Change the wearing course only. The walk surface stays on the
    # existing terrain. Survey cross sections give U,N,height in metres.
    # At the western bend the two diagonals have very different gradients.
    # Interpolate on the actual triangular halves, not one fitted plane.
    section('04 Forecourt | sloped paving and drains')
    shoulders=[
        ([(145.801,213.061,.3743),(153.664,213.212,.3792)],
         [(145.631,221.890,-.8243),(153.458,222.040,-.8199)],
         [(145.376,235.133,-2.6221),(153.150,235.282,-2.6185)]),
        ([(153.664,213.212,.3792),(162.765,213.387,.3240)],
         [(153.536,222.219,1.3403),(162.592,222.393,1.3072)],
         [(153.346,235.730,2.782),(162.333,235.902,2.782)]),
        ([(162.765,213.387,.3240),(168.982,213.246,.2718),(175.200,213.104,.2196)],
         [(162.694,222.218,-.8445),(169.052,222.074,-.8758),(175.410,221.931,-.9071)],
         [(162.590,235.464,-2.5972),(169.156,235.317,-2.5972),(175.725,235.170,-2.5972)]),
        ([(175.200,213.104,.2196),(183.667,212.563,.1980)],
         [(175.884,222.090,1.2446),(184.070,221.573,1.2316)],
         [(176.910,235.569,2.782),(184.673,235.088,2.782)]),
        ([(183.667,212.563,.1980),(191.981,212.068,.1070)],
         [(184.321,221.359,-.9402),(192.621,220.918,-.9099)],
         [(185.301,234.553,-2.6474),(193.580,234.192,-2.4351)])]
    for lane,grades in enumerate(shoulders):
        public=lane in (1,3)
        body=(0x918f88,22) if public else (0x61595a,21)
        edge=(0x605e57,22) if public else (0x484e4a,21)
        drain=(0x535e60,23)
        band=(0xc29e54,12) if public else (0xb4ad9b,21)
        def profile(j,t):
            row=[mix(V(a),V(b),t) for a,b in zip(grades[j],grades[j+1])]
            left,right=row[0],row[-1]
            run=(left.y-grades[0][0][1])/22.3
            # Clear the raised central cheek walls with their variable batter.
            limits=[(1.29,-.035), (1.10,1.20),(.19-run*.19,.27-run*.27),
                    (1.144-run*.79,.498-run*.47),( .73-run*.18,1.24+run*.14)]
            start=max(.008,limits[lane][0]);end=V(right-left).length-max(.008,limits[lane][1])
            camber=unit(left,right)
            def at(d):
                x=left.x+camber.x*d
                k=0 if len(row)==2 or x<=row[1].x else 1
                u=(x-row[k].x)/(row[k+1].x-row[k].x)
                v=mix(row[k],row[k+1],u)
                a,b=map(V,grades[j][k:k+2]);d,c=map(V,grades[j+1][k:k+2])
                if (lane==4 and j==0) or (lane==3 and j==1) or k==1:
                    tri=(a,b,d) if t+u<1 else (b,c,d)
                else:tri=(a,b,c) if t<u else (a,c,d)
                p,q,r=tri;normal=(q-p).cross(r-p)
                v.z+=.009-(v-p).dot(normal)/normal.z
                return T(v)
            border=.124 if public else .083
            marks=.237 if public else .073
            offsets=[0,.115,.255,.255+border,.255+border+marks]
            # The west service lane twists across a diagonal crease. Subdivide
            # laterally so no wide quad spans two different terrain planes.
            inner=start+offsets[-1];width=end-offsets[-1]-inner
            centre=[at(inner+width*k/20) for k in range(1,20)]
            return [at(start+t) for t in offsets]+centre+[at(end-t) for t in reversed(offsets)]
        vs=[];ind=[];paint=[]
        for j in (0,1):
            count=19 if j==0 else 28
            for r in range(count+1):
                if j==1 and r==0:continue
                t=r/count*(.982 if j==1 else 1)
                row=profile(j,t);n=len(row);base=len(vs);vs.extend(row)
                if not base:continue
                for k,col in enumerate([edge,drain,edge,band]+[body]*20+[band,edge,drain,edge]):
                    i=base+k
                    ind.append((i-n,i+1-n,i+1,i))
                    if public and ((j==0 and r==2) or (j==1 and r==27)) and 4<=k<24:col=band
                    paint.append(col)
        mesh(vs,ind,paint)
    section('04 Forecourt | gallery linings and handrails')
    for idx,pair in enumerate(chutes):
        for side,values in enumerate(pair):
            a,b,c,d=map(V,values)
            x=unit(a,c);f=perp(x)*(1 if not side else -1)
            for t in [0,1]:
                l,r=(a,b) if not t else (c,d)
                out=x*(1 if t else -1)
                end=.976 if not t else .995
                for j in range(14):
                    s=mix(l,r,end*(j+.005)/14)
                    v=mix(l,r,end*(j+.995)/14)
                    bottom=-2.59 if t else -.018
                    sl=V((s.x,s.y,bottom));vr=V((v.x,v.y,bottom))
                    pane((sl,s-Z*.043),(vr,v-Z*.043),out*.023,stone if t else pale)
                beam(l+out*.024-Z*.136,mix(l,r,end)+out*.024-Z*.136,.052,.149,navy)
                beam(l+out*.025-Z*.248,mix(l,r,end)+out*.025-Z*.248,.048,.042,bronze)
                beam(l-Z*.005,mix(l,r,end)+Z*.004,.146,.094,pearl)
                if not t:
                    # Follow the spectator gradient rather than the lowered horse lane.
                    low=.38 if idx==0 else .25 if idx==1 else .185
                    if idx==0 and not side or idx==2 and side:continue
                    start=V((l.x,l.y,low+.825))+out*.115+f*.18
                    stop=V((r.x,r.y,3.623))+out*.115-f*.53
                    rail(start,stop,.063,steel)
                    for z in range(12):
                        h=mix(start,stop,z/11)
                        tube(h-Z*.045-out*.114,h,.036,rim,2)
            cub((a+c)*.5-f*.018-Z*(a.z*.5),x,(c-a).length-.035,.068,a.z+.071,navy,2)
            cub((a+c)*.5-f*.067-Z*.169,x,(c-a).length-.045,.046,.064,bronze)
            l=a+x*.265+f*.11+Z*.047;r=mix(a,b,.865)+x*.265+Z*.047
            for j in range(14):
                v=mix(l,r,j/13)
                cub(v-Z*.021,unit(a,b),.155,.128,.112,alloy)
                tube(v-Z*.044,v+Z*.574,.062,pearl,2,10)
            for k in [.173,.397,.578]:rail(l+Z*k,r+Z*k,.075 if k>.55 else .036,pearl)
            for j in range(5):
                p=mix(a,b,.012+j*.169)+x*.785+Z*.014
                q=mix(a,b,.176+j*.169)+x*.785+Z*.014
                planter(p,q,.65)
            # Rubber kick lining over the falling grade. Low doors at the
            # original service limit. Do not replace it by open black space.
            fall=-2.59
            for j in range(11):
                p=mix(c,d,j/11)+x*.031
                q=mix(c,d,(j+1)/11)+x*.031
                p.z=1.24+(a.z-1)+(fall-a.z+1)*j/11
                q.z=1.24+(a.z-1)+(fall-a.z+1)*(j+1)/11
                beam(mix(p,q,.0007)-Z*.65,mix(p,q,.9993)-Z*.65,.077,1.38,rub,2)
                beam(p,q,.121,.095,brown,2)
                beam(p-Z*.13,q-Z*.13,.095,.043,pearl)
                if j in (2,5,8):
                    cub(p+x*.058+Z*.511,f,.544,.081,.189,alloy,2)
                    cub(p+x*.104+Z*.49,f,.481,.03,.076,strip)
        a,b=V(pair[0][3]),V(pair[1][3]);x=unit(a,b);n=perp(x)
        w=(a-b).length
        p=(a+b)*.5
        p.z=min(a.z,b.z)
        cub(p-n*.098-Z*1.21,x,w-.038,.173,2.49,pale,2)
        cub(p-n*.117-Z*4.427,x,w-.025,.202,4.16,inkblue,2)
        for s in [-1,1]:
            v=p+x*(w*s*.237)-n*.231
            cub(v-Z*4.44,x,w*.466,.072,3.96,moss,2)
            for j in range(1,10):
                cub(v+Z*(-6.36+j*.381)-n*.041,x,w*.46,.032,.04,rim)
            cub(v-x*(s*w*.215)-n*.069-Z*5.119,x,.045,.062,.324,pearl,2)
            cub(p+x*(w*.5-.149)*s-Z*3.37-n*.368,x,.283,.745,6.62,steel,2)
        # Continuous rubber kick plate ahead of the recessed pull handles.
        shoe=V((p.x,p.y,-1.94))
        cub(shoe-n*.347,x,w-.44,.266,.246,rub,2)
        cub(shoe-n*.478+Z*.084,x,w-.46,.012,.027,bronze)
        cub(p-n*1.744-Z*.171,x,w+.291,3.586,.401,pale,2)
        cub(p-n*3.52-Z*.392,x,w+.38,.46,.813,navy,2)
        cub(p-n*3.79-Z*.725,x,w+.43,.108,.081,bronze)
        label(['東　　EAST','阪神競馬場      HANSHIN RACECOURSE','西　　WEST'][idx],p-n*3.752-Z*.308,x,w*.869,.426)
        for j in range(5):
            cub(p-n*(.624+j*.593)-Z*.412,x,w-.45,.091,.12,alloy)
        for t in [-1,1]:
            for j in range(2):
                v=p+t*x*w*.271-n*(.928+j*1.22)-Z*.395
                cub(v,x,w*.35,.175,.104,inkblue)
                cub(v-Z*.059,x,w*.339,.141,.035,strip)
    section('04 Forecourt | passage blooms',112)
    petals(0,len(beds),1)
    # Four sunken entrances flanked by real, sloping tiled sidewalls.
    section('04 Forecourt | lower door frames')
    low=[(63.444,222.574,-.608,.02),(116.91,223.595,-.607,.019),
         (222.071,221.289,-.586,-.064),(275.226,218.323,-.582,-.012)]
    def doors(x,n,h,s,w,count,code,title):
        axis=V((1,s,0)).normalized();front=-perp(axis)
        # Recess the lower leaves into the existing jamb. Keep the eave on
        # the original line. Clear the 0.62 m landing at the eastern return.
        p=V((x,n,h))-front*(.157 if count==4 else 0)
        cub(p+front*.081+Z*1.589,axis,w+.04,.192,3.256,inkblue,2)
        for j in range(count):
            u=p+axis*w*((j+.5)/count-.5)
            cub(u+front*.179+Z*1.247,axis,w/count-.024,.098,2.47,alloy,2)
            cub(u+front*.23+Z*1.339,axis,w/count-.151,.018,2.094,(0x374958,5),2)
            for y in [.993,1.058]:
                cub(u+front*.2415+Z*y,axis,w/count-.152,.007,.025,pearl)
            v=u+axis*(w/count*.5-.183)*(1 if j%2==0 else -1)+front*.291
            tube(v+Z*.815,v+Z*1.433,.032,steel,2)
            for y in [.839,1.415]:
                tube(v+Z*y,v+Z*y-front*.063,.028,alloy)
        # Shared door guard. Segment seams are decorative, not extra contact edges.
        cub(p+front*.302+Z*.465,axis,w-.052,.181,.196,inkblue,2)
        cub(p+front*.401+Z*.465,axis,w-.082,.036,.118,alloy,2)
        for j in range(1,count):
            cub(p+front*.42+axis*w*(j/count-.5)+Z*.465,axis,.021,.004,.122,inkblue)
        for signum in (-1,1):
            cub(p+axis*(w*.5-.049)*signum+front*.218+Z*1.36,axis,.136,.242,2.736,pearl,2)
        p=V((x,n,h))
        cub(p+front*.692+Z*2.89,axis,w+.412,1.442,.193,steel,2)
        cub(p+front*1.341+Z*2.925,axis,w+.475,.28,.614,navy,2)
        cub(p+front*1.422+Z*2.612,axis,w+.458,.129,.052,bronze)
        cub(p+front*.615+Z*2.777,axis,w-.27,.149,.061,strip)
        label(title,p+front*1.485+Z*2.949,axis,w*.69,.248)
        label(code,p+front*1.485+Z*2.739,axis,w*.77,.1,(0xbfd6d8,9))
        for signum in (-1,1):
            cub(p+axis*signum*(w*.5-.327)+front*1.49+Z*2.93,axis,.487,.036,.398,moss)
            label(code[-2:],p+axis*signum*(w*.5-.327)+front*1.51+Z*2.93,axis,.441,.221)
    for j,(x,n,h,s) in enumerate(low):
        doors(x,n,h,s,4.506,4,'STAND   /   '+str(j+1).zfill(2),'スタンド入口')
    for j,(x,n,s) in enumerate([(63.338,229.123,.019),(116.958,230.14,.019),(222.63,227.973,-.064)]):
        doors(x,n,2.0 if j<2 else 2.75,s,9.63,8,'UPPER   /   '+str(j+1).zfill(2),'観覧席    GRANDSTAND')
    # Western return area. Build around the measured partition blocks,
    # keeping the full width between each pair free and the front open.
    section('04 Forecourt | west return bays')
    for j in range(8):
        a=V((285.929+2.7817*j,212.925-.1184*j,0))
        n=V((.04785,.99885,0));x=V((n.y,-n.x,0))
        cub(a-n*.016+Z*.871,x,.511,.083,1.847,navy,2)
        cub(a+n*2.184+Z*1.827,x,.545,4.43,.097,alloy,2)
        for t in [-1,1]:
            cub(a+n*2.186+x*t*.261+Z*.627,x,.04,4.369,1.271,rub,2)
            cub(a+n*2.186+x*t*.27+Z*1.342,x,.047,4.368,.103,brown,2)
            for r in [0,1]:
                cub(a+n*(.249+r*3.865)+x*t*.283+Z*.742,x,.037,.071,1.48,steel)
        for v in [.22,4.03]:
            tube(a+n*v+Z*1.813,a+n*v+Z*3.486,.111,steel,2)
            tube(a+n*v+Z*1.818,a+n*v+Z*1.998,.18,navy,2)
        cub(a+n*2.094+Z*3.501,x,.143,5.37,.193,alloy,2)
        if j==7:continue
        v=a+x*1.392
        cub(v+n*2.119+Z*3.642,x,2.779,5.401,.131,pearl,2)
        cub(v-n*.519+Z*3.484,x,2.781,.233,.48,navy,2)
        label(str(j+1).zfill(2),v-n*.638+Z*3.485,x,.713,.323)
        cub(v+n*2.147+Z*3.548,x,.153,2.218,.079,strip)
        for t in (1.65,3.1):
            cub(v+n*t+Z*3.455,x,2.695,.08,.111,steel)
    section('04 Forecourt | winners enclosure')
    # Work inside the existing enclosure and keep both entrances open.
    x=V((1,.01945,0)).normalized();n=perp(x)
    o=V((247.34,203.24,.026))
    white=(0xf1f0e7,3)
    for j in range(22):
        a=o+x*(1.456*j)
        cub(a+Z*.664,x,.133,.184,1.356,navy,2)
        cub(a+Z*1.366,x,.179,.206,.091,alloy)
        cub(a+Z*1.412,x,.141,.18,.019,white)
        if j%3==0:
            cub(a-n*.107+Z*.976,x,.109,.055,.116,bronze)
        t=a+x*.728
        for h in [.164,1.252,1.38]:
            cub(t+Z*h,x,1.353,.144,.081,white,2)
        for j0 in range(1,12):
            v=a+x*(.088+j0*.116)
            cub(v-n*.044+Z*.684,x,.031,.055,1.026,pearl)
    for k in [-1,1]:
        p=o+x*11.28+n*k*.142+Z*.791
        cub(p,x,8.344,.085,.766,navy,2)
        cub(p+Z*.344+n*(.046*k),x,8.27,.009,.022,bronze)
        cub(p-Z*.344+n*(.046*k),x,8.27,.009,.022,bronze)
        label('阪 神 競 馬 場    HANSHIN',p+n*(.0468*k),x*(-k),7,.379)
    m=len(beds)
    for j in range(9):
        p=o+x*(3.4+j*2.96)-n*1.775+Z*.001
        planter(p,p+x*2.903,.576,inkblue)
    # A low photo riser with visible timber planking, matching a single
    # traversable step. No wall proxy across either lawn access.
    v=o+x*11.28-n*2.533-Z*.027
    cub(v+Z*.074,x,5.495,.914,.162,inkblue,4)
    for j in range(9):
        cub(v+n*(j-4)*.101+Z*.156,x,5.491,.098,.011,teak)
    cub(v-n*.464+Z*.082,x,5.485,.028,.021,bronze)
    for signum in [-1,1]:
        for t in range(2):
            p=o+x*(11.28+signum*(4.133+t*1.477))-n*2.474-Z*.02
            cub(p+Z*.293,x,.327,.324,.618,navy,2)
            cub(p+Z*.604,x,.355,.364,.041,bronze,2)
            cub(p+Z*.658,x,.31,.306,.071,pearl,2)
    # Framing the return lane. White crossbars sit beside native rail, not
    # across the approach from the track. Use short removable sections.
    for i in range(5):
        p=V((245.094-.025*i,190.44+i*1.93,0))
        cub(p+Z*.672,x,.155,.173,1.354,navy,2)
        cub(p+Z*1.353,x,.182,.204,.073,white)
        if i==4:continue
        q=V((245.094-.025*(i+1),190.44+(i+1)*1.93,0))
        for k in [.511,.967,1.287]:
            beam(p+Z*k,q+Z*k,.11,.09,white,2)
    section('04 Forecourt | presentation flowers',116)
    petals(m,len(beds),0)
    section('04 Forecourt | approach edge planting')
    m=len(beds)
    # Narrow, staggered container planting against the existing crowd line.
    # Keep the sight lines and original crossing points clear.
    for i,(u,h) in enumerate([(76,.0),(94,.0),(130,0),(181,.01),(199,.01),(217,.016)]):
        n0=186.716+.01943*(u-111)
        p=V((u,n0+.342,h))
        for j in range(2):
            v=p+x*(j*2.76)
            planter(v,v+x*2.673,.479,inkblue)
    section('04 Forecourt | approach blossoms',104)
    petals(m,len(beds),2)
