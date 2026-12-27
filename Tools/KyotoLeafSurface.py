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
    """Supersample at two points per axis, including across every tile edge.
    The diffuse mean stays close to 0.495 so the last mip fits the far LOD.
    """
    rng=np.random.default_rng(20260408)
    side=2*n
    tex=np.zeros((side,side,4),np.float32)
    tex[:]=(.5,.5,.151,.24)
    # Earlier, shaded growth fills the gaps between lighter terminal shoots.
    # Offset the leaf axils along each twig to avoid flat, radial rosettes.
    for shoot in range(2300):
        age=shoot/2300
        x,z=rng.uniform(0,side,2)
        angle=rng.uniform(0,math.tau)
        hue=rng.uniform(.18,.79)
        growth=rng.uniform(.83,1.16)
        w=rng.uniform(.35,.56)
        bend=rng.uniform(-.38,.38)
        for k in range(rng.integers(3,6)):
            phase=angle+bend*k
            a=phase+(1 if k%2 else -1)*rng.uniform(.63,1.61)
            c,s=math.cos(a),math.sin(a)
            h=rng.uniform(.014,.021)*side*growth
            width=h*w*rng.uniform(.86,1.13)
            x+=h*.63*math.cos(phase)
            z+=h*.63*math.sin(phase)
            tx=int(x+h*c*.91)
            ty=int(z+h*s*.91)
            reach=math.ceil(h*1.37)
            px=np.arange(-reach,reach+1,dtype=np.float32)
            pz=px[:,None]
            u=(px*c+pz*s)/h
            curve=rng.uniform(-.26,.26)
            v=(pz*c-px*s)/width + curve*(1-u*u)
            av=np.abs(v)
            # A serrated shoulder, pointed apex and slightly rounded base.
            blade=1-u*u-av**1.53*(1+u*rng.uniform(.04,.38))
            blade+=.033*np.sin(rng.uniform(24,37)*u+3*v)*(1-.44*u*u)
            # Dim only the layers below the leaf. The penumbra follows its
            # silhouette, fading faster on the more exposed outer shoots.
            j,i=np.nonzero((blade<=0)&(blade>-.51))
            shade=(1+blade[j,i]/.51)
            tex[(j+ty-reach)%side,(i+tx-reach)%side,2]*=1-.37*shade**2
            j,i=np.nonzero(blade>0)
            ix=(i+tx-reach)%side
            iz=(j+ty-reach)%side
            u=u[j,i]
            v=v[j,i]
            av=av[j,i]
            wing=blade[j,i]
            mid=np.maximum(0.,1.-av*13.)*(.91-.26*u)
            phase_rib=24.*(u-av*(.32+.13*av)+.02*v)
            rib=np.maximum(0,np.cos(phase_rib)-.86)*(1.-av)
            edge=np.maximum(0.,1.-wing*9.)
            # Tilt around the curved axis, roll the rim and emboss each vein.
            fold=v*.45-.25*np.sign(v)+rng.uniform(-.61,.61)+.2*v*edge
            fold+=.175*mid*np.sign(v)+.078*np.sin(phase_rib)*(1.-av)
            twist=u*.41+rng.uniform(-.46,.46)+v*.186-.15*curve*u
            tex[iz,ix,0]=.5+.43*(twist*c-fold*s)
            tex[iz,ix,1]=.5+.43*(twist*s+fold*c)
            tex[iz,ix,2]=(.241+.328*age+rng.uniform(-.098,.098)+mid*.139+
                            rib*.47+.085*u+.073*wing+.068*edge+.033*v)
            tex[iz,ix,3]=hue+rng.uniform(-.137,.137)+u*.101+mid*.093+.04*(age-.5)
    tex=tex.reshape(n,2,n,2,4).mean(axis=(1,3))
    return (np.clip(tex,0,1)*255+.5).astype(np.uint8)

if __name__=='__main__':
    dst=Path(__file__).resolve().parents[1]/'Assets'/'Resources'/'KyotoLeaves.bytes'
    tile=leaves()
    assert tile.shape==(1024,1024,4)
    dst.write_bytes(tile.tobytes())
    print('SURFACE',tile.mean((0,1)),tile.std((0,1)))
