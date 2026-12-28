"""Reproducible metric ground microsurface. RG = grass understorey shading
and straw fraction. BA = graded aggregate height and mineral tint. Linear,
periodic data, with runtime mip generation. One tile covers 0.96 m."""
from pathlib import Path
import numpy as np
from numba import njit
from scipy.ndimage import gaussian_filter

@njit
def fibers(n):
    np.random.seed(10008)
    g=np.zeros((n,n,2),np.float32)
    for j in range(48000):
        x,y=np.random.rand(2)*n
        a=np.random.normal(.35,.78) if j%4 else np.random.rand()*6.283
        u,v=np.cos(a),np.sin(a)
        length=np.random.uniform(13,76)
        width=np.random.uniform(1.6,5.3)
        curve=np.random.uniform(-.31,.31)
        hue=np.random.rand()**4
        light=np.random.uniform(.35,.95)
        for d in range(int(length)):
            s=d/length
            h=curve*d*s
            b=width*(1.-.81*s*s)
            for i in range(-6,7):
                if abs(i)>b:continue
                r=int(x+u*d-v*(h+i))%n
                c=int(y+v*d+u*(h+i))%n
                val=light*(.49+.37*s+.24*i/b+.13*(i==0))
                g[c,r,0]=.22*g[c,r,0]+.78*val
                g[c,r,1]=hue
    return g

@njit
def grains(n):
    np.random.seed(5849)
    g=np.zeros((n,n,2),np.float32)
    for j in range(270000):
        x,y=np.random.rand(2)*n
        a=np.random.rand()*6.283
        u,v=np.cos(a),np.sin(a)
        r=1.1+6.6*np.random.rand()**5
        short=r*np.random.uniform(.56,1.)
        tint=np.random.uniform(.04,.96)
        h=np.random.uniform(.3,.78)
        for dy in range(-int(r+1),int(r+2)):
            for dx in range(-int(r+1),int(r+2)):
                d=((u*dx+v*dy)/r)**2+((v*dx-u*dy)/short)**2
                if d>1:continue
                c=int(x+dx)%n
                b=int(y+dy)%n
                g[b,c,0]=h*(1-d)**.41
                g[b,c,1]=tint
    return g

def main():
    n=1536
    data=np.concatenate([fibers(n),grains(n)],axis=2)
    for i in range(4):
        layer=gaussian_filter(data[:,:,i], .57, mode='wrap')
        # A constant mip tail makes the relief energy-neutral at a distance.
        data[:,:,i]=np.clip(.5+(layer-layer.mean())*(.205/layer.std()),0,1)
    target=Path(__file__).resolve().parents[1]/'Assets'/'Resources'/'KyotoFiber.bytes'
    target.write_bytes(np.rint(data*255).astype('u1').tobytes())
    print('YODO_GRAIN',data.shape, data.mean((0,1)),target.stat().st_size)

if __name__=='__main__':
    main()
