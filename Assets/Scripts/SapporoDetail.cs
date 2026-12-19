using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V = UnityEngine.Vector3;

// All dimensions are in the local space of the 10001 course. No changes to its
// prefab, collision, spline, lightmaps or shared materials are needed.
internal sealed partial class SapporoDetail : MonoBehaviour
{
    const int Iron=0x343f45, White=0xfffef4, Steel=0x9dadb3, Dark=0x172731, Wood=0xb37246;
    Camera monitorCamera;
    bool captured;
    Material monitor;
    RenderTexture picture;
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
        Entry();
        Flush("Entrance",solid);
        Board();
        Flush("Infield screen",solid);
        Moiwa();
        Flush("Moiwa terrace",solid);
        Tables();
        Flush("Terrace tables",solid);
        basicTerrace=transform.GetChild(transform.childCount-1).gameObject;
        Landscape();
        Infield();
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
        if (monitorCamera) monitorCamera.targetTexture = null;
        if (picture) Destroy(picture);
        if (monitor) Destroy(monitor);
        if (solid) Destroy(solid);
        if (shade) Destroy(shade);
        if (lawn) Destroy(lawn);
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

    // The front lip of each balcony is sloped. Keep the new skin parallel
    // to the stock edge and leave gaps for the original crowd and aisles.
    void Balcony(float y,float z,float height,float overhang)
    {
        const float span=11.17f;
        for(int i=0;i<14;i++)
        {
            float x=-48.81f+(i+.5f)*span;
            Beam(At(x,y,z-.1f),At(x,y+height,z-overhang-.1f),span-.035f,White,.14f);
            Box(x,y-.025f,z-.11f,span,.1f,.21f,Steel);
            Box(x,y+height,z-overhang-.12f,span,.13f,.28f,White);
            Box(x,y+height+.12f,z-overhang,span,.13f,.13f,Iron);
            for(int j=0;j<8;j++)
                Box(x+(j-4)*span/8,y+height+.35f,z-overhang,.046f,.55f,.055f,Steel);
            Box(x,y+height+.59f,z-overhang,span,.056f,.076f,White);
            Box(x,y+height+.33f,z-overhang,span,.034f,.044f,Steel);
        }
    }

    void Grandstand()
    {
        Balcony(8.28f,157.64f,1.74f,.97f);
        Balcony(14.73f,159.81f,1.41f,.91f);
        Balcony(20.44f,156.86f,1.58f,1.08f);
        // The two projecting booths interrupt the top balcony.
        foreach (var booth in new[]{(x:67.08f,w:8.38f),(x:88.675f,w:6.89f)})
        {
            Beam(At(booth.x,20.44f,154.31f),At(booth.x,22.02f,153.23f),booth.w,White,.16f);
            Box(booth.x,20.42f,155.46f,booth.w,.095f,2.38f,Steel);
            Box(booth.x,22.045f,153.75f,booth.w,.1f,1.27f,White);
        }
        Windows(85.23f,22.1f,154.32f,5,1.378f,1.3f);
        Box(29.38f,28.33f,144.56f,157.44f,.64f,.43f,White);
        Box(29.38f,27.97f,144.62f,157.44f,.08f,.44f,Steel);
        for(int i=0;i<14;i++)
        {
            float x=-48.81f+(i+.5f)*11.17f;
            Beam(At(x,27.99f,144.57f),At(x,27.26f,145.6f),11.135f,White,.13f);
            Beam(At(x,27.25f,145.6f),At(x,25.58f,153),11.135f,0xd6d6cd,.13f);
            Box(x,26.12f,149.81f,.82f,.15f,.62f,Iron);
            Box(x,26.03f,149.81f,.7f,.055f,.52f,0xfff9da);
            if(i%4==0)
            {
                Box(x,28.81f,145.94f,3.6f,.45f,.74f,Steel);
                for(int k=-2;k<=2;k++)
                {
                    Box(x+k*.69f,29.19f,145.92f,.6f,.58f,.55f,Iron);
                    Box(x+k*.69f,29.19f,145.63f,.53f,.43f,.05f,White);
                }
            }
        }
        foreach(float x in new[]{-49.39f,108.15f})
        {
            // Stepped curtain wall with the same rake as the two end walls.
            const float start=156.67f;
            float Edge(float y) => start-(y-9.35f)*.3f;
            Beam(At(x,9.35f,start),At(x,28.59f,150.89f),.21f,White);
            for(int j=0;j<=10;j++)
            {
                float z=165.25f-j*1.425f;
                float bottom=Max(9.35f,9.35f+(start-z)/.3f);
                Box(x,(28.59f+bottom)/2,z,.12f,28.59f-bottom,.09f,White);
            }
            for(int k=0;k<=6;k++)
            {
                float y=9.35f+k*3.19f;
                Box(x,y,(Edge(y)+165.25f)/2,.15f,k%2==0?.19f:.08f,165.25f-Edge(y),White);
            }
        }
    }

