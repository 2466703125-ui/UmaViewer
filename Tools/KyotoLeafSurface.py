"""A seamless two metre field of folded leaves in tangent space.

No external art is needed. Each leaf has a curved midrib and secondary
veins. RG holds the surface tilt, B combines diffuse variation and local
occlusion, A is the warm/green tint. Unity generates the mip chain in linear
space. The actual silhouettes and near branch structure are separate meshes.
"""
from pathlib import Path
import math
import numpy as np

def leaves(n=1024):
    rng=np.random.default_rng(20260408)
    tex=np.zeros((n,n,4),np.float32)
    tex[:]=(.5,.5,.085,.175)
    for k in range(7600):
        # Small groups grow out of the crown along the same twig.
        if k%4==0:
            x,z=rng.uniform(0,n,2)
            angle=rng.uniform(0,math.tau)
        a=angle+(k%4)*1.571+rng.uniform(-.44,.44)
        c,s=math.cos(a),math.sin(a)
        h=rng.uniform(13.5,23.)
        width=h*rng.uniform(.34,.59)
        tx=int(x+h*c*.94);ty=int(z+h*s*.94)
        reach=math.ceil(h+4.)
        px=np.arange(-reach,reach+1);pz=px[:,None]
        u=(px*c+pz*s)/h
        v=(pz*c-px*s)/width + rng.uniform(-.26,.26)*(1-u*u)
        av=np.abs(v)
        blade=1-u*u-av**1.48+.032*np.sin(29*u+3*v)
        take=blade>0
        j,i=np.nonzero(take); ix=(px[i]+tx)%n; iz=(px[j]+ty)%n
        u=u[take];v=v[take];av=av[take]
        wing=blade[take]
        mid=np.maximum(0.,1.-av*12.)
        twig=np.maximum(0,np.cos(25.*(u-av*.34))-.89)*(1.-av)
        fold=v*.51-.20*np.sign(v)+rng.uniform(-.64,.64)+twig
        twist=u*.35+rng.uniform(-.48,.52)+v*.19
        tex[iz,ix,0]=.5+.43*(twist*c-fold*s)
        tex[iz,ix,1]=.5+.43*(twist*s+fold*c)
        tex[iz,ix,2]=(.22+.35*k/7600+rng.uniform(-.125,.082)+mid*.14+twig*.61+
                      .07*u+.082*wing+.08*np.maximum(0,1-wing*10))
        tex[iz,ix,3]=rng.uniform(.11,.86)+u*.1+mid*.105
    return (np.clip(tex,0,1)*255+.5).astype(np.uint8)

if __name__=='__main__':
    dst=Path(__file__).resolve().parents[1]/'Assets'/'Resources'/'KyotoLeaves.bytes'
    tile=leaves()
    assert tile.shape==(1024,1024,4)
    dst.write_bytes(tile.tobytes())
    print('SURFACE',tile.mean((0,1)),tile.std((0,1)))
