using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    Material FinishPaint(int style)
    {
        var m=new Material(SummerShader("SummerTrim"));
        owned.Add(m);
        m.SetTexture("_Sky",panorama);
        m.SetFloat("_Style",style);
        if(style==0) glazing=m;
        return m;
    }

    void FinishArchitecture()
    {
        // Keep the two projecting boxes and the public entrances open.
        const float left=-48.81f, bay=11.17f;
        var levels=new[]{
            (bottom:11.37f,top:14.56f,z:164.94f),
            (bottom:17.33f,top:20.29f,z:164.94f),
            (bottom:22.31f,top:25.27f,z:156.71f)
        };
        for(int b=0;b<14;b++)
        foreach(var level in levels)
        {
            if(level.bottom>22 && (b==10 || b==12)) continue;
            for(int j=0;j<5;j++)
            {
                float a=left+(b+j*.2f)*bay+.049f, x=a+bay*.2f-.098f;
                var tint=RGB(0x1a4665,Rand(.82f,1.23f));
                int k=points.Count;
                Push(new V(a,level.bottom,level.z),V.back,tint);
                Push(new V(a,level.top,level.z),V.back,tint,0,1);
                Push(new V(x,level.top,level.z),V.back,tint,1,1);
                Push(new V(x,level.bottom,level.z),V.back,tint,1);
                Tri(k,k+1,k+2); Tri(k+2,k+3,k);
            }
        }
        // Keep all panes on one -Z plane per facade and on the same renderer
        // so the reflection pass can use its silhouette as a visibility mask.
        void Windows(float start,float z,float bottom,float top,float pitch,int count)
        {
            for(int j=0;j<count;j++)
            {
                float a=start+j*pitch+.031f, x=start+(j+1)*pitch-.031f;
                var tint=RGB(0x24485c,.93f+.15f*Sin(a*7.56f));
                tint.a=0; // Additional panes, only visible in the natural treatment.
                int k=points.Count;
                Push(new V(a,bottom,z),V.back,tint);
                Push(new V(a,top,z),V.back,tint,0,1);
                Push(new V(x,top,z),V.back,tint,1,1);
                Push(new V(x,bottom,z),V.back,tint,1);
                Tri(k,k+1,k+2); Tri(k+2,k+3,k);
            }
        }
        Windows(left,164.94f,5.1f,8.16f,bay/5,70);
        Windows(left+10*bay,156.71f,22.31f,25.27f,bay/5,5);
        Windows(left+12*bay,156.71f,22.31f,25.27f,bay/5,5);
        Windows(85.23f,154.29f,22.12f,23.37f,1.378f,5);
        for(int i=0;i<3;i++)
        {
            Windows(86.22f+i*7.18f,149.98f,.10f,2.24f,1.2f,5);
            Windows(86.22f+i*7.18f,159.74f,3.35f,5.74f,1.2f,5);
        }
        Flush(summer,"Club • reflective glazing",FinishPaint(0));

        for(int b=0;b<14;b++)
        {
            float x=left+(b+.5f)*bay;
            foreach(var level in levels)
            {
                if(level.bottom>22 && (b==10 || b==12)) continue;
                for(int j=0;j<=5;j++)
                {
                    if(j==5 && b!=13 && !(level.bottom>22 && (b==9 || b==11))) continue;
                    Slab(x+(j-2.5f)*.2f*bay,(level.bottom+level.top)*.5f,level.z-.028f,
                        .107f,level.top-level.bottom,.105f,0x88a4af);
                }
                Slab(x,level.top-.58f,level.z-.06f,bay,.061f,.1f,0x99b7c2);
            }
            Slab(x,28.13f,144.22f,bay-.04f,.24f,.29f,0x176c79);
            Slab(x,28.57f,144.21f,bay-.04f,.14f,.29f,0xe4f4f2);
            Slab(x,10.02f,156.42f,bay-.02f,.27f,.289f,0x257b88);
            Slab(x,16.14f,158.65f,bay-.02f,.24f,.285f,0x257b88);
            if(b!=10 && b!=12) Slab(x,22,155.51f,bay-.02f,.25f,.32f,0x257b88);
            for(int j=-1;j<=1;j++)
                Slab(x+j*3.69f,26.177f,149.81f,1.06f,.43f,.68f,0x465664);
            V basePoint=new V(x-3,28.5f,145.1f);
            Tube(basePoint,basePoint+V.up*4.72f,.121f,.099f,12,0xdae6ed);
            Tube(basePoint+V.up*4.72f,basePoint+V.up*4.83f,.138f,.081f,12,0xeaaf47);
            Slab(x-3,28.72f,145.1f,.25f,.34f,.25f,0xb9c6cf);
        }
        Flush(summer,"Club • fins and standards",Paint(8,0xffffff,.38f));
        for(int b=0;b<14;b++)
        {
            float x=left+(b+.5f)*bay;
            Slab(x,27.99f,144.2f,bay-.28f,.066f,.22f,0xffd791);
            Slab(x,9.82f,156.4f,bay-.21f,.092f,.23f,0xffd293);
            Slab(x,15.96f,158.64f,bay-.21f,.067f,.23f,0xffdfac);
            for(int j=-1;j<=1;j++)
                Slab(x+j*3.69f,25.935f,149.81f,.94f,.083f,.56f,0xfff0cf);
        }
        Flush(summer,"Club • accent lighting",FinishPaint(3));

        int[] silk={0x118499,0xdf584b,0x168676,0xeeac42};
        for(int b=0;b<14;b++)
        {
            float x=left+(b+.5f)*bay-3;
            var tint=RGB(silk[b%silk.Length]);
            for(int j=0;j<=6;j++)
            for(int i=0;i<=20;i++)
            {
                float u=i*.05f,v=j/6f;
                int k=points.Count;
                Push(new V(x+u*3.42f,31.02f+v*2.04f,145.1f),V.back,tint,u,v);
                if(i==0 || j==0) continue;
                Tri(k-22,k-1,k); Tri(k,k-21,k-22);
            }
        }
        Flush(summer,"Club • summer pennants",FinishPaint(1));
        CloseClubExterior();
        ClubStructure(left,bay);
        ClubSeating(left,bay);
    }

    // base04 only models the race-facing elevations of several buildings.
    // Back the original faces from inside, leaving the logo and entrances in place.
    void CloseClubExterior()
    {
        const int wall=0xb7b5ad, roof=0xaeb8b9, edge=0xe0dfd7, rim=0x67757b, pane=0x456274;
        const float mid=29.38f, pitch=11.17f;
        void Block(float x0,float x1,float z0,float z1,float low,float high,int tint)
        {
            Slab((x0+x1)*.5f,(low+high)*.5f,(z0+z1)*.5f,x1-x0,high-low,z1-z0,tint);
        }

        // The leading fascia ends at z=144.775. Overlap both it and the older
        // plant deck starting at z=175.50. The lower soffit stays open to the track.
        Block(-49.32f,108.08f,144.65f,175.76f,28.35f,28.606f,roof);
        Block(107.45f,108.08f,175.47f,194.5f,28.16f,28.78f,roof);
        Block(-49.28f,108.04f,165.28f,166.68f,-3.66f,-.086f,0x918e85);
        Block(-49.21f,107.97f,165.32f,189.72f,-.15f,28.41f,wall);
        Block(-49.21f,107.97f,156.96f,165.44f,23.25f,28.4f,0x78878b);
        for(int sign=-1;sign<=1;sign+=2)
        {
            float x=mid+78.65f*sign;
            // Close the triangular cheek between the raked soffit and flat roof.
            int k=points.Count;
            foreach(var yz in new[]{new Vector2(28.48f,144.73f),new Vector2(27.23f,145.56f),
                new Vector2(25.47f,153),new Vector2(25.47f,157.18f),new Vector2(28.48f,157.18f)})
                Push(new V(x,yz.x,yz.y),sign*V.right,RGB(0xc5c9c6));
            Tri(k,k+1,k+2); Tri(k,k+2,k+3); Tri(k,k+3,k+4);
            Slab(x,28.686f,169.4f,.23f,.32f,49.43f,edge);
            Slab(x,28.861f,169.4f,.31f,.079f,49.49f,rim);
        }
        // The four rear window strips step out at different depths. The
        // infill is set back from their existing glass and metal trim.
        for(int i=0;i<4;i++)
        {
            float y=5.08f+i*6.08f, z=189.93f+i*1.37f;
            Block(-49.18f,107.94f,189.64f,z+.319f,y-.19f,Min(28.45f,y+5.91f),0xa8a59e);
            Slab(mid,y+4.01f,z+.4f,157.25f,.19f,.462f,edge);
            for(int b=0;b<=14;b++)
                Slab(-48.81f+b*pitch,y+1.94f,z+.464f,.234f,3.89f,.486f,rim);
        }
        Slab(mid,28.85f,194.36f,157.42f,.22f,.41f,edge);
        Slab(mid,28.635f,175.43f,157.3f,.131f,.33f,rim);
        for(int i=0;i<14;i++)
        {
            float x=-48.81f+(i+.5f)*pitch;
            // Shallow folded sheet joints flank the existing larger roof ribs.
            for(int j=-2;j<=2;j++)
                if(j!=0) Slab(x+j*pitch*.2f,28.635f,160.1f,.057f,.068f,30.56f,0x8e999b);
            if(i%2==0) continue;
            Slab(x,28.786f,169,6.44f,.378f,2.47f,rim);
            for(int j=-2;j<=2;j++)
                Slab(x+1.24f*j,29.014f,169,1.165f,.094f,2.22f,0x748e95);
        }

        // Stepped east annex. Its lower front, upper tower and rear wing have
        // three distinct eaves. Avoid covering the street-level entry canopy.
        Block(109.2f,170.2f,140.23f,192.4f,-3.66f,-.072f,0x918e85);
        Block(119.95f,132.2f,143.33f,155.84f,-.12f,12.57f,wall);
        Block(116.36f,132.2f,155.78f,173.81f,-.12f,12.57f,wall);
        Block(118.72f,132.2f,155.78f,173.68f,12.5f,22.65f,wall);
        Block(116.29f,118.66f,155.71f,173.68f,12.54f,12.71f,roof);
        Block(116.36f,132.2f,173.56f,187.37f,-.12f,20.96f,wall);
        Block(116.29f,132.27f,187.22f,187.49f,-.12f,21.04f,wall);
        // Second building has a front balcony and an exposed stair on the
        // west, so the backing stops behind its original facade at z=144.61.
        Block(141.66f,166.54f,144.68f,158.67f,-.12f,18.29f,0xafada5);
        Block(141.66f,166.61f,142.94f,159.74f,18.24f,19.77f,wall);
        Block(141.66f,166.61f,158.53f,158.79f,-.12f,18.3f,wall);
        // The small utility building in the same mesh also lacked its back.
        Block(194.9f,205.51f,186.69f,209.7f,-3.66f,-.067f,0x938f84);
        Block(195.79f,204.63f,187.44f,208.78f,-.12f,6.14f,wall);

        void Cap(float a,float b,float front,float back,float y)
        {
            float x=(a+b)*.5f, z=(front+back)*.5f;
            Slab(x,y,z,b-a+.25f,.2f,back-front+.25f,roof);
            for(int s=-1;s<=1;s+=2)
            {
                Slab(x,y+.19f,z+s*(back-front)*.5f,b-a+.24f,.25f,.18f,edge);
                Slab(x+s*(b-a)*.5f,y+.19f,z,.18f,.25f,back-front,edge);
            }
            Slab(x,y+.326f,z,3.36f,.46f,1.97f,rim);
            for(int i=-2;i<=2;i++) Slab(x+i*.622f,y+.58f,z,.446f,.064f,1.79f,edge);
        }
        Cap(119.88f,132.27f,143.26f,155.71f,12.65f);
        Cap(118.65f,132.27f,155.71f,173.68f,22.72f);
        Cap(116.29f,132.27f,173.68f,187.37f,21);
        Cap(141.66f,166.61f,142.9f,159.78f,19.84f);
        Cap(195.72f,204.7f,187.37f,208.79f,6.21f);

        void RearWindows(float a,float b,float z,int bays,float y)
        {
            float dx=(b-a)/bays;
            Slab((a+b)*.5f,y-.98f,z+.124f,b-a+.17f,.143f,.26f,edge);
            for(int i=0;i<bays;i++)
            {
                float x=a+(i+.5f)*dx;
                Slab(x,y,z+.056f,dx-.57f,1.81f,.137f,rim);
                Slab(x,y,z+.117f,dx-.74f,1.64f,.086f,pane);
                Slab(x,y,z+.163f,.064f,1.74f,.066f,edge);
            }
        }
        for(int i=0;i<5;i++) RearWindows(116.57f,131.99f,187.49f,4,2.2f+3.95f*i);
        for(int i=0;i<3;i++)
        {
            float y=3.16f+5.92f*i;
            RearWindows(141.96f,166.31f,158.79f,6,y);
            // The stair climbs beside the blank end; keep the lower landing free.
            Slab(141.59f,y+1.94f,151.64f,.19f,.21f,14.03f,edge);
            for(int j=0;j<4;j++)
                Slab(141.603f,y,146.38f+j*3.47f,.146f,1.87f,2.49f,pane);
        }
        RearWindows(195.95f,204.47f,208.78f,3,2.69f);
        // Carry a continuous pedestrian apron under the rear doors, over the
        // original seam between the game terrain and the edge of the city.
        Block(-49.46f,108.23f,190,207.3f,-.13f,.065f,0xa6a195);
        Block(-49.46f,108.23f,207.3f,219.3f,-.17f,.012f,0x676c6b);
        Block(-49.46f,108.23f,207.12f,207.38f,.012f,.126f,0xddddce);
        for(int i=0;i<14;i++)
        {
            float x=-48.81f+(i+.5f)*pitch;
            Slab(x,.073f,199.1f,.083f,.014f,15.77f,0x817e78);
            Slab(x,.021f,213.18f,4.89f,.017f,.16f,Ivory);
            if(i==3 || i==10)
            {
                for(int j=0;j<11;j++) Slab(x,.026f,208.16f+j,5.67f,.021f,.48f,0xe7e8d7);
                continue;
            }
            // Street lamps, low planting beds and short seats on the plaza.
            Slab(x,.26f,203.7f,6.59f,.52f,1.71f,rim);
            Slab(x,.53f,203.7f,6.68f,.09f,1.8f,edge);
            Slab(x,.775f,203.7f,6.24f,.4f,1.42f,0x487042);
            Slab(x,.34f,202.62f,4.92f,.24f,.45f,0x9d643f);
            if(i%2!=0) continue;
            float pole=x+4.18f;
            Slab(pole,2.38f,205.76f,.143f,4.72f,.143f,0x475260);
            Slab(pole,4.76f,205.76f,1.81f,.14f,.39f,rim);
            Slab(pole,4.67f,205.76f,1.59f,.08f,.34f,0xffefd9);
        }
        Flush(summer,"Club • roof and annex enclosures",Paint(8,0xffffff,.68f));
    }

    void ClubStructure(float left,float bay)
    {
        // Each balcony's underside and outer lip are taken from the section
        // of base04. The sloping precast face sits just outside Balcony().
        var fronts=new[] {
            (low:8.28f,high:10.02f,back:157.64f,front:156.67f),
            (low:14.73f,high:16.14f,back:159.81f,front:158.9f),
            (low:20.44f,high:22.02f,back:156.86f,front:155.78f)
        };
        for(int b=0;b<14;b++)
        {
            float x=left+(b+.5f)*bay;
            foreach(var f in fronts)
            {
                V a=new V(x,f.low+.056f,f.back-.254f);
                V c=new V(x,f.high-.207f,f.front-.128f);
                for(int j=-1;j<=1;j++)
                {
                    V offset=V.right*(j*bay/3);
                    Plank(a+offset,c+offset,bay/3-.045f,.094f,0xe4dfd3);
                }
                // Recessed soffit, a return beam at the rear of each cantilever.
                Slab(x,f.low-.068f,f.back+.54f,bay-.025f,.147f,1.56f,0x9c9e99);
                Slab(x,f.low-.15f,f.back+1.19f,bay-.025f,.285f,.29f,0x827f76);
            }
            float u=left+b*bay;
            Slab(u,6.62f,164.59f,.49f,3.44f,.77f,0xc0beb5);
            Slab(u,8.07f,164.4f,.78f,.4f,1.27f,0xacaea6);
            Slab(u,5.14f,164.59f,.64f,.49f,.94f,0x868480);
        }
        // The outer circulation wall has a 2.39 m door in the centre.
        foreach(var panel in new[]{(a:70.78f,b:77.66f),(a:80.05f,b:85.23f)})
            Slab((panel.a+panel.b)/2,2.12f,159.72f,panel.b-panel.a,4.21f,.19f,0xa6988e);
        Slab(78.855f,3.17f,159.72f,2.39f,2.11f,.19f,0xb2a698);
        Flush(summer,"Club • precast returns",FinishPaint(4));

        const int alloy=0xc7cacc, reveal=0x314550;
        var windows=new[]{
            (low:5.1f,high:8.16f,z:164.94f),
            (low:11.37f,high:14.56f,z:164.94f),
            (low:17.33f,high:20.29f,z:164.94f),
            (low:22.31f,high:25.27f,z:156.71f)
        };
        for(int b=0;b<14;b++)
        {
            float x=left+(b+.5f)*bay;
            foreach(var f in windows)
            {
                float z=f.z, y=(f.low+f.high)/2, h=f.high-f.low;
                // Flashing, horizontal gaskets and projecting vertical caps.
                Slab(x,f.high,z-.082f,bay-.025f,.13f,.274f,reveal);
                Slab(x,f.low,z-.116f,bay-.025f,.15f,.335f,alloy);
                Slab(x,f.high-.58f,z-.101f,bay-.025f,.082f,.109f,0x5e6c73);
                for(int j=0;j<5;j++)
                {
                    float a=x+(j-2.5f)*bay/5;
                    Slab(a,y,z-.117f,j==0?.193f:.094f,h,.202f,reveal);
                    Slab(a,y,z-.23f,j==0?.162f:.058f,h,.047f,alloy);
                }
            }
            foreach(var f in fronts)
            {
                Slab(x,f.low-.112f,f.back-.263f,bay-.024f,.122f,.203f,reveal);
                Slab(x,f.low-.061f,f.back-.37f,bay-.024f,.044f,.06f,alloy);
            }
            // Tapered cantilever ribs follow both changes of roof pitch.
            float rib=x-bay*.5f;
            V tip=new V(rib,27.79f,144.54f),knee=new V(rib,27.05f,145.53f);
            V heel=new V(rib,25.14f,153.08f);
            Plank(tip,knee,.18f,.22f,alloy);
            Plank(knee,heel,.174f,.394f,0x69797f);
            Plank(knee-V.up*.213f,heel-V.up*.213f,.39f,.068f,alloy);
            Plank(heel,new V(rib,25.14f,156.54f),.34f,.35f,0x97a6a7);
            for(int j=0;j<=4;j++)
            {
                V at=V.Lerp(knee,heel,j*.25f);
                Slab(rib,at.y,at.z,.263f,.395f,.101f,alloy);
            }
            Slab(x,27.61f,144.93f,bay-.018f,.131f,.29f,0x596775);
            Slab(x,27.72f,144.77f,bay-.018f,.059f,.188f,alloy);
        }
        Slab(78.855f,2.34f,159.08f,3.32f,.168f,1.54f,reveal);
        for(int i=-1;i<=1;i+=2)
        {
            Slab(78.855f+i*1.25f,1.14f,159.57f,.164f,2.28f,.177f,reveal);
            Plank(new V(78.855f+i*1.25f,3.13f,159.58f),new V(78.855f+i*1.25f,2.4f,158.46f),
                .057f,.057f,alloy);
        }
        EntranceTrim();
        Flush(summer,"Club • curtain framing and roof steel",FinishPaint(5));
    }

    // Follow the two changes of slope beside the central entrance on base04.
    // Leave the cross passages and the opening at the rear unobstructed.
    void EntranceTrim()
    {
        const int cap=0xcac6b7,frame=0x31454a,bronze=0x95694e;
        for(int s=-1;s<=1;s+=2)
        {
            float x=22.875f+5.8f*s;
            V a=new V(x,.91f,142.93f),b=new V(x,2.16f,146.02f);
            V c=new V(x,2.93f,147.82f),d=new V(x,6.03f,159.70f);
            Plank(a,b,.52f,.075f,cap);
            Plank(b,new V(x,b.y,c.z),.52f,.075f,cap);
            Plank(c,d,.52f,.075f,cap);
            float wall=x-s*.28f;
            for(int i=0;i<48;i++)
            {
                float z=143.06f+.35f*i;
                float h=z<147.82f ? Lerp(.88f,2.13f,(z-142.93f)/3.09f) :
                    Lerp(2.9f,6f,(z-147.82f)/11.88f);
                float foot=z>151.7f && z<156.12f ? 3.19f : .12f;
                Slab(wall,(h+foot)/2,z,.074f,h-foot,.256f,i%4==0?0x78533e:bronze);
            }
            Slab(wall,3.19f,153.91f,.17f,.14f,4.16f,frame);
            foreach(float z in new[]{151.8f,156.02f})
                Slab(wall,1.58f,z,.16f,3.17f,.13f,frame);
            Slab(22.87f+4.77f*s,2.04f,159.45f,.18f,4.08f,.23f,frame);
            // Raised guide strips embedded in the passage floor.
            Slab(22.87f+4.45f*s,.023f,151.42f,.11f,.027f,16.07f,0xb29962);
        }
        Slab(22.87f,4.03f,159.43f,9.68f,.16f,.27f,frame);
        Slab(22.87f,4.14f,159.34f,9.86f,.08f,.58f,cap);
        for(int i=-5;i<=5;i++)
            Slab(22.87f+i*.843f,4.61f,159.57f,.69f,.32f,.16f,0x506560);
    }

    void ClubSeating(float left,float bay)
    {
        // Boundaries of the fourteen seat strips on base04. Keep every aisle
        // clear, in particular the central tunnel and its two handrails.
        float[] edges={-25.72f,-21.84f,-19.81f,-15.3f,-13.23f,-8.76f,-6.68f,-2.21f,
            -.13f,4.34f,6.41f,10.87f,12.98f,16.84f,28.68f,32.46f,34.48f,38.85f,
            40.87f,45.26f,47.25f,51.63f,53.66f,58.03f,60.05f,64.43f,66.43f,70.22f};
        void Steps(float x,float w,float y,float z,float height,float run,int count)
        {
            float rise=height/count, tread=run/count, thickness=rise+.019f;
            if(y<5) walkFlights.Add((x,w,y,z,rise,tread,count,y+.5f*rise+.069f+thickness*.5f));
            for(int r=0;r<count;r++)
                Slab(x,y+(r+.5f)*rise+.069f,z+(r+.5f)*tread,w,thickness,tread,0xaaa9a0);
        }
        for(int i=0;i<2;i++)
        {
            float a=edges[14*i],b=edges[14*i+13];
            Steps((a+b)/2,b-a,0,142.93f,1.25f,3.31f,8);
            Steps((a+b)/2,b-a,1.25f,147.82f,3.65f,12.22f,14);
        }
        float center=left+bay*7;
        Steps(center,bay*14,10.19f,157.12f,2.51f,8.13f,9);
        Steps(center,bay*14,16.3f,159.19f,1.11f,4.57f,5);
        Flush(summer,"Club • stepped terraces",FinishPaint(4));

        // Shared folded shell profile, eight triangles per seat. A continuous
        // plinth at the back of the row supports the cantilevered seats.
        void Row(float a,float b,float y,float z,int paint)
        {
            int count=FloorToInt((b-a)/.535f);
            float pitch=(b-a)/count;
            Slab((a+b)/2,y+.176f,z+.093f,b-a-.13f,.36f,.169f,0x37474b);
            for(int s=0;s<count;s++)
            {
                float x=a+(s+.5f)*pitch;
                int k=points.Count;
                void Edge(float h,float depth,float half,V n,float value)
                {
                    var color=RGB(paint,value);
                    Push(new V(x-half,y+h,z+depth),n,color);
                    Push(new V(x+half,y+h,z+depth),n,color);
                }
                Edge(.312f,-.216f,.203f,V.back,.63f);
                Edge(.385f,-.197f,.238f,V.up,1.06f);
                Edge(.348f,.158f,.237f,V.up,.67f);
                Edge(.665f,.213f,.233f,V.back,.98f);
                Edge(.714f,.228f,.188f,V.up,1.17f);
                for(int j=k;j<k+8;j+=2)
                {
                    Tri(j,j+2,j+1);
                    Tri(j+1,j+2,j+3);
                }
            }
        }
        for(int i=0;i<edges.Length;i+=2)
            for(int r=0;r<14;r++)
                Row(edges[i],edges[i+1],1.319f+(r+1)*3.65f/14,147.82f+(r+.5f)*12.22f/14,
                    (i/2+r/4)%3==0?0x996353:0x44707c);
        for(int b=0;b<14;b++)
        {
            float a=left+bay*b+.87f, end=a+bay-1.74f;
            // Leave the front row open as a walkway. The back row stops
            // short of the glazed wall and the projecting mullion caps.
            for(int r=1;r<8;r++)
                Row(a,end,10.259f+(r+1)*2.51f/9,157.12f+(r+.5f)*8.13f/9,0x466677);
            for(int r=1;r<5;r++)
                Row(a,end,16.369f+(r+1)*1.11f/5,159.19f+(r+.5f)*4.57f/5,0x965443);
        }
        Flush(summer,"Club • moulded seats",FinishPaint(6));
    }

    static readonly Vector4[] Aprons={new Vector4(100,134,12.5f,8),new Vector4(130,138,10,4)};

    // The level plaza lies beyond the public fence and ends before the entry gates.
    void PlantPlaza()
    {
        var paving=Paint(9,0xffffff,.88f,"raked_dirt");
        var shade=new RenderTexture(1536,1536,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
            {name="Plaza shade",wrapMode=TextureWrapMode.Clamp};
        owned.Add(shade);
        if(!shade.Create()) throw new System.InvalidOperationException("Plaza shade allocation failed");
        var center=new Vector4(115,134,0,0);
        paving.SetTexture("_Shade",shade);
        paving.SetFloat("_Span",64);
        paving.SetVector("_Center",center);
        // fence07/08 bound the access lane. Stay on the concourse side of both.
        field.SetVector("_Plaza",Aprons[0]);
        field.SetVector("_East",Aprons[1]);
        air.SetVector("_Plaza",Aprons[0]);
        air.SetVector("_East",Aprons[1]);
        air.SetVector("_Terrace",TerracePad);
        foreach(var pad in Aprons)
        {
            Slab(pad.x,.003f,pad.y,pad.z*2,.03f,pad.w*2,0xbaa795);
            for(int i=-1;i<=1;i+=2)
                Slab(pad.x,.016f,pad.y+i*(pad.w-.38f),pad.z*2,.017f,.45f,0xe3d9c6);
        }
        Flush(summer,"Avenue • pavers",paving);
        foreach(var p in AvenueTrees)
        {
            Tube(p,p+V.up*.226f,1.08f,1.08f,28,0xcdbda2);
            Tube(p+V.up*.219f,p+V.up*.245f,.959f,.959f,28,0x523b2e);
        }
        Flush(summer,"Avenue • tree wells",Paint(8,0xffffff,.82f));
        foreach(var p in AvenueTrees)
        {
            for(int i=0;i<8;i++)
                Border(p+V.up*.245f+Radial(i*PI*.25f)*.693f,.225f,.225f,6,1.16f);
        }
        Flush(summer,"Avenue • understory",Paint(5,0xffffff));
        foreach(float x in new[]{92,106,122,130,138})
        {
            const float z=138.76f;
            for(int s=-1;s<=1;s+=2)
            {
                Slab(x+s*.96f,.225f,z,.146f,.445f,.52f,0x265562);
                Slab(x+s*.96f,.651f,z+.277f,.058f,.524f,.061f,0x265562);
            }
            for(int i=-2;i<=2;i++) Slab(x,.474f,z+i*.107f,2.44f,.069f,.095f,0xd99455);
            for(int i=0;i<3;i++) Slab(x,.622f+.117f*i,z+.216f,2.44f,.1f,.063f,0xcf8644);
        }
        Flush(summer,"Avenue • slatted seats",Paint(8,0xffffff,.78f));

        foreach(var f in summer.GetComponentsInChildren<MeshFilter>(true))
            if(f.name!="Summer atmosphere") casters.Add(f);
        summer.SetActive(true);
        try { Cast(shade,center,64); }
        finally { summer.SetActive(false); }
    }

    static readonly V[] AvenueTrees={
        new V(110,0,136),new V(104,0,131),new V(124,0,137),new V(131,0,136),
        new V(137,0,136),new V(92,0,135),new V(101,0,138)
    };

    // Reuse the toroidal grass mesh for a denser, shorter inner ring.
    void FineGrass()
    {
        var grass=new GameObject("Short summer turf");
        grass.transform.SetParent(summer.transform,false);
        grass.AddComponent<MeshFilter>().sharedMesh=lateGrass.GetComponent<MeshFilter>().sharedMesh;
        var blades=grass.AddComponent<MeshRenderer>();
        shortGrass=blades;
        blades.sharedMaterial=field;
        blades.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        blades.allowOcclusionWhenDynamic=false;
        var settings=new MaterialPropertyBlock();
        settings.SetFloat("_Fill",1);
        blades.SetPropertyBlock(settings);
    }

    void BuildFinishGarden()
    {
        // Planting sits between the back of the running rail and the public fence.
        var wood=Paint(2,0x927157,1,"japanese_zelkova_bark");
        foreach(var p in AvenueTrees)
            Tree(p,Rand(6.8f,10.4f),.433f,0x73ae54);
        Flush(summer,"Avenue • timber",wood);
        foreach(var bud in tips)
        {
            float size=Rand(.42f,.77f);
            for(int i=0;i<29;i++)
            {
                V dir=Radial(Rand(0,PI*2));
                float d=Sqrt(Rand(.01f,1));
                V p=bud.tip+dir*d*size+V.up*(Rand(-.17f,.45f)-d*d*.31f);
                V n=(dir*d+V.up*Rand(.25f,1.37f)).normalized;
                V along=(dir+V.up*Rand(-1.26f,.4f)).normalized*Rand(.19f,.39f);
                Leaf(p,along,n,0x1a6053,bud.tint,bud.shade*Rand(.84f,1.34f),.366f);
            }
        }
        tips.Clear();
        Flush(summer,"Avenue • leaves",FinishPaint(2));
        for(int i=0;i<24;i++)
        {
            float x=-5.4f+3*i;
            Slab(x,.175f,117.17f,2.987f,.35f,.851f,0x38666b);
            Slab(x,.346f,117.17f,3,.055f,.923f,0xfff1d4);
            Slab(x,.374f,117.17f,2.92f,.024f,.81f,0x392d28);
        }
        Flush(summer,"Concourse • planter walls",Paint(8,0xffffff,.47f));
        for(int i=0;i<24;i++)
        {
            for(int k=-1;k<=1;k++) Border(new V(-5.4f+3*i+k,.385f,117.17f),.67f,.319f,20,1.33f);
        }
        Flush(summer,"Concourse • flowers",Paint(5,0xffffff));
        var beds=new[]{new V(91,0,128),new V(98.6f,0,128),new V(106.2f,0,128),
            new V(123.5f,0,140.55f),new V(130,0,140.55f),new V(136.5f,0,140.55f)};
        foreach(var p in beds)
        {
            Slab(p.x,.106f,p.z,5.98f,.206f,1.98f,0xd2c6ae);
            Slab(p.x,.215f,p.z,5.71f,.037f,1.72f,0x4f3d32);
        }
        Flush(summer,"Avenue • beds",Paint(8,0xffffff,.65f));
        foreach(var p in beds)
            for(int j=-2;j<=2;j++)
                Border(p+new V(1.09f*j,.233f,0),.57f,.65f,26,1.59f);
        Flush(summer,"Avenue • flowers",Paint(5,0xffffff));
        FinishArchitecture();
        PlantPlaza();
        FineGrass();
    }
}
