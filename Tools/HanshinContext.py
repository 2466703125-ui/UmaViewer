"""Build fresh, metric design surfaces in Blender from the local station survey.
Runs in the same offline Python environment as HanshinSurvey.py. No texture,
object or index data is copied from the game. Requires Shapely >= 2.1.
Usage: python Tools/HanshinContext.py QA_DIRECTORY PLAYER/Views/Refinement
"""
from pathlib import Path
import sys, json
import numpy as np
from scipy.interpolate import LinearNDInterpolator, NearestNDInterpolator
import shapely as sh

folder, survey = map(Path,sys.argv[1:3])
data={}
surfaces=[]
for label in ['turf','dirt','base']:
    raw=np.vstack([np.loadtxt(survey/(label+'_lm0'+str(i)+'-triangles.csv'),
        delimiter=',',skiprows=1)[:,1:].reshape(-1,3,5)[:,:,:3] for i in [0,1]])
    patches=sh.polygons(raw[:,:,[0,2]].round(3))
    outline=sh.union_all(patches[sh.area(patches)>1.e-6],grid_size=.001).buffer(.022,join_style=2).buffer(-.022,join_style=2)
    pieces=sorted(sh.get_parts(outline),key=lambda p:-p.area)
    surfaces.append(pieces)
    print(label,'shape areas', [round(p.area) for p in pieces])
    samples=raw.reshape(-1,3)
    points=np.unique(samples.round(3),axis=0)
    # Mean of coincident level samples. Keep elevations as an independent
    # design field, then re-tessellate from planar regions and a regular grid.
    data[label]=(LinearNDInterpolator(points[:,[0,2]],points[:,1]),NearestNDInterpolator(points[:,[0,2]],points[:,1]))
grass,jumps=surfaces[0]
dirt=surfaces[1][0]
outer=sh.Polygon(surfaces[2][0].exterior)
footprint=sh.union_all([outer,grass,dirt,jumps])
lawn=sh.difference(footprint,sh.union_all([grass,dirt,jumps]))
print('full area',footprint.area)
out={}
for name,part,key,step,rails in [('Turf',grass,'turf',7,1),('Steeplechase',jumps,'turf',8,1),('Sand',dirt,'dirt',7,1),('Infield',lawn,'base',18,0)]:
    f,near=data[key]
    def height(q):
        z=f(q)
        missing=~np.isfinite(z)
        if missing.any():z[missing]=near(q[missing])
        return z
    part=sh.set_precision(part.simplify(.075),.005)
    x,z=np.meshgrid(np.arange(-500,545,step),np.arange(-275,375,step))
    tiles=sh.box(x,z,x+step,z+step).ravel()
    sh.prepare(part)
    cut=sh.intersection(tiles[sh.intersects(part,tiles)],part)
    tris=sh.get_parts(sh.constrained_delaunay_triangles(cut))
    tris=sh.orient_polygons(tris[sh.area(tris)>.0001])
    q=sh.get_coordinates(tris).reshape(-1,4,2)[:,:3]
    pts,idx=np.unique(q.reshape(-1,2),axis=0,return_inverse=True)
    h=height(pts)
    if not rails:
        # Keep the infield and shoulders below the profile edges. This
        # tie-in is local to the DCC and does not alter game support heights.
        for other,field in [(grass,'turf'),(dirt,'dirt'),(jumps,'turf')]:
            close=sh.dwithin(sh.points(pts),other,.18)
            h[close]=data[field][1](pts[close])
        h-=.036
    edges=[]
    if rails:
        for l in [part.exterior,*part.interiors]:
            t=sh.get_coordinates(sh.segmentize(l,4.0))
            edges.append(np.c_[t,height(t)].round(4).tolist())
    out[name]={'positions':np.c_[pts,h].round(4).tolist(),
        'faces':idx.reshape(-1,3).tolist(),'rails':edges}
    print(name,len(pts),len(tris),len(edges),'aggregate area',np.sum(sh.area(tris)),'min max height',h.min(),h.max())
(folder/'Context.json').write_text(json.dumps(out,separators=(',',':')),encoding='utf8')
