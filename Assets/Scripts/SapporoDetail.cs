using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

// All dimensions are in the local space of the 10001 course. No changes to its
// prefab, collision, spline, lightmaps or shared materials are needed.
internal sealed class SapporoDetail : MonoBehaviour
{
    const int Iron=0x243d48, Teal=0x176362, Jade=0x288681, Gold=0xeeb865,
        Ivory=0xfff2d4, Steel=0x91a4a8, Dark=0x142934, Wood=0xad6541;
    readonly List<Mesh> owned = new List<Mesh>();
    readonly System.Random random = new System.Random(10001);
    readonly List<V> vertices = new List<V>();
    readonly List<Color32> colors = new List<Color32>();
    readonly List<int> indices = new List<int>();
    readonly List<(float x,float z,float w,float d)> shadows = new List<(float,float,float,float)>();
    Material solid, shade;
    float R(float a,float b) => Lerp(a,b,(float)random.NextDouble());
    static V At(float x,float y,float z) => new V(x,y,z);
    static Color32 Tint(int rgb,float k=1f) => new Color32(
        (byte)Min(255,(rgb>>16)*k),(byte)Min(255,((rgb>>8)&255)*k),(byte)Min(255,(rgb&255)*k),255);

    public static SapporoDetail Create(Transform parent,int weather,Color haze)
    {
        var root = new GameObject("Sapporo • architectural details");
        root.transform.SetParent(parent,false);
        var detail = root.AddComponent<SapporoDetail>();
        try { detail.Build(weather,haze); }
        catch (System.Exception e)
        {
            Debug.LogException(e);
            Destroy(root);
            return null;
        }
        return detail;
    }

    void Build(int weather,Color haze)
    {
        var shader = Resources.Load<Shader>("SapporoDetail");
        if (!shader || !shader.isSupported) throw new System.InvalidOperationException("Sapporo shader unavailable");
        solid = new Material(shader);
        solid.SetColor("_Weather",new Color[] { Color.white, new Color(.82f,.88f,.95f),
            new Color(.70f,.78f,.87f),new Color(.86f,.92f,1f) }[weather]);
        solid.SetColor("_Haze",haze);
        shade = new Material(solid) { renderQueue = 2990 };
        shade.SetFloat("_Depth",0);
        Grandstand();
        Flush("Grandstand",solid);
        Forecourt();
        Flush("Winner's court",solid);
        Board();
        Flush("Infield screen",solid);
        Garden();
        Flush("Infield garden",solid);
        foreach (var s in shadows)
        {
            var center=At(s.x,.055f,s.z);
            for(int j=0;j<16;j++)
            {
                V Rim(int i) => center+At(Cos(i*PI/8)*s.w,0,Sin(i*PI/8)*s.d);
                int n=vertices.Count;
                Add(center,new Color32(8,21,38,(byte)(weather==0?205:115)));
                Add(Rim(j),new Color32(8,21,38,0));
                Add(Rim(j+1),new Color32(8,21,38,0));
                Tri(n,n+1,n+2);
            }
        }
        Flush("Contact shadows",shade);
        vertices.TrimExcess(); colors.TrimExcess(); indices.TrimExcess(); shadows.Clear();
    }

