using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Clock = System.Diagnostics.Stopwatch;
using V = UnityEngine.Vector3;
using Obj = UnityEngine.Object;

// Two nested sets of world-anchored blades. Only the active camera's
// neighbourhood exists as geometry. Stable seeds and buried, individually
// sampled roots prevent a camera move from replanting the turf.
internal sealed class TokyoTrackGrass : IDisposable
{
    const int Cell=6, Fine=3, MaxNear=24, MaxFar=34, Cached=16;
    readonly Transform root;
    readonly Material grass;
    readonly BitArray jumpTurf;
    readonly Vector2Int origin;
    readonly int width;
    readonly Vector4 water;
    readonly Plane[] planes=new Plane[6];
    readonly Dictionary<Vector2Int,Ground> cells=new Dictionary<Vector2Int,Ground>();
    readonly Dictionary<Vector3Int,Tile> drawn=new Dictionary<Vector3Int,Tile>();
    readonly List<(Vector3Int key, float cost)> near=new List<(Vector3Int,float)>(56);
    readonly List<(Vector3Int key, float cost)> far=new List<(Vector3Int,float)>(96);
    readonly HashSet<Vector3Int> wanted=new HashSet<Vector3Int>();
    readonly List<V> vertices=new List<V>(45360);
    readonly List<Color32> colours=new List<Color32>(45360);
    readonly List<Vector4> blade=new List<Vector4>(45360);
    readonly List<int> indices=new List<int>(97200);
    V previousEye, previousView;
    Camera last;
    bool pending;
    int tick, pendingTurn;
    internal int TurfFaces {get; private set;}
    internal int ActiveBlades {get; private set;}
    internal int ActiveTiles {get; private set;}

    // Convert native XZ triangles to precomputed barycentric coefficients
    // once. Compute signed heights using local differences to avoid losing
    // millimetres at the far ends of the 980 m site.
    readonly struct Face
    {
        readonly V a, u, v;
        readonly float du, dv, eu, ev;
        internal Face(V a,V b,V c,float inverse)
        {
            this.a=a;
            u=b-a; v=c-a;
            du=v.z*inverse; dv=-v.x*inverse;
            eu=-u.z*inverse; ev=u.x*inverse;
        }
        internal bool At(float x, float z, out float h)
        {
            float dx=x-a.x, dz=z-a.z;
            float i=dx*du+dz*dv,j=dx*eu+dz*ev;
            h=a.y+i*u.y+j*v.y;
            return i>=-1e-6f && j>=-1e-6f && i+j<=1.000001f;
        }
    }

    sealed class Ground
    {
        internal readonly List<Face> grass=new List<Face>(4);
        internal List<Face> sand, paving;
        internal float bottom=float.MaxValue, top=float.MinValue;
        static bool Covered(List<Face> faces, float x, float z, float height)
        {
            if (faces!=null)
                foreach (Face t in faces) if (t.At(x,z,out float y) && y>=height) return true;
            return false;
        }
        internal bool At(float x, float z, out float y)
        {
            y=float.MinValue;
            foreach (Face t in grass)
                if (t.At(x,z,out float h) && h>y) y=h;
            return y>float.MinValue && !Covered(sand,x,z,y-.012f) && !Covered(paving,x,z,y+.018f);
        }
    }

    sealed class Tile
    {
        internal GameObject go;
        internal Mesh mesh;
        internal int count, used, bytes;
        internal void Free()
        {
            if (go) { go.SetActive(false); Obj.Destroy(go); }
            if (mesh) Obj.Destroy(mesh);
        }
    }

    internal TokyoTrackGrass(Transform root,MeshFilter[] sources,Material grass,
                            BitArray jumpTurf,Vector2Int origin,int width,Vector4 water,Func<Vector2,bool> extraLawn=null)
    {
        this.root=root; this.grass=grass; this.jumpTurf=jumpTurf;
        this.origin=origin; this.width=width; this.water=water;
        // Only create cells that intersect the turf's triangle envelopes.
        // The base layer is much larger. Retain its veto only in these cells.
        for (int pass=0;pass<3;pass++) foreach (var f in sources)
        {
            string n=f.name;
            bool selected=pass==0 ? (n=="turf_lm00"||n=="turf_lm01") :
                          pass==1 ? (n=="dirt_lm00"||n=="dirt_lm01") :
                                    (n=="base_lm00"||n=="base_lm01");
            if (extraLawn!=null && (n=="base_lm00"||n=="base_lm01")) {
                // Sample genuine lawn UV islands. Raised paving in the same
                // renderer vetoes blades even when it is only 1 cm higher.
                if(pass<2 && f.sharedMesh && f.sharedMesh.isReadable) Add(f,pass,extraLawn);
                continue;
            }
            if (!selected || !f.sharedMesh || !f.sharedMesh.isReadable) continue;
            Add(f,pass);
        }
        if (TurfFaces==0) throw new InvalidOperationException("Tokyo ground unavailable");
    }

