using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using V = UnityEngine.Vector3;
using Obj = UnityEngine.Object;

// A venue-local layer. The native surface mesh remains the source of the
// visible base colour, light map, walkable slopes and switchable rail state.
internal sealed class TokyoTrack : IDisposable
{
    readonly List<Obj> owned = new List<Obj>();
    readonly List<GameObject> additions = new List<GameObject>();
    readonly Material[] seasonal = new Material[3];
    internal readonly List<(V a, V b)> RailTops = new List<(V, V)>();
    readonly Transform root;
    TokyoTrackGrass grass;
    bool disposed;
    internal int ActiveBlades => grass?.ActiveBlades ?? 0;
    internal int ActiveTiles => grass?.ActiveTiles ?? 0;

    T Own<T>(T x) where T : Obj { owned.Add(x); return x; }
    static Shader Load(string name)
    {
        Shader s = Resources.Load<Shader>(name);
        if (!s || !s.isSupported) throw new InvalidDataException("Unsupported Tokyo shader " + name);
        return s;
    }

    internal TokyoTrack(Transform courseRoot)
    {
        root = courseRoot;
        try { Build(); }
        catch { Dispose(); throw; }
    }

    Texture2D ReadField(BinaryReader reader, int w, int h, string name, BitArray jumps)
    {
        byte[] data = reader.ReadBytes(w*h*4);
        if (data.Length != w*h*4) throw new InvalidDataException("Truncated Tokyo track plan");
        if (jumps != null)
            for (int i = 0; i < jumps.Length; i++)
                jumps[i] = data[i*4] == 255 && data[i*4+1] == 255;
        var tex = Own(new Texture2D(w, h, TextureFormat.RGBA32, false, true)
        {
            name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp
        });
        tex.LoadRawTextureData(data);
        tex.Apply(false, true);
        return tex;
    }

    Material Surface(Shader shader, string name, Texture2D lane, Vector4 uv, bool dirt, Vector4[] jumps)
    {
        var mat = Own(new Material(shader) {name = "Fuchu " + name});
        mat.SetMatrix("_TokyoSpace", root.worldToLocalMatrix);
        mat.SetVector("_TokyoLaneUV", uv);
        mat.SetTexture("_TokyoLane", lane);
        mat.SetVectorArray("_TokyoJumps", jumps);
        mat.SetFloat("_Dirt", dirt ? 1 : 0);
        void Map(string property, string suffix)
        {
            string path = "SapporoStudy/" + name + "_" + suffix + "_1k";
            var map = Resources.Load<Texture2D>(path);
            if (!map) throw new InvalidDataException("Missing " + path);
            mat.SetTexture(property, map);
        }
        Map("_Map", "diff");
        Map("_Normal", "nor_gl");
        Map("_Rough", "rough");
        return mat;
    }

    void Attach(string name, Transform parent, Mesh mesh, Material mat)
    {
        var go = new GameObject(name);
        additions.Add(go);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = mat;
        r.receiveShadows = false;
        r.shadowCastingMode = ShadowCastingMode.Off;
        r.lightProbeUsage = LightProbeUsage.Off;
        r.reflectionProbeUsage = ReflectionProbeUsage.Off;
    }

    void Build()
    {
        var source = root.GetComponentsInChildren<MeshFilter>();
        var asset = Resources.Load<TextAsset>("TokyoTrackPlan");
        if (!asset) throw new InvalidDataException("Missing Tokyo survey");
        var jumps = new Vector4[8];
        Vector4 uv;
        Vector2Int origin;
        int width, height;
        BitArray plain;
        Texture2D turf, sand;
        using (var reader = new BinaryReader(new GZipStream(new MemoryStream(asset.bytes), CompressionMode.Decompress)))
        {
            if (new string(reader.ReadChars(4)) != "TKS2") throw new InvalidDataException("Unknown Tokyo survey");
            width = reader.ReadInt32();
            height = reader.ReadInt32();
            if (width != 1024 || height != 512) throw new InvalidDataException("Unexpected Tokyo field size");
            origin = new Vector2Int(Mathf.RoundToInt(reader.ReadSingle()), Mathf.RoundToInt(reader.ReadSingle()));
            uv = new Vector4(1f/width, 1f/height, -(float)origin.x/width, -(float)origin.y/height);
            for (int i=0; i<jumps.Length; i++)
                jumps[i] = new Vector4(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            plain = new BitArray(width*height);
            turf = ReadField(reader, width, height, "Fuchu turf", plain);
            sand = ReadField(reader, width, height, "Fuchu dirt", null);
        }
        Shader finish = Load("TokyoTrackGround");
        seasonal[0] = Surface(finish, "grass_ground", turf, uv, false, jumps);
        seasonal[1] = Surface(finish, "raked_dirt", sand, uv, true, jumps);
        seasonal[2] = Own(new Material(Load("TokyoTrackBlades")) { name="Fuchu close sward" });
        seasonal[2].SetTexture("_TokyoLane", turf);
        seasonal[2].SetVector("_TokyoLaneUV", uv);
        int count = 0;
        foreach (MeshFilter f in source)
        {
            string name = f.name;
            bool soil = name == "dirt_lm00" || name == "dirt_lm01";
            if (!soil && name != "turf_lm00" && name != "turf_lm01") continue;
            if (!f.sharedMesh || !f.sharedMesh.isReadable || f.sharedMesh.subMeshCount != 1)
                throw new InvalidDataException("Unexpected Tokyo surface " + name);
            Attach("Fuchu surface " + name, f.transform, f.sharedMesh, seasonal[soil ? 1 : 0]);
            count++;
        }
        if (count!=4) throw new InvalidDataException("Unexpected Tokyo surface count " + count);
        var rails = new TokyoTrackRails();
        rails.Bake(root, source, RailTops, (mesh, mat) =>
        {
            Own(mesh);
            Attach(mesh.name, root, mesh, mat);
        }, Load("TokyoTrackRail"), mat => Own(mat));
        grass = new TokyoTrackGrass(root, source, seasonal[2], plain, origin, width, jumps[0]);
        SetWeather(0,1);
        Debug.Log($"[TokyoTrack] surfaces={count} railTops={RailTops.Count} field=4MiB terrainFaces={grass.TurfFaces} survey=TKS2");
    }

    internal void SetWeather(int weather, int time)
    {
        if (disposed) return;
        var state = new Vector4(weather == 2 ? 1 : 0, weather == 3 ? 1 : 0,
                                time == 0 || time == 2 ? 1 : 0, time == 3 ? 1 : 0);
        foreach (Material mat in seasonal) mat.SetVector("_TokyoFinish", state);
    }

    internal void UpdateForCamera(Camera cam, bool immediate = false)
    {
        if (!disposed && cam && root && root.gameObject.activeInHierarchy)
            grass?.UpdateForCamera(cam, immediate);
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        grass?.Dispose();
        grass = null;
        foreach (GameObject go in additions) if (go) { go.SetActive(false); Obj.Destroy(go); }
        foreach (Obj x in owned) if (x) Obj.Destroy(x);
        additions.Clear();
        owned.Clear();
        RailTops.Clear();
    }
}
