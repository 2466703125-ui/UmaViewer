using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using V=UnityEngine.Vector3;

// Optional local demo. Created on demand only for Sapporo, owned by its detail root.
internal sealed partial class SapporoDetail
{
    GameObject basicShelter,basicTerrace;
    SapporoStudy study;
    internal void SetAerial(bool visible)
    {
        if(StudyActive) study.SetAerial(visible);
    }
    public bool StudyActive => study && study.gameObject.activeSelf;
    internal bool StudyLayoutOK => !study || (study.MatchesLayout(study.isActiveAndEnabled) && study.VenueReady
        && basicTerrace.activeSelf!=StudyActive && basicShelter.activeSelf!=StudyActive);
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
                root.SetActive(false);
                Destroy(root);
                study=null;
                return;
            }
            Debug.Log("[Study] setup ms="+timer.ElapsedMilliseconds);
        }
        if(study) study.gameObject.SetActive(enabled);
        basicShelter.SetActive(!enabled);
        basicTerrace.SetActive(!enabled);
    }
}

internal sealed partial class SapporoStudy : MonoBehaviour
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
        m.SetFloat("_Span",span);
        if(kind==11)
        {
            // Blend the perimeter over the existing infield's grass/paving pass.
            m.renderQueue=2982;
            m.SetFloat("_Depth",0);
        }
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

    float span;
    GameObject Plot(string name,Vector4 area,float width=40,int resolution=2048)
    {
        plot=area; span=width;
        depth=new RenderTexture(resolution,resolution,0,RenderTextureFormat.RHalf,RenderTextureReadWrite.Linear)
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
    MeshRenderer Flush(GameObject root,string label,Material m)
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
        CaptureFittings(label,r);
        points.Clear(); normals.Clear(); colors.Clear(); coords.Clear(); faces.Clear();
        return r;
    }

    public void Build(float light)
    {
        sun=light>.95f?1f:.47f;
        shader=Resources.Load<Shader>(Folder+"Surface");
        if(!shader || !shader.isSupported) throw new System.InvalidOperationException("Study shader unavailable");
        var park=Plot("Cedar garden",new Vector4(-93,-16.9f,9.4f,5.95f));
        AddShelter(park,Shelters[0]);
        PlantGarden(park);
        Bake(park);
        Terrace();
        BuildVenue();
        points.TrimExcess(); colors.TrimExcess(); faces.TrimExcess();
        normals.TrimExcess(); coords.TrimExcess();
    }

    void AddShelter(GameObject park,V p)
    {
        var house=Instantiate(Resources.Load<GameObject>(Folder+"Shelter"),park.transform,false);
        house.transform.localPosition=new V(p.x,0,p.z);
        house.transform.localRotation=Quaternion.Euler(0,-p.y,0);
        var paints=new Dictionary<string,Material> {
            {"Cedar",Paint(1,0xb97446,.95f,"japanese_cedar_planks")},
            {"Oak",Paint(1,0xe3ac70,.87f,"japanese_cedar_planks")},
            {"Cap",Paint(1,0x783d23,1,"japanese_cedar_planks")},
            {"Roof",Paint(0,0x853b2d,.57f)}, {"Rib",Paint(0,0x9c4a33,.51f)},
            {"Steel",Paint(0,0x36454b,.36f)}, {"Bolt",Paint(0,0xbfc3ba,.28f)},
            {"Trim",Paint(0,0xf5e4bf,.56f)}, {"Plinth",Paint(0,0xa9a399,.87f)}
        };
        foreach(var r in house.GetComponentsInChildren<MeshRenderer>())
        {
            r.sharedMaterial=paints[r.name];
            r.shadowCastingMode=ShadowCastingMode.Off;
        }
    }

    void Tube(V a,V b,float radius,float end,int sides=10,int tint=0xffffff,bool capped=true)
    {
        V dir=(b-a).normalized;
        V x=V.Cross(dir,Abs(dir.y)>.95f?V.forward:V.up).normalized,y=V.Cross(dir,x);
        int n=points.Count;
        float length=V.Distance(a,b);
        for(int i=0;i<=sides;i++)
        {
            float t=i*2*PI/sides;
            V v=x*Cos(t)+y*Sin(t);
            Push(a+radius*v,v,RGB(tint),radius*t,a.y);
            Push(b+end*v,v,RGB(tint),radius*t,a.y+length);
            if(i==0) continue;
            int j=n+2*i;
            Tri(j-2,j,j+1); Tri(j-2,j+1,j-1);
        }
        if(capped && (radius>.03f || tint==0xf8b42a))
        {
            for(int k=0;k<=1;k++)
            {
                int cap=points.Count;
                for(int i=0;i<sides;i++)
                {
                    Push(points[n+2*i+k],k==1?dir:-dir,RGB(tint),.5f,.5f);
                    if(i>1) Tri(cap,cap+i-1,cap+i);
                }
            }
        }
    }

}