    static Vector2Int Key(float x,float z) => new Vector2Int(Mathf.FloorToInt(x/Cell),Mathf.FloorToInt(z/Cell));

    void Add(MeshFilter f,int pass,Func<Vector2,bool> extraLawn=null)
    {
        Mesh mesh=f.sharedMesh;
        V[] p=mesh.vertices;
        Matrix4x4 m=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
        for (int i=0;i<p.Length;i++) p[i]=m.MultiplyPoint3x4(p[i]);
        int[] ix=mesh.triangles;
        var uv=extraLawn==null?null:mesh.uv;
        for (int i=0;i<ix.Length;i+=3)
        {
            if(extraLawn!=null && extraLawn((uv[ix[i]]+uv[ix[i+1]]+uv[ix[i+2]])/3)!=(pass==0))continue;
            V a=p[ix[i]], b=p[ix[i+1]], c=p[ix[i+2]];
            V n=V.Cross(b-a,c-a);
            if (Mathf.Abs(n.y)<.000002f || n.y*n.y<.19f*n.sqrMagnitude) continue;
            var face=new Face(a,b,c,-1f/n.y);
            V lo=V.Min(a,V.Min(b,c)), hi=V.Max(a,V.Max(b,c));
            var k=Key(lo.x,lo.z); var end=Key(hi.x,hi.z);
            if (pass==0) TurfFaces++;
            for (int z=k.y;z<=end.y;z++) for (int x=k.x;x<=end.x;x++)
            {
                var key=new Vector2Int(x,z);
                if (!cells.TryGetValue(key,out Ground cell))
                {
                    if (pass!=0) continue;
                    cells.Add(key,cell=new Ground());
                }
                if (pass==0)
                {
                    cell.grass.Add(face);
                    cell.bottom=Mathf.Min(cell.bottom,lo.y);
                    cell.top=Mathf.Max(cell.top,hi.y);
                }
                else if (pass==1) (cell.sand ??= new List<Face>()).Add(face);
                else (cell.paving ??= new List<Face>()).Add(face);
            }
        }
    }

    bool JumpCourse(float x, float z)
    {
        int u=Mathf.FloorToInt(x)-origin.x, v=Mathf.FloorToInt(z)-origin.y;
        return (uint)u<(uint)width && (uint)v<(uint)(jumpTurf.Length/width) && jumpTurf[v*width+u];
    }

    bool Root(Ground cell, float x, float z, bool jumps, out float y)
    {
        y=0;
        if (jumps)
        {
            // Obstacle 1. Leave both narrow lips and the 2.70 m water
            // surface bare. The cross-course dimension is from Park.
            float dx=x-water.x, dz=z-water.y;
            float along=dx*water.z+dz*water.w;
            if (along>.59f && along<3.41f && Mathf.Abs(dx*water.w-dz*water.z)<8.82f) return false;
        }
        return cell.At(x,z,out y);
    }

    struct Pattern
    {
        uint seed;
        internal Pattern(Vector3Int key)
        {
            seed=unchecked((uint)(key.x*73856093 ^ key.y*19349663 ^ (key.z+179)*83492791)) | 1u;
        }
        internal float Draw()
        {
            uint s=seed;
            s^=s<<13; s^=s>>17; s^=s<<5;
            seed=s;
            return (s&0x00ffffffu)*(1f/16777216f);
        }
    }

    void Point(V rootPoint,V d,Color32 tint,float tip,byte side)
    {
        vertices.Add(rootPoint+d);
        tint.a=side;
        colours.Add(tint);
        blade.Add(new Vector4(d.x,d.y,d.z,tip));
    }

    void Leaf(V p,V direction,float h,float span,float lean,Color32 tint,float layer)
    {
        int i=vertices.Count;
        V side=new V(-direction.z*span*.5f,0,direction.x*span*.5f);
        Point(p,-side,tint,layer,0);
        Point(p,side,tint,layer,255);
        if (layer>0)
        {
            // Two bends on the close layer, with the tip following a
            // quadratic arc. A blade stays broad until its upper third.
            V lower=V.up*(h*.34f)+direction*(lean*.088f);
            Point(p,lower-side*.94f,tint,layer+.34f,0);
            Point(p,lower+side*.94f,tint,layer+.34f,255);
            indices.Add(i); indices.Add(i+1); indices.Add(i+2);
            indices.Add(i+1); indices.Add(i+3); indices.Add(i+2);
            i+=2;
        }
        float t=layer>0 ? .697f : .569f;
        V mid=V.up*(h*t)+direction*(lean*t*t);
        float w=layer>0 ? .69f : .77f;
        Point(p,mid-side*w,tint,layer+t,0);
        Point(p,mid+side*w,tint,layer+t,255);
        Point(p,V.up*h+direction*lean,tint,layer+1f,128);
        indices.Add(i); indices.Add(i+1); indices.Add(i+2);
        indices.Add(i+1); indices.Add(i+3); indices.Add(i+2);
        indices.Add(i+2); indices.Add(i+3); indices.Add(i+4);
    }