    void Windows(float x,float y,float z,int count,float pitch,float h)
    {
        // Sky and turf tones in the glass, inset behind the metal frames.
        for(int i=0;i<count;i++)
        {
            float a=x+i*pitch, b=a+pitch;
            float k=R(.88f,1.08f);
            Quad(At(a,y,z),At(b,y,z),At(b,y+h,z),At(a,y+h,z),Tint(0x172830,k),Tint(0x6d879b,k));
            Box(a,y+h/2,z-.036f,.066f,h,.11f,Iron);
            Box(a+.036f,y+h/2,z-.09f,.02f,h,.027f,Steel);
        }
        Box(x+pitch*count,y+h/2,z-.036f,.066f,h,.11f,Iron);
        Box(x+pitch*count/2,y+h*.8f,z-.035f,pitch*count,.05f,.09f,Iron);
        Box(x+pitch*count/2,y,z-.055f,pitch*count,.09f,.14f,Steel);
    }

    void Entry()
    {
        for(int i=0;i<8;i++)
        {
            float x=95.77f+i*1.247f;
            Box(x,1.39f,144.9f,.38f,.065f,3.18f,Steel);
            Box(x,.7f,143.32f,.37f,1.38f,.052f,Iron);
            for(int j=0;j<7;j++)
                Box(x,.13f+j*.177f,143.28f,.3f,.15f,.043f,0x87634f);
        }
        Box(96.65f,2.84f,149.22f,22.84f,.8f,.49f,White);
        Box(96.65f,2.41f,149.35f,22.84f,.12f,.58f,Iron);
        for(int i=0;i<3;i++)
        {
            Windows(86.22f+i*7.18f,.09f,150.01f,5,1.2f,2.18f);
            Windows(86.22f+i*7.18f,3.33f,159.77f,5,1.2f,2.44f);
        }
        for(int i=0;i<4;i++)
        {
            float x=85.58f+7.36f*i;
            Box(x,1.23f,149.84f,.27f,2.46f,.32f,0x9b705f);
            Box(x,.22f,149.84f,.35f,.44f,.4f,Steel);
            shadows.Add((x,149.84f,.78f,.53f));
        }
    }

    void Planter(float x,float y,float z,float width,int paint)
    {
        Box(x,y+.23f,z,width,.46f,.46f,paint);
        Box(x,y+.46f,z,width+.035f,.06f,.5f,paint);
        Box(x,y+.49f,z,width-.05f,.035f,.42f,0x413530);
        Flowers(x,y+.49f,z,width);
    }

    void Flowers(float x,float y,float z,float width)
    {
        for(float u=x-width/2+.12f;u<x+width/2;u+=.21f)
        {
            Crown(At(u,y+.05f,z),At(.16f,.115f,.224f),0x628f37,6,4);
            for(int j=0;j<3;j++)
                Crown(At(u+R(-.095f,.095f),y+R(.13f,.22f),z+R(-.14f,.14f)),
                    At(.063f,.051f,.068f),j==0?White:j==1?0xffc538:0xe55a38,5,3);
        }
    }

