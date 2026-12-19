using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Optional local demo. Created on demand only for Sapporo, owned by its detail root.
internal sealed partial class SapporoDetail
{
    GameObject basicShelter;
    SapporoStudy study;
    public bool StudyActive => study && study.gameObject.activeSelf;
    public void SetStudy(bool enabled)
    {
        if(enabled && !study)
        {
            var root=new GameObject("Sapporo • material study");
            root.transform.SetParent(transform,false);
            study=root.AddComponent<SapporoStudy>();
            var timer=System.Diagnostics.Stopwatch.StartNew();
            try { study.Build(solid.GetColor("_Weather").r); }
            catch(System.Exception ex)
            {
                Debug.LogException(ex);
                Destroy(root);
                study=null;
                return;
            }
            Debug.Log("[Study] setup ms="+timer.ElapsedMilliseconds);
        }
        if(study) study.gameObject.SetActive(enabled);
        basicShelter.SetActive(!enabled);
    }
}

internal sealed class SapporoStudy : MonoBehaviour
{
    const string Folder="SapporoStudy/";
    readonly List<Object> owned=new List<Object>();
    readonly List<V> points=new List<V>(), normals=new List<V>();
    readonly List<Vector2> coords=new List<Vector2>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<int> faces=new List<int>();
    readonly System.Random rng=new System.Random(10001);
    Vector4 plot;
    RenderTexture depth;
    float sun;
    Shader shader;
    float Rand(float a,float b)=>Lerp(a,b,(float)rng.NextDouble());
    static Color32 RGB(int c,float k=1)=>new Color32((byte)Min(255,(c>>16)*k),
        (byte)Min(255,((c>>8)&255)*k),(byte)Min(255,(c&255)*k),255);
    void OnDestroy()
    {
        foreach(var o in owned) if(o) Destroy(o);
    }

    Material Paint(int kind,int rgb,float rough=1,string source=null)
    {
        var m=new Material(shader);
        owned.Add(m);
        Color color=RGB(rgb);
        color.a=rough;
        m.SetColor("_Paint",color);
        m.SetFloat("_Kind",kind);
        m.SetVector("_Center",plot);
        m.SetFloat("_Sun",sun);
        m.SetTexture("_Shade",depth);
        if(source!=null)
        {
            Texture2D Map(string name)
            {
                var tex=Resources.Load<Texture2D>(Folder+source+"_"+name+"_1k");
                if(!tex) throw new System.InvalidOperationException(source+" "+name);
                return tex;
            }
            m.SetTexture("_Albedo",Map("diff"));
            m.SetTexture("_Bump",Map("nor_gl"));
            m.SetTexture("_Rough",Map("rough"));
        }
        return m;
    }

