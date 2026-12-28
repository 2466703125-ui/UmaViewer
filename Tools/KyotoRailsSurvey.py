"""Register measured Kyoto 10008 race and winner's circle rail geometry.
    py -B Tools/KyotoRailsSurvey.py <QA directory>

Plan coordinates X,Z with elevation Y last internally. Unity export is X,Y,Z.
Needs local Survey/. Reuse TokyoParkSurvey's sparse connected components
(SciPy 1.13, BSD-3-Clause) offline. No mesh or Python dependency in Unity.
"""
from pathlib import Path
import sys

import numpy as np
from scipy.spatial import cKDTree

from TokyoParkSurvey import read_mesh,groups,table
from KyotoTrackSurvey import spans,unit,norm,Surface

CT,ST=.98836151,.15212339


def xyz(u,n,h):
    return [round(u*CT+n*ST,5),h,round(-u*ST+n*CT,5)]


def winner_rails(raw,folder):
    """Index both white rails, including the previously visible outer one.
    The new podium starts at N=168. Keep the return corner and its three
    legs, stopping before the original continuation into the seating bowl."""
    a=read_mesh(raw,'base04')
    assert len(a)==7111
    local=a[:,:,:3] @ np.array([[CT,ST,0.],[-ST,CT,0.],[0.,0.,1.]])
    keep=np.zeros(len(a),bool)
    bars=np.zeros(len(a),bool)
    feet=[]
    for ids,p,c,e in groups(local,2):
        if ids.min() in (2527,2637):
            assert len(ids) in (382,264)
            assert .69<p[:,2].min()<.70 and .83<p[:,2].max()<.84
            bars[ids]=True
        elif len(ids)==22 and 0<c[0]<55 and 142<c[1]<169.5:
            assert np.allclose([p[:,2].min(),p[:,2].max()],[-.03,.817],atol=.018)
            keep[ids]=True
            feet.append(p[p[:,2]>.695,:2])
    bars &= local[:,:,1].max(1)<169.5
    keep |= bars
    assert len(feet)==76 and bars.sum()==542 and keep.sum()==2214
    # Each existing post must touch the beam above its foot. Check
    # the actual beam surfaces, not a convex hull over either gate.
    import shapely as sh
    roofs=local[bars & (local[:,:,2].min(1)>.82),:,:2]
    deck=sh.union_all(sh.polygons(roofs))
    distance=np.array([sh.distance(deck,sh.points(p)).min() for p in feet])
    assert distance.max()<.001,distance.max()
    # The only cut perimeter is a single 92 x 142 mm opening, sealed by
    # KyotoTrack. Do not connect either pair of opposing gate ends.
    vertices,idx=np.unique(local[bars].reshape(-1,3).round(2),axis=0,return_inverse=True)
    idx=idx.reshape(-1,3)
    edges=np.stack([idx,np.roll(idx,1,axis=1)],axis=2).reshape(-1,2)
    edges,count=np.unique(np.sort(edges,axis=1),axis=0,return_counts=True)
    rim=vertices[np.unique(edges[count==1])]
    assert len(rim)==4 and np.allclose(rim.mean(0),[53.,168.935,.765],atol=.01)
    slices=np.flatnonzero(np.diff(np.r_[False,keep,False])).reshape(-1,2)
    table(folder,'keep.csv','mesh,from,inclusiveEnd',
          [('base04',i,j-1) for i,j in slices])
    table(folder,'old-beams.csv','mesh,from,inclusiveEnd',[])
    print('KYOTO_WHITE_RAILS',bars.sum(),'posts',len(feet),'retained',keep.sum(),
          'maxPostOffset',round(distance.max(),4))