    // Ten stepped deck bays with open cross aisles on the stock roof.
    void Moiwa()
    {
        Box(-103.24f,4.22f,154.21f,95,.86f,.35f,White);
        Box(-103.24f,3.69f,154.29f,95,.2f,.42f,Steel);
        Windows(-150.31f,.78f,154.61f,64,1.47f,2.78f);
        Box(-103.27f,.39f,154.58f,94.2f,.78f,.21f,0xc4947e);
        for(int i=0;i<=64;i++)
            Box(-150.31f+i*1.47f,.39f,154.46f,.024f,.78f,.025f,0x956757);
        for(int i=0;i<10;i++)
        {
            float x=-165.82f+i*11.692f;
            for(int j=0;j<14;j++)
                Box(x,4.527f,161.09f+j*.162f,10.2f,.03f,.156f,
                    j%3==0?0xa77d63:0xaf886d);
            for(int tier=0;tier<2;tier++)
            {
                float y=4.92f+tier*.4f, z=163.3f+tier*1.28f;
                Box(x,y-.19f,z-.015f,10.2f,.405f,.05f,0xad7758);
                for(int j=0;j<8;j++)
                    Box(x,y+.024f,z+.08f+.16f*j,10.2f,.042f,.153f,
                        j%3==0?0xe4b78a:0xdaad86);
                for(int j=0;j<3;j++)
                    Box(x-3.4f+j*3.4f,y-.19f,z-.047f,.027f,.39f,.02f,0x79513e);
            }
            for(int j=0;j<=8;j++)
                Box(x-5.07f+j*1.2675f,5.13f,163.24f,.045f,1.22f,.046f,Iron);
            Box(x,5.74f,163.24f,10.18f,.07f,.105f,Iron);
            Box(x,5.47f,163.24f,10.18f,.03f,.046f,Iron);
            Box(x,5.371f,165.49f,1.35f,.012f,.55f,0x735342);
            Planter(x,5.375f,165.49f,1.25f,Iron);
        }
        Box(-113.61f,9.22f,173.83f,50.6f,.42f,.42f,White);
        Box(-113.61f,8.87f,173.97f,50.6f,.29f,.26f,Steel);
        for(int i=0;i<=12;i++)
        {
            float x=-138.7f+4.18f*i;
            Box(x,7.2f,174.64f,.14f,3,.14f,Iron);
            Box(x,5.84f,174.64f,.27f,.3f,.27f,Steel);
        }
    }

    void Tables()
    {
        // Keep the original dining furniture, entrances and round pedestals.
        const float mid=-34.45f;
        for(int side=-1;side<=1;side+=2)
        {
            float eave=35+side*3.61f;
            Box(mid,2.76f,eave,24.58f,.34f,.16f,0x13584c);
            Box(mid,2.93f,eave,24.58f,.1f,.23f,White);
            Beam(At(mid,3.96f,35),At(mid,2.98f,eave),24.58f,0xf2f1df,.072f);
            for(int i=0;i<=32;i++)
            {
                float x=mid-12.27f+i*.767f;
                Beam(At(x,4.02f,35),At(x,3.04f,eave),.038f,Steel,.053f);
            }
            for(int i=0;i<4;i++)
            {
                float x=mid+(i-1.5f)*5.233f, z=35+side*3.1f;
                Box(x,2.05f,z,.34f,1.54f,.34f,Wood);
                Box(x,1.29f,z,.44f,.1f,.44f,0xa89c8f);
                Beam(At(x,3.52f,35),At(x,2.55f,eave),.19f,Wood,.18f);
                Beam(At(x,2.27f,z),At(x,2.63f,z-side*1.24f),.11f,Wood);
                Box(x,2.43f,z-side*.87f,.23f,.16f,.26f,Iron);
            }
            for(int i=0;i<7;i++)
            {
                float x=mid+(i-3)*3.5f;
                // Thin slats accent the existing chair backs.
                for(int j=-1;j<=1;j++)
                    Box(x,1.03f,35+side*.9f+j*.103f,1.11f,.105f,.067f,Wood);
            }
            if(side<0)
                for(int i=-1;i<=1;i+=2)
                    Planter(mid+i*5.24f,.5f,35+side*3.28f,3.62f,Wood);
        }
        // The long sides (1.30 m) border the boxes. Leave both stairs open.
        foreach(float x in new[]{-46.45f,-44.15f,-41.85f,-38.05f,-35.65f,-33.25f,-30.85f,-27.05f,-24.75f,-22.45f})
            Flowers(x,1.18f,40.5f,1.17f);
        foreach(float x in new[]{-40.23f,-28.67f})
            for(int i=0;i<3;i++)
                Box(x,.135f+i*.13f,41.69f-.32f*i,2.04f,.037f,.324f,0xddd1bc);
        Box(mid,4.03f,35,24.62f,.105f,.21f,White);
    }

