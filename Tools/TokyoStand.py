"""Tokyo 10006 public stands. Execute in the shared HanshinBlender context.
Local u increases east, n north (away from the home straight), h is level.
The TW survey yields a 2 degree rotation about the Viewer world origin.
All dimensions are metres. No third-party geometry, shaders or textures here.
"""
# The shared Blender authoring dictionary supplies the geometry primitives.
_interior=Path(__file__).with_name('TokyoInterior.py')
exec(compile(_interior.read_text(encoding='utf-8-sig'),str(_interior),'exec'),globals())

def build_tokyo_stand(qa, horseway=False):
    import csv
    global frame
    folder=Path(qa)/'Stand'
    folder.mkdir(exist_ok=True)
    saved_frame=frame
    s,c=sin(pi/90),cos(pi/90)
    def site(u,n,h):
        return V((u*c-n*s,u*s+n*c,h))
    routes={};shots=[];seatlog=[];windows=[];posts=set()
    paving=(0xc7c4b5,1);precast=(0xaba99e,7);cream=(0xf1ecd9,0)
    satin=(0xb8c4bf,3);graphite=(0x364449,3);slate=(0x45555d,7)
    limestone=(0xd7caab,7);oxblood=(0x7f463b,8);ash=(0xae8870,10)
    fir=(0x215752,3);cedar=(0x338168,3);spruce=(0x174839,3)
    red=(0x9c3f39,0);amber=(0xe7b23e,12);walnut=(0x85513a,10)
    screen=(0x2c6c7b,9);mist=(0xb8cecd,5);indigo=(0x274861,3)
    sea=[(0x237962,2),(0x33836b,2),(0x2c725b,2),(0x3c846f,2)]
    mint=[(0x498e73,2),(0x509d78,2),(0x45896d,2),(0x559579,2)]
    sand=[(0xb08763,2),(0xc5a17c,2),(0xb39977,2),(0xaa8466,2)]
    ocean=[(0x466683,2),(0x51718c,2),(0x517c96,2),(0x557993,2)]
    plum=[(0x7a3649,2),(0x693448,2),(0x87404f,2),(0x93495d,2)]
    floor_h=[1.055,5.305,9.555,15.555,21.555,27.555,33.555]
    mem_h=[.055]+floor_h[1:]
    west,east=-311.5,103.5
    mw,me=122.5,217.25
    rear=296.
    throats=[-264.5,-184.5,-104.5,-24.5,55.5]
    stairs=[-285.,-199.,-111.,-38.,65.,172.]
    halls=[-238.,-3.]
    spine=274.55; stair_start=278.; stair_end=283.75


    def part(code,name,limit=0):
        global frame
        section('%02d Tokyo | %s'%(code,name),limit,True)
        frame=site

    def plate(x1,x2,n1,n2,h,c=paving,th=.36,mode=1):
        assert x2>x1 and n2>n1,(x1,x2,n1,n2)
        box((x1+x2)/2,(n1+n2)/2,h-th*.5,x2-x1,n2-n1,th,c,mode,precast)

    def slice_x(a,b,path,c,mode=2,sides=None):
        # Positive winding on the outer end cap in the n,h cross-section.
        if sum(n*q-h*p for (n,h),(p,q) in zip(path,path[1:]+path[:1]))<0:
            path=list(reversed(path))
        prism([site(a,n,h) for n,h in path],[site(b,n,h) for n,h in path],c,mode,sides)

    def handrail(start,end,height=1.05,gap=2.05,col=satin,mode=2):
        a,b=V(start),V(end)
        spans=max(1,ceil((b-a).length/gap))
        for j in range(spans+1):
            p=a.lerp(b,j/spans)
            key=tuple(round(v,3) for v in p)
            if key in posts: continue
            posts.add(key)
            beam(p-Z*.015,p+Z*height,.064,.064,col,mode)
        for h,w in ((.23,.037),(.62,.043),(height,.079)):
            unit=(b-a).normalized()
            beam(a+Z*h+unit*.012,b+Z*h-unit*.012,w,w,col,mode,6 if h==height else 4)

    def curtain(a,b,n,h0,h1,spacing=3.85):
        # Pane thickness gives the transparent collision face a back side.
        windows.append(((a+b)/2,n,(h0+h1)/2,b-a,.055,h1-h0))
        for h in [h0+.063,h1-.063]:box((a+b)/2,n,h,b-a,.162,.125,satin,2)
        num=ceil((b-a)/spacing)
        for j in range(num+1):
            x=a+.06+(b-a-.12)*j/num
            box(x,n,(h0+h1)/2,.116,.175,h1-h0-.25,satin,2)

    def points(run,coords):
        assert run not in routes
        routes[run]=[unity(p) for p in coords]

    def view(name,eye,target,fov=54):
        shots.append([name,*unity(eye),*unity(target),fov])

    def unity(p):
        x,z,y=site(*p)
        return tuple(round(v,5) for v in (x,y,z))

    def save(file_name,header,rows):
        with (folder/file_name).open('w',encoding='utf-8',newline='') as f:
            w=csv.writer(f)
            w.writerow(header.split(','))
            w.writerows(rows)


    def seating(ident,floor,blocks,total,tier_n,back_h,pitch,rise,rows,color,premium=False):
        # Place actual seats, not a solid proxy across row gaps. Every pair in
        # the premium bank has a writing rail and a monitor on its centreline.
        pair=2 if premium else 1
        assert total%pair==0 and blocks
        datum=back_h-rows*rise
        index=0
        cells=rows*len(blocks)
        count=0
        log=[]
        for row in range(rows):
            h=datum+rise*(row+1)
            n=tier_n+(row+1)*pitch-.295
            for i,(a,b) in enumerate(blocks):
                num=pair*(round((index+1)*total/pair/cells)-round(index*total/pair/cells))
                index+=1
                assert num>=1
                width=min(.722 if premium else .674,(b-a-.36)/num)
                assert width>=(.51 if premium else .49),(ident,i,width,num)
                x0=(a+b-num*width)/2
                count+=num
                log.append((ident,floor,i,row,num,round(x0,4),round(n,4),round(h,4),round(width,4)))
                # Steel runners support the seat shells just below the bowl.
                box((a+b)/2,n-.025,h+.332,num*width-.12,.112,.111,graphite,2)
                mount_count=max(2,ceil((num*width-.4)/2.6)+1)
                for j in range(mount_count):
                    x=x0+.225+(num*width-.45)*j/(mount_count-1)
                    box(x,n-.024,h+.148,.089,.1,.296,satin,2)
                if premium:
                    # A 70+ cm clear lane is left between the seat and desk.
                    desk=n-pitch+.482
                    box((a+b)/2,desk,h+.697,num*width-.025,.368,.087,walnut,2,graphite)
                    for j in range(0,num,2):
                        x=x0+(j+1)*width
                        box(x,desk,h+.33,.102,.182,.666,satin,2)
                        box(x,desk-.02,h+.869,.372,.101,.256,graphite,2)
                        box(x,desk+.035,h+.884,.337,.014,.19,screen)
                for j in range(num):
                    x=x0+(j+.5)*width
                    w=min(.25 if premium else .228,width*.432)
                    tint=color[(j*5+i*3+row)%len(color)]
                    # Seat and splayed back form one closed moulded shell.
                    profile=[(n-.244,h+.384),(n+.157,h+.384),(n+.241,h+.873),
                             (n+.173,h+.90),(n+.101,h+.478),(n-.214,h+.466)]
                    slice_x(x-w,x+w,profile,tint)
                    if not premium:
                        # Fold-away side shelf, supported at the outer side.
                        box(x+w-.015,n-.01,h+.608,.116,.284,.052,cream,2)
                        box(x+w-.014,n+.094,h+.529,.051,.048,.154,satin,2)
                        # Recessed cup liner, projected only on its upper face.
                        xx=x+w-.015;nn=n-.077
                        mesh([site(xx+.039*cos(j*pi/3),nn+.039*sin(j*pi/3),h+.637) for j in range(6)],[(0,1,2,3,4,5)],graphite)
        assert count==total
        seatlog.extend(log)


    def bank(a,b,n,h0,h1,rows,pitch,treads,blocks,openings,lower=None):
        """Seat terraces and independent smaller stair treads in each aisle.
        Openings are corridors underneath the rear cross gallery, not blocked
        by the risers, the balcony beam, or the exterior guard."""
        rise=(h1-h0)/rows
        assert .10<rise/treads<.19
        def slab(x1,x2,n0,n1,h,walk=True):
            if lower is None:
                plate(x1,x2,n0,n1,h,(0xbdbbb3,7),rise+.13,3 if walk else 1)
            else:
                plate(x1,x2,n0,n1,h,(0xbdbbb3,7),h-lower,3 if walk else 1)
        for i,(l,r) in enumerate(blocks):
            for j in range(rows):
                slab(l,r,n+j*pitch,n+(j+1)*pitch,h0+rise*(j+1),False)
        bounds=[(a,blocks[0][0])]+[(p[1],q[0]) for p,q in zip(blocks,blocks[1:])]+[(blocks[-1][1],b)]
        for l,r in bounds:
            if r-l<.02 or any(l<=x<=r for x in openings):continue
            for j in range(rows*treads):
                n0=n+pitch*j/treads
                h=h0+rise*(j+1)/treads
                # Only the tread and soffit are queried by the foot solver.
                plate(l,r,n0,n0+pitch/treads,h,precast,h-lower if lower!=None else .31,3)
                box((l+r)/2,n0+.065,h+.005,r-l-.125,.05,.01,amber)
            if r-l>3.2:
                x=(l+r)/2
                handrail((x,n,h0),(x,n+pitch*rows,h1),.945,2.05)
            if l==a or r==b:
                x=a+.092 if l==a else b-.092
                handrail((x,n,h0),(x,n+pitch*rows,h1))
        return rise

    def curb(a,b,n,h):
        box((a+b)/2,n,h-.11,b-a-.066,.225,.575,cream,2)
        box((a+b)/2,n-.125,h-.15,b-a-.094,.055,.135,cedar,2)
        handrail((a+.1,n,h+.11),(b-.1,n,h+.11),.96,2.37,satin)

    def front_wall(a,b,n,top,bot,throats,half=4):
        for l,r in zip([a]+[x+half for x in throats],[x-half for x in throats]+[b]):
            box((l+r)/2,n,(bot+top)/2,r-l,.22,top-bot,slate,2)

    def lower_bowl():
        part(1,'Fuji lower grandstand')
        lines=[-304.5+j*20 for j in range(21)]
        def half(x):
            return 4.0 if x in throats else 1.27
        blocks=[(a+half(a),b-half(b)) for a,b in zip(lines,lines[1:])]
        a,b=lines[0]-1.27,lines[-1]+1.27
        h0,h2,h3=floor_h[:3];half_h=(h0+h2)/2
        # Original paving rises to 1 m and falls back into five entrance cuts.
        # Recessed landings reach all of those cuts without closing the aisles.
        for x in throats:
            for d in (-1,1):
                xx=x+d*3.903
                box(xx,249.94,(h0+h2-.16)/2,.161,10.28,h2-h0-.17,limestone,2)
                box(xx,249.91,h0+.3,.195,10.21,.19,fir,2)
                for y in [245.25,249.5,253.77]:
                    box(xx,y,(h0+h2-.372)/2,.227,.27,h2-h0-.389,cream,2)
                # Retain the edge at the interrupted intermediate walk.
                handrail((x+d*4.09,250.8,half_h),(x+d*4.09,252.45,half_h))
            plate(x-4,x+4,249.65,258.45,h2,precast)
            curb(x-4,x+4,249.65,h2)
            sign(x,249.53,4.14,7.32,1.03,'場内入口   1F','CONCOURSE   /   PADDOCK',(0,-1),fir,True)
            for y in [251.35,255.41,260.78,264.96,268.84]:
                box(x,y,h2-.405,4.9,.215,.101,lit)
        for l,r in zip([a]+[x+4 for x in throats],[x-4 for x in throats]+[b]):
            plate(l,r,250.8,252.45,half_h,paving,half_h-h0)
        plate(a,b,258.45,260.35,h2)
        # Under-seat spaces are closed below the usable headroom. The five
        # public passages run from the apron to the back using the same slab.
        front_wall(a,b,258.33,h2-.125,h0,throats)
        plate(a,b,260.35,270.15,h2)
        for x in throats:
            for d in (-1,1):
                xx=x+d*3.914
                box(xx,265.25,(h2+h3-.34)/2,.146,9.786,h3-h2-.36,limestone,2)
                box(xx,265.21,h2+.51,.19,9.75,.14,fir)
            plate(x-4,x+4,267.1,270.15,h3)
            curb(x-4,x+4,267.1,h3)
            sign(x,267.01,h2+3.03,5.84,.78,'スタンド  2F','FUJI VIEW    /    2F',(0,-1),fir,True)
        front_wall(a,b,270.03,h3-.2,h2,throats)
        for x in (-305.648,96.648):
            box(x,262.6,h0+2.04,.2,14.93,4.068,limestone,2)
            box(x,265.23,h2+1.73,.18,9.74,3.448,limestone,2)
        # Five original portals remain full width. Each adjacent block has
        # another independent aisle. Ground floor supports run to actual grade.
        lower=[(1,244.8,h0,half_h,5,1.2,3,937,829),
               (2,252.45,half_h,h2,5,1.2,3,1094,1002),
               (3,260.35,h2,h3,8,1.225,3,1016,1272)]
        for lvl,n,bot,top,rows,pitch,split,w,e in lower:
            part(1,'Fuji %dF stepped plates'%lvl)
            rise=bank(a,b,n,bot,top,rows,pitch,split,blocks,throats,h0 if lvl<3 else h2)
            for side,bb,count in [('W',blocks[:10],w),('E',blocks[10:],e)]:
                part(2,'Fuji %dF smart %s'%(lvl,side),405)
                seating('Fuji-'+side,lvl,bb,count,n,top,pitch,rise,rows,sea if lvl!=2 else mint)
        # End return stairs link the lower viewing terraces and flanking foyers.
        part(1,'Fuji end stairs and intermediate sidings')
        for l,r in [(west,a),(b,east)]:
            center=(l+r)/2
            flight((center,245.,h0),(center,254.95,h2),r-l-.24,25,1.5)
            plate(l,r,254.95,260.2,h2)
            flight((center,260.2,h2),(center,270.15,h3),r-l-.24,25,1.5)
            outside=l+.1 if l==west else r-.1
            handrail((outside,254.95,h2),(outside,260.2,h2))
            box(center,254.78,(h0+h2)/2,r-l-.018,.25,h2-h0-.054,limestone,2)
            box(center,270.035,(h2+h3)/2,r-l-.018,.192,h3-h2-.064,limestone,2)

    def balconies():
        marks=[-304.5+j*20 for j in range(21)]
        blocks=[(l+1.28,r-1.28) for l,r in zip(marks,marks[1:])]
        a,b=marks[0]-1.28,marks[-1]+1.28
        for index,rows,pitch,rise,front in [(3,6,1.24,.383,260.54),(4,5,1.80,.45,258.9),(5,5,1.85,.48,258.1)]:
            level=index+1;top=floor_h[index];low=top-rows*rise
            n=270.15-rows*pitch
            part(1,'Fuji %dF cantilever and aisles'%level)
            bank(a,b,n,low,top,rows,pitch,3,blocks,[])
            plate(a,b,front,n,low,precast,.44)
            curb(a,b,front+.049,low)
            for x in (a+.092,b-.092): handrail((x,front+.1,low),(x,n,low))
            # Soffit and cantilever outriggers stoop toward the front fascia.
            y0=low-.45
            slice_x(a,b,[(front,y0),(n,y0),(270.217,top-.5),(270.217,top-.81),
                         (n,y0-.22),(front,y0-.22)],cream)
            for x in marks:
                beam((x,front+.06,y0-.32),(x,n,y0-.32),.36,.24,satin,2)
                beam((x,n,y0-.32),(x,270.33,top-.901),.349,.24,satin,2)
                box(x,front+.92,low-.746,2.11,.25,.18,lit)
            if level==4:
                for side,bb,count in [('W',blocks[:10],1038),('E',blocks[10:],1058)]:
                    part(2,'Fuji 4F smart '+side,415)
                    seating('Fuji-'+side,4,bb,count,n,top,pitch,rise,rows,mint)
            else:
                quantities=(294,1078,504) if level==5 else (348,884,576)
                for name,bb,total,color in zip('CAB',[blocks[:4],blocks[4:14],blocks[14:]],quantities,[mint,sand,sea]):
                    part(2,'Fuji %dF reserve %s'%(level,name),415)
                    seating('Fuji-'+name,level,bb,total,n,top,pitch,rise,rows,color,True)
            part(1,'Fuji %dF gallery returns'%level)
            for l,r in [(west,a),(b,east)]:
                plate(l,r,front,270.15,top,paving)
                xx=l+.08 if l==west else r-.08
                handrail((xx,front,top),(xx,270.15,top))
                xx=r-.12 if l==west else l+.12
                handrail((xx,front,top),(xx,269.81,top))
                curb(l,r,front+.125,top)
                box((l+r)/2,(front+270.15)/2,top-1.32,r-l-.015,270.15-front-.012,1.93,cream,2)
            if level==5:
                for side in [-270.,69.]:
                    for j in range(6):
                        x=side+(j-2.5)*1.51
                        box(x,271.25,top+.005,1.435,1.74,.010,(0x548d9a,2))
                        box(x-.21,271.25,top+.015,.054,1.02,.01,cream)
                        box(x-.02,271.61,top+.016,.43,.055,.016,cream)
                        box(x+.18,271.04,top+.016,.055,.48,.016,cream)
                        box(x,270.81,top+.017,.38,.065,.018,cream)
                    for x in (side-4.61,side+4.61):handrail((x,270.4,top),(x,272.19,top),.87)


    def stairs_and_slabs():
        # Switchback wells. Lower and upper flights share an open half-landing;
        # cut the floor around the handrails instead of burying the stairs.
        for is_mem in [False,True]:
            x0,x1=(mw,me) if is_mem else (west,east)
            levels=mem_h if is_mem else floor_h
            wells=stairs[-1:] if is_mem else stairs[:-1]
            label='Memorial' if is_mem else 'Fuji'
            for i,h in enumerate(levels[:6]):
                part(1,'%s %dF halls'%(label,i+1))
                front=(243. if not i else 270.15)
                if not i and not is_mem:
                    plate(x0,x1,front,rear,h)
                elif not i:
                    # Real openings to the two B1 flights, supplied by TokyoBasement.
                    plate(x0,x1,front,278.,h)
                    plate(x0,x1,286.55,rear,h)
                    for a,b in [(mw,137.22),(144.78,194.22),(201.78,me)]:
                        plate(a,b,278.,286.55,h)
                else:
                    plate(x0,x1,front,278.,h)
                    holes=[(x-3.78,x+3.78,286.55) for x in wells]
                    if not is_mem and i==2:
                        holes.extend((x-11.75,x+11.75,289.6) for x in halls)
                    left=x0
                    for a,b,end in sorted(holes):
                        if not is_mem and i==1 and left< -53 and a> -43:
                            # Single slab under the Keio opening. This avoids
                            # the T joint on the precise survey line N=296.
                            plate(left,-53.,278.,rear,h)
                            plate(-53.,-43.,278.,307.5,h)
                            plate(-43.,a,278.,rear,h)
                        else:plate(left,a,278.,rear,h)
                        plate(a,b,end,rear,h)
                        for x in (a-.105,b+.105):
                            if x>b and end<288:
                                # Return into the two faces of the lift door
                                # pocket. No rail passes through the jamb.
                                handrail((x,278.,h),(x,278.47,h),1.09,1.65,fir)
                                handrail((x,278.842,h),(x,end,h),1.09,1.65,fir)
                            else:handrail((x,278.,h),(x,end,h),1.09,1.65,fir)
                        handrail((a,end+.105,h),(b,end+.105,h),1.09,1.65,fir)
                        if end>288.:
                            handrail((a,277.895,h),(b,277.895,h),1.09,1.65,fir)
                        left=b
                    plate(left,x1,278.,rear,h)
                for x in wells:
                    if i==5:
                        handrail((x-3.78,277.865,h),(x+.098,277.865,h))
                    if i<5:
                        top=levels[i+1]
                        mid=(top+h)/2
                        count=ceil((mid-h)/.18)
                        flight((x-1.895,stair_start,h),(x-1.895,stair_end,mid),3.63,count)
                        flight((x+1.895,stair_end,mid),(x+1.895,stair_start,top),3.63,count)
                        plate(x-3.75,x+3.75,stair_end,286.51,mid,(0xd4cbb8,1))
                        handrail((x-3.62,286.38,mid),(x+3.62,286.38,mid),1.08)
                        for dx in [-3.62,3.62]:
                            handrail((x+dx,283.75,mid),(x+dx,286.38,mid),1.08)
                        for dx in [-3.72,3.72]:
                            box(x+dx,285.997,mid-.405,.38,.58,.21,lit)
                        box(x,285.98,mid-.53,7.48,.61,.35,precast,2)
                    if i==0:
                        # Enclose the space under the returning stair.
                        box(x,286.76,h+2.10,7.6,.26,4.2,limestone,2)
                        box(x+1.89,278.18,h+.602,3.63,.27,1.204,fir,2)
                        for side in (-1,1):
                            box(x+side*3.75,282.36,h+1.06,.065,8.45,2.118,limestone,2)
                    # Outer frames and suspended wayfinding over each arrival.
                    box(x,277.62,h+3.10,7.535,.22,.682,indigo,2)
                    lettering('%dF  /  %s'%(i+1,'MEMORIAL 60' if is_mem else 'FUJI VIEW'),
                              (x,277.494,h+3.09),(0,-1),6.1,.37,lit)
                    for dx in [-3.21,3.21]:
                        box(x+dx,277.62,(h+levels[i+1]+3.08)/2,.051,.06,levels[i+1]-h-3.19,satin)
                    box(x-1.89,277.16,h+.012,3.04,.332,.024,amber)
                    # Boarding bays are authored by TokyoInterior on every public level.
                    # Structural shaft around the return and level supports.
                    for side in [-1,1]:
                        column(x+3.94*side,285.9,h,levels[i+1]-.36,.39,cream)
            # Seal the service block above the sixth public floor.
            plate(x0,x1,270.15,rear,levels[6],cream,.43,2)
        # At 1F preserve the 1 metre native descent between the stands.
        for i,h in enumerate(floor_h[1:6],1):
            part(1,'Memorial link %dF'%(i+1))
            plate(east,mw,271.,289.7,h)
            for n in (271.12,289.58):
                box((east+mw)/2,n,h+.22,mw-east,.25,.44,limestone,2)
                curtain(east,mw,n,h+.44,floor_h[i+1]-.36,2.9)
            for x in [106.5,119.5]:
                for n in [271.66,289.09]:
                    column(x,n,h,floor_h[i+1]-.36,.505,cream)
                    if i==1:column(x,n,.05,h-.36,.62,cream)
            box((east+mw)/2,281.1,floor_h[i+1]-.52,1.09,14.65,.34,lit)
        plate(east,mw,270.93,289.77,floor_h[6],cream,.36,2)

    def memorial():
        part(1,'Memorial free terrace and front hall')
        a,b=124.35,215.35
        mid=169.85
        for left,right in [(a,165.15),(174.55,b)]:
            mark=[left+(right-left)*j/4 for j in range(5)]
            blocks=[(u+1.12,v-1.12) for u,v in zip(mark,mark[1:])]
            # The free outdoor 2F terrace is not in the JRA ticket totals.
            bank(left,right,246.3,mem_h[0],mem_h[1],9,1.27,4,blocks,[],mem_h[0])
            plate(left,right,257.73,270.15,mem_h[1])
            # Full-depth terrace backs close this side of the lower bowl.
            for l,r in blocks:
                for j in range(9):
                    n=247.21+1.27*j;h=mem_h[0]+(j+1)*(mem_h[1]-mem_h[0])/9
                    box((l+r)/2,n,h+.427,r-l-.275,.421,.096,fir,2)
                    for k in range(4):
                        box(l+.43+(r-l-.86)*k/3,n,h+.192,.101,.254,.384,satin,2)
        for x in [165.26,174.44]:
            box(x,257.65,(mem_h[0]+mem_h[1]-.36)/2,.217,20.7,mem_h[1]-mem_h[0]-.37,precast,2)
            box(x,247.42,2.3,.31,.32,4.61,limestone,2)
            handrail((x,252.1,mem_h[1]),(x,257.72,mem_h[1]))
        plate(165.15,174.55,252.1,270.15,mem_h[1])
        curb(165.15,174.55,252.1,mem_h[1])
        sign(mid,251.97,3.89,8.5,1.04,'メモリアル 60','MEMORIAL GRANDSTAND    /   1F',(0,-1),indigo,True)
        for x in (mid-3.12,mid+3.12):
            box(x,260.78,4.889,.31,16.96,.132,lit)
        # The blue glazed wall is optically distinct from the open Fuji seats.
        for index,total,color in [(2,426,sea),(3,532,mint),(4,426,ocean),(5,426,plum)]:
            h=mem_h[index];premium=index>3
            rows=6 if premium else 5
            pitch=1.815 if premium else 1.29
            n=270.15-pitch*rows
            rise=.427 if premium else (.260 if index==2 else .374)
            low=h-rows*rise
            part(1,'Memorial %dF interior bowl'%(index+1))
            marks=[125.55+j*11.075 for j in range(9)]
            blocks=[(l+1.015,r-1.015) for l,r in zip(marks,marks[1:])]
            l,r=marks[0]-1.015,marks[-1]+1.015
            bank(l,r,n,low,h,rows,pitch,2 if index==2 else 3,blocks,[])
            plate(l,r,255.5,n,low)
            roof=mem_h[index+1]-(6*.427 if index>=3 and index!=5 else 5*.374 if index==2 else 0)
            if index<5:
                # Adjust the upper transom to the actual following floor lip.
                roof-=.36
            else:roof=32.67
            aperture=min(low+4.9,roof-.42)
            curtain(l,r,255.59,low+.365,aperture,3.165)
            box((l+r)/2,255.59,low+.1825,r-l,.319,.365,indigo,2)
            box((l+r)/2,255.59,(aperture+roof)/2,r-l,.297,roof-aperture,cream,2)
            for x in [l+.1,r-.1]:
                box(x,262.77,(low+roof)/2,.19,14.55,roof-low-.031,slate,2)
            handrail((l+.15,256.,low),(r-.15,256.,low),.93,2.91)
            slice_x(l,r,[(255.4,low-.36),(n,low-.36),(270.206,h-.41),(270.206,h-.77),
                         (n,low-.614),(255.4,low-.614)],limestone)
            part(2,'Memorial %dF seats'%(index+1),305)
            seating('Memorial-S' if premium else 'Memorial-smart',index+1,blocks,total,n,h,pitch,rise,rows,color,premium)
        part(1,'Memorial roof and observation booth')
        slice_x(mw-1,me+1,[(244.,31.2),(244.,32.7),(264.,36.7),(290.5,36.2),
                            (297.,34.1),(297.,33.555),(270.15,33.555),(255.4,32.67)],(0x77978e,3))
        for n in [244.16,244.66,245.16]:
            box((mw+me)/2,n,31.44,me-mw+1.89,.191,.35,cream)
        for j in range(15):
            x=mw+1+j*(me-mw-2)/14
            beam((x,244.75,31.28),(x,255.52,32.69),.27,.34,cream)
            beam((x,245.,32.9),(x,264,36.715),.21,.09,satin)
        for x in [mw+4,me-3.8]:
            box(x,273.,37.,4.6,6.5,2.06,cream,2)
            box(x,273.,38.41,5.91,7.19,1.56,glass,2)
            box(x,273.,39.26,6.35,7.81,.22,satin)
            tube((x,273.,39.29),(x,273.,50.19),.22,satin,0,8)
            for i in range(4):
                box(x,273,40.5+i*1.69,1.61,.17,.125,cream)


    def walks():
        def stair_path(x,low=0,high=5):
            floors=mem_h if x>mw else floor_h
            p=[(x-1.895,spine,floors[low])]
            for i in range(low,high):
                if i>low:p.append((x-1.895,276.41,floors[i]))
                mid=(floors[i]+floors[i+1])/2
                p.extend([(x-1.895,277.67,floors[i]),(x-1.895,283.94,mid),
                          (x-1.895,285.026,mid),(x+1.895,285.026,mid),
                          (x+1.895,283.94,mid),(x+1.895,277.69,floors[i+1]),
                          (x+1.895,276.41,floors[i+1])])
            p.append((x+1.895,spine,floors[high]))
            return p
        h0,h2,h3,h4,h5,h6=floor_h[:6]
        # Main continuous visit. Only the origin is intended as a spawn.
        route=[(-184.5,243.76,h0),(-184.5,spine,h0)]+stair_path(-199.)
        route.extend([(-184.5,spine,h6),(-184.5,270.37,h6),(-184.5,260.74,h6-2.4),
                      (-184.5,259.56,h6-2.4),(-164.5,259.56,h6-2.4),(-164.5,260.74,h6-2.4),
                      (-164.5,270.37,h6),(-164.5,spine,h6),(113.5,spine,h6),
                      (169.85,spine,h6),(169.85,270.36,h6),(169.85,259.1,h6-6*.427),
                      (169.85,257.42,h6-6*.427),(169.85,259.1,h6-6*.427),
                      (169.85,270.36,h6),(169.85,spine,h6)])
        route+=list(reversed(stair_path(172.)))+[(169.85,spine,mem_h[0]),(169.85,244.55,mem_h[0])]
        points('stand-grand',route)
        points('stand-south',[
            (-184.5,243.76,h0),(-204.5,243.76,h0),(-204.5,244.65,h0),
            (-204.5,251.31,(h0+h2)/2),(-204.5,252.29,(h0+h2)/2),(-204.5,258.65,h2),
            (-204.5,260.19,h2),(-204.5,270.35,h3),(-204.5,spine,h3),
            (-224.5,spine,h3),(-224.5,270.35,h3),(-224.5,260.19,h2),
            (-224.5,259.25,h2),(-184.5,259.25,h2),(-184.5,spine,h2)]+
            list(reversed(stair_path(-199.,0,1)))+[(-184.5,spine,h0),(-184.5,243.76,h0)])
        for x,code in [(-285.,'west'),(-111.,'middle'),(-38.,'east'),(65.,'link')]:
            path=stair_path(x)
            points('stand-'+code,path+list(reversed(path[:-1])))
        points('stand-link-2',[(55.5,251.1,h2),(55.5,spine,h2),(113.,spine,h2),
                               (169.85,spine,h2),(169.85,253.55,h2)])
        points('stand-upper',[(15.5,spine,h4),(15.5,270.31,h4),(15.5,262.56,h4-6*.383),
                              (15.5,261.64,h4-6*.383),(35.5,261.64,h4-6*.383),
                              (35.5,262.56,h4-6*.383),(35.5,270.31,h4),(35.5,spine,h4)])
        points('stand-row',[(-204.5,251.55,(h0+h2)/2),(-199.5,251.55,(h0+h2)/2)])
        points('stand-underpass',[(1.,243.754,h0),(-24.5,243.754,h0),(-24.5,spine,h0)])
        view('stand-front',(-251.,187.,2.12),(-167.4,264.,16.6),52)
        view('stand-east',(238.,198.,14.2),(91.,265.,21.6),53)
        view('stand-roof',(-380.,102.,147.),(-93.,264.,20.),47)
        view('stand-apron',(-183.,243.61,2.69),(-185.,255.1,4.53),58)
        view('stand-seats',(-193.5,259.19,h2+1.57),(-215.6,265.58,h2+3.15),57)
        view('stand-fuji',(-184.5,267.3,h6-.82+1.62),(-222.,182.,2.),57)
        view('stand-memorial',(169.85,267.62,h6+1.15),(147.,232.,15.),58)
        view('stand-stairs',(-202.32,272.03,h3+1.62),(-198.14,281.,h3+2.36),58)
        view('stand-west',(-239.,279.1,h2+1.63),(-238.,285.,h2+5.08),77)
        view('stand-east-hall',(-6.,293.61,h3+1.62),(-2.,281.,h3-.46),61)
        view('stand-concourse',(-184.5,273.64,h0+1.62),(-220.,275.7,h0+1.54),65)
        view('stand-link',(108.,277.1,h2+1.64),(148.,274.,h2+1.53),57)
        view('stand-elevator',(68.12,273.2,h4+1.62),(71.,278.81,h4+1.69),59)
        return [('富士看台','Fuji View',(-184.5,259.65,h2),178),
                ('富士指定席','Fuji Reserve',(-184.5,259.64,h6-2.4),201),
                ('纪念看台','Memorial 60',(169.85,257.63,h6-6*.427),204),
                ('西厅','West Hall',(-238.,275.8,h2),358),
                ('东厅','East Hall',(-2.,291.8,h3),178),
                ('连廊','East Link',(113.45,274.55,h2),89)]


    def big_roof():
        part(1,'Fuji suspended roof')
        # Main cantilever. Stabiliser and fins project off the white fascia.
        # The exterior of the service floors is sealed above the public decks.
        l,r=-310.2,104.5
        middle=(l+r)/2;span=r-l
        box(middle,283.,36.17,span-.19,26.,5.23,slate,2)
        for y,signum in [(270.,-1),(296.,1)]:
            box(middle,y+signum*.06,35.92,span-.3,.21,3.69,glass,2)
            for yy,hh,thick,col in [(.21,33.79,.76,cream),(.24,35.84,.12,satin),(.3,38.13,.76,cream)]:
                box(middle,y+signum*yy,hh,span+.02,.38,thick,col,2)
            for k in range(87):
                x=l+.4+(span-.8)*k/86
                box(x,y+signum*.145,35.94,.121,.114,3.74,satin)
        slice_x(l+.043,r-.043,[(254.5,37.87),(255.5,37.54),(270.1,37.54),
                     (270.1,38.77),(257.,39.)],cream,2)
        box(middle,254.65,38.63,span-.1,.38,.81,glass)
        box(middle,254.59,38.17,span,.56,.252,satin)
        for k in range(66):
            x=l+.93+(span-1.86)*k/65
            box(x,254.48,38.66,.072,.116,.725,satin)
        slice_x(l,r,[(238.3,43.625),(257.,41.54),(279.6,41.26),
                      (297.31,39.09),(297.31,38.58),(270.,38.58),(254.,40.44),
                      (238.3,42.94)],(0xb2c1bd,3),2)
        # 45 m to the leading edge from the primary suspension line.
        for j in range(7):
            n=234.685+j*.53;h=42.26+.337*(n-234.685)
            slice_x(l,r,[(n-.072,h-.21),(n+.135,h+.178),(n+.252,h+.178),
                         (n+.054,h-.233)],cream,2)
        for n,h in [(234.66,42.23),(238.31,43.18)]:
            box(middle,n,h,span+.4,.21,.366,cream,2)
        # Braced roof modules span the whole bowl, including both end panels.
        for j in range(27):
            x=l+.36+(span-.72)*j/26
            beam((x,234.54,42.37),(x,239.24,43.45),.233,.287,cream,2)
            beam((x,238.35,42.99),(x,254.6,40.51),.195,.221,satin,2)
            beam((x,255.,38.84),(x,270.4,38.33),.49,.335,graphite)
            beam((x,254.6,40.51),(x,270.4,38.49),.235,.297,satin)
            for nn in [243.,249.54,253.6]:
                box(x,nn,42.82-(nn-238.3)*.156,1.95,.45,.205,lit)
            if j%2==1:continue
            mast=(x,279.6,51.48)
            beam((x,278.35,40.6),mast,.64,.57,cream,2)
            beam((x,282.54,40.6),mast,.36,.39,satin,2)
            beam((x,278.73,46.8),(x,280.94,46.8),.31,.31,satin)
            for dx in [-.26,.26]:
                for n,h in [(239.42,43.36),(251.31,42.11),(296.,39.05)]:
                    tube((x+dx,279.6,51.26),(x+dx,n,h),.103,graphite,2,6)
                    beam((x+dx,n,h),(x+dx*.5,n+.8,h+.174),.21,.22,cream)
            for n,h in [(251.25,42.),(239.66,43.32),(295.66,39.1)]:
                box(x,n,h,.87,1.79,.526,cream)
            box(x,279.6,51.49,.89,.76,.239,cream)
        for j in range(4):
            xx=-295.435+j*124.
            tube((xx,275.1,41.14),(xx,275.1,56.625),.167,satin,2)
            for k in range(3):
                box(xx,275.1,43.7+1.66*k,1.04,.21,.145,satin)
        section_name='Fuji viewing and press rooms'
        part(1,section_name)
        # Announcers' room projects from the otherwise uninterrupted glass belt.
        box(-210.88,263.,34.19,24.8,14.19,1.66,cream,2)
        box(-210.88,262.9,35.9,23.,13.83,2.73,glass,2)
        for j in range(12):
            box(-222.+j*2.04,255.99,36.12,.127,.194,2.27,cream)
        box(-210.88,255.79,35.,24.9,.46,.33,fir)
        box(-210.88,262.94,37.36,24.3,14.06,.28,cream,2)
        lettering('TOKYO  RACECOURSE',(-210.88,255.876,34.35),(0,-1),21.34,.815,indigo)
        # Glazed terminal and side screens under the overhang.
        for x in [west+.11,east-.11]:
            box(x,279.,36.62,.24,34.,4.29,slate,2)
            for n in [265.,270.,275.,280.,285.,290.,295.]:
                box(x,n,36.84,.269,.155,4.06,satin)
            for h in (34.57,36.76,38.805):
                box(x,279.,h,.295,33.98,.115,cream)

    def facades():
        # Perimeter panels always terminate at a real opening or a post.
        # At the link and at the horse ring the galleries remain open.
        for is_mem in [False,True]:
            levels=mem_h if is_mem else floor_h
            l,r=(mw,me) if is_mem else (west,east)
            name='Memorial' if is_mem else 'Fuji'
            for i,h in enumerate(levels[:6]):
                part(1,'%s %dF exterior bays'%(name,i+1))
                top=levels[i+1]-.36
                # End walls at the gallery. The first floor is open between stands.
                for x in [l+.097,r-.097]:
                    through=(x<l+.2 if is_mem else x>r-.2)
                    front=(243. if i==0 else 270.15)
                    spans=[(front,rear-.376)]
                    if through:spans=[(front,271.),(289.7,rear-.376)] if i>0 else [(front,270.),(289.7,rear-.376)]
                    if i==0 and ((not is_mem and x<l+.2) or (is_mem and x>r-.2)):
                        spans=[(front,rear-.376)]
                    if not is_mem and i==1 and x<l+.2:
                        spans=[(260.2,270.55),(278.55,rear-.376)]
                    for p,q in spans:
                        box(x,(p+q)/2,(h+top)/2,.194,q-p,top-h,slate if is_mem else limestone,2)
                        box(x,(p+q)/2,h+.44,.263,q-p-.012,.184,fir,2)
                        if q-p>4.:
                            box(x,(p+q)/2,h+(top-h)*.59,.258,q-p-.38,(top-h)*.465,glass,2)
                            for j in range(ceil((q-p)/3.)):
                                box(x,p+.18+j*3.,(top+h)/2,.276,.121,top-h-.075,cream)
                cols=9 if is_mem else 40
                for k in range(cols):
                    x0=l+(r-l)*k/cols
                    x1=l+(r-l)*(k+1)/cols
                    mid=(x0+x1)/2
                    open_bay=not is_mem and ((i in (0,1) and any(abs(mid-x)<7.28 for x in (-238.,-184.,-145.,-96.,-3.,55.))))
                    if not is_mem and i==1 and x0< -48.<x1:open_bay=True
                    if open_bay:
                        for x in [x0+.17,x1-.17]:
                            box(x,rear-.18,(h+top)/2,.33,.37,top-h-.035,limestone,2)
                        box(mid,rear-.14,top-.36,x1-x0,.46,.72,cedar,2)
                        continue
                    sill=.50 if i in (1,2) else .93
                    box(mid,rear-.18,h+sill/2,x1-x0,.36,sill,oxblood if not is_mem else slate,2)
                    box(mid,rear-.18,top-.237,x1-x0,.35,.474,cream,2)
                    curtain(x0,x1,rear-.136,h+sill,top-.474,2.83)
                box((l+r)/2,rear+.098,h-.096,r-l-.076,.233,.345,cream,2)
                box((l+r)/2,rear+.175,h-.345,r-l-.14,.256,.144,fir)
        # Activity under the rear eaves and around the opened 2F doors.
        part(1,'Fuji rear arcades')
        for j in range(41):
            x=west+(east-west)*j/40
            box(x,296.235,16.08,.342,.46,30.23,limestone,2)
            for h in floor_h[1:]:
                box(x,296.18,h-.24,.592,.58,.52,cream,2)
        for center in halls:
            box(center,296.621,16.09,22.15,.595,1.52,indigo,2)
            lettering('WEST HALL' if center< -100 else 'EAST HALL',(center,296.936,16.12),(0,1),15.93,.864,lit)
            for k in range(16):
                x=center-10.71+1.428*k
                box(x,296.54,21.7,.196,.47,9.86,cream)


    def clockface(x,n,h,r,face):
        # Applied bronze dial rim, radial indices and a pair of hands.
        tube((x,n,h),(x,n+face*.18,h),2*r,brass,2,32)
        tube((x,n+.166*face,h),(x,n+.212*face,h),2*r-.186,cream,0,32)
        for j in range(12):
            angle=2*pi*j/12
            u=sin(angle);v=cos(angle)
            beam((x+.72*r*u,n+.229*face,h+.72*r*v),
                 (x+.862*r*u,n+.229*face,h+.862*r*v),.036,.044,graphite)
        for theta,length,off in [(1.05,.57,.261),(-1.54,.722,.301)]:
            beam((x,n+face*off,h),(x+r*length*sin(theta),n+face*off,h+r*length*cos(theta)),.063,.058,graphite)
        tube((x,n+.18*face,h),(x,n+.332*face,h),.159,brass)

    def feature_halls():
        # 2F/3F East and West Hall double-height volumes. No public floor
        # crosses the empty space; the balcony frame follows the opening.
        h=floor_h[1];ceiling=floor_h[3]-.36
        for center,title,code in [(-238.,'ウエストホール','WEST HALL'),(-3.,'イーストホール','EAST HALL')]:
            part(1,code+' double height foyer')
            x=center
            # East uses oxidised green panels and pale green timber.
            # West has stained wood, warm arch returns and bronze fanlights.
            west_hall=x<-100
            upright=(0x884527,10) if west_hall else (0x17654c,3)
            edging=(0x553426,10) if west_hall else (0x358965,3)
            lintel=(0x6e432c,10) if west_hall else (0x154639,3)
            for d in [-1,1]:
                for y in [278.52,284.,289.07]:
                    k=x+d*11.08
                    column(k,y,h,ceiling,.792,limestone)
                    tube((k,y,h+.049),(k,y,h+.56),.982,fir,2,12)
                    tube((k,y,ceiling-.64),(k,y,ceiling-.26),1.087,brass,0,12)
                # Tall arched returns around the information board.
                xside=x+d*10.47
                box(xside,283.94,h+2.83,.31,8.42,5.66,upright,2)
                for y in (280.31,287.57):
                    box(xside-d*.17,y,h+2.97,.366,.563,5.915,edging,2)
                    for k in [-1,1]:
                        box(xside-d*.378,y+k*.163,h+2.955,.061,.071,5.067,brass)
                    box(xside-d*.187,y,h+.385,.485,.731,.758,limestone,2)
                    box(xside-d*.19,y,h+5.74,.435,.846,.35,cream)
                for u0,h0,span,rise,col,t in [(xside-d*.19,h+5.71,7.27,2.09,cream,.458),
                                             (xside-d*.20,h+5.68,6.41,1.74,brass,.165)]:
                    pts=[(u0,283.94+span*.5*cos(pi*j/16),h0+rise*sin(pi*j/16)) for j in range(17)]
                    for j,(p,q) in enumerate(zip(pts,pts[1:])):
                        beam(p,q,t+.006*(j%2),t,col)
                # Radial timber/painted mullions split a recessed glazed fan.
                s0=xside-d*.139
                for j in range(16):
                    def arc(theta):
                        return (s0,283.94+3.197*cos(theta),h+5.68+1.734*sin(theta))
                    p,q=arc(pi*j/16),arc(pi*(j+1)/16)
                    slice_x(s0-.018,s0+.018,[(283.94,h+5.68),p[1:],q[1:]],mist if j%2 else glass,0)
                    if j%2==0 and j>0:
                        beam((s0-d*.079,283.94,h+5.68),
                             (s0-d*.079,p[1],p[2]),.088,.072,edging)
                box(s0-d*.064,283.94,h+5.645,.187,6.471,.125,brass)
                box(xside-d*.192,283.94,h+3.464,.157,6.68,3.83,graphite,2)
                box(xside-d*.279,283.94,h+3.46,.071,6.28,3.47,ink)
                lettering('TOKYO',(xside-d*.324,283.94,h+4.17),(-d,0),4.27,.572,lit)
                lettering('TURF   /   2400 m',(xside-d*.325,283.94,h+3.38),(-d,0),5.38,.26,amber)
                for j in range(5):
                    ns=286.45-j*.146
                    beam((xside-d*.326,281.21,h+2.22+j*.132),
                         (xside-d*.326,ns,h+2.41+j*.133),.026,.06,cedar if j%2 else satin)
            for n in [278.,289.61]:
                box(x,n,floor_h[2]-.34,23.46,.35,.712,lintel,2)
                box(x,n,floor_h[2]-.695,23.41,.404,.104,brass)
            for d in [-1,1]:
                box(x+d*11.59,283.77,floor_h[2]-.34,.33,11.19,.711,lintel,2)
                box(x+d*11.59,283.77,floor_h[2]-.716,.414,11.41,.114,brass)
            for j in range(7):
                k=x-9.+3*j
                box(k,283.8,ceiling-.236,.39,11.57,.482,edging,2)
                if j<6:
                    for m in (279.13,282.23,285.37,288.47):
                        box(k+1.5,m,ceiling-.237,2.621,.218,.355,upright)
                        box(k+1.5,m,ceiling-.443,2.519,.141,.074,brass)
                for y in (280.5,287.1):
                    box(k,y,ceiling-.52,.28,3.39,.098,lit)
            # Clock with suspended bilingual sign between the two stair cores.
            box(x,283.8,h+7.556,.245,.158,4.062,satin,2)
            for side in [-1,1]:
                clockface(x,283.8+side*.066,h+6.934,1.15,side)
            box(x,283.8,h+5.07,9.16,.245,1.23,lintel,2)
            for side in [-1,1]:
                n=283.8+side*.139
                lettering(title,(x,n,h+5.27),(0,side),7.86,.518,lit)
                lettering(code,(x,n,h+4.788),(0,side),6.21,.22,brass)
            for x0 in (x-4.,x+4.):
                tube((x0,283.8,h+5.67),(x0,283.8,ceiling),.061,satin,2)
            # The compass is flush with the floor and visible from the mezzanine.
            for j in range(36):
                angle=2*pi*j/36;b=angle+2*pi/36
                def p(ang,r):return site(x+r*cos(ang),283.8+r*sin(ang),h+.008)
                mesh([p(angle,3.49),p(angle,3.89),p(b,3.89),p(b,3.49)],[(0,1,2,3)],brass if j%2 else fir)
                if j%3==0:mesh([p(angle-.18,.67),p(angle,3.48),p(angle+.18,.67)],[(0,1,2)],fir if j%6 else brass)

    def kiosks():
        for i,h in enumerate(floor_h[:6]):
            part(2,'Concourse %dF service bays'%(i+1),235)
            ceiling=floor_h[i+1]-.36
            for j,x in enumerate(FOYER_GRID):
                if x>east:
                    h=mem_h[i]
                if x>east and i==0:continue  # basement stairs
                if j in INTERIOR_BAYS[i]:continue
                ht=ceiling-h
                cafe=j in INTERIOR_COUNTERS[i]
                tint=oxblood if cafe else limestone
                box(x,284.28,h+ht/2,13.38,3.78,ht,tint,2)
                for side in (-1,1):
                    rimx=x+6.112*side
                    box(rimx,282.054,h+ht*.5,.463,.61,ht-.021,cream,2)
                    box(rimx,281.952,h+.398,.61,.836,.789,slate,2)
                    box(rimx,282.,h+ht-.37,.71,.87,.411,limestone,2)
                if cafe:
                    box(x,282.29,h+1.933,11.78,.245,2.222,walnut,2)
                    box(x,281.54,h+.509,11.62,1.22,1.014,ash,2)
                    box(x,281.55,h+1.062,11.814,1.361,.114,cream,2)
                    for j2 in [-1,0,1]:
                        xx=x+j2*3.645
                        box(xx,282.09,h+1.994,3.338,.214,1.343,ink,2)
                        box(xx,281.963,h+2.448,3.227,.057,.353,fir)
                        lettering(('MENU','ORDER','PICK UP')[j2+1],(xx,281.918,h+2.447),
                                  (0,-1),2.831,.211,lit)
                        for a in range(3):
                            box(xx-.289,281.955,h+2.124-a*.248,1.769-.239*a,.061,.047,cream)
                            box(xx+1.098,281.954,h+2.124-a*.248,.201,.063,.075,amber)
                        box(xx,281.54,h+1.184,.7,.46,.148,graphite,2)
                        box(xx,281.63,h+1.37,.632,.16,.315,ink,2)
                    label=INTERIOR_COUNTERS[i][j]
                else:
                    box(x,282.24,h+1.56,11.516,.42,2.34,slate,2)
                    for k in range(7):
                        xx=x-4.75+k*1.585
                        box(xx,281.92,h+.956,1.386,.552,1.91,cream,2)
                        box(xx,281.63,h+1.36,1.134,.16,.755,graphite,2)
                        box(xx,281.524,h+1.36,.926,.068,.591,screen)
                        box(xx,281.436,h+.912,1.409,.505,.115,fir,2)
                        box(xx,281.583,h+.654,.633,.152,.076,ink)
                        box(xx,282.013,h+2.254,1.348,.169,.335,cedar)
                    label='%03d    /    TICKETS'%(100*(i+1)+j+1)
                box(x,281.996,h+2.982,11.68,.529,.711,indigo if not cafe else fir,2)
                lettering(label,(x,281.714,h+2.996),(0,-1),8.89,.384,lit)
                box(x,281.693,h+2.676,11.38,.141,.064,brass)
                # Display wall on the back of each service bay.
                box(x,286.25,h+1.66,10.745,.276,1.58,graphite,2)
                for k in [0,1,2]:
                    xx=x+3.55*(k-1)
                    box(xx,286.416,h+1.694,3.382,.117,1.371,(0x345d67,5))
                    for a in range(3):
                        box(xx-.156,286.49,h+2.053-.34*a,2.29-.28*a,.079,.041,lit)
            # Suspended linear lighting and pier markers at the gallery edge.
            h=floor_h[i]
            for j in range(54):
                x=-305.65+j*9.762
                if 101.<x<126. or x>215.:continue
                y=272.45
                # All portals and the six ways from the foot of the stairs are open.
                if all(abs(x-v)>1.31 for v in throats+stairs+[-204.5,-224.5,15.5,35.5,169.85,1.]):
                    fl=mem_h[i] if x>mw else h
                    column(x,y,fl,ceiling,.495,limestone)
                    tube((x,y,fl+1.902),(x,y,fl+2.47),.527,indigo if x>mw else fir,2,12)
                    if j%2==1:
                        for d in [-1,1]:
                            lettering(str(j+1),(x+.283*d,y,fl+2.182),(d,0),.36,.272,lit)
                for yy in (274.41,291.79):
                    box(x,yy,ceiling-.149,7.735,.521,.308,slate)
                    box(x,yy,ceiling-.353,7.491,.299,.119,lit)
            stripe=HALL_ACCENTS[i]
            for x in [-269.,-230.,-179.,-129.,-78.,-23.,20.,80.,148.,189.]:
                fl=mem_h[i] if x>mw else h
                for d in [-1,1]:
                    box(x,274.57+d*1.83,(fl+ceiling+3.02)/2,.053,.053,ceiling-fl-2.92,satin)
                box(x,274.57,fl+3.092,.206,4.832,.818,stripe,2)
                # Keep floor identifiers readable from both directions.
                box(x,274.57,fl+2.669,.167,4.441,.043,lit)
                for d in [-1,1]:
                    box(x+.108*d,274.57+.006*d,fl+3.153,.021,.063,.434,brass)
                    lettering('%dF'%(i+1),(x+d*.127,274.57+.958*d,fl+3.133),
                              (d,0),1.533,.498,lit)
                    lettering('EAST' if d<0 else 'WEST',(x+d*.127,274.57-1.163*d,fl+3.135),
                              (d,0),1.713,.345,lit)
                    box(x+.102*d,274.57,fl+2.767,.06,4.64,.063,brass)


    def paddock():
        # Northern court. The footprint behind the measured apron is an
        # interpretation of the JRA map. The public entry and balcony loop
        # around the ring, without opening the horse paddock to pedestrians.
        part(1,'Parade court and two level entry')
        h,k=floor_h[:2]
        if horseway:
            # Leave a true opening through the paving and the slab soffit.
            for a,b,n,m in [(west,east,rear,307.9),(west,east,312.3,389.),
                            (west,-157.,307.9,312.3),(-126.,east,307.9,312.3)]:
                plate(a,b,n,m,h,(0xb9b4a8,21),.485)
        else:
            plate(west,east,rear,389.,h,(0xb9b4a8,21),.485)
        plate(mw,me,rear,337.,mem_h[0],(0xb1aca1,21),.475)
        # Public ground surface of the 1F gap between the 2 buildings.
        # Continue the descent after the end of the original ground.
        def ramp(a,b,n0,n1,ha,hb):
            upper=[site(u,n,y) for u,n,y in [(a,n0,ha),(b,n0,hb),(b,n1,hb),(a,n1,ha)]]
            prism([p-Z*.411 for p in upper],upper,paving,1,precast)
        ramp(east,110.25,302.71,337.,h,mem_h[0])
        plate(110.25,mw,302.71,337.,mem_h[0])
        # Ring-view balcony spans only a narrow strip next to the stand.
        plate(-256.,-53.,296.,307.5,k,limestone)
        plate(-43.,16.,296.,307.5,k,limestone)
        plate(-206.,-193.,307.5,355.,k,limestone)
        plate(-88.,-75.,307.5,355.,k,limestone)
        plate(-206.,-75.,355.,365.,k,limestone)
        plate(-149.,-133.,365.,386.,k,limestone)
        for y,spans in [(307.5,[(-256.,-206.),(-193.,-88.),(-75.,-53.),(-43.,16.)]),
                        (355.,[(-193.,-88.)]),(365.,[(-206.,-149.),(-133.,-75.)])]:
            for a,b in spans:handrail((a,y,k),(b,y,k),1.12,2.56)
        for x,n0,n1 in [(-206.,307.5,365.),(-193.,307.5,355.),(-88.,307.5,355.),(-75.,307.5,365.),
                       (-149.,365.,386.),(-133.,365.,386.),(-256.,296.,307.5),(16.,296.,307.5)]:
            if x in (-149.,-133.):
                handrail((x,n0,k),(x,371.6,k),1.09,2.55)
                handrail((x,379.61,k),(x,n1,k),1.09,2.55)
            else:handrail((x,n0,k),(x,n1,k),1.09,2.55)
        # The rear ticket hall meets a broad flight down to court level.
        for x in [-201.,-81.]:
            for n in [306.63,321.,338.,356.]:
                column(x-4.,n,h,k-.36,.76,limestone)
                column(x+4.,n,h,k-.36,.76,limestone)
                box(x,n,k-.636,11.32,.89,.566,precast,2)
        for x in (-248.,-218.,-188.,-158.,-126.,-96.,-56.,-26.,6.):
            column(x,305.61,h,k-.36,.83,limestone)
            box(x,302.1,k-.623,.819,10.21,.54,precast,2)
        for x in [-186.,-164.,-140.,-116.,-93.]:
            column(x,363.86,h,k-.36,.88,limestone)
            box(x,360.12,k-.591,.893,9.69,.476,precast,2)
        # Two parallel ramps join the 2F entrance in the east/west direction.
        for x0,x1 in [(-200.,-149.),(-82.,-133.)]:
            a,b=sorted((x0,x1))
            ramp(a,b,371.6,379.61,h if a==x0 else k,k if b==x1 else h)
            for n in (371.73,379.49):
                handrail((x0,n,h),(x1,n,k),1.09,2.3)
                beam((x0,n,h-.3),(x1,n,k-.3),.195,.476,precast,2)
            for j in range(1,5):
                for n in (372.1,379.11):
                    column(x0+(x1-x0)*j/5,n,h,h+(k-h)*j/5-.398,.396,cream)
            # Block the space with low overhead clearance below the ramp.
            ux=sorted((x0+(x1-x0)*.106,x0+(x1-x0)*.659))
            corners=[(ux[0],371.62),(ux[1],371.62),(ux[1],379.59),(ux[0],379.59)]
            prism([site(x,n,h-.015) for x,n in corners],
                  [site(x,n,h+(x-x0)/(x1-x0)*(k-h)-.404) for x,n in corners],limestone,2)
        # Wide ceremonial portal and steel/glass entrance canopy.
        for x in (-148.17,-133.83):
            for n in (365.44,375.1,385.22):
                column(x,n,h,k-.36,.876,limestone)
                column(x,n,k,k+5.01,.581,limestone)
        handrail((-148.963,385.88,k),(-133.037,385.88,k),1.08,1.79,fir)
        box(-141.,375.46,k+5.02,17.63,22.74,.26,cream,2)
        for j in range(9):
            x=-148.99+2.*j
            box(x,375.44,k+5.24,.216,22.72,.354,fir)
            if j<8:box(x+1.,375.42,k+5.18,1.765,22.38,.14,mist)
        for n in (365.1,375.,385.85):
            box(-141.,n,k+4.791,16.37,.332,.45,graphite,2)
        sign(-141.,385.72,k+4.05,15.823,1.419,'パドック','PADDOCK',(0,1),fir,True)
        sign(-141.,385.542,k+4.05,15.823,1.419,'パドック','PADDOCK',(0,-1),fir,True)
        # Paddock weather shelter, outside the Keio station access gates.
        for x in (-145.3,-136.7):
            box(x,383.8,k+.44,5.204,.36,.89,limestone,2)
            box(x,383.8,k+.932,5.353,.41,.102,teak,2)
        # Side rails and retaining walls enclose the modelled court.
        for l,r,y in [(west,east,389.),(mw,me,337.)]:
            z=h if l==west else mem_h[0]
            box((l+r)/2,y-.13,z+.522,r-l,.26,1.044,fir,2)
            for x in [l+.113,r-.113]:
                y0=337. if x>100. and x<110. else 296.
                if y>y0+1:
                    box(x,(y+y0-.26)/2,z+.53,.219,y-y0-.26,1.046,fir,2)
        handrail((east,336.93,h),(110.25,336.93,mem_h[0]))
        handrail((110.25,336.93,mem_h[0]),(mw,336.93,mem_h[0]))
        # Central parade ring. The long flats are linked by elliptical ends.
        part(1,'Parade ring and railings')
        cx,cn=-140.5,331.35
        def outline(dx,dy,z):
            path=[]
            for k in range(25):
                ang=pi*(k/24-.5)
                path.append((cx+22.25+dx*cos(ang),cn+dy*sin(ang),z))
            for k in range(25):
                ang=pi*(k/24+.5)
                path.append((cx-22.25+dx*cos(ang),cn+dy*sin(ang),z))
            return path
        bands=[(22.6,18.3,(0x5d8556,4)),(21.71,17.41,(0xb59461,6)),(15.66,11.36,(0x8ca769,4))]
        for layer,(dx,dy,col) in enumerate(bands):
            z=h+.029+layer*.025
            shape=outline(dx,dy,z)
            polygon([(x,y) for x,y,_ in shape],z-.086,z,col,0)
            if layer==1:continue
            for a,b in zip(shape,shape[1:]+shape[:1]):
                if horseway and layer==0 and abs(a[1]-313.05)<.001 and abs(b[1]-a[1])<.001:
                    handrail(a,(-124.85,a[1],z),1.19,2.042,cream)
                    handrail((-119.99,a[1],z),b,1.19,2.042,cream)
                else:
                    handrail(a,b,1.19 if layer==0 else .703,2.042,cream if layer==0 else fir)
        for j in range(23):
            x=cx-22.+2*j
            for n in [cn+17.86,cn-17.86]:
                if horseway and n<cn and -125.<x<-119.9:continue
                box(x,n,h+.345,1.888,.495,.557,(0x517949,4),2)
        box(cx,cn,h+.788,23.,.83,1.42,fir,2)
        lettering('TOKYO    RACECOURSE',(cx,cn-.423,h+.797),(0,-1),19.12,.76,lit)
        for x in [-220.,-57.]:
            for n in [317.,332.,347.]:
                box(x,n,h+.264,10.42,3.26,.528,limestone,2)
                box(x,n,h+.701,10.14,3.02,.547,(0x47784f,4),2)
                for d in [-1,1]:
                    box(x+d*2.45,n+1.78,h+.414,3.434,.54,.097,ash,2)
                    for signum in [-1,1]:
                        box(x+d*2.45+signum*1.441,n+1.78,h+.194,.15,.47,.378,satin,2)

    def back_routes():
        a,b=floor_h[:2]
        points('stand-parade',[(-203.1,376.53,a),(-200.1,376.53,a),(-148.74,376.53,b),
             (-141.,376.53,b),(-141.,360.04,b),(-199.5,360.04,b),(-199.5,302.42,b),
             (-184.5,302.42,b),(-184.5,291.7,b),(-184.5,spine,b),(-184.5,251.15,b)])
        points('stand-rear',[(-184.5,291.74,a),(-184.5,302.22,a),(-192.,302.22,a),
             (-192.,359.8,a),(-90.,359.8,a),(-90.,302.22,a),(-96.,302.22,a),(-96.,291.74,a)])
        view('stand-paddock',(-195.2,306.41,b+1.66),(-128.,335.,2.55),57)
        view('stand-rear',(-212.,368.,12.42),(-130.,296.,13.8),56)
        view('stand-entrance',(-158.,386.,9.36),(-141.,380.,8.31),60)


    def forecourt_details():
        part(2,'Pedestrian approach and ring furniture',245)
        h,k=floor_h[:2]
        for x in [-205.76,-193.24,-87.76,-75.24]:
            box(x,331.25,k+.018,.198,46.76,.036,limestone)
            for i in range(14):
                box(x,308.88+i*3.4,k+.041,.137,.612,.018,brass)
        for y in [307.14,355.31]:
            box(-140.5,y,k+.014,104.58,.272,.028,fir)
        # Track-colour strips and flush stone expansion joints on the public loop.
        for x in [-201.25,-82.6]:
            for j in range(2):
                box(x+j*.236,331.29,k+.008,.133,48.1,.016,amber if j==0 else fir)
        for j in range(40):
            x=-251.3+6.632*j
            box(x,301.74,k+.005,.034,11.398,.014,(0x847d71,1))
        for j in range(34):
            x=-202.22+3.719*j
            box(x,360.,k+.005,.035,9.96,.014,(0x847d71,1))
        for x in [-188.,-173.,-108.,-93.]:
            box(x,361.98,k+.38,6.1,1.635,.76,limestone,2)
            box(x,361.98,k+.789,6.265,1.764,.099,ash,2)
            box(x,361.98,k+.975,5.835,1.405,.297,(0x486b43,4),2)
            for j in [-2,-1,0,1,2]:
                tube((x+j,361.98,k+1.04),(x+j,361.98,k+1.25),.45,(0x768f50,4),0,8)
        # Race-day rail labels and fixed cameras. Keep the track sightline clear.
        for x in [-272.,-214.,-148.,-94.,-54.,-28.,26.,62.,146.,203.]:
            z=h if x<mw else mem_h[0]
            if horseway and x==-148.:continue
            n=312.5 if x<-200 or x> -75. else 311.45
            tube((x,n,z+.047),(x,n,z+4.82),.157,satin,2)
            tube((x,n,z),(x,n,z+.49),.36,slate,2)
            box(x,n,z+4.904,.99,.82,.169,indigo)
            box(x,n,z+4.761,.84,.69,.146,lit)
            box(x,n,z+3.33,.869,.169,1.39,fir,2)
            lettering('F',(x,n-.102,z+3.523),(0,-1),.418,.637,lit)
            box(x,n-.097,z+2.919,.679,.048,.053,brass)
        # Two rows of lamps down each ticket aisle, with a recessed linear
        # valance instead of a glow floating a few centimetres below the slab.
        for i in range(6):
            for x in [-266.,-154.,-70.,50.,128.,192.]:
                top=floor_h[i+1]-.36
                box(x,291.41,top-.088,.20,7.003,.185,satin)
                box(x,291.41,top-.211,.163,6.651,.082,lit)
        # Gate banners and route indicators are arranged clear of the apron.
        for x in [-264.5,-184.5,-104.5,-24.5,55.5]:
            for d in [-1,1]:
                xx=x+d*3.794
                box(xx,247.549,2.869,.129,3.02,1.37,indigo,2)
                lettering('1F',(xx-d*.079,247.554,3.029),(-d,0),1.57,.65,lit)
                lettering('TURF',(xx-d*.079,247.554,2.48),(-d,0),1.594,.229,brass)
            for xx in [x-3.59,x+3.59]:
                box(xx,257.79,h+.009,.14,25.39,.018,amber)
        for j in range(7):
            x=-178.+11.66*j
            n=306.96 if horseway and 2<=j<=5 else 309.84
            box(x,n,h+.58,5.51,.74,1.16,limestone,2)
            box(x,n,h+1.216,5.692,.92,.126,walnut,2)
            box(x,n-.406,h+.695,4.825,.094,.573,indigo)
            lettering('TOKYO    /    %02d'%(j+1),(x,n-.47,h+.7),(0,-1),4.18,.283,lit)

    def grove():
        # Reuse the metric project tree generator, with an isolated random
        # stream and the same physical trunk at all close viewing distances.
        state=rng.getstate()
        keep=len(crowns)
        rng.seed(100060713)
        trees=[]
        for x in [-301.,-283.,-257.,-231.,-33.,-19.,8.,38.,61.,87.,134.,158.,184.,205.]:
            ground=mem_h[0] if x>=mw else floor_h[0]
            for j in range(2 if x>=mw else 4):
                n=314.28+j*14.4 if x>=mw else 319.+j*19.24
                trees.append((x+rng.uniform(-2,2),n+rng.uniform(-1.7,1.7),ground,
                              rng.uniform(5.8,10.62),int((j+int(x))%4==0)))
        for j in range(0,len(trees),10):
            part(2,'Back court grove %d'%j,706)
            for x,n,h,height,form in trees[j:j+10]:
                box(x,n,h+.279,6.585,5.228,.558,limestone,2)
                box(x,n,h+.624,6.713,5.389,.132,ash,2)
                box(x,n,h+.708,6.388,5.133,.04,(0x786852,6))
                race_tree(x,n,h+.715,height,form)
                for k in range(8):
                    t=k*pi/4
                    crown(x+2.36*cos(t),n+1.82*sin(t),h+.846,.49,
                          rng.choice([0x426a44,0x73984e,0x537b48,0x7f964e]))
        part(2,'Spring leaves next to ring',71)
        for tuft in crowns[keep::19]:
            leafwork(*tuft)
        del crowns[keep:]
        rng.setstate(state)


    if horseway:
        # Rebuild only the three replaced HNG2 groups in the overlay.
        paddock()
        forecourt_details()
        frame=saved_frame
        return
    lower_bowl()
    balconies()
    stairs_and_slabs()
    memorial()
    big_roof()
    facades()
    feature_halls()
    kiosks()
    public_interiors(qa,part,unity,windows,stairs,floor_h,mem_h)
    paddock()
    forecourt_details()
    grove()
    back_routes()
    part(3,'Glass viewing windows')
    for pane in windows:box(*pane,mist,2)
    spots=walks()+[('遛马场','Parade Ring',(-184.5,305.8,floor_h[1]),46),
                   ('亮相圈平台','Paddock deck',(-141.,375.66,floor_h[1]),178)]
    frame=saved_frame
    save('spots.csv','zh,en,x,y,z,heading',([zh,en,*unity(p),angle] for zh,en,p,angle in spots))
    save('seating.csv','stand,floor,block,row,seats,u0,n,h,pitch',seatlog)
    assert sum(row[4] for row in seatlog)==13740
    save('routes.csv','run,x,y,z',([k,*p] for k,pts in routes.items() for p in pts))
    save('shots.csv','name,ex,ey,ez,tx,ty,tz,fov',shots)