    // Paired with tuftShade in TokyoTrackGround so the little hollows
    // between clumps and the bases of the blades line up, even on slopes.
    static Vector2 Jitter(int x,int z)
    {
        unchecked
        {
            uint s=((uint)x*1034215477u ^ (uint)z*1541534247u)+748133871u;
            s^=s>>16; s*=2246822519u; s^=s>>13;
            return new Vector2(s&65535u,s>>16)*(.72f/65535f)+Vector2.one*.14f;
        }
    }

    Tile Build(Vector3Int key)
    {
        var tile=new Tile();
        bool fine=key.z==1;
        int size=fine ? Fine : Cell, grid=fine ? 36 : 25, leaves=fine ? 5 : 4;
        float step=(float)size/grid, x0=key.x*size, z0=key.y*size;
        if (!cells.TryGetValue(Key(x0+.5f,z0+.5f),out var cell)) return tile;
        var rng=new Pattern(key);
        vertices.Clear(); colours.Clear(); blade.Clear(); indices.Clear();
        for (int row=0;row<grid;row++) for (int col=0;col<grid;col++)
        {
            Vector2 offset=fine ? Jitter(key.x*grid+col,key.y*grid+row) :
                                  new Vector2(.10f+.80f*rng.Draw(),.10f+.80f*rng.Draw());
            float x=x0+(col+offset.x)*step;
            float z=z0+(row+offset.y)*step;
            bool jumps=JumpCourse(x,z);
            if (!Root(cell,x,z,jumps,out _)) continue;
            float patch=Mathf.PerlinNoise(x*.48f,z*.53f);
            if (!fine && rng.Draw()>.73f+.31f*patch) continue;
            float tint=.82f+.25f*rng.Draw()+.094f*patch;
            bool straw=rng.Draw()<.043f;
            float turn=rng.Draw()*6.283185f;
            for (int i=0;i<leaves;i++)
            {
                float angle=turn+i*2.399963f+.67f*(rng.Draw()-.5f);
                V axis=new V(Mathf.Cos(angle),0,Mathf.Sin(angle));
                float spread=(.003f+.036f*rng.Draw())*(fine ? .69f:1f);
                float u=x+axis.x*spread,v=z+axis.z*spread;
                // Keep roots in the tile owning the sampling lattice. Even
                // the last blade of a clump gets its own support test.
                if (u<x0 || v<z0 || u>=x0+size || v>=z0+size || !Root(cell,u,v,jumps,out float y)) continue;
                bool rye=!jumps && rng.Draw()<(fine ? .24f:.32f);
                float height=rye ? .088f+.047f*rng.Draw():(fine ? .042f:.052f)+.034f*rng.Draw();
                float span=rye ? .0041f+.0029f*rng.Draw():.0051f+.0034f*rng.Draw();
                float shade=tint*(.93f+.17f*rng.Draw());
                var colour=new Color32((byte)((straw?158:rye?106:96)*shade),
                                       (byte)((straw?148:rye?170:150)*shade),
                                       (byte)((straw?69:rye?76:56)*shade),255);
                Leaf(new V(u,y-.0022f,v),axis,height,span,height*(.22f+.68f*rng.Draw()),colour,fine?2:0);
            }
        }
        if (vertices.Count==0) return tile;
        tile.count=vertices.Count/(fine?7:5);
        tile.bytes=vertices.Count*32+indices.Count*2; // 32 bytes/vertex plus 16-bit indices
        tile.mesh=new Mesh{name="Fuchu bent blades"};
        tile.mesh.SetVertices(vertices);
        tile.mesh.SetColors(colours);
        tile.mesh.SetUVs(0,blade);
        tile.mesh.SetTriangles(indices,0,true);
        var bounds=tile.mesh.bounds;
        bounds.Expand(.22f);
        tile.mesh.bounds=bounds;
        tile.mesh.UploadMeshData(true);
        tile.go=new GameObject(fine?"Fuchu short grass":"Fuchu grass");
        tile.go.transform.SetParent(root,false);
        tile.go.AddComponent<MeshFilter>().sharedMesh=tile.mesh;
        var r=tile.go.AddComponent<MeshRenderer>();
        r.sharedMaterial=grass;
        r.shadowCastingMode=ShadowCastingMode.Off;
        r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;
        r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return tile;
    }