    void Flush(string label,Material mat)
    {
        var mesh = new Mesh { name = label, indexFormat = vertices.Count>65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
        owned.Add(mesh);
        mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
        mesh.UploadMeshData(true);
        var part = new GameObject(label);
        part.transform.SetParent(transform,false);
        part.AddComponent<MeshFilter>().sharedMesh = mesh;
        var renderer = part.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = mat;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
        vertices.Clear(); colors.Clear(); indices.Clear();
    }

    void OnDestroy()
    {
        foreach (var mesh in owned) Destroy(mesh);
        if (solid) Destroy(solid);
        if (shade) Destroy(shade);
    }

    void Add(V p,Color32 c) {vertices.Add(p); colors.Add(c);}
    void Tri(int a,int b,int c) {indices.Add(a);indices.Add(b);indices.Add(c);}
    void Quad(V a,V b,V c,V d,Color32 bottom,Color32 top)
    {
        int n=vertices.Count;
        Add(a,bottom); Add(b,bottom); Add(c,top); Add(d,top);
        Tri(n,n+1,n+2); Tri(n+2,n+3,n);
    }

    void Beam(V a,V b,float width,int rgb,float thickness=0)
    {
        V dir = (b-a).normalized;
        V u = V.Cross(dir,Abs(dir.y)>.99f ? V.forward : V.up).normalized*(width*.5f);
        V v = V.Cross(u,dir).normalized*((thickness>0?thickness:width)*.5f);
        Solid((a+b)*.5f,(b-a)*.5f,u,v,rgb);
    }

    void Box(float x,float y,float z,float w,float h,float d,int rgb)
        => Solid(At(x,y,z),V.right*(w*.5f),V.forward*(d*.5f),V.up*(h*.5f),rgb);

    void Solid(V p,V x,V z,V y,int rgb)
    {
        void Face(V n,V u,V v)
        {
            var q=p+n;
            var normal=n.normalized;
            float k=.82f+.22f*normal.y+.10f*normal.x-.06f*normal.z;
            Quad(q-u-v,q+u-v,q+u+v,q-u+v,Tint(rgb,k-.07f*(1-Abs(normal.y))),Tint(rgb,k));
        }
        Face(x,z,y); Face(-x,z,y); Face(z,x,y); Face(-z,x,y); Face(y,x,z); Face(-y,x,z);
    }

    void Disk(V center,float radius,int rgb,int count=48)
    {
        int n=vertices.Count;
        Add(center,Tint(rgb));
        for (int j=0;j<count;j++)
        {
            float t=j*2*PI/count;
            Add(center+At(Cos(t),Sin(t),0)*radius,Tint(rgb));
            Tri(n,n+j+1,n+1+(j+1)%count);
        }
    }

    // Round, raised sans lettering. Reverse X for the screen facing the stands.
    void Letters(V center,float h,int color,int sign)
    {
        const string word="SAPPORO";
        for(int i=0;i<word.Length;i++)
        {
            V P(float x,float y) => center + At((i-3+x-.36f)*sign,y-.5f,0)*h;
            void Stroke(float x1,float y1,float x2,float y2)
            {
                V a=P(x1,y1), b=P(x2,y2), dir=(b-a).normalized;
                Beam(a-dir*.018f*h,b+dir*.018f*h,.126f*h,color);
            }
            void Arc(float x,float y,float r,float start,float angle)
            {
                for(int j=0;j<12;j++)
                {
                    float a=start+angle*j/12,b=start+angle*(j+1)/12;
                    Stroke(x+r*Cos(a),y+r*Sin(a),x+r*Cos(b),y+r*Sin(b));
                }
            }
            switch(word[i])
            {
                case 'S':
                    Arc(.25f,.75f,.25f,PI/2,PI); Arc(.47f,.25f,.25f,-PI/2,PI);
                    Stroke(.25f,1,.67f,1); Stroke(.25f,.5f,.47f,.5f); Stroke(.05f,0,.47f,0); break;
                case 'A':
                    Stroke(0,0,.34f,1); Stroke(.38f,1,.72f,0); Stroke(.14f,.33f,.58f,.33f); break;
                case 'P': case 'R':
                    Stroke(0,0,0,1); Stroke(0,1,.43f,1); Stroke(0,.46f,.43f,.46f);
                    Arc(.43f,.73f,.27f,-PI/2,PI);
                    if (word[i]=='R') Stroke(.37f,.46f,.72f,0);
                    break;
                case 'O':
                    Arc(.36f,.64f,.36f,0,PI); Arc(.36f,.36f,.36f,PI,PI);
                    Stroke(0,.36f,0,.64f); Stroke(.72f,.36f,.72f,.64f); break;
            }
        }
    }

    void Grandstand()
    {
        // Fourteen 11.17 m bays line up with the concrete columns of base04.
        for(int j=0;j<=14;j++)
        {
            float x=107.57f-11.17f*j;
            Beam(At(x,27.35f,145),At(x,24.85f,155.5f),.28f,Steel);
            Beam(At(x,27.35f,145),At(x,23.46f,156.5f),.24f,Iron);
            for(int i=1;i<6;i++)
            {
                float z=145+i*1.8f;
                Beam(At(x,27.34f-.6f*i,z),At(x,26.88f-.43f*i,z+1.8f),.12f,Steel);
            }
            Box(x,27.86f,144.36f,.45f,1.07f,.62f,Steel);
            if(j==14) break;
            for(int k=0;k<4;k++)
            {
                float px=x-4.4f-k*.8f;
                Box(px,26.92f,145.22f,.79f,.63f,.53f,Iron);
                Box(px,26.92f,144.92f,.61f,.39f,.08f,0xffebae);
            }
            // Each panel follows the slope of the existing parapet.
            for(int k=0;k<5;k++)
            {
                float u=x-k*2.234f;
                var a=At(u,20.46f,156.58f);
                var b=At(u,22.02f,155.56f);
                var width=V.left*2.234f;
                Quad(a,a+width,b+width,b,Tint(0x142933),Tint(k%2==0?0x557383:0x496878));
                Beam(a,b,.106f,Steel);
            }
        }
        Box(29.38f,27.89f,144.56f,157,1.08f,.72f,Teal);
        Box(29.38f,28.52f,144.43f,157,.16f,.99f,Ivory);
        Box(29.38f,27.37f,144.13f,157,.12f,.14f,Gold);
        Box(29.38f,21.95f,155.64f,156,.21f,.56f,Steel);
        Box(29.38f,20.46f,156.71f,156,.18f,.59f,Teal);
        foreach(var ledge in new[]{(y:9.35f,z:156.54f),(y:15.48f,z:158.78f)})
        {
            float y=ledge.y,z=ledge.z;
            Box(29.38f,y,z,156,.66f,.62f,Teal);
            Box(29.38f,y-.35f,z,156,.10f,.73f,Gold);
            Box(29.38f,y+.34f,z,156,.11f,.76f,Steel);
            Box(29.38f,y+1.12f,z,156,.084f,.094f,Ivory);
            Box(29.38f,y+.71f,z,156,.035f,.055f,Steel);
            for(int i=0;i<=84;i++)
                Box(107.38f-i*156f/84,y+.7f,z,.061f,.88f,.09f,Steel);
        }
        Box(56,28.64f,144.2f,30,4.4f,.79f,Iron);
        Box(56,28.64f,143.73f,29.55f,3.92f,.19f,Teal);
        Letters(At(56,28.64f,143.32f),2.5f,Ivory,1);
        foreach(int side in new[]{-1,1})
        {
            for(int j=0;j<3;j++) Box(56+side*(11.7f-.32f*j),28.64f+.42f*(j-1),143.55f,3.18f-j*.54f,.116f,.18f,Gold);
            for(int j=0;j<3;j++) Flag(56+side*(19+6*j),28.44f,146.18f,side*(j+1));
        }
        // Gallery over the winner's enclosure.
        Box(96.65f,2.46f,149.18f,23,.86f,.5f,Teal);
        Box(96.65f,2.89f,149.16f,23,.11f,.61f,Gold);
        for(int j=0;j<=4;j++)
        {
            float x=85.34f+j*5.64f;
            Box(x,1.24f,149.72f,.2f,2.48f,.22f,Steel);
            Box(x,.32f,149.72f,.38f,.64f,.38f,Iron);
            Beam(At(x,1.5f,149.72f),At(x,2,149.15f),.12f,Steel);
        }
        for(int j=0;j<22;j++)
            Box(85.75f+j,2.5f,148.89f,.75f,.054f,.06f,Gold);
        Clock(79,6.8f,149.8f);
    }

    void Flag(float x,float y,float z,int index)
    {
        Box(x,y+2.6f,z,.09f,5.2f,.09f,Steel);
        Box(x,y+5.25f,z,.18f,.18f,.18f,Gold);
        V P(float t,float h) => At(x+3.15f*t,y+4.96f-.45f*t+.14f*Sin(6*t)+h,
            z+.36f*Sin(7*t+index)*t);
        for(int i=0;i<12;i++)
        {
            float t=i/12f,b=(i+1)/12f;
            var c=Tint(Abs(index)%2==0 ? 0x1c9990 : 0xbd4352,.92f+.16f*Cos(7*t+index));
            Quad(P(t,-1.59f),P(b,-1.59f),P(b,0),P(t,0),c,c);
            Quad(P(t,-1.72f),P(b,-1.72f),P(b,-1.59f),P(t,-1.59f),Tint(Gold),Tint(Ivory));
        }
    }

    void Clock(float x,float y,float z)
    {
        Box(x,(y-1.91f)/2,z+.33f,.63f,y-1.91f,.63f,Teal);
        Box(x,1,z+.22f,.95f,2,.96f,Iron);
        Box(x,2,z+.22f,1.06f,.19f,1.06f,Gold);
        V center=At(x,y,z);
        for(int i=0;i<48;i++)
        {
            V P(int n) => center+At(Sin(n*PI/24),Cos(n*PI/24),0)*2.06f;
            Quad(P(i),P(i+1),P(i+1)+V.forward*.55f,P(i)+V.forward*.55f,Tint(Iron),Tint(Teal));
        }
        Disk(center+V.forward*.55f,2.06f,Teal);
        Disk(center,2.06f,Gold); Disk(center-V.forward*.026f,1.93f,Iron);
        Disk(center-V.forward*.05f,1.79f,Ivory);
        for(int i=0;i<60;i++)
        {
            float a=i*PI/30;
            V r=At(Sin(a),Cos(a),0), o=center-V.forward*.08f;
            Beam(o+r*1.68f,o+r*(i%5==0?1.39f:1.59f),i%5==0?.093f:.028f,Iron);
        }
        center.z-=.18f;
        Beam(center,center+At(-.88f,.56f,0),.16f,Iron);
        Beam(center,center+At(1.18f,.74f,0),.11f,Iron);
        Disk(center-V.forward*.12f,.148f,Wood);
    }

    // Start from an irregular ring mesh, shading the underside and light-facing
    // tips separately. Reuse ring vertices between adjacent faces.
    void Crown(V p,V size,int rgb,int sides=9,int rings=5)
    {
        int start = vertices.Count;
        for(int j=0;j<=rings;j++)
        {
            float t=j*PI/rings;
            for(int i=0;i<sides;i++)
            {
                float a=(i+.38f*(j%2))*PI*2/sides;
                V d=At(Cos(a)*Sin(t),-Cos(t),Sin(a)*Sin(t));
                var color=Tint(rgb,R(.77f,1.15f)*(.76f+.32f*d.y+.12f*d.x));
                color.a=254; // Let the shader distinguish foliage from painted surfaces.
                Add(p+V.Scale(size,d)*R(.82f,1.15f),color);
                if (j==0) continue;
                int n=start+j*sides+i, b=start+j*sides+(i+1)%sides;
                if(j>1) Tri(n,b-sides,n-sides);
                if(j<rings) Tri(n,b,b-sides);
            }
        }
    }

    void Tree(float x,float z,float h)
    {
        shadows.Add((x-.13f*h,z-.06f*h,.49f*h,.36f*h));
        shadows.Add((x,z,1,.76f));
        Beam(At(x,0,z),At(x+.14f,.68f*h,z),.048f*h,0x604837);
        int leaf=R(0,1)>.48f?0x467b3b:0x326e51;
        for (int i=0;i<9;i++)
        {
            float a=2.4f*i,r=.17f*h*(1-i*.076f);
            V point=At(x+Cos(a)*r,h*(.47f+i*.049f),z+Sin(a)*r);
            Beam(At(x+.08f,point.y-.21f*h,z),point,.024f*h,0x69503c);
            Crown(point,At(.17f,.205f,.16f)*h,leaf);
            for(int j=0;j<9;j++)
                Crown(point+At(R(-.18f,.18f),R(-.105f,.16f),R(-.18f,.18f))*h,
                    V.one*R(.05f,.106f)*h, i>4?0x689445:leaf,7,4);
        }
    }

    void Bed(float x,float z,float w,int flowers)
    {
        shadows.Add((x,z,w*.77f,1.24f));
        Box(x,.23f,z,w,.46f,1.18f,Iron);
        Box(x,.47f,z,w+.1f,.12f,1.28f,0xdfc798);
        Box(x,.54f,z,w-.11f,.06f,1.07f,0x40382a);
        for(float dx=-w/2+.26f;dx<w/2;dx+=.45f)
        {
            Crown(At(x+dx,.67f,z),At(.44f,R(.26f,.42f),.56f),0x54863d,7,4);
            for(int i=0;i<7;i++)
            {
                float dz=R(-.52f,.52f);
                Crown(At(x+dx+R(-.21f,.21f),1.02f-.36f*Abs(dz)+R(0,.135f),z+dz),
                    At(.122f,.118f,.122f),i==0?Ivory:flowers,5,3);
            }
        }
    }

    void Bench(float x,float z,int sign)
    {
        shadows.Add((x,z,1.9f,.81f));
        foreach(int side in new[]{-1,1})
        {
            Box(x+side*.89f,.24f,z,.09f,.48f,.57f,Iron);
            Beam(At(x+side*.89f,.39f,z),At(x+side*.89f,1,z-sign*.42f),.07f,Iron);
        }
        for(int i=0;i<4;i++)
            Box(x,.49f,z-.21f+.14f*i,2.35f,.085f,.125f,Wood);
        for(int i=0;i<3;i++)
            Box(x,.68f+i*.14f,z-sign*(.27f+i*.067f),2.35f,.118f,.08f,Wood);
    }

    void Lamp(float x,float z)
    {
        shadows.Add((x,z,.62f,.56f));
        Box(x,.44f,z,.39f,.88f,.39f,Iron);
        Box(x,2.5f,z,.14f,5,.14f,Iron);
        Box(x,4.12f,z,1.61f,.105f,.15f,Teal);
        Box(x,4.98f,z,.24f,.22f,.24f,Gold);
        foreach(int s in new[]{-1,1})
        {
            float u=x+s*.7f;
            Beam(At(x,3.51f,z),At(u,4.1f,z),.07f,Iron);
            Box(u,4.53f,z,.36f,.69f,.36f,Ivory);
            Box(u,4.91f,z,.57f,.12f,.57f,Iron);
            Box(u,5.05f,z,.27f,.16f,.27f,Teal);
            for(int i=0;i<4;i++)
                Box(u+(i<2?-.18f:.18f),4.53f,z+(i%2==0?-.18f:.18f),.042f,.73f,.042f,Iron);
        }
    }

    void Forecourt()
    {
        // Keep the original painted emblem and the entry to the turf open.
        for(int i=0;i<6;i++)
        {
            float x=86+7.4f*i;
            Tree(x,132,7.6f+.84f*(i%3));
            Bed(x,130.68f,5.66f,i%2==0?0xe95369:0xffbd42);
            Bench(x,133.24f,1);
            if(i%2==0) Lamp(x-3.48f,131);
        }
        for(int i=0;i<3;i++)
        {
            float x=89+5.3f*i;
            Bed(x,122.9f,5.19f,0xdf4564);
            Flag(x,0,124,i+1);
            Bed(x,125.1f,5.18f,0xffae46);
        }
        Bed(79,148.62f,6.28f,0xffb335);
        Lamp(72,134); Lamp(82,134);
        Bed(71.94f,132.9f,4.14f,0xda4263);
        for(int i=0;i<4;i++)
        {
            float x=137+i*8.1f;
            Tree(x,137.4f,R(7,10));
            Bed(x,136,6.6f,0xffb852);
        }
        // The top storey steps back from z=143.26 to z=155.71.
        Box(126.08f,12.65f,143.19f,12.64f,.24f,.64f,Teal);
        Box(125.46f,22.72f,155.67f,13.87f,.25f,.78f,Teal);
        Box(126.08f,3.48f,140.51f,12.56f,.26f,.46f,Teal);
        for(int i=0;i<5;i++)
            Box(120.08f+i*3,1.23f,140.75f,.19f,2.46f,.22f,Steel);
        for(int j=0;j<3;j++)
        {
            float y=j==0?0:j==1?5.84f:11.77f;
            Box(154.14f,y+.22f,142.75f,24.9f,.24f,.68f,Steel);
            // Keep the windows above the ground-floor canopy.
            if(j==0) continue;
            float z=j==1?143.26f:155.71f;
            if(j==2) y=14.7f;
            Box(126.08f,y+.3f,z-.11f,12.55f,.29f,.52f,Steel);
            for(int i=0;i<6;i++)
            {
                float x=120.95f+2.06f*i;
                Box(x,y+2.98f,z-.08f,1.87f,2.76f,.26f,0x355164);
                Box(x,y+2.98f,z-.25f,.075f,2.76f,.16f,Steel);
                Box(x,y+3.58f,z-.26f,1.89f,.071f,.16f,Steel);
                Box(x,y+1.6f,z-.28f,2,.13f,.48f,Ivory);
                Box(x,y+4.42f,z-.33f,2,.16f,.65f,Steel);
            }
        }
    }

    void Board()
    {
        // The stock monitor is an empty black rectangle. Draw a decorative
        // mountain panorama over it without replacing its renderer.
        V P(float x,float y,float offset) => At(-86.02f-x,y,27.63f+offset);
        Quad(P(-10.91f,2.45f,0),P(10.91f,2.45f,0),P(10.91f,14.75f,0),P(-10.91f,14.75f,0),
            Tint(0x98e1ba),Tint(0x064268));
        Disk(P(5.65f,6.32f,.03f),2.35f,0xffcd75,64);
        for(int j=0;j<3;j++)
        {
            float depth=.06f+.038f*j;
            int color=j==0?0x386987:j==1?0x137071:0x123c50;
            V last=V.zero;
            for(int i=0;i<=60;i++)
            {
                float x=10.91f*(i/30f-1);
                float y=6.4f-j*1.17f+1.04f*Sin(.37f*x+j*2)+.35f*Cos(x*1.15f)+R(-.26f,.26f);
                V peak=P(x,y,depth);
                if(i>0) Quad(At(last.x,2.45f,last.z),P(x,2.45f,depth),peak,last,Tint(color,.66f),Tint(color));
                last=peak;
            }
        }
        Letters(P(0,11.28f,.225f),2.22f,Ivory,-1);
        for(int j=0;j<3;j++) Box(-86,9.39f-.195f*j,27.82f,14-j*2.36f,.072f,.065f,Gold);
        foreach(float x in new[]{-98.61f,-97.16f,-74.89f,-65.67f})
            Box(x,8.7f,27.74f,.33f,13.2f,.45f,Iron);
        Box(-82.12f,15.31f,26.47f,33.72f,.41f,3.6f,Teal);
        Box(-82.12f,15.5f,28.29f,33.82f,.12f,.14f,Gold);
        Box(-82.12f,2.23f,27.72f,33.14f,.38f,.43f,Iron);
        for(int i=0;i<=8;i++)
        {
            float x=-98.4f+i*4.07f;
            Box(x,7.56f,24.96f,.26f,15.22f,.58f,Steel);
            Box(x,15.77f,27.84f,1.81f,.57f,.56f,Iron);
            for(int j=0;j<3;j++)
                Box(x-.55f+.55f*j,15.77f,28.14f,.46f,.37f,.09f,Ivory);
            if(i==8) break;
            for(int j=0;j<3;j++)
            {
                Beam(At(x,1.3f+4.44f*j,24.81f),At(x+4.07f,5.74f+4.44f*j,24.81f),.15f,Steel);
                Beam(At(x,5.74f+4.44f*j,24.81f),At(x+4.07f,1.3f+4.44f*j,24.81f),.13f,Steel);
            }
        }
        for(int i=0;i<3;i++) Flag(-90+i*4,15.42f,26,i+1);
    }

    void Garden()
    {
        // Paving stays within the hardstanding in front of the display.
        for(int i=0;i<36;i++)
        for(int j=0;j<11;j++)
        {
            float x=-100.25f+i,z=28.4f+j;
            int tile=j==4 || j==10 || i%9==0 ? 0x887669 : 0xb1a490;
            var c=Tint(tile,R(.81f,.9f));
            Quad(At(x-.49f,.026f,z-.49f),At(x+.49f,.026f,z-.49f),
                At(x+.49f,.026f,z+.49f),At(x-.49f,.026f,z+.49f),c,c);
        }
        for(int i=0;i<6;i++)
        {
            float x=-98.8f+i*6.3f;
            for(int j=0;j<6;j++)
            {
                float a=j*PI/3;
                V o=At(x,.038f,35.4f), dir=At(Cos(a),0,Sin(a)), width=At(-dir.z,0,dir.x)*.29f;
                Quad(o,o+dir*.64f+width,o+dir*1.47f,o+dir*.64f-width,Tint(0x7b6455),Tint(0xae8054));
            }
        }
        for(int i=0;i<6;i++)
        {
            float x=-96.1f+5.57f*i;
            Bed(x,28.91f,5.42f,i%2==0?0xf04b67:0xffb632);
            if(i%2==0) Bench(x,30.41f,1);
            else Lamp(x,30.36f);
        }
        for(int i=0;i<4;i++)
        {
            Tree(-105.5f+14.4f*i,18.4f,8+i%3);
            Tree(-119-i*9.6f,29.4f,7+i%2);
            Lamp(-115-i*9.6f,29.4f);
        }
        foreach(var plot in new[] {(-98f,35f),(-67.4f,36.4f)})
        {
            Tree(plot.Item1,plot.Item2,6.48f);
            Bed(plot.Item1,plot.Item2+1.27f,4.5f,0xee608c);
            Bench(plot.Item1,plot.Item2-1,-1);
        }
        for(int i=0;i<5;i++)
        {
            float x=-37+7.1f*i;
            Tree(x,22.45f,R(6.8f,8.75f));
            Bench(x,23.82f,1);
            Lamp(x-3.4f,22.51f);
        }
    }
}
