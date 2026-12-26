using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using Obj = UnityEngine.Object;
using V = UnityEngine.Vector3;

// 10008 only. The two right-hand turf circuits, dirt course and steeple
// garden share one surveyed 1 m field. Existing shaders read the same
// distance/flow encoding as Fuchu, never Fuchu's course data or coordinates.
internal sealed class KyotoTrack : IDisposable
{
    readonly Transform root;
    readonly List<Obj> owned = new List<Obj>();
    readonly List<GameObject> additions = new List<GameObject>();
    readonly Material[] seasonal = new Material[3];
    internal readonly List<(V a,V b)> RailTops = new List<(V,V)>();
    TokyoTrackGrass grass;
    bool disposed;
    internal int ActiveBlades => grass?.ActiveBlades ?? 0;
    internal int ActiveTiles => grass?.ActiveTiles ?? 0;

    internal KyotoTrack(Transform courseRoot)
    {
        root = courseRoot;
        try { Build(); }
        catch { Dispose(); throw; }
    }

    T Own<T>(T value) where T : Obj { owned.Add(value); return value; }
    static T Need<T>(string path) where T : Obj
    {
        var value = Resources.Load<T>(path);
        if (!value) throw new InvalidDataException("Missing Kyoto dependency " + path);
        return value;
    }

    Texture2D Field(BinaryReader reader,int width,int height,BitArray steeple)
    {
        var bytes = reader.ReadBytes(width*height*4);
        if (bytes.Length != width*height*4) throw new EndOfStreamException("Kyoto track field");
        if (steeple != null)
            for (int i=0; i<steeple.Length; i++)
                steeple[i] = bytes[i*4]==255 && bytes[i*4+1]==255;
        var tex = Own(new Texture2D(width,height,TextureFormat.RGBA32,false,true) {
            name = steeple==null ? "Yodo sand" : "Yodo turf",
            filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp });
        tex.LoadRawTextureData(bytes);
        tex.Apply(false,true);
        return tex;
    }

    void Attach(Transform parent,Mesh mesh,Material mat)
    {
        var obj = new GameObject("Yodo / " + mesh.name);
        additions.Add(obj);
        obj.transform.SetParent(parent,false);
        obj.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = obj.AddComponent<MeshRenderer>();
        r.sharedMaterial=mat;
        r.receiveShadows=false;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }

