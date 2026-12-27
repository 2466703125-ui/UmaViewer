using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Obj = UnityEngine.Object;

// Flat racing at Chukyo. The original visible triangles remain the collision
// source. The two local metre fields are direction and distance only.
internal sealed class ChukyoTrack : IDisposable
{
    readonly Transform root;
    readonly List<Obj> owned = new List<Obj>();
    readonly List<GameObject> additions = new List<GameObject>();
    readonly List<(GameObject obj,int bit,bool wasOn)> groups = new List<(GameObject,int,bool)>();
    readonly Dictionary<int,int> stow = new Dictionary<int,int>();
    readonly Material[] seasonal = new Material[3];
    internal readonly List<(V a,V b)> RailTops = new List<(V,V)>();
    TokyoTrackGrass blades;
    bool disposed;
    internal int ActiveBlades => blades?.ActiveBlades ?? 0;
    internal int ActiveTiles => blades?.ActiveTiles ?? 0;

    internal ChukyoTrack(Transform courseRoot)
    {
        root = courseRoot;
        var plan = Resources.Load<TextAsset>("Chukyo/Track/Field");
        if (!plan) throw new InvalidDataException("Missing Chukyo A-course field");
        try
        {
            using (var file = new MemoryStream(plan.bytes))
            using (var reader = new BinaryReader(new GZipStream(file, CompressionMode.Decompress)))
                Build(reader);
        }
        catch { Dispose(); throw; }
        finally { Resources.UnloadAsset(plan); }
    }

    T Own<T>(T obj) where T : Obj { owned.Add(obj); return obj; }

    static Shader Program(string suffix)
    {
        var shader = Resources.Load<Shader>("TokyoTrack"+suffix);
        if (!shader || !shader.isSupported) throw new InvalidDataException("Track shader unavailable "+suffix);
        return shader;
    }

