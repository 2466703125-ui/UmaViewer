"""Meitetsu 7000 panorama display. Loaded by ChukyoStand.py."""
def panorama_station():
    global site
    old_site=site
    # The stock car roof and platform are in a separate -8 degree frame.
    # T and B are longitudinal distance and lateral offset. The negative
    # travel directions put our opening doors on the race-facing side.
    def station(x,n,h):
        t=108.648-(132+x)*1.114
        b=107.094-(n-18.2)
        c=cos(radians(8));s=sin(radians(8))
        return V((t*c+b*s,b*c-t*s,h+.034))
    site=station
    glass_start=len(glass_panels)
    part('01 Chukyo | Panorama Station')
    deck(-160.95,-103.08,16.2,27.30,0,(0xa9947c,21),.17,3)
    deck(-160.95,-103.08,19.636,23.1,1.20,teak,.21,3)
    box(-132.015,21.368,.49,57.87,3.464,1.0,con,2)
    for a,b in cuts(-160.95,-103.08,[(-149.78,-148.36),(-112.28,-110.86)]):
        wall(a,b,19.69,.99,1.19,pearl,.114)
    for x in (-160.85,-103.18):
        guard((x,19.74,1.2),(x,23.04,1.2))
    box(-132.01,20.132,1.206,57.64,.266,.012,yellow)
    # The original arched train shed, roof over the stairs and vertical
    # columns stay in the native mesh. New landing and flights fit its bays.
    for x in (-108.65,-127.25,-146.55):
        flight((x,25.5,0),(x,23.1,1.2),4.2,8)
    for a,b in cuts(-160.9,-103.12,[(x-2.11,x+2.11) for x in (-108.65,-127.25,-146.55)]):
        guard((a,23.02,1.2),(b,23.02,1.2))
    for x in (-152.1,-132.2,-113.2):
        sign(x,23.21,4.103,8.2,.86,'パノラマステーション','PANORAMA   STATION',(0,1),cobalt,True)
        for dx in (-3.22,3.22):
            tube((x+dx,23.21,4.548),(x+dx,23.21,6.084),.044,steel)
    box(-132,18.2,.086,57.92,3.0,.172,(0x5b5c59,6),2)
    for j in range(95):box(-160.71+j*.61,18.2,.23,.182,2.38,.133,ash,2)
    for n in (17.67,18.73):
        box(-132,n,.355,57.88,.085,.137,steel,2)
        box(-132,n,.423,57.88,.127,.044,pewter,2)
    for j in range(3):
        center=-150.75+j*18.75
        leading=1 if j==2 else -1 if j==0 else 0
        part('02 Chukyo | Panorama car '+str(j+1))
        a=center-9.23;b=center+9.23
        n=18.2
        # Exposed bogies and truck wheel discs.
        for dx in (-6,6):
            xx=center+dx
            box(xx,n,.815,3.35,2.36,.404,charcoal,2)
            for k in (-1,1):
                for side in (-1,1):
                    x=xx+k*1.04
                    tube((x,n+side*.98,.738),(x,n+side*1.21,.738),.608,pewter,2,12)
                    tube((x,n+side*1.204,.738),(x,n+side*1.24,.738),.226,steel,2,10)
        deck(a,b,n-1.402,n+1.402,1.20,(0x796e61,1),.239,3)
        for side in (-1,1):
            v=n+1.364*side
            # Only the platform side of the lead cars opens to visitors.
            doors=[(center+.98,center+2.36)] if j!=1 and side>0 else []
            for lo,hi in cuts(a,b,doors):
                wall(lo,hi,v,.974,2.015,scarlet,.079)
                wall(lo,hi,v,3.064,3.538,scarlet,.079)
                wall(lo,hi,v+side*.047,1.119,1.183,(0x761414,3),.043)
                pane((lo,v),(hi,v),2.015,3.064,1.51)
                for k in range(1,ceil((hi-lo)/1.51)):
                    x=lo+k*(hi-lo)/ceil((hi-lo)/1.51)
                    box(x,v,2.527,.19,.154,1.18,scarlet,2)
            if doors:
                for x in doors[0]:
                    box(x,v,2.286,.064,.09,2.309,pearl,2)
                wall(center+.99,center+2.35,v,3.389,3.56,scarlet,.121)
                deck(center+1,center+2.34,19.592,19.64,1.2,steel,.178,3)
            # Aluminium roof coving.
            beam((a,v,3.521),(b,v,3.521),.19,.162,scarlet,2,8)
        box(center,n,3.597,18.41,2.74,.151,rim,2)
        for k in range(8):
            box(a+1.41+k*2.07,n,3.805,1.44,1.81,.266,pewter,2)
            for r in range(5):
                box(a+1.08+k*2.07+r*.155,n,3.95,.066,1.39,.026,steel)
        for k in range(15):
            x=a+.653+k*1.183
            if center+.36<x<center+2.95:continue
            for side in (-1,1):
                z=n+side*.872
                box(x,z,1.427,.085,.782,.432,steel,2)
                box(x,z,1.636,.443,.898,.109,(0x63333a,2),2)
                box(x-.22,z,1.914,.106,.899,.624,(0x74373d,2),2)
                box(x-.224,z,2.184,.148,.912,.132,pearl,2)
        for k in (-1,1):
            x=center+k*9.185
            if k!=leading:
                box(x,n,2.325,.09,2.728,2.567,scarlet,2)
                box(x+k*.059,n,2.205,.041,.952,2.043,pearl,2)
                box(x+k*.091,n,2.526,.047,.746,.782,glass)
                continue
            # The glazed passenger nose below the raised cab, V headboard,
            # lower bumper and paired lamps identify the preserved 7000.
            box(x,n,1.426,.142,2.74,1.009,scarlet,2)
            pane((x,n-1.352),(x,n+1.352),1.925,3.47,1.4)
            for i in (-1,1):
                nn=n+i*1.14
                box(x+k*.116,nn,1.321,.25,.339,.832,pearl,2)
                tube((x+k*.153,nn,1.546),(x+k*.265,nn,1.546),.255,lit,2,10)
                tube((x+k*.159,nn,1.165),(x+k*.267,nn,1.165),.186,scarlet,2,10)
                beam((x+k*.214,n,1.061),(x+k*.214,n+i*.808,1.731),.132,.118,pearl,2)
            box(x+k*.129,n,.941,.281,2.525,.185,steel,2)
            box(x+k*.215,n,1.69,.09,1.38,.344,cobalt,2)
            lettering('中京競馬場',(x+k*.268,n,1.701),(k,0),1.265,.273,lit)
            box(x-k*1.867,n,3.966,2.87,2.48,.814,scarlet,2)
            box(x-k*.359,n,4.047,.181,2.154,.503,glass,2)
            box(x-k*1.811,n,4.424,3.17,2.54,.144,scarlet,2)
            for m in (-1,1):
                tube((x-k*.35,n+m*.93,4.436),(x-k*.067,n+m*.93,4.436),.268,lit,2,10)
        for x in (-5.2,-.2,4.9):lum(center+x,n,3.423,3.23,.76)
    route('panorama-express',[(-108.65,26.67,0),(-108.65,21.51,1.2),(-111.58,21.51,1.2),
            (-111.58,18.2,1.2),(-106.6,18.2,1.2)])
    route('panorama-platform',[(-106.25,21.55,1.2),(-149.08,21.55,1.2),(-149.08,18.2,1.2),(-157.6,18.2,1.2)])
    spot('全景列车','Panorama',(-106.3,21.43,1.2),37)
    camera('panorama-station',(-99,26.64,2.58),(-113,18.56,2.42),47)
    camera('panorama-cabin',(-110.92,18.23,2.77),(-104,18.23,2.68),63)
    camera('panorama-platform',(-117,21.62,2.88),(-135,20.97,2.77),56)
    part('03 Tokyo | Glass Chukyo station')
    for a,b,d,t in glass_panels[glass_start:]:beam(a,b,d,t,mist,2)
    del glass_panels[glass_start:]
    site=old_site
panorama_station()