    void Build()
    {
        var native = root.GetComponentsInChildren<MeshFilter>();
        var jumps = new Vector4[8]; // slot 0 is Kyoto obstacle 2 (water)
        var clear = new V[8];
        int width, height;
        Vector2Int origin;
        Texture2D turf,sand;
        BitArray steeple;
        var plan = Need<TextAsset>("KyotoTrackPlan");
        using (var input = new MemoryStream(plan.bytes,false))
        using (var reader = new BinaryReader(new GZipStream(input,CompressionMode.Decompress)))
        {
            if (new string(reader.ReadChars(4))!="KYT1") throw new InvalidDataException("Kyoto track revision");
            width=reader.ReadInt32(); height=reader.ReadInt32();
            if (width!=1152 || height!=512) throw new InvalidDataException("Kyoto track extent");
            origin = new Vector2Int(reader.ReadInt32(),reader.ReadInt32());
            for (int i=0; i<jumps.Length; i++)
                jumps[i] = new Vector4(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            // The grass sampler accepts exclusions through its existing
            // paving pass. Read exact plan footprints for water and bank.
            for (int i=0; i<clear.Length; i++)
                clear[i] = new V(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            steeple = new BitArray(width*height);
            turf = Field(reader,width,height,steeple);
            sand = Field(reader,width,height,null);
        }
        var uv = new Vector4(1f/width,1f/height,-(float)origin.x/width,-(float)origin.y/height);
        for (int i=0;i<3;i++)
        {
            var shader = Need<Shader>(i==2 ? "TokyoTrackBlades" : "TokyoTrackGround");
            if (!shader.isSupported) throw new InvalidDataException("Unsupported Kyoto track shader");
            string layer = i==0 ? "grass_ground" : i==1 ? "raked_dirt" : "sward";
            var mat = seasonal[i] = Own(new Material(shader){name="Yodo " + layer});
            mat.SetVector("_TokyoLaneUV",uv);
            mat.SetTexture("_TokyoLane",i==1 ? sand : turf);
            if (i==2) continue;
            string path="SapporoStudy/"+layer+"_";
            mat.SetMatrix("_TokyoSpace",root.worldToLocalMatrix);
            mat.SetVectorArray("_TokyoJumps",jumps);
            mat.SetFloat("_Dirt",i);
            mat.SetTexture("_Map",Need<Texture2D>(path+"diff_1k"));
            mat.SetTexture("_Normal",Need<Texture2D>(path+"nor_gl_1k"));
            mat.SetTexture("_Rough",Need<Texture2D>(path+"rough_1k"));
        }

        int surfaces=0;
        foreach (var f in native)
        {
            bool soil = f.name=="dirt_lm00" || f.name=="dirt_lm01";
            if (!soil && f.name!="turf_lm00" && f.name!="turf_lm01") continue;
            if (!f.sharedMesh || !f.sharedMesh.isReadable || f.sharedMesh.subMeshCount!=1)
                throw new InvalidDataException("Unexpected Kyoto track surface " + f.name);
            Attach(f.transform,f.sharedMesh,seasonal[soil ? 1 : 0]);
            surfaces++;
        }
        if (surfaces!=4) throw new InvalidDataException("Kyoto surface count "+surfaces);
        Rails(native);
        grass = Seed(native,steeple,origin,width,clear);
        SetWeather(0,1);
        Debug.Log($"[KyotoTrack] surfaces={surfaces} railTops={RailTops.Count} terrainFaces={grass.TurfFaces} field={width}x{height} KYT1");
    }

    // Kyoto base00 uses UV rows 547, 548 and 648 in a 2048 atlas.
    // Separate cyan, green and ivory crowns. Parent switches are never
    // promoted to fixed rails. Native posts and gaps remain authoritative.
    void Rails(MeshFilter[] filters)
    {
        var runs = new[] {new HanshinRailwork(),new HanshinRailwork(),new HanshinRailwork()};
        var seen = new HashSet<(V,V)>();
        int misses=0;
        foreach (var f in filters)
        {
            var n=f.name;
            if (n.Length!=9 || !n.StartsWith("fence0",StringComparison.Ordinal) ||
                n[6]<'1' || n[6]>'8' || !n.EndsWith("_H",StringComparison.Ordinal)) continue;
            var render = f.GetComponent<Renderer>();
            if (!render || !render.enabled || render.forceRenderingOff) continue;
            var mesh=f.sharedMesh;
            if (!mesh || !mesh.isReadable) continue;
            var v=mesh.vertices;
            var uv=mesh.uv;
            var ix=mesh.triangles;
            if (uv.Length!=v.Length) continue;
            var space=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
            var diag=new Dictionary<(V,V),V>();
            for (int i=0;i<ix.Length;i+=3)
            {
                int a=ix[i],b=ix[i+1],c=ix[i+2];
                float top=Mathf.Max(uv[a].y,Mathf.Max(uv[b].y,uv[c].y));
                int row=Mathf.RoundToInt(top*2048f);
                int paint=row==547 ? 1 : row==548 ? 0 : row==648 ? 2 : -1;
                if (paint<0) continue;
                float ab=(v[a]-v[b]).sqrMagnitude,bc=(v[b]-v[c]).sqrMagnitude,ca=(v[c]-v[a]).sqrMagnitude;
                if (bc<ab && bc<=ca) (a,b,c)=(b,c,a);
                else if (ca<ab) (a,b,c)=(c,a,b);
                var p=space.MultiplyPoint3x4(v[a]);
                var q=space.MultiplyPoint3x4(v[b]);
                var r=space.MultiplyPoint3x4(v[c]);
                float width=V.Distance(p,q);
                if (width<.06f || width>.18f || V.Cross(q-p,r-p).normalized.y<.8f) continue;
                if (Mathf.Abs(uv[b].y-uv[c].y)<.001f) (a,b)=(b,a);
                var diagonal=uv[b].y<uv[c].y ? (v[b],v[c]) : (v[c],v[b]);
                var end=(p+q)*.5f;
                if (!diag.TryGetValue(diagonal,out var start)) {diag.Add(diagonal,end);continue;}
                diag.Remove(diagonal);
                float length=V.Distance(start,end);
                if (length<.35f || length>12 || seen.Contains((end,start)) || !seen.Add((start,end))) continue;
                const float radius=.049f;
                var crown=V.up*.002f;
                RailTops.Add((root.TransformPoint(start+crown),root.TransformPoint(end+crown)));
                var shift=crown-V.up*radius;
                runs[paint].Add(start+shift,end+shift,radius,n);
            }
            misses+=diag.Count;
        }
        var shader=Need<Shader>("KyotoTrackRail");
        for (int i=0;i<runs.Length;i++)
        {
            var mat=Own(new Material(shader){name="Yodo running rail "+i});
            mat.SetFloat("_Type",i);
            runs[i].Bake(mesh=>Attach(root,Own(mesh),mat));
        }
        Debug.Log($"[KyotoRails] crowns={RailTops.Count} unpaired={misses}");
    }

    TokyoTrackGrass Seed(MeshFilter[] source,BitArray steeple,Vector2Int origin,int width,V[] clear)
    {
        // Temporary masks only. Never add renderers, colliders or persistent
        // walk surfaces to the two exclusions. Seed caches barycentric faces
        // synchronously. A zero water vector disables Tokyo's default extent.
        var mask = new GameObject("base_lm00") {hideFlags=HideFlags.HideAndDontSave};
        var mesh = new Mesh {name="Yodo grass exclusions"};
        try
        {
            mask.SetActive(false);
            mask.transform.SetParent(root,false);
            mesh.vertices=clear;
            mesh.triangles=new[]{0,1,2,0,2,3,4,5,6,4,6,7};
            var f=mask.AddComponent<MeshFilter>();
            f.sharedMesh=mesh;
            Array.Resize(ref source,source.Length+1);
            source[source.Length-1]=f;
            return new TokyoTrackGrass(root,source,seasonal[2],steeple,origin,width,Vector4.zero);
        }
        finally
        {
            Obj.Destroy(mesh);
            Obj.Destroy(mask);
        }
    }

    internal void SetWeather(int weather,int time)
    {
        if (disposed) return;
        var state = new Vector4(weather==2 ? 1:0, weather==3 ? 1:0,
                                time==0 || time==2 ? 1:0, time==3 ? 1:0);
        foreach (var mat in seasonal) mat.SetVector("_TokyoFinish",state);
    }

    internal void UpdateForCamera(Camera cam,bool immediate=false)
    {
        if (!disposed && cam && root && root.gameObject.activeInHierarchy)
            grass?.UpdateForCamera(cam,immediate);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed=true;
        grass?.Dispose();
        grass=null;
        foreach (var obj in additions) if (obj) {obj.SetActive(false);Obj.Destroy(obj);}
        foreach (var value in owned) if (value) Obj.Destroy(value);
        additions.Clear(); owned.Clear(); RailTops.Clear();
    }
}

// Each switch is the complete native parent including its shadow. The caller
// restores the original state on unload and rebuilds the walk world on change.
internal sealed partial class HanshinDetail
{
    internal void ArrangeKyoto(bool dirt,int distance,int loop=0)
    {
        bool inner = !dirt && distance>0 && (loop==2 || distance==1200 || distance==2000);
        bool outer = !dirt && distance>0 && (loop==3 || distance==1800 || distance==2200 ||
                                            distance==2400 || distance==3000 || distance==3200);
        bool turfChute = !dirt && (distance==1400 || distance==1600 || distance==1800);
        bool sandChute = dirt && distance==1400;
        foreach (var item in movable)
        {
            bool show;
            switch (item.number)
            {
                case 1: show=inner; break;   // closes the outer C3 entrance
                case 2: show=outer; break;   // inner boundary of outer C3
                case 3: show=!turfChute; break;
                case 4: show=inner || (outer && distance!=2400); break;
                case 5: show=turfChute || sandChute; break;
                case 6: show=sandChute; break;
                case 7: show=!sandChute; break;
                default: continue;
            }
            if (item.obj) item.obj.SetActive(item.on && show);
        }
    }
}