def support_audit(raw,folder):
    """Check the contact of every native support arm with its own beam.
    The last two off-centre trestles are at the ends of a service opening."""
    rails=np.array([[a[[0,2,1]],b[[0,2,1]]] for _,r,a,b in spans(raw)
                    if r in (547,548,645,648)])
    assert len(rails)==1521
    # Track tracing filters individual triangle edges below 350 mm.
    # The runtime pairs both halves first, retaining this short mitre.
    mitre=read_mesh(raw,'fence04_H')[90:92,:,:3]
    short=np.array([mitre[0,[0,2]].mean(0),mitre[1,[1,2]].mean(0)])
    assert .35<norm(short[1]-short[0])<.45
    rails=np.concatenate((rails,short[None]),axis=0)
    assert 14.46<norm(rails[:,1]-rails[:,0]).max()<14.5
    tree=cKDTree(rails.mean(1)[:,:2])
    def offset(tips):
        near=rails[tree.query(tips[:,:2],k=6)[1]]
        start=near[:,:,0,:2]
        delta=near[:,:,1,:2]-start
        t=((tips[:,None,:2]-start)*delta).sum(2)/(delta*delta).sum(2)
        q=start+t.clip(0,1)[:,:,None]*delta
        vector=q-tips[:,None,:2]
        i=norm(vector).argmin(1)
        return vector[np.arange(len(i)),i]
    audit=[]
    for k in range(1,9):
        mesh=f'fence0{k}'
        a=read_mesh(raw,mesh)
        uv=(a[:,:,3:]*2048).round().astype(int)
        def island(lo,hi):
            return np.flatnonzero(((uv.min(1)==lo)&(uv.max(1)==hi)).all(1))
        caps=island([1734,202],[1744,228]).reshape(-1,2)
        pins=island([1757,323],[1845,340]).reshape(-1,6)
        assert (np.diff(caps)==1).all() and (np.diff(pins)==1).all()
        assert np.array_equal(caps[:,0]+8,island([1749,203],[1753,227])[::2])
        back=a[caps,:,:3].mean((1,2))
        pts=a[caps[:,0,None]+np.arange(10),:,:3].reshape(-1,30,3)
        far=norm(pts-back[:,None,:])>.15
        assert (far.sum(1)==12).all()
        tip=pts[far].reshape(-1,12,3).mean(1)
        assert np.allclose(norm(tip-back),.245,atol=.003)
        assert 2*len(caps)-np.count_nonzero(abs(tip[:,2]-back[:,2])<.01)==len(pins)
        gap=norm(offset(tip))
        # Reproduce the runtime offsets and test both edges at every seat.
        moved=gap>.25
        assert moved.sum()==(2 if k==8 else 0)
        if moved.any():
            assert np.allclose(caps[moved,0],[42,3626])
            shift=np.array([[.74976,-.11174],[-.82206,.12590]])
            for center in back[moved,:2]:
                inside=norm(a[:,:,:2]-center)<.55
                assert (inside.all(1)==inside.any(1)).all() and inside.all(1).sum()==42
            tip[moved,:2]+=shift
            pts[moved,:,:2]+=shift[:,None,:]
        delta=offset(tip)
        assert norm(delta).max()<.20
        seat=delta*np.maximum(0.,1.-.018/np.maximum(norm(delta),1e-6))[:,None]
        end=pts[far].reshape(-1,12,3)
        end[:,:,:2]+=seat[:,None,:]
        error=norm(offset(end.reshape(-1,3)))
        assert error.max()<.046,error.max()
        # Two nine-index rings per stem, one at each end.
        stems=a[pins,:,:3].reshape(-1,18,3)
        high=uv[pins,:,0].reshape(-1,18)>1802
        assert (high.sum(1)==9).all()
        upper=stems[high].reshape(-1,9,3).mean(1)
        lower=stems[~high].reshape(-1,9,3).mean(1)
        assert np.all((norm(upper-lower)>.085)&(norm(upper-lower)<.15))
        audit.append([mesh,len(pins),len(caps),int(moved.sum()),
                      round(gap.max(),5),int((gap>.049).sum()),round(error.max(),5)])
    table(folder,'contact.csv','mesh,pins,arms,moved,oldMaxAxisDistance,oldOutsideCover,newMaxEdgeDistance',audit)
    print('KYOTO_RAIL_CONTACT',np.sum([r[1:4] for r in audit],axis=0))


