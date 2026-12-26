"""Metric brush fences, water jump, green wall, bamboo and infield groves.
Executed by HanshinBlender in the same authoring space. X is the direction of
approach and Y the span in each obstacle's fitted surface frame.
"""
def build_infield(survey):
    global frame
    state=rng.getstate()
    rng.seed(961103)
    for rec in survey['fences']:
        number,x,z,dx,dz,du,dv,h,H,D,brush=rec
        def fitted(s,t,y):
            return V((x+dx*s-dz*t,z+dz*s+dx*t,h+y+du*s+dv*t))
        def layer(label,limit):
            global frame
            section('06 Infield | %02d %s'%(number,label),limit,True)
            frame=fitted
        def ribbon(lo,hi,w0,w1,c,mode=2,span=8.796,offset=0.):
            # A closed swept trapezoid. Its sloping sides and crest are the
            # actual stop and the jump-clearance shape, including the ends.
            def strip(w,y):
                return [fitted(offset+s*w*.5,t*span,y) for s,t in [(-1,-1),(1,-1),(1,1),(-1,1)]]
            prism(strip(w0,lo),strip(w1,hi),c,mode)
        pool=number==2
        cane=number in (5,6)
        two=number in (4,7,8)
        base=1. if pool else D
        sill=.59 if pool else .705 if not cane else .571
        layer('brush' if not cane else 'bamboo',0)
        # Keep the beam inside the visible skin. A dark continuous material is
        # needed below the porous tips, including in the distant silhouette.
        bank=(0x606237 if not cane else 0x585d36,26)
        ribbon(-.083,sill,base,brush+.115,bank)
        box(0,0,.047,base-.001,17.569,.102,(0x544935,10),2)
        shade=0x273c22 if not cane else (0x134836 if number==5 else 0x665233)
        ribbon(sill,H-.068,brush,brush*.89,(shade,26))
        ribbon(H-.068,H,brush*.89,brush*.78,(shade,28 if cane else 26))
        # Top and bottom bands of the padded kickboard. Intermediate timber
        # slats follow, rather than slice through, the batter of the bank.
        for signum in [-1,1]:
            inset=(base-brush-.115)*.5/(sill+.083)
            def edge(y):return signum*(base*.5-inset*(y+.083))
            for y,r,c in [(.171,.096,(0x7c663b,10)),(sill-.04,.085,(0xf1ebc8,0))]:
                ribbon(y-r*.5,y+r*.5,.039,.039,c,0,8.791,edge(y))
        if pool:
            # Three metres of wet tray on the landing side. The existing
            # turf is the bed, about four centimetres below the visible film.
            # The water is visual only. The low perimeter is treadable.
            box(2,0,.035,3.,17.58,.018,(0x336462,27))
            box(3.546,0,.024,.094,17.63,.094,light,1)
            for signum in [-1,1]:
                box(1.998,8.792*signum,.016,3.013,.074,.105,(0x88815c,10),1)
        # White wing markers are borne by a visible post at either end,
        # clear of the through line. Numeric plates face the approach.
        for end in [-1,1]:
            t=end*8.585
            box(.008,t,.936,.164,.152,2.036,(0xd5d9ce,0),2)
            box(.008,t,1.94,.198,.186,.086,light,2)
            box(.008,t,1.814,.18,.166,.092,(0xbc4839,3) if end>0 else jade)
            for side in ([-1,1] if two else [-1]):
                box(.146*side,t,1.561,.115,.555,.571,(0xf3ecdb,0),2)
                box(.209*side,t,1.562,.013,.483,.502,(0x192f31,0))
                lettering(str(number),(.218*side,t,1.57),(side,0),.339,.406,light)
        layer('fasteners and wattle',112)
        for side in [-1,1]:
            def margin(y):return side*(base*.5-inset*(y+.083)+.012)
            for i in range(25):
                t=(i-12)*.716
                beam((margin(.087),t,.087),(margin(sill-.038),t,sill-.038),.061,.041,(0x685532,10))
                for y in [.144,sill-.108]:
                    tube((margin(y),t,y),(margin(y)+.025*side,t,y),.032,rim,0,6)
            for y in [.215,.336,.457]:
                if y<sill-.086:
                    tube((margin(y),-8.767,y),(margin(y),8.767,y),.018,(0xa59268,10),0,5)
        if cane:
            # Individually raked and lashed slats, with the sheared ends
            # separate from the enclosing pack and a lighter, cut face.
            for side in [-1,1]:
                palette=[0x417343,0x285c3d,0x598249,0x699250] if number==5 else [0xb58c53,0x8f743f,0x785a35,0xc1a66f]
                for k in range(336):
                    t=k*.0522-8.74
                    a=side*brush*.503;top=H+rng.uniform(-.05,.026)
                    b=side*brush*rng.uniform(.442,.49)
                    end=t+rng.uniform(-.026,.026)
                    stem=(rng.choice(palette),10)
                    tube((a,t,sill-.019),(b,end,top),.046,stem,0,7)
                    for q in [.29,.71]:
                        frac=q+rng.uniform(-.06,.06)
                        p=V((a,t,sill-.019)).lerp(V((b,end,top)),frac)
                        tube(p-Z*.006,p+Z*.006,.052,(0x526732 if number==5 else 0x826132,10),0,6)
                    tube((b,end,top-.013),(b,end,top+.003),.048,(0x95ad60 if number==5 else 0xc3aa73,10),0,7)
                    for s in range(2):
                        u=side*(.072+.176*s+rng.uniform(0,.089))*brush
                        tube((u,t,H-.109),(u+.013*side,t+.01,H+rng.uniform(.008,.051)),.049,stem,0,5)
                for y in [sill+.101,H-.224,H-.18]:
                    tube((a+side*.018,-8.73,y),(a+side*.018,8.73,y),.022,ink,0,6)
        else:
            layer('clipped foliage',194)
            # Coarse and fine silhouettes share roots, not freestanding cards.
            palette=[0x44632b,0x607833,0x344e28,0x556d23,0x668338,0x566d35]
            crowns.clear()
            for i in range(55):
                t=-8.593+i*.317
                for side in [-1,1]:
                    for zeta in [.28,.775]:
                        crown(side*brush*.388,t+rng.uniform(-.096,.096),
                              sill+(H-sill)*zeta,.226+rng.uniform(-.018,.093),rng.choice(palette))
                for o in [-.26,0,.26]:
                    crown(o*brush,t,H-.153,rng.uniform(.202,.265),rng.choice(palette))
            layer('spring tips',52)
            for tip in crowns[::2]:leafwork(*tip)
    for k in sorted({row[0] for row in survey['grove']}):
        patch=[row for row in survey['grove'] if row[0]==k]
        section('06 Infield | copse %02d'%k,935,True)
        crowns.clear()
        for _,x,z,h,size,kind in patch:
            race_tree(x,z,h,size,kind)
            # Flat evergreen mats around selected roots. The clear zone for
            # the avatar is measured to the trunk. Keep runners' shins clear.
            for j in range(7):
                a=j*2.4+size
                r=.14+rng.random()*.34
                crown(x+r*cos(a),z+r*sin(a),h+.058,rng.uniform(.108,.187),
                      rng.choice([0x3f5736,0x748333,0x547d32,0x60743d]))
        section('06 Infield | canopy and seed heads %02d'%k,65,True)
        for tip in crowns[::6]:leafwork(*tip)
    rng.setstate(state)