    void Scan(V eye,bool fine)
    {
        var queue=fine ? near : far;
        int size=fine ? Fine : Cell;
        int cap=fine ? MaxNear : MaxFar;
        float radius=fine ? 9.4f : 24.5f;
        queue.Clear();
        int minX=Mathf.FloorToInt((eye.x-radius)/size), maxX=Mathf.FloorToInt((eye.x+radius)/size);
        int minZ=Mathf.FloorToInt((eye.z-radius)/size), maxZ=Mathf.FloorToInt((eye.z+radius)/size);
        for (int iz=minZ;iz<=maxZ;iz++) for (int ix=minX;ix<=maxX;ix++)
        {
            float x=(ix+.5f)*size, z=(iz+.5f)*size;
            if (!cells.TryGetValue(Key(x,z),out Ground cell)) continue;
            V center=new V(x,(cell.top+cell.bottom)*.5f,z);
            V extent=new V(size+.5f,cell.top-cell.bottom+.6f,size+.5f);
            var bounds=new Bounds(center,extent);
            float distance=bounds.SqrDistance(eye);
            if (distance>radius*radius) continue;
            if (distance>12f && !GeometryUtility.TestPlanesAABB(planes,new Bounds(root.TransformPoint(center),extent))) continue;
            var key=new Vector3Int(ix,iz,fine?1:0);
            float cost=distance;
            if (drawn.TryGetValue(key,out Tile tile) && tile.used==tick-1) cost-=fine?1.4f:5f;
            queue.Add((key,cost));
        }
        queue.Sort((a,b)=>a.cost.CompareTo(b.cost));
        if (queue.Count>cap) queue.RemoveRange(cap,queue.Count-cap);
        foreach (var entry in queue) wanted.Add(entry.key);
    }

    void Trim()
    {
        int bytes=0, count=0;
        ActiveBlades=ActiveTiles=0;
        foreach (var item in drawn)
        {
            var tile=item.Value;
            bool show=wanted.Contains(item.Key);
            if (tile.go && tile.go.activeSelf!=show) tile.go.SetActive(show);
            if (show)
            {
                tile.used=tick;
                if (tile.go) { ActiveBlades+=tile.count; ActiveTiles++; }
            }
            else { bytes+=tile.bytes; count++; }
        }
        while (count>Cached || bytes>12*1024*1024)
        {
            int oldest=int.MaxValue;
            Vector3Int key=default;
            foreach (var item in drawn)
                if (item.Value.used<oldest && item.Value.used!=tick) { oldest=item.Value.used; key=item.Key; }
            Tile tile=drawn[key];
            bytes-=tile.bytes;
            count--;
            tile.Free();
            drawn.Remove(key);
        }
    }

    bool Fill(List<(Vector3Int key,float cost)> queue, int budget,long deadline)
    {
        foreach (var entry in queue)
        {
            if (drawn.ContainsKey(entry.key)) continue;
            if (budget--<=0 || Clock.GetTimestamp()>=deadline) return true;
            Tile tile=Build(entry.key);
            tile.used=tick;
            drawn.Add(entry.key,tile);
            if (tile.go) { ActiveTiles++; ActiveBlades+=tile.count; }
        }
        return false;
    }

    internal void UpdateForCamera(Camera camera,bool immediate)
    {
        V eye=root.InverseTransformPoint(camera.transform.position), forward=camera.transform.forward;
        bool moved=last!=camera || (previousEye-eye).sqrMagnitude>.64f || V.Dot(forward,previousView)<.982f;
        if (!pending && !moved && !immediate) return;
        long start=Clock.GetTimestamp();
        if (moved || immediate)
        {
            previousEye=eye; previousView=forward; last=camera; tick++;
            GeometryUtility.CalculateFrustumPlanes(camera,planes);
            wanted.Clear();
            Scan(eye,true);
            Scan(eye,false);
            Trim();
        }
        // Bound construction work even on a 1 km camera warp. A synchronous
        // photo asks explicitly for the current set to be finished now.
        long deadline=immediate ? long.MaxValue : start+Clock.Frequency*24/10000;
        int budget=immediate ? MaxFar+MaxNear : 3;
        bool first=(pendingTurn++&1)==0;
        bool a=Fill(first?near:far,budget,deadline);
        bool b=Fill(first?far:near,budget,deadline);
        pending=a||b;
        if (immediate && moved)
            Debug.Log($"[TokyoGrass] active={ActiveTiles} blades={ActiveBlades} cached={drawn.Count-ActiveTiles}");
    }

    public void Dispose()
    {
        foreach (var tile in drawn.Values) tile.Free();
        drawn.Clear();
        cells.Clear();
    }
}
