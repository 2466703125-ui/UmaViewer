"""淀. Live screen housings with maintenance gantries and access ladders."""
import csv
def yodo_display(x,z,angle,height,width,east):
    global frame
    v=math.radians(angle)
    def facing(a,b,h):return V((x+a*cos(v)-b*sin(v),z+a*sin(v)+b*cos(v),h))
    label='Split' if east else 'Turf vision'
    section('07 Vision | '+label)
    frame=facing
    steelblue=(0x46555c,3);al=(0xaab4b4,3);rear=(0x2b4a52,3);slate=(0x253032,3)
    length=width+1.85
    # Service building with closed doors, trim and plinth.
    box(0,-1.72,(height+4.88)*.5,length-.15,3.48,height+7.42,rear,2)
    box(0,-1.65,.37,length+.2,3.7,2.75,(0x848884,7),2)
    box(0,-1.69,height, length,3.52,12.42,slate,2)
    for k in [-1,1]:
        box(k*(width/2+.42),.052,height,.84,.11,12.32,steelblue,2)
        box(0,.056,height+k*5.681,width,.106,.565,steelblue,2)
        box(k*(width/2+.36),.111,height,.031,.026,12.26,al)
        box(k*length*.5,-1.72,height,.088,3.65,12.55,al,2)
        for d in np.arange(-3.2,0,.35):
            box(k*(length/2+.044),d,height,.034,.051,12.24,steelblue)
        for j in range(2):
            xx=k*(length*.5-.33-j*1.26)
            tube((xx,-2.48,height+6.25),(xx,-2.48,height+7.33),.06,al)
            box(xx,-2.48,height+7.34,.16,.16,.18,(0xec4d31,9))

    # Bronze and deep indigo louvres and a copper roof edge.
    box(0,-3.487,height,length-.52,.05,11.74,(0x1f373e,3))
    for i in range(int(length/.52)):
        a=-length*.5+.38+i*.52
        box(a,-3.53,height,.038,.08,11.72,(0x4b6063,3))
    for i in range(8):
        for side in (-1,1):
            a=(i-3.5)*length/8.3
            beam((a-.93,-3.60,height-2.06),(a,-3.60,height-2.06+side*1.06),.06,.065,brass)
            beam((a,-3.6,height-2.06+side*1.06),(a+.93,-3.6,height-2.06),.06,.065,brass)
    for side in [-1,1]:
        box(side*(length*.5-.14),-3.57,height,.3,.25,12.46,steelblue)
    for h in [height-5.94,height+5.91]:
        box(0,-3.58,h,length,.25,.25,al)
    lettering('京都競馬場',(0,-3.61,height+3.1),(0,-1),width*.74,2.59,light)
    lettering('KYOTO  RACECOURSE',(0,-3.61,height+1.15),(0,-1),width*.68,.75,(0xa4d9ce,0))
    for a in (-length*.35,length*.35):
        box(a,-3.61,.34,2.6,.13,2.86,steelblue,2)
        for d in [-.57,.57]:
            box(a+d,-3.69,.33,1.11,.05,2.65,al)
            box(a+d,-3.731,.85,.69,.06,.51,glass)
            box(a+d*.41,-3.776,.2,.045,.075,.53,slate)
        box(a,-3.86,1.86,2.9,.71,.115,slate,2)
        box(a,-3.98,1.77,1.03,.16,.045,lit)
    section('07 Vision | '+label+' maintenance',205);frame=facing
    for w in (-3.35,-.41):beam((-length*.5,w,height+7.2),(length*.5,w,height+7.2),.054,.06,al)
    for w in (-3.35,-.41):
        beam((-length*.5,w,height+6.75),(length*.5,w,height+6.75),.035,.042,al)
        for xx in np.linspace(-length*.49,length*.49,round(length/2)):
            tube((xx,w,height+6.34),(xx,w,height+7.20),.049,al)
    for xx in np.arange(-length*.5+.7,length*.5-.7,2.68):
        box(xx,-1.51,height+6.41,1.91,1.5,.38,steelblue)
        for j in range(5):box(xx,-2.27,height+6.27+.067*j,1.75,.05,.039,al)
    for xx in np.arange(-length*.5+.16,length*.5-.11,1.62):
        box(xx,.113,height+5.72,.016,.019,.52,slate)
        for h in [height-5.72,height+5.70]:
            for m in [-.16,.16]:tube((xx,.116,h+m),(xx,.154,h+m),.057,al)
    xx=length*.5-1.5
    for j in [-1,1]:
        tube((xx+j*.32,-3.93,-.92),(xx+j*.32,-3.93,height+7.23),.078,al,2)
    for h in np.arange(-.63,height+6.6,.31):tube((xx-.32,-3.93,h),(xx+.32,-3.93,h),.041,al,2)
    for h in np.arange(2.5,height+6.9,.89):
        pts=[(xx+.54*cos(a),-3.9-.70*sin(a),h) for a in np.linspace(0,pi,12)]
        for a,b in zip(pts,pts[1:]):tube(a,b,.039,al,2,5)
    for a in np.linspace(0,pi,5):
        tube((xx+.54*cos(a),-3.9-.7*sin(a),2.5),(xx+.54*cos(a),-3.9-.7*sin(a),height+6.8),.038,al,2,6)

def build_kyoto_vision(qa):
    yodo_display(-78.67435,49.61893,-9,8.96323,64,False)
    yodo_display(-269.1555,74.41680,-9,8.44919,22,True)