    void Board()
    {
        // A preview still of this very course, not a second continuous render.
        var shader=Resources.Load<Shader>("SapporoScreen");
        if (shader && shader.isSupported)
        {
            picture=new RenderTexture(960,540,24,RenderTextureFormat.ARGB32);
            monitor=new Material(shader) { mainTexture=picture };
            Quad(At(-75.11f,2.45f,27.63f),At(-96.93f,2.45f,27.63f),
                 At(-96.93f,14.75f,27.63f),At(-75.11f,14.75f,27.63f),Tint(White),Tint(White));
            Flush("Trackside still",monitor);
            var go=new GameObject("Trackside view");
            go.transform.SetParent(transform,false);
            go.transform.localPosition=At(118,5,65);
            go.transform.localRotation=Quaternion.LookRotation(At(45,11,149)-go.transform.localPosition);
            monitorCamera=go.AddComponent<Camera>();
            monitorCamera.targetTexture=picture;
            monitorCamera.clearFlags=CameraClearFlags.SolidColor;
            monitorCamera.backgroundColor=solid.GetColor("_Haze");
            monitorCamera.fieldOfView=28;
            monitorCamera.farClipPlane=5000;
            monitorCamera.cullingMask=~(1<<5);
            monitorCamera.depth=-100;
            monitorCamera.allowHDR=false;
            monitorCamera.allowMSAA=false;
            monitorCamera.enabled=false;
        }
        Box(-82.14f,15.23f,27.49f,33.22f,.19f,.66f,White);
        Box(-82.14f,14.78f,27.67f,33.12f,.115f,.28f,Iron);
        Box(-82.14f,2.4f,27.72f,33.12f,.12f,.38f,Iron);
        foreach(float x in new[]{-98.62f,-97f,-75.05f,-73.94f,-65.66f})
            Box(x,8.59f,27.69f,.106f,12.29f,.19f,Iron);
        for(int i=0;i<44;i++)
        {
            float x=-98.28f+.75f*i;
            Box(x,1.18f,27.65f,.735f,2.34f,.15f,0xc2c6c2);
            for(int j=0;j<5;j++)
                Box(x,.24f+j*.073f,27.74f,.59f,.047f,.04f,Iron);
        }
        shadows.Add((-82,27.6f,21,1.84f));
    }

    internal bool ScreenReady => captured && picture && picture.IsCreated() && !monitorCamera.enabled;

    void LateUpdate()
    {
        if (!monitorCamera) return;
        // Binding a target can allocate it before the camera renders a frame.
        if (monitorCamera.enabled)
        {
            monitorCamera.enabled=false;
            captured=picture.IsCreated();
        }
        else if (!captured || !picture.IsCreated()) monitorCamera.enabled=true;
    }
}
