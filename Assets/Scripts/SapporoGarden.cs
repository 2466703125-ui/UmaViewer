using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    static V Radial(float a)=>new V(Cos(a),0,Sin(a));
    readonly List<(V tip,float shade,int tint)> tips=new List<(V,float,int)>();

    void PlantGarden(GameObject park)
    {
        V a=new V(-95.9f,0,-12.78f), b=new V(-88.23f,0,-19.77f), c=new V(-90.2f,0,-20.9f);
        Tree(a,5.6f,.445f,0x7f9b41);
        Tree(b,6.55f,.363f,0x56803e);
        Tree(c,4.1f,.382f,0x859944);
        Flush(park,"Zelkova",Paint(2,0x998878,1,"japanese_zelkova_bark"));
        foreach(var bud in tips)
        {
            float size=Rand(.26f,.46f);
            for(int j=0;j<52;j++)
            {
                V dir=Radial(Rand(0,PI*2));
                float radius=Sqrt(Rand(.01f,1));
                V p=bud.tip+dir*radius*size+V.up*(Rand(-.13f,.28f)-radius*radius*.205f);
                V n=(dir*radius+V.up*Rand(.3f,1.1f)).normalized;
                V along=(dir+V.up*Rand(-1.62f,.22f)).normalized*Rand(.12f,.235f);
                float k=bud.shade*Rand(.77f,1.17f)*(.93f+.18f*n.y);
                Leaf(p,along,n,0x324a22,bud.tint,k,.245f);
            }
        }
        tips.Clear();
        Flush(park,"Summer canopy",Paint(5,0xffffff,.97f));
        Border(a+new V(-.24f,.007f,-.37f),1.41f,.61f,82,1.02f);
        Border(a+new V(.78f,.007f,.21f),.61f,.38f,26,.81f);
        Border(b+new V(-.64f,.007f,.15f),1.75f,.81f,122,1.15f);
        Border(c+new V(-.41f,.007f,.14f),1.09f,.61f,53,.89f);
        Flush(park,"Perennials",Paint(5,0xffffff));
    }

    // Sweep successive cross sections along a taper. Only the bottom rings
    // have root flare. Forks branch from different points on the parent limb.
    void Limb(V start,V end,V bend,float r0,float r1,int sides,int steps,bool trunk=false)
    {
        V reference=V.Cross((end-start).normalized,V.right).normalized;
        float phase=Rand(0,PI);
        int stride=sides+1;
        float length=V.Distance(start,end);
        for(int j=0;j<=steps;j++)
        {
            float t=(float)j/steps;
            V axis=(end-start+bend*(4-8*t)).normalized;
            V x=V.Cross(reference,axis).normalized, z=V.Cross(axis,x);
            V p=V.Lerp(start,end,t)+bend*(4*t*(1-t));
            float flare=trunk?Exp(-6*Max(0,p.y)):0;
            for(int k=0;k<=sides;k++)
            {
                float u=2*PI*k/sides;
                V n=x*Cos(u)+z*Sin(u);
                float lobe=.36f+.54f*Pow(.5f+.5f*Cos(5*u+phase+Sin(3*u)),3);
                float radius=Lerp(r0,r1,t)*(1+.061f*Sin(3*u+phase+t)+lobe*flare);
                int i=points.Count;
                Push(p+n*radius,(n+V.up*flare*lobe).normalized,RGB(0xffffff,1-.52f*flare),u*r0,t*length);
                if(j==0 || k==0) continue;
                Tri(i-stride-1,i-stride,i); Tri(i-stride-1,i,i-1);
            }
        }
    }
    void Tree(V p,float h,float spread,int tint)
    {
        V drift=Radial(Rand(0,6.28f))*.25f;
        V start=p-V.up*.046f, top=p+V.up*h*.65f+drift;
        int trunkStart=faces.Count;
        Limb(start,top,-drift*.56f,h*.035f,.053f,21,23,true);
        CaptureTrunk(trunkStart);
        float angle=Rand(0,PI*2);
        for(int k=0;k<10;k++)
        {
            float t=.42f+k*.058f;
            V fork=V.Lerp(start,top,t)-drift*(2.24f*t*(1-t));
            float bearing=angle+k*2.4f+Rand(-.32f,.32f);
            V dir=Radial(bearing);
            float span=h*spread*Rand(.73f,1.02f)*(1-.58f*t*t);
            V shoulder=fork+dir*span*.65f+V.up*h*Rand(.14f,.245f);
            Limb(fork,shoulder,dir*-.096f,.082f,.039f,10,5);
            for(int j=0;j<5;j++)
            {
                V outward=Radial(bearing+Rand(-1.32f,1.32f));
                V end=shoulder+outward*span*Rand(.21f,.58f)+V.up*(h*(.17f+.16f*t)+Rand(-.51f,.39f));
                Limb(shoulder,end,outward*Rand(-.1f,.13f),.038f,.011f,7,4);
                for(int m=0;m<6;m++)
                {
                    V tip=end+Radial(Rand(0,6.28f))*Rand(.046f,.52f)+V.up*Rand(-.27f,.47f);
                    Tube(V.Lerp(shoulder,end,.72f),tip,.013f,.003f,5);
                    tips.Add((tip,Rand(.69f,.91f)+.26f*InverseLerp(.58f*h,h,tip.y),tint));
                }
            }
        }
    }

    void Leaf(V p,V along,V n,int baseColor,int tint,float scale,float width)
    {
        V side=V.Cross(along,n).normalized;
        float radius=along.magnitude*width;
        V across=side*radius;
        V mid=p+along*.44f+n*(radius*.19f);
        int k=points.Count;
        // A raised midrib and two differently angled halves catch light as
        // the view changes. UV.x is signed distance from the midrib.
        Push(p,n,RGB(baseColor,scale),0,0);
        Push(mid+across,n+side*.31f,RGB(tint,scale*.94f),1,.44f);
        Push(mid+n*(radius*.26f),n,RGB(tint,scale*1.09f),0,.44f);
        Push(mid-across*.93f,n-side*.26f,RGB(tint,scale*.83f),-1,.44f);
        Push(p+along,n,RGB(tint,scale),0,1);
        Tri(k,k+1,k+2); Tri(k,k+2,k+3);
        Tri(k+4,k+1,k+2); Tri(k+4,k+2,k+3);
    }

    static readonly int[] Blooms={0xfff7cf,0xd76a80,0xb5a1f5,0xffb234,0xfffafa,0xd74451};
    void Border(V c,float width,float depth,int count,float size)
    {
        for(int i=0;i<count;i++)
        {
            float r=Sqrt(Rand(0,1)), a=Rand(0,PI*2);
            V p=c+new V(width*Cos(a)*r,0,depth*Sin(a)*r);
            float h=size*Rand(.16f,.36f)*(1-.34f*r*r);
            for(int j=0;j<12;j++)
            {
                V along=Radial(a+2.4f*j);
                V n=(V.up+along*.6f).normalized;
                Leaf(p,along*Rand(.06f,.18f)*size+V.up*h*Rand(.3f,1),n,0x263913,
                    j%2==0?0x709633:0x47762f,Rand(.62f,1.13f),.165f);
            }
            int tint=Blooms[FloorToInt(Abs(p.x*2+p.z*.56f))%Blooms.Length];
            for(int j=0;j<3;j++)
            {
                V head=p+Radial(a+j*2.1f)*size*.066f+V.up*(h+Rand(.021f,.141f)*size);
                V n=(V.up+Radial(a+j*2)*Rand(.2f,2)).normalized;
                V x=V.Cross(n,V.up).normalized,y=V.Cross(x,n);
                float rad=Rand(.026f,.053f)*size;
                for(int k=0;k<7;k++)
                {
                    float phi=k*2*PI/7;
                    V outDir=x*Cos(phi)+y*Sin(phi);
                    Leaf(head,(outDir+n*.22f)*rad,n,0xfac469,tint,1,.33f);
                }
                Tube(head-n*.002f,head+n*.008f,rad*.28f,rad*.20f,6,0xf8b42a);
                Tube(p,head,.003f,.0016f,4,0x517630);
            }
        }
    }
}
