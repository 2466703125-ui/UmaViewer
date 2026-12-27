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
    readonly List<(MeshFilter filter,Mesh source)> supportMeshes = new List<(MeshFilter,Mesh)>();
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
    // Another 12 short ivory bends and return pieces use row 645.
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
                int paint=row==547 ? 1 : row==548 ? 0 : (row==648 || row==645) ? 2 : -1;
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
                // The longest native downhill span on fence05_H is 14.464 m.
                if (length<.35f || length>14.5f || seen.Contains((end,start)) || !seen.Add((start,end))) continue;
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
            if (i==2) CloseWinnerEnd(mat);
        }
        int arms=0,pins=0;
        foreach (var f in filters)
        {
            var n=f.name;
            if (n.Length==7 && n.StartsWith("fence0",StringComparison.Ordinal) && n[6]>='1' && n[6]<='8')
                SeatSupports(f,ref pins,ref arms);
        }
        Debug.Log($"[KyotoRails] crowns={RailTops.Count} unpaired={misses} arms={arms} pins={pins}");
    }

    // The old north continuation would run through the new grandstand.
    // Close just its surveyed cross-section (base04 faces 2527 and 2634).
    void CloseWinnerEnd(Material ivory)
    {
        var cap=Own(new Mesh {name="Yodo winner rail end"});
        cap.vertices=new[] {new V(78.03407f,.69288f,158.9096f),new V(78.12627f,.69288f,158.9047f),
                            new V(78.12625f,.83507f,158.9046f),new V(78.03404f,.83507f,158.9096f)};
        cap.triangles=new[] {0,1,2,0,2,3};
        var profile=new Vector4(1,1,0,-.046f);
        cap.SetUVs(0,new[] {profile,profile,profile,profile});
        cap.RecalculateNormals();
        Attach(root,cap,ivory);
    }

    // Look only for the nearby fixed beam. Never extend a rail across a
    // switch or an opening. RailTops uses the same world space as walking.
    V SeatOffset(V tip)
    {
        V delta=V.zero;
        float best=.20f*.20f;
        foreach (var (a,b) in RailTops)
        {
            if (tip.x<Mathf.Min(a.x,b.x)-.2f || tip.x>Mathf.Max(a.x,b.x)+.2f ||
                tip.z<Mathf.Min(a.z,b.z)-.2f || tip.z>Mathf.Max(a.z,b.z)+.2f) continue;
            var d=b-a; d.y=0;
            var p=a+d*Mathf.Clamp01(V.Dot(tip-a,d)/d.sqrMagnitude)-tip;
            if (p.y<.02f || p.y>.11f) continue;
            p.y=0;
            if (p.sqrMagnitude<best) {best=p.sqrMagnitude;delta=p;}
        }
        // Keep the open end buried inside the 92 mm native beam.
        return delta.sqrMagnitude>.018f*.018f ? delta-delta.normalized*.018f : V.zero;
    }

    // Retain native UVs, materials, and collider topology. A single pin on
    // the lakeside has almost 120 mm of unsupported arm behind it. Angled
    // two-leg trestles also carry the back end so retain their full length.
    void SeatSupports(MeshFilter filter,ref int pins,ref int arms)
    {
        var source=filter.sharedMesh;
        if (!source || !source.isReadable) return;
        var v=source.vertices;
        var uv=source.uv;
        if (v.Length!=uv.Length) return;
        var ix=source.triangles;
        var world=filter.transform.localToWorldMatrix;
        var local=filter.transform.worldToLocalMatrix;
        for (int i=0;i<v.Length;i++) v[i]=world.MultiplyPoint3x4(v[i]);
        if (filter.name=="fence08")
        {
            // Two complete trestles stood in the 3.52 m service opening.
            // Set both 120 mm back from their own beam ends, feet included.
            void MoveEnd(float x,float z,float dx,float dz)
            {
                var pivot=root.TransformPoint(new V(x,0,z));
                var offset=root.TransformVector(new V(dx,0,dz));
                for (int j=0;j<v.Length;j++)
                {
                    var d=v[j]-pivot;d.y=0;
                    if (d.sqrMagnitude<.55f*.55f) v[j]+=offset;
                }
            }
            MoveEnd(25.64789f,104.1984f,.74976f,-.11174f);
            MoveEnd(23.49768f,104.53485f,-.82206f,.12590f);
        }
        var adjusted=(V[])v.Clone();
        bool Island(int i,int u0,int u1,int v0,int v1)
        {
            var a=uv[ix[i]]*2048;var b=uv[ix[i+1]]*2048;var c=uv[ix[i+2]]*2048;
            var lo=Vector2.Min(a,Vector2.Min(b,c));
            var hi=Vector2.Max(a,Vector2.Max(b,c));
            return Mathf.RoundToInt(lo.x)==u0 && Mathf.RoundToInt(hi.x)==u1 &&
                   Mathf.RoundToInt(lo.y)==v0 && Mathf.RoundToInt(hi.y)==v1;
        }
        for (int i=0;i<ix.Length;i+=3)
        {
            if (i+18<=ix.Length && Island(i,1757,1845,323,340) && Island(i+15,1757,1845,323,340))
            {
                // Widen both rings of the thin pin about their own centres
                // and seat them in the post and the underside of the arm.
                V top=V.zero,foot=V.zero;
                for (int j=i;j<i+18;j++)
                    if (uv[ix[j]].x>.88f) top+=v[ix[j]]; else foot+=v[ix[j]];
                top/=9;foot/=9;
                var axis=top-foot;
                if (axis.magnitude<.085f || axis.magnitude>.15f) continue;
                for (int j=i;j<i+18;j++)
                {
                    int id=ix[j];
                    bool high=uv[id].x>.88f;
                    var center=high?top:foot;
                    adjusted[id]=center+(v[id]-center)*2.6f+axis*(high ? .08f : -.05f);
                }
                pins++;i+=15;
            }
            else if (i+30<=ix.Length && Island(i,1734,1744,202,228) && Island(i+27,1749,1753,203,227))
            {
                V back=V.zero,tip=V.zero;
                for (int j=i;j<i+6;j++) back+=v[ix[j]];
                back/=6;
                for (int j=i;j<i+30;j++)
                    if ((v[ix[j]]-back).sqrMagnitude>.15f*.15f) tip+=v[ix[j]];
                tip/=12;
                var arm=tip-back;
                if (Mathf.Abs(arm.magnitude-.245f)>.005f) continue;
                var seat=SeatOffset(tip);
                var trim=Mathf.Abs(arm.y)<.01f ? arm*.31f : V.zero;
                for (int j=i;j<i+30;j++)
                {
                    int id=ix[j];
                    adjusted[id]=v[id]+((v[id]-back).sqrMagnitude>.15f*.15f ? seat : trim);
                }
                arms++;i+=27;
            }
        }
        for (int i=0;i<adjusted.Length;i++) adjusted[i]=local.MultiplyPoint3x4(adjusted[i]);
        var copy=Own(Obj.Instantiate(source));
        copy.vertices=adjusted;
        copy.RecalculateBounds();
        supportMeshes.Add((filter,source));
        filter.sharedMesh=copy;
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
        foreach (var item in supportMeshes) if (item.filter) item.filter.sharedMesh=item.source;
        supportMeshes.Clear();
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