def shots_and_runs(raw,folder):
    """Aim at actual beam midpoints. The blue beam is flanked by a second
    parallel rail after 5.56 m. Verify usable level ground on both sides."""
    rows=[(i,r,a,b) for i,r,a,b in spans(raw) if r in (547,548,648)]
    assert len(rows)==1509
    cameras=[
        ['RailWinnerTurn',*xyz(50.,158.0,3.15),*xyz(40.8,152.1,.68),45],
        ['RailWinnerYard',*xyz(38.,161.1,6.8),*xyz(21.,150.2,.51),53],
        ['RailWinnerJoin',*xyz(43.7,158.5,1.32),*xyz(48.4,168.8,.68),49],
        ['RailWinnerEnd',*xyz(54.3,170.3,1.13),*xyz(52.6,168.9,.73),48],
        ['RailWinnerGate',*xyz(7.5,149.,1.8),*xyz(7.6,144.3,.54),50],
        ['RailLakeside',35.9,2.13,-115.1,30.6,.63,-112.38,47],
        ['RailLakeBracket',32.6,.79,-111.95,31.806,.62,-112.84,37],
        ['RailLakeBend',-46.6,1.27,-110.9,-49.09,.63,-113.22,45],
        ['RailDownhill',-209.7,2.35,-111.8,-211.8,1.16,-116.1,47],
        ['RailServiceGate',24.43,1.44,100.18,24.6,.61,104.7,48],
        ['RailParkFeet',61.5,1.15,-113.91,66.23,.59,-112.12,47],
        ['RailCyan',62.1,1.36,90.92,67.8,.47,92.48,48],
        ['RailGreen',42.2,1.39,-140.21,47.56,.61,-137.43,47]]
    table(folder,'shots.csv','name,ex,ey,ez,tx,ty,tz,fov',cameras)
    tests=[]
    targets=[('lake',1047,648),('park',1043,648),('green',1259,548),('blue',1461,547)]
    for tag,j,row in targets:
        i,r,a,b=rows[j]
        assert r==row
        x,y,z=(a+b)/2
        normal=unit(b[[0,2]]-a[[0,2]])[::-1]*[1,-1]
        tests.append([tag,x,0.,z,*normal,y+.002,.098,norm(b-a)])
    winner=read_mesh(raw,'base04')
    for tag,idx in [('white',2873),('outer',3155),('yard',2937)]:
        p=winner[idx:idx+2,:,:3].reshape(-1,3)
        x,z,h=(p.min(0)+p.max(0))/2
        normal=unit(p[1,:2]-p[0,:2])[::-1]*[-1,1]
        tests.append([tag,x,0.,z,*normal,h,norm(p[2]-p[1]),norm(p[1]-p[0])])
    ground=np.vstack([np.array([x,z])+np.arange(-4.4,4.401,.1)[:,None]*[dx,dz]
                      for name,x,y,z,dx,dz,*_ in tests])
    surfaces=[Surface(raw,n) for n in ('base','dirt','turf')]
    levels=[s.heights(ground) for s in surfaces]
    top=np.maximum.reduce([np.where(d<.001,h,-100.) for h,d in levels])
    assert np.abs(top).max()<.065
    table(folder,'jumps.csv','id,x,y,z,dx,dz,height,depth,width,role',
          [[tag,*np.round(fields,7),'jump'] for tag,*fields in tests])
    print('KYOTO_RAIL_PROBES',len(tests),'support',len(ground),'min',top.min(),'max',top.max())


def run(qa):
    folder=qa/'Rails'
    folder.mkdir(exist_ok=True)
    raw=qa/'Survey'
    table(folder,'routes.csv','run,x,y,z',[
        ['RailServiceGate',24.40,0,103.10],
        ['RailServiceGate',24.88,0,106.12],
    ])
    winner_rails(raw,folder)
    support_audit(raw,folder)
    shots_and_runs(raw,folder)


if __name__=='__main__':
    run(Path(sys.argv[1]))