    GameObject Plot(string name,Vector4 area)
    {
        plot=area;
        depth=new RenderTexture(2048,2048,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
            {name=name+" sun depth",wrapMode=TextureWrapMode.Clamp};
        owned.Add(depth);
        if(!depth.Create()) throw new System.InvalidOperationException("Study depth allocation failed");
        var root=new GameObject(name);
        root.transform.SetParent(transform,false);
        return root;
    }

    void Bake(GameObject root)
    {
        using(var cmd=new CommandBuffer { name="Bake "+root.name })
        {
            cmd.SetRenderTarget(depth);
            cmd.ClearRenderTarget(false,true,Color.black);
            var caster=Paint(0,0);
            caster.SetTexture("_Shade",null);
            int count=0;
            foreach(var f in root.GetComponentsInChildren<MeshFilter>())
            {
                cmd.DrawMesh(f.sharedMesh,f.transform.localToWorldMatrix,caster,0,1);
                count++;
            }
            Graphics.ExecuteCommandBuffer(cmd);
            Debug.Log($"[Study] {root.name} shadow meshes={count}");
        }
    }

    void Push(V p,V normal,Color32 tint,float u=0,float v=0)
    {
        points.Add(p); normals.Add(normal); colors.Add(tint); coords.Add(new Vector2(u,v));
    }
    void Tri(int a,int b,int c) {faces.Add(a);faces.Add(b);faces.Add(c);}
    void Flush(GameObject root,string label,Material m)
    {
        if(points.Count==0) throw new System.InvalidOperationException("Empty "+label);
        var mesh=new Mesh {name=label,indexFormat=IndexFormat.UInt32};
        owned.Add(mesh);
        mesh.SetVertices(points); mesh.SetNormals(normals); mesh.SetUVs(0,coords);
        mesh.SetColors(colors); mesh.SetTriangles(faces,0); mesh.UploadMeshData(true);
        var go=new GameObject(label);
        go.transform.SetParent(root.transform,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=go.AddComponent<MeshRenderer>();
        r.sharedMaterial=m; r.shadowCastingMode=ShadowCastingMode.Off;
        points.Clear(); normals.Clear(); colors.Clear(); coords.Clear(); faces.Clear();
    }

    public void Build(float light)
    {
        sun=light>.95f?1f:.47f;
        shader=Resources.Load<Shader>(Folder+"Surface");
        if(!shader || !shader.isSupported) throw new System.InvalidOperationException("Study shader unavailable");
        var park=Plot("Cedar garden",new Vector4(-93,-16.9f,9.4f,5.95f));
        var house=Instantiate(Resources.Load<GameObject>(Folder+"Shelter"),park.transform,false);
        house.transform.localPosition=new V(-92.15f,0,-15.51f);
        var paints=new Dictionary<string,Material> {
            {"Cedar",Paint(1,0xb97446,.95f,"japanese_cedar_planks")},
            {"Oak",Paint(1,0xe3ac70,.87f,"japanese_cedar_planks")},
            {"Cap",Paint(1,0x783d23,1,"japanese_cedar_planks")},
            {"Roof",Paint(0,0x9a3827,.49f)}, {"Rib",Paint(0,0xaf4b34,.41f)},
            {"Steel",Paint(0,0x36454b,.36f)}, {"Bolt",Paint(0,0xbfc3ba,.28f)},
            {"Trim",Paint(0,0xf5e4bf,.56f)}, {"Plinth",Paint(0,0xa9a399,.87f)}
        };
        foreach(var r in house.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterial=paints[r.name];
            r.shadowCastingMode=ShadowCastingMode.Off;
        }
        Tree(new V(-95.9f,0,-12.78f),5.4f);
        Tree(new V(-88.23f,0,-19.77f),6.3f);
        Tree(new V(-90.2f,0,-20.9f),4.2f);
        Flush(park,"Zelkova",Paint(2,0xa88c76,1,"japanese_zelkova_bark"));
        Foliage();
        Flush(park,"Leaves",Paint(5,0xffffff,.95f));
        Bake(park);
        Ground(park,false);
        var rail=Plot("Home straight",new Vector4(34,84.2f,17.3f,11));
        Rails(rail);
        Bake(rail);
        Ground(rail,true);
        points.TrimExcess(); colors.TrimExcess(); faces.TrimExcess();
        normals.TrimExcess(); coords.TrimExcess();
    }

    static float Level(float x,float z)
    {
        float dirt=(x-67.93f)*.0004283f;
        float turf=(x-67.93f)*.00084f;
        return Lerp(dirt,turf,InverseLerp(85.335f,88.543f,z));
    }

    void Ground(GameObject root,bool straight)
    {
        float left=plot.x-plot.z,right=plot.x+plot.z;
        float bottom=straight?85.34f:plot.y-plot.w;
        float top=straight?94.9f:plot.y+plot.w;
        void Strip(float a,float b,float scale)
        {
            int n=points.Count;
            for(int i=0;i<=1;i++)
            for(int j=0;j<=1;j++)
            {
                float x=i==0?left:right,z=j==0?a:b;
                Push(new V(x,(straight?Level(x,z):0)+.009f,z),V.up,RGB(0xffffff),x/scale,z/scale);
            }
            Tri(n,n+1,n+2); Tri(n+1,n+2,n+3);
        }
        if(straight)
        {
            Strip(73.2f,85.34f,3.65f);
            Flush(root,"Harrowed dirt",Paint(4,0x99886d,1,"raked_dirt"));
            Strip(bottom,88.543f,2.15f);
            bottom=88.543f;
        }
        Strip(bottom,top,2.15f);
        Flush(root,"Sod",Paint(3,0x546f29,1,"grass_ground"));
        if(straight) bottom=85.35f;
        for(int j=0;j<(straight?61000:46000);j++)
        {
            float x=Rand(left,right),z=Rand(bottom,top);
            float edge=Min(plot.z-Abs(x-plot.x),plot.w-Abs(z-plot.y));
            if(edge<Rand(0,1.7f)) continue;
            float h=Rand(.034f,.102f)*Clamp01(edge*.55f);
            if(!straight && Abs(x+92.15f)<2.04f && Abs(z+15.51f)<2.12f) h*=.37f;
            var basePos=new V(x,straight?Level(x,z):0,z);
            var tint=RGB(Rand(0,1)>.81f?0x9eaf4f:0x79a141,Rand(.64f,1.15f));
            for(int i=0;i<4;i++)
            {
                float a=Rand(0,2*PI);
                V dir=new V(Cos(a),0,Sin(a)), side=V.Cross(dir,V.up)*Rand(.0025f,.007f);
                V p=basePos+dir*.026f;
                int n=points.Count;
                Push(p-side,V.up,RGB(0x31471c));
                Push(p+side,V.up,RGB(0x31471c));
                Push(p+(V.up*Rand(.63f,1.12f)+dir*Rand(.12f,.66f))*h,V.up,tint);
                Tri(n,n+1,n+2);
            }
        }
        Flush(root,"Fescue",Paint(6,0xffffff,.99f));
    }

    void Tube(V a,V b,float radius,float end,int sides=10)
    {
        V dir=(b-a).normalized;
        V x=V.Cross(dir,Abs(dir.y)>.95f?V.forward:V.up).normalized,y=V.Cross(dir,x);
        int n=points.Count;
        float length=V.Distance(a,b);
        for(int i=0;i<=sides;i++)
        {
            float t=i*2*PI/sides;
            V v=x*Cos(t)+y*Sin(t);
            Push(a+radius*v,v,RGB(0xffffff),radius*t,a.y);
            Push(b+end*v,v,RGB(0xffffff),radius*t,a.y+length);
            if(i==0) continue;
            int j=n+2*i;
            Tri(j-2,j,j+1); Tri(j-2,j+1,j-1);
        }
        if(radius>.03f)
        {
            for(int k=0;k<=1;k++)
            {
                int cap=points.Count;
                for(int i=0;i<sides;i++)
                {
                    Push(points[n+2*i+k],k==1?dir:-dir,RGB(0xffffff),.5f,.5f);
                    if(i>1) Tri(cap,cap+i-1,cap+i);
                }
            }
        }
    }

    void Rails(GameObject root)
    {
        var centres=new List<V>();
        // Keep the stock spacing, including the offset between turf and dirt rails.
        foreach(var f in transform.parent.parent.GetComponentsInChildren<MeshFilter>())
        {
            if(f.name!="fence08_H" || !f.sharedMesh.isReadable) continue;
            var mesh=f.sharedMesh;
            var v=mesh.vertices;
            var uv=mesh.uv;
            var t=mesh.triangles;
            for(int i=0;i<t.Length;i+=3)
            {
                int a=t[i],b=t[i+1],c=t[i+2];
                if(uv[a].y<uv[b].y) (a,b)=(b,a);
                if(uv[a].y<uv[c].y) (a,c)=(c,a);
                if(uv[b].y<uv[c].y) (b,c)=(c,b);
                if(Abs(uv[a].y-.499f)>.001f || Abs(uv[b].y-.499f)>.001f || Abs(uv[c].y-.487f)>.001f) continue;
                V l=f.transform.TransformPoint(v[a]), r=f.transform.TransformPoint(v[b]);
                V w=V.ProjectOnPlane(f.transform.TransformVector(v[c]-v[a]),r-l);
                V mid=(l+r+w)*.5f;
                if(Abs(mid.x-34)>15 || Abs(mid.z-87.5f)>3) continue;
                l+=w*.5f-V.up*.058f; r+=w*.5f-V.up*.058f;
                Tube(l,r,.093f,.093f,20);
                Tube(l,(r-l).normalized*.078f+l,.104f,.104f,20);
                centres.Add(mid);
            }
        }
        Flush(root,"Porcelain rail",Paint(0,0xfffef5,.43f));
        foreach(var p in centres)
        {
            float sign=p.z<87?1:-1;
            V knee=p-V.up*.197f+V.forward*(sign*.127f);
            V foot=new V(p.x,Level(p.x,p.z),p.z+sign*(sign==1?.416f:.62f));
            Tube(foot,knee,.097f,.091f,16);
            Tube(knee,p-V.up*.07f,.086f,.086f,16);
            Tube(foot,Vector3.Lerp(foot,knee,.25f),.101f,.097f,16);
            Tube(knee-V.right*.096f,knee+V.right*.096f,.092f,.092f,16);
        }
        Flush(root,"Enamel stays",Paint(0,0x197456,.38f));
        foreach(var p in centres)
        {
            V knee=p-V.up*.197f+V.forward*(p.z<87?.127f:-.127f);
            for(int s=-1;s<=1;s+=2)
            {
                Tube(knee+s*V.right*.092f,knee+s*V.right*.109f,.052f,.052f,16);
                Tube(knee+s*V.right*.109f,knee+s*V.right*.129f,.035f,.035f,6);
            }
        }
        Flush(root,"Rail bolts",Paint(0,0xbfc6c4,.32f));
    }

    readonly List<V> tips=new List<V>();
    void Tree(V p,float h)
    {
        V fork=p+new V(.11f,1.82f,.09f);
        Tube(p,fork,.19f,.118f,14);
        for(int k=0;k<8;k++)
        {
            float a=k*2.4f;
            var radial=new V(Cos(a),0,Sin(a));
            Tube(p+radial*.47f,fork*.18f+p*.82f,.043f,.12f);
            V elbow=fork+radial*Rand(.36f,.82f)+V.up*Rand(.65f,1.22f);
            Tube(fork,elbow,.082f,.045f,9);
            for(int j=0;j<6;j++)
            {
                float t=a+Rand(-.96f,.96f);
                float size=Rand(.45f,1);
                V end=p+new V(Cos(t)*size*.36f*h,h*(1-.34f*size*size)+Rand(-.46f,.38f),Sin(t)*size*.36f*h);
                Tube(elbow,end,.039f,.012f,7);
                for(int m=0;m<6;m++)
                {
                    V tip=end+new V(Rand(-.47f,.47f),Rand(-.26f,.53f),Rand(-.49f,.49f));
                    Tube(V.Lerp(elbow,end,.68f),tip,.014f,.004f,5);
                    tips.Add(tip);
                }
            }
        }
    }

    void Foliage()
    {
        foreach(V tip in tips)
        {
            float tone=Rand(.66f,1.1f);
            for(int j=0;j<68;j++)
            {
                V dir=new V(Rand(-1,1),Rand(-1,1),Rand(-1,1));
                V p=tip+dir*.27f;
                V n=(dir+V.up*.8f).normalized;
                V x=V.Cross(n,V.up).normalized*Rand(.024f,.052f);
                V y=V.Cross(n,x).normalized*Rand(.059f,.119f);
                int k=points.Count;
                var c=RGB(j%5==0?0x91aa42:0x658c35,tone*Rand(.74f,1.17f));
                Push(p-y,n,RGB(0x395625,tone));
                Push(p+x*.82f-y*.56f,n,c); Push(p+x*.9f+y*.27f,n,c);
                Push(p+y,n,c); Push(p-x*.9f+y*.27f,n,c); Push(p-x*.82f-y*.56f,n,c);
                Tri(k,k+1,k+2); Tri(k,k+2,k+3);
                Tri(k,k+3,k+4); Tri(k,k+4,k+5);
            }
        }
        tips.Clear();
    }
}
