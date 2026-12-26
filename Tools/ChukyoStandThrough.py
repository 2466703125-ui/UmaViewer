"""Build continuous public itineraries from the stand planning table.
Only the first point is a placement. Player controls movement at every turn.
"""
import csv
from pathlib import Path
import sys, math
route={}
src=Path(__file__).resolve().parents[1]/'Assets'/'Resources'/'Chukyo'/'Stand'
if len(sys.argv)>2:src=Path(sys.argv[2])
target=Path(sys.argv[1])/'Stand'/'Through'
target.mkdir(parents=True,exist_ok=True)
with (src/'links.csv').open(encoding='utf-8-sig') as f:
    for row in list(csv.reader(f))[1:]:
        route.setdefault(row[0],[]).append(row[1:])
with (target/'links.csv').open('w',encoding='utf8',newline='') as f:
    writer=csv.writer(f,lineterminator='\n')
    writer.writerow(['run','x','y','z'])
    def add(name,points):
        for p in points:writer.writerow([name,*p])
    def frame(u,n,y):
        c=math.cos(math.radians(5));s=math.sin(math.radians(5))
        return [round(u*c-n*s,5),y,round(u*s+n*c,5)]
    east_walk=[frame(86,71,0),frame(49,70,-.12),frame(10,70,-.086),frame(10,102.45,-.086),
               frame(2,102.45,-.055),frame(-6,102.45,.145),frame(-15,102.45,.145)]
    add('panorama-to-twin',route['panorama-express'][::-1]+east_walk+
        route['stand-spine-1'][3:0:-1]+route['twin-64-stairs'][:8]+route['twin-seat-3'])
    add('paddock-to-pegasus',route['paddock-view'][::-1]+route['pegasus-92-stairs'][:16]+route['pegasus-seat-5'])
    add('apron-to-roof-hall',route['pegasus-street']+route['pegasus-30-stairs']+route['stand-spine-6'][2::-1])
