"""Seeded, seamless leaf relief for Chukyo. No images or game artwork required.
Run from the worktree root with Python 3.10+, NumPy and SciPy.
Optional argument: the local Chukyo Survey directory for a UV inventory.
"""
from pathlib import Path
import gzip
import sys
import numpy as np
from scipy.ndimage import gaussian_filter

SIZE = 512
rng = np.random.default_rng(710792)
unit = rng.uniform

def canopy():
    # R diffuse value, G age and vein colour, B grouping at a much coarser
    # scale, A elevation within a tuft. All four channels are linear data.
    def clouds(sigma):
        t = gaussian_filter(rng.normal(size=(SIZE, SIZE)), sigma, mode='wrap')
        return t / t.std()
    cluster = clouds(27)*.60 + clouds(12)*.22 + clouds(4)*.18
    h = np.zeros_like(cluster)
    shade = np.full_like(h,.20)
    age = np.full_like(h,.38)
    y,x = np.mgrid[-20:21,-20:21]
    # Staggered opposite leaf pairs and the terminal bud of each twig.
    # Each lamina has a curved midrib, two folded halves and a soft rim.
    for i in range(930):
        ox,oy = rng.integers(SIZE,size=2)
        pitch = unit(0,np.pi*2)
        t = unit(.14,.76) + cluster[oy,ox]*.06
        young = unit(.14,.85)
        length = unit(.74,1.17)
        for j in range(5):
            a = pitch + (0 if j==4 else (1 if j%2 else -1)*unit(.58,1.37))
            w = length*unit(2.68,6.30)
            r = length*unit(7.8,13.0)
            u = (x*np.cos(a) + y*np.sin(a))/r
            v = (-x*np.sin(a) + y*np.cos(a))/w + unit(-.36,.36)*(1-u*u)
            body = (1-u*u)*(1-u*.21)
            edge = body - v*v
            q = np.where(edge>0)
            k = r + (j//2-1)*.86*r
            ix = (int(ox+k*np.cos(a)) + x[q])%SIZE
            iy = (int(oy+k*np.sin(a)) + y[q])%SIZE
            bend = .08*np.sqrt(edge[q]) + .04*u[q] + unit(-.036,.036)*v[q]
            leaf = t + j*.039 + bend
            rib = np.exp(-85*v[q]**2) * (.85-.53*u[q])
            light = (.25+t*.47+.047*j+unit(-.11,.06) + 1.2*bend
                     + .124*rib + unit(-.114,.114)*np.tanh(v[q]*5)
                     - .115*np.maximum(0,1-edge[q]*4))
            fresh = young + j*.033 + .08*rib + unit(-.16,.08)
            show = leaf>h[iy,ix]
            ij = (iy[show],ix[show])
            h[ij] = leaf[show]
            shade[ij] = light[show]
            age[ij] = fresh[show]
    # Leaf shadows are baked only into the underlying foliage, never the
    # adjacent track or playing surface.
    shadow = np.maximum(0,gaussian_filter(h,2.3,mode='wrap')-h)
    data = np.dstack([shade-.64*shadow,age,.5+.235*cluster,h])
    return np.rint(np.clip(data,0,1)*255).astype('u1').tobytes()

def skin_check(p):
    # Mirror the split rule in double precision on the survey. A negative
    # dot product would push the cover back through a visible source face.
    result = []
    while len(p):
        edges = ((p-np.roll(p,-1,axis=1))**2).sum(2)
        refine = edges.max(1)>1.98
        result.append(p[~refine])
        p = p[refine]
        k = edges[refine].argmax(1)
        row = np.arange(len(p))
        a,b,c = (p[row,(k+i)%3] for i in range(3))
        w = (a+b)*.5
        p = np.concatenate([np.stack([a,w,c],1),np.stack([w,b,c],1)])
    t = np.vstack(result)
    normals = np.cross(t[:,1]-t[:,0],t[:,2]-t[:,0])
    normals /= np.linalg.norm(normals,axis=1,keepdims=True)
    xyz = np.rint(t*2000).reshape(-1,3).astype(np.int32)
    vertices,ix = np.unique(xyz,axis=0,return_inverse=True)
    mean = np.zeros(vertices.shape)
    np.add.at(mean,ix.reshape(-1),np.repeat(normals,3,axis=0))
    mean /= np.maximum(1e-8,np.linalg.norm(mean,axis=1,keepdims=True))
    dots = np.einsum('ijk,ik->ij',mean[ix.reshape(-1,3)],normals)
    if not np.isfinite(dots).all() or dots.min()<=0:
        raise ValueError('normal crosses a hedge face')
    return len(t), round(dots.min(),4)

def check(path):
    total = 0
    for source in sorted(path.glob('base*-triangles.csv')):
        triangles = np.loadtxt(source,delimiter=',',skiprows=1)[:,1:].reshape(-1,3,5)
        uv = triangles[:,:,3:]*[2048,-2048]+[0,2048]
        masks = []
        for x,y,x2,y2 in [(0,1407,543,1536),(0,1535,280,2048),(1243,1805,1386,1936)]:
            masks.append(((uv>=[x-2,y-2]) & (uv<=[x2+2,y2+2])).all((1,2)))
        ids = np.any(masks,0)
        if not ids.any(): continue
        p = triangles[ids,:,:3]
        area = .5*np.linalg.norm(np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]),axis=1).sum()
        print(source.name, int(ids.sum()), round(area,2), 'm2',p.min((0,1)),p.max((0,1)),
              'skin faces/min dot',skin_check(p))
        total += int(ids.sum())
    if total!=6402: raise ValueError(('recheck native UV layout',total))

if __name__=='__main__':
    if len(sys.argv)>1: check(Path(sys.argv[1]))
    out = Path(__file__).resolve().parents[1]/'Assets/Resources/ChukyoHedgeLeaf.bytes'
    raw = canopy()
    out.write_bytes(gzip.compress(raw,compresslevel=7,mtime=0))
    print(out, out.stat().st_size)