    void Attach(string label, Transform parent, Mesh mesh, Material mat)
    {
        var go = new GameObject("Chukyo " + label);
        additions.Add(go);
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.receiveShadows = false;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    void Build(BinaryReader reader)
    {
        if (new string(reader.ReadChars(4))!="CKT1") throw new InvalidDataException("Chukyo field version");
        int w = reader.ReadInt32(), h = reader.ReadInt32();
        var origin = new Vector2Int(reader.ReadInt32(), reader.ReadInt32());
        if (w!=1024 || h!=512) throw new InvalidDataException("Chukyo field extent");
        int switchCount = reader.ReadByte();
        for (int k=0; k<switchCount; k++)
            stow.Add(reader.ReadInt32(),reader.ReadInt32());
        var uv = new Vector4(1f/w,1f/h,-(float)origin.x/w,-(float)origin.y/h);
        var sources = root.GetComponentsInChildren<MeshFilter>(true);
        seasonal[2] = Own(new Material(Program("Blades")) { name="Chukyo spring sward" });
        var surface = Program("Ground");
        for (int k=0; k<2; k++)
        {
            string basis = k==0 ? "grass_ground" : "raked_dirt";
            byte[] pixels = reader.ReadBytes(w*h*4);
            if (pixels.Length!=w*h*4) throw new InvalidDataException("Short Chukyo field");
            var field = Own(new Texture2D(w,h,TextureFormat.RGBA32,false,true)
            {
                name="Chukyo " + basis, filterMode=FilterMode.Bilinear, wrapMode=TextureWrapMode.Clamp
            });
            field.LoadRawTextureData(pixels);
            field.Apply(false,true);
            var mat = seasonal[k] = Own(new Material(surface) { name="Chukyo " + basis });
            mat.SetMatrix("_TokyoSpace",root.worldToLocalMatrix);
            mat.SetTexture("_TokyoLane",field);
            mat.SetVector("_TokyoLaneUV",uv);
            mat.SetFloat("_Dirt",k);
            void Bind(string prop,string suffix)
            {
                string path = "SapporoStudy/" + basis + "_" + suffix + "_1k";
                var map = Resources.Load<Texture2D>(path);
                if (!map) throw new InvalidDataException("Missing "+path);
                mat.SetTexture(prop,map);
            }
            Bind("_Map","diff");
            Bind("_Normal","nor_gl");
            Bind("_Rough","rough");
            if (k==0)
            {
                seasonal[2].SetTexture("_TokyoLane",field);
                seasonal[2].SetVector("_TokyoLaneUV",uv);
            }
        }
        if (reader.BaseStream.ReadByte()!=-1) throw new InvalidDataException("Trailing Chukyo data");
        int count = 0;
        var active = new List<MeshFilter>();
        // Several children share the same name. Only their parent identifies
        // the route switch, and includes every post and the shadow underneath.
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
        {
            string n=t.name;
            if (n.Length==8 && n.StartsWith("rachi_",StringComparison.Ordinal) &&
                int.TryParse(n.Substring(6),out int tag) && tag>=1 && tag<=5)
                groups.Add((t.gameObject,1 << tag,t.gameObject.activeSelf));
        }
        if (groups.Count!=5) throw new InvalidDataException("Changed Chukyo switches");
        foreach (var f in sources)
        {
            string n = f.name;
            if (!f.gameObject.activeInHierarchy) continue;
            active.Add(f);
            bool sand = n=="dirt_lm00" || n=="dirt_lm01";
            if (!sand && n!="turf_lm00" && n!="turf_lm01") continue;
            if (!f.sharedMesh || !f.sharedMesh.isReadable || f.sharedMesh.subMeshCount!=1)
                throw new InvalidDataException("Chukyo surface "+n);
            Attach("surface " + n, f.transform, f.sharedMesh, seasonal[sand?1:0]);
            count++;
        }
        if (count!=4) throw new InvalidDataException("Incomplete Chukyo ground");
        Arrange(false,0);
        var meshes = active.ToArray();
        RailCovers(meshes);
        // There is no separate jump course or water obstacle on this site.
        blades = new TokyoTrackGrass(root, meshes, seasonal[2], new BitArray(w*h), origin, w, Vector4.zero, HanshinDetail.ChukyoLawn);
        SetWeather(0,1);
        Debug.Log($"[ChukyoTrack] surfaces={count} turf={blades.TurfFaces} fixedTops={RailTops.Count} switchGroups={groups.Count}");
    }

    // The selector stops exploration before a gate change. Posts, crowns
    // and shadows follow one switch number. The next PhysX scene sees this set.
    internal void Arrange(bool dirt, int distance)
    {
        if (disposed) return;
        if (!stow.TryGetValue(dirt ? -distance : distance,out int mask))
            mask = stow[0];
        foreach (var part in groups)
            if (part.obj) part.obj.SetActive(part.wasOn && (part.bit & mask)==0);
    }

    internal void SetWeather(int weather,int hour)
    {
        if (disposed) return;
        var state = new Vector4(weather==2?1:0, weather==3?1:0, hour==0||hour==2?1:0, hour==3?1:0);
        foreach (var mat in seasonal) mat.SetVector("_TokyoFinish",state);
    }

    internal void UpdateForCamera(Camera camera,bool immediate=false)
    {
        if (!disposed && camera && root && root.gameObject.activeInHierarchy)
            blades?.UpdateForCamera(camera,immediate);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        blades?.Dispose();
        blades = null;
        foreach (var p in groups) if (p.obj) p.obj.SetActive(p.wasOn);
        foreach (var go in additions) if (go) { go.SetActive(false); Obj.Destroy(go); }
        foreach (var obj in owned) if (obj) Obj.Destroy(obj);
        additions.Clear();
        owned.Clear();
        groups.Clear();
        RailTops.Clear();
    }

    // The four upper-face strips in this base00 atlas have different UVs,
    // widths and underside heights from Tokyo. Consult the same strips used
    // by ChukyoTrackSurvey. Pair halves across the diagonal, never across a gap.
    static int Strip(float lo, float hi)
    {
        if (Mathf.Abs(lo-.36730f)<.00056f && Mathf.Abs(hi-.37654f)<.00056f) return 0;
        if (Mathf.Abs(lo-.41838f)<.00056f && Mathf.Abs(hi-.42900f)<.00056f) return 1;
        if (Mathf.Abs(lo-.47230f)<.00056f && Mathf.Abs(hi-.48140f)<.00056f) return 2;
        if (Mathf.Abs(lo-.41800f)<.00056f && Mathf.Abs(hi-.42790f)<.00056f) return 3;
        return -1;
    }

    void RailCovers(MeshFilter[] sources)
    {
        var covers = new[] { new HanshinRailwork(), new HanshinRailwork() };
        var half = new Dictionary<(V,V),(V center,float width)>();
        foreach (var f in sources)
        {
            if (!f.name.StartsWith("fence0",StringComparison.Ordinal) ||
                !f.name.EndsWith("_H",StringComparison.Ordinal)) continue;
            var r = f.GetComponent<MeshRenderer>();
            if (!r || !r.enabled || r.forceRenderingOff || !f.sharedMesh || !f.sharedMesh.isReadable) continue;
            var m = f.sharedMesh;
            V[] v = m.vertices;
            var uv = m.uv;
            if (uv.Length!=v.Length) continue;
            int[] ix = m.triangles;
            var matrix = root.worldToLocalMatrix*f.transform.localToWorldMatrix;
            half.Clear();
            for (int i=0; i<ix.Length; i+=3)
            {
                int a=ix[i], b=ix[i+1], c=ix[i+2];
                int kind=Strip(Mathf.Min(uv[a].y,Mathf.Min(uv[b].y,uv[c].y)),
                               Mathf.Max(uv[a].y,Mathf.Max(uv[b].y,uv[c].y)));
                if (kind<0) continue;
                float ab=(v[b]-v[a]).sqrMagnitude, bc=(v[c]-v[b]).sqrMagnitude, ca=(v[a]-v[c]).sqrMagnitude;
                if (Mathf.Max(ab,Mathf.Max(bc,ca))<.1225f) continue;
                if (bc<ab && bc<=ca) (a,b,c)=(b,c,a);
                else if (ca<ab) (a,b,c)=(c,a,b);
                if (Mathf.Abs(uv[b].y-uv[c].y)<.001f) (a,b)=(b,a);
                var key = uv[b].y < uv[c].y ? (v[b],v[c]) : (v[c],v[b]);
                V u = matrix.MultiplyPoint3x4(v[a]), w = matrix.MultiplyPoint3x4(v[b]);
                float width=V.Distance(u,w);
                if (width<=.045f || width>=.18f) continue;
                V mid=(u+w)*.5f;
                if (!half.TryGetValue(key,out var start)) { half.Add(key,(mid,width)); continue; }
                half.Remove(key);
                if ((mid-start.center).sqrMagnitude<.1225f) continue;
                float radius=Mathf.Clamp((start.width+width)*.25f+.002f,.042f,.053f);
                V crown=V.up*.002f;
                RailTops.Add((start.center+crown,mid+crown));
                V offset=crown - V.up*radius;
                covers[kind/2].Add(start.center+offset,mid+offset,radius,f.name);
            }
            if (half.Count!=0) throw new InvalidDataException("Unpaired Chukyo rail "+f.name);
        }
        if (RailTops.Count!=971) throw new InvalidDataException("Changed Chukyo rails "+RailTops.Count);
        var shader = Program("Rail");
        for (int type=0; type<2; type++)
        {
            var material = Own(new Material(shader) {name=type==0?"Chukyo turf rails":"Chukyo sand rails"});
            material.SetFloat("_Type",type==0?2:1);
            covers[type].Bake(mesh => Attach("rail " + type,root,Own(mesh),material));
        }
    }
}
