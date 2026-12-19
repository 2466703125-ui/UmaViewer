using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    const int Ivory=0xe9e6d8, Steel=0x74878d, Iron=0x293943, Brick=0xa26854;

    void ParkArchitecture(GameObject root)
    {
        // Secondary shelters on the brick concourse. Match each stock column
        // line rather than assuming both have the same plan as Elm Terrace.
        void CanopyRoof(float x,float z,float width,float inset,int bays)
        {
            for(int s=-1;s<=1;s+=2)
            {
                float e=z+3.61f*s;
                Plank(new V(x,3.975f,z),new V(x,2.986f,e),width,.10f,Ivory);
                Slab(x,2.755f,e,width+.04f,.34f,.18f,Pine);
                Slab(x,2.948f,e,width+.08f,.066f,.23f,0xfffcf4);
                int count=CeilToInt(width/.54f);
                for(int j=0;j<=count;j++)
                {
                    float u=x-width*.5f+width*j/count;
                    Plank(new V(u,4.035f,z),new V(u,3.051f,e),.039f,.045f,0xc4c8bd);
                }
                for(int j=0;j<=bays;j++)
                {
                    float u=x+(j/(float)bays-.5f)*(width-.92f);
                    float v=z+s*inset;
                    Tube(new V(u,.49f,v),new V(u,1.34f,v),.29f,.273f,20,0x998876);
                    Slab(u,1.369f,v,.41f,.083f,.41f,Iron);
                }
            }
            Slab(x,4.04f,z,width+.11f,.092f,.185f,Ivory);
        }
        CanopyRoof(-140,25,27,2.6f,5);
        CanopyRoof(46.035f,35,20.25f,3.1f,4);
        // Clerestory and louvres on the circular hall. Follow the twelve facets.
        for(int j=0;j<12;j++)
        {
            V P(float k,float r,float y)=>new V(-36.51f,y,-3.26f)+Radial(k*PI/6)*r;
            for(int n=1;n<5;n++)
            {
                float t=n*.2f;
                V L(float k)=>V.Lerp(P(k,9.51f,2.19f),P(k,7.38f,3.53f),t);
                Plank(L(j),L(j+1),.045f,.044f,0xc5ad8f);
            }
            Plank(P(j,8.84f,2),P(j+1,8.84f,2),.14f,.11f,0x61493b);
            var e=P(j,8.81f,1);
            Tube(e-V.up*.2f,e+V.up*.81f,.179f,.17f,14,0x855438);
        }
        // Flat-roof building on the track side of the forecourt.
        for(int s=-1;s<=1;s+=2)
        {
            float z=35.74f+s*5.16f;
            Slab(11.84f,2.97f,z,25.12f,.33f,.16f,Pine);
            Slab(11.84f,3.184f,z,25.22f,.086f,.245f,Ivory);
            for(int i=0;i<=18;i++)
            {
                float x=-.54f+i*1.374f;
                Slab(x,3.592f,z,.041f,.86f,.043f,Iron);
                Slab(x,1.44f,z,.065f,2.74f,.124f,0xbb8e6d);
            }
            Slab(11.84f,4.02f,z,25.03f,.075f,.093f,Iron);
        }
        // Board back, formerly a single grey plane.
        for(int j=0;j<=12;j++)
        {
            float x=-98.48f+2.73f*j;
            Slab(x,7.55f,25.028f,.17f,15.18f,.22f,Steel);
            Slab(x,.47f,24.99f,.57f,.94f,.48f,0xaaa9a1);
            if(j==12) continue;
            for(int k=0;k<3;k++)
            {
                float y=.94f+k*4.61f;
                Plank(new V(x,y,24.98f),new V(x+2.73f,y+4.61f,24.98f),.124f,.113f,Steel);
                Slab(x+1.366f,y+4.61f,25,2.73f,.132f,.216f,Iron);
            }
        }
        Slab(-82.1f,2.14f,24.645f,32.96f,.12f,.76f,Iron);
        for(int j=0;j<=36;j++) Slab(-98.46f+j*.91f,2.625f,24.315f,.045f,.96f,.046f,Steel);
        Slab(-82.08f,3.1f,24.31f,32.89f,.058f,.065f,Steel);
        Flush(root,"Park roof seams, clerestory and board frame",Paint(8,0xffffff,.63f));

        void Frame(float x,float z,float width,float inset,int bays)
        {
            for(int s=-1;s<=1;s+=2)
            {
                float v=z+inset*s;
                Slab(x,2.67f,v,width,.165f,.31f,0x8c4928);
                for(int j=0;j<=bays;j++)
                {
                    float u=x+(j/(float)bays-.5f)*(width-.92f);
                    Plank(new V(u,1.38f,v),new V(u,2.76f,v),.352f,.352f,Chestnut);
                    Plank(new V(u,2.14f,v),new V(u,2.73f,v-s*.87f),.139f,.146f,Chestnut);
                    Plank(new V(u,3.69f,z),new V(u,2.73f,z+s*3.58f),.22f,.20f,0x93502e);
                }
            }
        }
        Frame(-140,25,27,2.6f,5);
        Frame(46.035f,35,20.25f,3.1f,4);
        // Long visitor hall, new sun-breaks at the back and timber reveals.
        for(int s=-1;s<=1;s+=2)
        {
            float z=-9.51f+27.51f*s;
            Slab(17.04f,3.91f,z,17.12f,.34f,.19f,0x974f2b);
            for(int j=0;j<24;j++)
                Slab(13.31f+j*.487f,1.69f,z,.124f,3.16f,.242f,0xad633b);
        }
        for(int j=0;j<=54;j++)
        {
            float z=-36.51f+j;
            Slab(25.715f,1.84f,z,.20f,3.56f,.102f,Chestnut);
            Slab(25.88f,2.94f,z,.61f,.083f,.12f,Chestnut);
        }
        Slab(25.88f,3.029f,-9.51f,.77f,.076f,55.09f,0x794328);
        // Narrow slatted seats beneath the upper wall at the circular hall.
        for(int j=0;j<12;j++)
        {
            if(j%3==0) continue;
            V p=new V(-36.51f,0,-3.26f)+Radial((j+.5f)*PI/6)*9.18f;
            V ahead=Radial((j+.5f)*PI/6),along=V.Cross(ahead,V.up);
            for(int k=-2;k<=2;k++)
            {
                V q=p+ahead*k*.089f+V.up*.45f;
                Plank(q-along*1.26f,q+along*1.26f,.082f,.054f,0xba7a48);
            }
            for(int s=-1;s<=1;s+=2)
                Plank(p+s*along*.92f,p+s*along*.92f+V.up*.427f,.124f,.38f,0x513826);
        }
        Flush(root,"Park timber fittings",Paint(7,0xffffff,1,"japanese_cedar_planks"));

        foreach(float z in new[]{-29.11f,-18.30f,-6.8f,5.16f,16.66f})
            Border(new V(7.9f,.64f,z),.23f,.94f,22,.91f);
        foreach(float x in new[]{-149f,-143f,-137f,-131f})
            Border(new V(x,0,20.42f),1.5f,.34f,43,1.34f);
        foreach(float x in new[]{-72.18f,-70.16f})
            Border(new V(x,.79f,-61.32f),.87f,.21f,24,1);
        Flush(root,"Concourse planting",Paint(5,0xffffff));
    }

    void Grandstands(GameObject root)
    {
        const float pitch=11.17f;
        for(int bay=0;bay<14;bay++)
        {
            float x=-48.81f+(bay+.5f)*pitch;
            // Underside of the cantilever, tie plates, lighting and fascia.
            Plank(new V(x,27.11f,145.55f),new V(x,25.45f,153.18f),.195f,.24f,0xc8cdc8);
            for(int i=-4;i<=4;i++)
            {
                float u=x+i*1.24f;
                Plank(new V(u,27.19f,145.52f),new V(u,25.52f,153.12f),.04f,.053f,0x9eaaa9);
            }
            for(int s=-1;s<=1;s+=2)
            {
                Slab(x+s*3.14f,26.46f,148.53f,.58f,.132f,.67f,Iron);
                Slab(x+s*3.14f,26.375f,148.53f,.46f,.045f,.57f,0xffedb4);
            }
            foreach(var tier in new[]{(y:10.04f,z:156.66f),(y:16.15f,z:158.89f),(y:22.04f,z:155.76f)})
            {
                if(tier.y>20 && (bay==10 || bay==12)) continue;
                Slab(x,tier.y-.08f,tier.z-.22f,pitch,.132f,.18f,0xa1b1b5);
                Slab(x,tier.y-.176f,tier.z-.147f,pitch,.051f,.149f,0x344e53);
                Slab(x,tier.y+.63f,tier.z-.024f,pitch,.064f,.095f,Steel);
                for(int j=-8;j<=8;j++)
                    Slab(x+j*.648f,tier.y+.31f,tier.z-.019f,.034f,.633f,.047f,Steel);
            }
            // Sloping rear curtain wall with successive floors slightly inset.
            for(int floor=0;floor<4;floor++)
            {
                float y=5.08f+floor*6.08f;
                float z=189.93f+floor*1.37f;
                Slab(x,y,z,pitch,.24f,.47f,Ivory);
                for(int j=-2;j<=2;j++)
                {
                    float a=x+j*2.22f;
                    Slab(a,y+2.02f,z+.52f,2.15f,3.37f,.12f,0x445e6a);
                    Slab(a,y+1.81f,z+.61f,.058f,3.58f,.09f,0x9eb0b7);
                    Slab(a,y+2.66f,z+.607f,2.21f,.06f,.08f,Steel);
                }
            }
            Slab(x,28.66f,166.94f,.112f,.143f,43.96f,Steel);
            Slab(x,28.71f,190.93f,10.98f,.17f,3.38f,Ivory);
            for(int k=0;k<3;k++)
            {
                float u=x+(k-1)*2.55f;
                Slab(u,29.09f,189.91f,2.192f,.78f,1.43f,Steel);
                for(int j=-3;j<=3;j++)
                    Slab(u+j*.274f,29.5f,189.91f,.15f,.058f,1.32f,0x35434a);
            }
        }
        // Public stair rails track the original pitch between the crowd panels.
        foreach(float x in new[]{-20.7f,-14.4f,-7.8f,-1.65f,5.26f,11.89f,29.18f,33.5f,40f,46.26f,52.6f,59.09f,65.41f})
        {
            V a=new V(x,1.25f,147.8f),b=new V(x,4.96f,160.02f);
            for(int k=0;k<=8;k++)
            {
                V post=V.Lerp(a,b,k/8f);
                Tube(post-V.up*.14f,post+V.up*.87f,.037f,.037f,8,Steel);
            }
            Tube(a+V.up*.87f,b+V.up*.87f,.052f,.052f,10,Ivory);
            Tube(a+V.up*.44f,b+V.up*.44f,.026f,.026f,8,Steel);
        }
        for(int s=-1;s<=1;s+=2)
        {
            float x=22.885f+s*5.97f;
            for(int k=0;k<12;k++)
            {
                V post=new V(x,1.19f+k*.35f,146.52f+k*1.174f);
                Tube(post,post+V.up, .041f,.041f,10,Steel);
            }
            Tube(new V(x,2.19f,146.52f),new V(x,6.04f,159.434f),.056f,.056f,10,Ivory);
        }
        // Vertical ribs, canopies and ticket-window fittings on the public wing.
        for(int j=0;j<15;j++)
        {
            float x=85.77f+j*1.543f;
            Slab(x,3.263f,154.34f,.064f,.098f,10.47f,Steel);
            if(j%3==0) Slab(x,2.336f,149.08f,1.021f,.074f,.426f,0xffeed3);
        }
        for(int k=0;k<8;k++)
        {
            float x=95.77f+1.247f*k;
            Slab(x,1.477f,143.66f,.37f,.12f,.755f,Iron);
            Slab(x,1.553f,143.57f,.235f,.051f,.335f,0x48736b);
            Tube(new V(x,1.03f,143.25f),new V(x+.67f,1.03f,143.25f),.036f,.036f,10,Steel);
        }
        Flush(root,"Stands, circulation and roof plant",Paint(8,0xffffff,.63f));
        // Moiwa terrace: planters sit on the upstage side of the deck, leaving
        // the existing central circulation strip and stairs unobstructed.
        for(int i=0;i<10;i++)
        {
            float x=-165.82f+i*11.692f;
            for(int k=-2;k<=2;k++)
                Slab(x+k*1.92f,4.547f,162.03f,.029f,.022f,2.035f,0x77533e);
            Slab(x,5.357f,165.74f,10.22f,.09f,.16f,0x9d6845);
            // Board edges, step nosings and stainless posts on the track side.
            for(int j=-5;j<=5;j++)
            {
                float u=x+j*.982f;
                Tube(new V(u,4.515f,161.035f),new V(u,5.789f,161.035f),.031f,.031f,8,Steel);
                Slab(u,4.541f,161.035f,.136f,.061f,.12f,Iron);
            }
            Slab(x,5.838f,161.035f,10.21f,.066f,.082f,0xd2d2c4);
            for(int k=0;k<2;k++)
                Slab(x,4.72f+.202f*k,163.31f,10.22f,.052f,.053f,0xdbb281);
            for(int s=-1;s<=1;s+=2)
            {
                float u=x+s*3.7f;
                Slab(u,5.126f,165.44f,1.07f,.48f,.7f,0x4f5351);
                Slab(u,5.63f,165.44f,1.14f,.536f,.72f,0x3d4644);
                Slab(u,5.903f,165.44f,1.204f,.067f,.762f,0x364e4e);
            }
        }
        for(int j=0;j<44;j++)
        {
            float x=-138.31f+1.14f*j;
            Slab(x,7.142f,177.052f,1.093f,2.55f,.137f,0x394e55);
            Slab(x,7.08f,176.955f,.066f,2.605f,.085f,0x9eabae);
        }
        Flush(root,"Moiwa observation deck",Paint(8,0xffffff,.66f));
        for(int i=0;i<10;i++)
        {
            float x=-165.82f+i*11.692f;
            for(int s=-1;s<=1;s+=2) Border(new V(x+s*3.7f,5.932f,165.44f),.48f,.28f,19,1.1f);
        }
        for(int i=0;i<9;i++)
            Border(new V(109.92f+i*.99f,0,141.2f),.68f,.46f,21,1.2f);
        Flush(root,"Deck flower boxes",Paint(5,0xffffff));
    }

    void ServiceYard(GameObject root)
    {
        // Repeated gabled ranges east of the bend. The west eave is a unique
        // pair of surveyed corner positions on each roof in base03 and base04.
        var eaves=new System.Collections.Generic.HashSet<Vector2>();
        foreach(var f in transform.parent.parent.GetComponentsInChildren<MeshFilter>())
        {
            var mesh=f.sharedMesh;
            if(!mesh || !mesh.isReadable || (mesh.name!="base03" && mesh.name!="base04")) continue;
            var local=transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
            foreach(V v in mesh.vertices)
            {
                V p=local.MultiplyPoint3x4(v);
                if(p.x<221 || Abs(p.y-8.25f)>.018f) continue;
                eaves.Add(new Vector2(Round(p.x*10)*.1f,Round(p.z*10)*.1f));
            }
        }
        foreach(var eave in eaves)
        {
            bool start=true;
            foreach(var other in eaves)
                if(Abs(eave.x-other.x)<.08f && eave.y-other.y>.1f && eave.y-other.y<13) {start=false;break;}
            if(!start) continue;
            float len=0;
            foreach(var other in eaves)
                if(Abs(eave.x-other.x)<.08f && other.y-eave.y<=31.2f) len=Max(len,other.y-eave.y);
            if(len<19) continue;
            stableBays++;
            float x=eave.x,z=eave.y;
            int n=RoundToInt(len/2.6f);
            // Opaque siding covers the painted windows behind each new reveal.
            Slab(x+.117f,4.11f,z+len*.5f,.087f,8.34f,len-.066f,0xb9c1be);
            Slab(x-.066f,8.238f,z+len*.5f,.207f,.228f,len,Steel);
            Slab(x+.018f,.301f,z+len*.5f,.23f,.61f,len,0x717574);
            Slab(x-.486f,.031f,z+len*.5f,1.26f,.062f,len+.4f,0xa9a698);
            Slab(x+1.606f,10.58f,z+len*.5f,.165f,.125f,len,Steel);
            Slab(x+.047f,3.98f,z+len*.5f,.32f,.19f,len,0x97a1a0);
            for(int j=0;j<=n;j++)
            {
                float v=z+len*j/n;
                Plank(new V(x,8.525f,v),new V(x+1.61f,10.61f,v),.052f,.095f,0x9ea6a8);
                Plank(new V(x+1.61f,10.61f,v),new V(x+6.77f,8.741f,v),.052f,.095f,0x9ea6a8);
                Slab(x+.12f,4.12f,v,.21f,8.2f,.098f,Ivory);
                if(j%4==0)
                    Tube(new V(x-.067f,0,v),new V(x-.067f,8.235f,v),.071f,.071f,9,Steel);
                if(j==n) continue;
                float mid=v+len*.5f/n;
                for(int floor=0;floor<2;floor++)
                {
                    float y=2.14f+floor*4.09f;
                    if(floor==0 && j%5==1)
                    {
                        Slab(x+.022f,1.47f,mid,.105f,2.82f,1.72f,0x394a49);
                        Slab(x-.04f,1.88f,mid,.059f,1.39f,1.51f,0x63797b);
                        Slab(x-.112f,1.205f,mid,.078f,.069f,.57f,0xe2e0cf);
                        continue;
                    }
                    Slab(x+.027f,y,mid,.126f,1.5f,1.84f,0x354952);
                    Slab(x-.033f,y+.218f,mid,.058f,.935f,1.76f,0x516874);
                    Slab(x-.068f,y,mid,.066f,1.5f,.053f,Ivory);
                    Slab(x-.054f,y-.74f,mid,.213f,.073f,1.98f,Ivory);
                    for(int side=-1;side<=1;side+=2)
                        Slab(x-.052f,y,mid+side*.91f,.083f,1.5f,.051f,0xe1e3de);
                }
                Plank(new V(x-.01f,3.223f,mid),new V(x-.684f,3.063f,mid),2.19f,.072f,0x616969);
                for(int side=-1;side<=1;side+=2)
                    Plank(new V(x-.017f,2.936f,mid+side*.977f),new V(x-.603f,3.05f,mid+side*.977f),.043f,.052f,Steel);
            }
        }
        if(points.Count>0) Flush(root,"Service buildings",Paint(8,0xffffff,.7f));
    }

    MeshRenderer aerial,skyline;
    // Western background flats turn off in the bird's-eye view. Fill the
    // corresponding apron with low detail blocks only while those flats are off.
    void WesternBlocks(GameObject root)
    {
        void Wing(float x,float z,float w,float d,int floors)
        {
            float h=floors*3.15f;
            int tint=floors<3?0xb9a996:0xb8c4c7;
            Slab(x,h*.5f,z,w,h,d,tint);
            Slab(x,h+.14f,z,w+.41f,.29f,d+.41f,0x61757a);
            Slab(x+.13f*w,h+.83f,z,4.55f,1.26f,3.89f,0x9a9f9c);
            for(int j=0;j<floors;j++)
            for(int k=-1;k<=1;k+=2)
                Slab(x,1.61f+3.15f*j,z+k*.5f*d,w-1.7f,1.51f,.24f,0x485862);
            // Softly tinted service strip and rooftop lights.
            Slab(x,.021f,z,w+4,.04f,d+3,0x948e84);
            for(int j=0;j<4;j++) Slab(x+(j-1.5f)*w*.216f,h+.36f,z+.32f*d,2,.267f,1.32f,0xd5d5cf);
        }
        for(int j=0;j<6;j++)
        {
            float x=-430+j*23;
            Wing(x,-266,16,12,j%3+2);
            if(j<4) Wing(x,-238,18,11,2);
        }
        for(int j=0;j<6;j++)
        {
            float z=-200+j*22;
            Wing(-468,z,24,13,3);
            if(j>1) Wing(-503,z,14,14,j%3+1);
            Wing(-432,z,15,12,2);
        }
        Slab(-375,.028f,-251,174,.054f,7,0x656962);
        Slab(-450,.028f,-168,7,.054f,171,0x656962);
        for(int i=0;i<24;i++)
        {
            Slab(-453+i*7,.06f,-251,3,.01f,.154f,Ivory);
            Slab(-450,.06f,-249+i*7,.154f,.01f,3,Ivory);
        }
        aerial=Flush(root,"Western aerial blocks",Paint(8,0xffffff));
        aerial.enabled=false;
    }

    // Distant roadside trees share the skyline mesh. Staggered tiers of long
    // and short boughs break up their outline without per-leaf draw calls.
    void RoadsideTree(V p,float h)
    {
        float phase=p.x*1.73f+p.z*3.21f;
        V axis=V.up+Radial(phase)*.043f;
        Tube(p,p+axis*h*.78f,.205f,.049f,6,0x544a35,false);
        int green=Sin(phase)>0?0x386645:0x426d49;
        const int ends=12;
        for(int j=0;j<4;j++)
        {
            float f=j/3f;
            V q=p+axis*(h*(.30f+.46f*f));
            float radius=h*Rand(.219f,.316f)*(1-.56f*f);
            int start=points.Count;
            Push(q+axis*(h*.254f),axis,RGB(green,1.19f));
            Push(q, -axis,RGB(0x263e32));
            for(int k=0;k<ends;k++)
            {
                float a=phase+j*2.4f+k*(2*PI/ends);
                V dir=Radial(a);
                bool longBranch=(k&1)==0;
                float reach=(longBranch?1:.62f)+.13f*Sin(a*4+phase);
                V tip=q+dir*(radius*reach)+V.up*h*((longBranch?-.021f:.054f)+.021f*Sin(a*3));
                Push(tip,dir,RGB(green,longBranch?1.07f+.12f*f:.74f));
                int b=start+2+k,c=start+2+(k+1)%ends;
                Tri(start,c,b); Tri(start+1,b,c);
            }
        }
    }

    void Surroundings(GameObject root)
    {
        // Generic low-rise surroundings beyond the finite course mesh. Keep
        // their ground below the lowest authored passage and away from racing.
        // A low plinth under the public entrance and a paved forecourt close the back of the stand.
        Slab(29,-1.79f,193,164,3.5f,53,0x848276);
        Slab(29,10.31f,182,156,20.7f,15.73f,0x938f87);
        Slab(29,24.46f,184,156,7.63f,12.5f,0x999895);
        Slab(29,28.48f,185,157,.59f,19,0xb2ada5);
        for(int k=0;k<14;k++)
        {
            float x=-43.2f+k*11.17f;
            Slab(x,2.39f,190,1.27f,4.8f,2.1f,0xd6d1c7);
            Slab(x+5.45f,2.05f,190.06f,9.61f,4.14f,.45f,0x435968);
        }
        Slab(29,4.57f,192,157,.39f,6.21f,Ivory);
        Flush(root,"Stand rear arcade",Paint(14,0xffffff,.84f));
        Slab(-60,-3.56f,-32,3800,.24f,3800,0x647b45);
        for(int axis=0;axis<2;axis++)
        for(int s=-1;s<=1;s+=2)
        {
            V along=axis==0?V.right:V.forward, across=axis==0?V.forward:V.right;
            V origin=new V(-60,-3.36f,-32)+s*across*(axis==0?286:506);
            float half=axis==0?517:293;
            Plank(origin-along*half,origin+along*half,16,.11f,0x747975);
            for(int i=-1;i<=1;i++)
            {
                V p=origin+across*(i*6.85f)+V.up*.064f;
                Plank(p-along*half,p+along*half,.118f,.015f,0xd4d3bd);
            }
            for(float a=-half+9;a<half-9;a+=5.4f)
            {
                V p=origin+along*a+across*(s*Rand(10,15));
                RoadsideTree(p,Rand(5,11));
            }
            for(float a=-half+35;a<half-25;a+=Rand(25,44))
            {
                V p=origin+along*a+across*(s*Rand(42,84));
                float h=Rand(8,25),w=Rand(13,24);
                Slab(p.x,-3.414f,p.z,w+5,.065f,w+6,0x928e7c);
                for(int side=-1;side<=1;side+=2)
                {
                    V sub=p-along*(w*.51f*side)-across*(s*23);
                    float hh=Rand(5,13);
                    int tone=Rand(0,1)<.5f?0xad9886:0x9aadaf;
                    Slab(sub.x,sub.y+hh*.5f,sub.z,10,hh,10,tone);
                    Slab(sub.x,sub.y+hh,sub.z,10.38f,.46f,10.38f,0x5a6f74);
                }
                int c=Rand(0,1)<.5f?0xada99d:0x849499;
                Slab(p.x,p.y+h*.5f,p.z,w,h,w,c);
                Slab(p.x,p.y+h,p.z,w+.6f,.53f,w+.64f,0xbbc3c2);
                Slab(p.x,p.y+h+.79f,p.z,6,1.38f,4.8f,Steel);
                for(float y=3.7f;y<h-1;y+=3.36f)
                {
                    V q=p+V.up*y-across*(w*.5f*s);
                    Plank(q-along*(w*.45f),q+along*(w*.45f),.17f,1.475f,0x475e64);
                    for(int k=-3;k<=3;k++)
                    {
                        V v=q+along*(k*w*.126f);
                        Slab(v.x,v.y,v.z,.34f,1.54f,.345f,c);
                    }
                }
            }
        }
        skyline=Flush(root,"Skyline",Paint(14,0xffffff,.84f));
        WesternBlocks(root);
    }
}
