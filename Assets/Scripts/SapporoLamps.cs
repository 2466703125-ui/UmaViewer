using UnityEngine;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoStudy
{
    // One opaque batch for the new fittings. Existing luminaires on the
    // parapets, eaves and rear plaza only need their luminous surfaces.
    void BuildLamps(GameObject parent)
    {
        const int amber=0xffb267, pearl=0xffe2ac, warm=0xffca7c, milk=0xfff2d5;
        V Post(int j)=>j<4?new V(88+j*7.6f,4.65f,126.45f):new V(121+(j-4)*8,4.65f,134.44f);
        for(int j=0;j<7;j++)
        {
            V p=Post(j), foot=new V(p.x,0,p.z);
            Tube(foot,foot+V.up*.38f,.16f,.13f,10,Iron);
            Tube(foot+V.up*.36f,p-V.up*.18f,.081f,.055f,10,0x41505a);
            Slab(p.x,p.y-.201f,p.z,.37f,.11f,.37f,Iron);
            Slab(p.x,p.y,p.z,.314f,.32f,.314f,0xf0ead4);
            Slab(p.x,p.y+.19f,p.z,.54f,.073f,.54f,Iron);
            Tube(p+V.up*.211f,p+V.up*.294f,.238f,.066f,8,0x637277);
        }
        foreach(var s in Shelters)
        {
            V p=new V(s.x,2.24f,s.z);
            Tube(p+V.up*.14f,p+V.up*1.28f,.022f,.022f,6,Iron);
            Tube(p+V.up*.11f,p+V.up*.218f,.254f,.07f,10,0x72452c);
            Slab(p.x,p.y,p.z,.244f,.238f,.244f,0xffdfb6);
        }
        Flush(parent,"Course • plaza lanterns and pendants",Paint(8,0xffffff,.52f));

        // UV.x encodes the type in two-unit bands: lens, pane, camera-facing halo.
        void Face(V p,V width,V height,int tint,float power,int type=0,float radius=0)
        {
            int i=points.Count;
            float u=type*2;
            var c=RGB(tint,power);
            V n=type==2?new V(radius,0,0):V.Cross(width,height).normalized;
            V a=width*.5f,b=height*.5f;
            Push(p-a-b,n,c,u,0); Push(p+a-b,n,c,u+1,0);
            Push(p+a+b,n,c,u+1,1); Push(p-a+b,n,c,u,1);
            Tri(i,i+1,i+2); Tri(i,i+2,i+3);
        }
        void Glow(V p,float radius,int tint,float power)=>Face(p,V.zero,V.zero,tint,power,2,radius);
        void Strip(float x,float y,float z,float width,float h,int tint,float power,bool back=false)
            =>Face(new V(x,y,z),V.right*(back?width:-width),V.up*h,tint,power);
        void Window(float x,float y,float z,float width,float h,int tint,float power,bool back=false)
            =>Face(new V(x,y,z),V.right*(back?width:-width),V.up*h,tint,power,1);
        void Lantern(V p,float half,float height,float radius)
        {
            for(int i=0;i<4;i++)
            {
                V outward=Radial(i*PI*.5f);
                Face(p+outward*half,V.Cross(V.up,outward)*(half*1.92f),V.up*height,pearl,.92f);
                Glow(p+outward*(half+.025f),radius,warm,.43f);
            }
            Face(p-V.up*(height*.5f+.01f),V.right*half*2,V.forward*half*2,warm,.7f);
        }
        for(int i=0;i<7;i++) Lantern(Post(i),.162f,.30f,1.75f);
        foreach(var s in Shelters) Lantern(new V(s.x,2.24f,s.z),.128f,.234f,1.03f);

        // Spacing is shared with FinishArchitecture and the rear window bays.
        const float bay=11.17f;
        for(int b=0;b<14;b++)
        {
            float x=-48.81f+(b+.5f)*bay;
            Strip(x,27.99f,144.078f,bay-.28f,.074f,pearl,.79f);
            Strip(x,9.82f,156.269f,bay-.21f,.093f,warm,.72f);
            Strip(x,15.96f,158.512f,bay-.21f,.074f,warm,.68f);
            Face(new V(x,28.65f,144.21f),V.right*(bay-.11f),V.back*.222f,warm,.5f);
            for(int j=-1;j<=1;j++)
            {
                float u=x+j*3.69f;
                Strip(u,25.935f,149.51f,.92f,.082f,milk,.91f);
                Face(new V(u,25.88f,149.81f),V.right*.93f,V.forward*.55f,milk,.97f);
                Glow(new V(u,25.84f,149.45f),1.49f,pearl,.65f);
            }
            if(b%4==0)
            {
                for(int j=-2;j<=2;j++) Strip(x+j*.69f,29.19f,145.59f,.51f,.416f,milk,.94f);
                Glow(new V(x,29.19f,145.52f),3.2f,pearl,.67f);
            }
            // Small uplights at the foot of each flag give the eave a readable
            // outline even in a high oblique view where its underside is hidden.
            Face(new V(x-3,28.668f,144.59f),V.right*.87f,V.back*.32f,pearl,.88f);
            Glow(new V(x-3,28.72f,144.47f),1.61f,warm,.53f);
            if(b%2==0 && b!=10)
            {
                V p=new V(x+4.18f,4.67f,205.76f);
                Face(p-V.up*.048f,V.right*1.59f,V.forward*.34f,pearl,.94f);
                for(int side=-1;side<=1;side+=2)
                {
                    Strip(p.x,p.y,p.z+side*.185f,1.58f,.088f,pearl,.86f,side>0);
                    Glow(p+V.forward*(side*.29f),1.52f,warm,.55f);
                }
            }
            for(int floor=0;floor<4;floor++)
            for(int j=-2;j<=2;j++)
            {
                // Stable room groups; keep some offices dark on every floor.
                int key=(7*b+3*floor+(j+2)/2*5)%13;
                int tint=key%4==0?milk:key%3==0?amber:pearl;
                if(key<6 && !(floor==3 && b==12))
                {
                    float y=floor==0?6.63f:floor==1?13.04f:floor==2?18.74f:23.81f;
                    Window(x+j*bay*.2f,y,floor==3?156.68f:164.91f,2.01f,2.71f,tint,.37f+.049f*key);
                }
                if((key+4)%13<6)
                    Window(x+j*2.22f,7.1f+floor*6.08f,190.535f+floor*1.37f,2.09f,3.24f,tint,.47f,true);
            }
        }
        for(int i=0;i<64;i++)
            if(i/3%3!=0) Window(-149.575f+i*1.47f,2.17f,154.582f,1.38f,2.67f,warm,.48f);
        Strip(-103.24f,3.69f,154.064f,94.82f,.104f,pearl,.62f);
        for(int i=0;i<3;i++)
        {
            float x=89.22f+7.18f*i;
            Strip(x,2.41f,149.04f,7.05f,.064f,pearl,.78f);
            for(int j=-2;j<=2;j++)
            {
                Window(x+1.2f*j,1.164f,149.956f,1.1f,2.03f,pearl,.56f);
                if((i+j+2)%4!=0) Window(x+1.2f*j,4.54f,159.72f,1.1f,2.32f,warm,.41f);
            }
        }
        for(int j=0;j<15;j+=3)
        {
            V p=new V(85.77f+j*1.543f,2.285f,149.08f);
            Face(p,V.right*1.02f,V.forward*.425f,milk,.93f);
            Glow(p+V.back*.26f,1.05f,pearl,.57f);
        }
        Strip(22.87f,4.03f,159.275f,9.48f,.091f,pearl,.8f);
        for(int j=-1;j<=1;j++) Glow(new V(22.87f+j*3.9f,3.93f,159.24f),1.4f,warm,.56f);
        for(int j=0;j<24;j++)
            Strip(-5.4f+3*j,.295f,116.725f,2.84f,.042f,warm,.55f);

        // Follow the actual rail joints, including camber and breaks at gates.
        // No walkway light stands are placed on either racing surface.
        var rails=transform.parent.GetComponent<SapporoDetail>().rails;
        for(int i=0;i<rails.Count;i+=7)
        {
            var rail=rails[i];
            V p=rail.a+V.up*(Max(.088f,rail.radius+.012f)-.039f);
            V along=(rail.b-rail.a).normalized;
            Face(p,along*.131f,V.Cross(V.up,along)*.093f,warm,.78f);
            Glow(p+V.up*.021f,.69f,warm,.35f);
        }
        foreach(var roof in new[]{new V(-140,2.76f,25),new V(-34.45f,2.81f,35),new V(46.035f,2.76f,35)})
        for(int side=-1;side<=1;side+=2)
        {
            float z=roof.z+side*3.728f;
            Strip(roof.x,roof.y,z,19.96f,.063f,warm,.69f,side>0);
            for(int j=-2;j<=2;j++) Glow(new V(roof.x+j*4.35f,roof.y,z+side*.02f),1.05f,warm,.38f);
        }
        for(int j=0;j<12;j++)
        {
            V a=Radial(j*PI/6),b=Radial((j+1)*PI/6);
            V p=new V(-36.51f,2,-3.26f)+(a+b)*4.478f;
            Face(p,V.Cross(V.up,(a+b).normalized)*4.48f,V.up*.06f,warm,.64f);
            Glow(p,.95f,amber,.45f);
        }
        var m=new Material(SummerShader("Lamps"));
        owned.Add(m);
        var r=Flush(parent,"Course • lenses, lit rooms and halos",m);
        var box=r.localBounds;
        box.Expand(16);
        r.localBounds=box;
    }
}
