using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Clock = System.Diagnostics.Stopwatch;
using V = UnityEngine.Vector3;
using Obj = UnityEngine.Object;

// Kyoto-only course microgeometry. Keep the two Fuchu tile radii and
// transition convention. Raised sand clusters and grass share one stream
// and one material. Nothing here creates a collision surface.
internal sealed class KyotoTrackTufts : IDisposable
{
    const int Cell=6, Fine=3, MaxNear=24, MaxFar=34, Cached=16;
    readonly Transform root;
    readonly Material grass;
    readonly byte[] turfPlan, sandPlan;
    readonly Vector2Int origin;
    readonly int width;
    readonly Plane[] planes=new Plane[6];
    readonly Dictionary<Vector2Int,Ground> cells=new Dictionary<Vector2Int,Ground>();
    readonly Dictionary<Vector3Int,Tile> drawn=new Dictionary<Vector3Int,Tile>();
    readonly List<(Vector3Int key, float cost)> near=new List<(Vector3Int,float)>(56);
    readonly List<(Vector3Int key, float cost)> far=new List<(Vector3Int,float)>(96);
    readonly HashSet<Vector3Int> wanted=new HashSet<Vector3Int>();
    readonly List<V> vertices=new List<V>(50544);
    readonly List<Color32> colours=new List<Color32>(50544);
    readonly List<Vector4> blade=new List<Vector4>(50544);
    readonly List<int> indices=new List<int>(105000);
    V previousEye, previousView;
    Camera last;
    bool pending;
    int tick, pendingTurn;
    internal int TurfFaces {get; private set;}
    internal int SandFaces {get; private set;}
    internal int ActiveGrains {get; private set;}
    internal int ActiveBlades {get; private set;}
    internal int ActiveTiles {get; private set;}

    // Convert native XZ triangles to precomputed barycentric coefficients
    // once. Compute signed heights using local differences to avoid losing
    // millimetres at the far ends of the 980 m site.
    readonly struct Face
    {
        readonly V a;
        readonly float du, dv, eu, ev, sx, sz;
        readonly V altitude;
        internal Face(V a,V b,V c,float inverse)
        {
            this.a=a;
            V u=b-a,v=c-a;
            du=v.z*inverse; dv=-v.x*inverse;
            eu=-u.z*inverse; ev=u.x*inverse;
            sx=du*u.y+eu*v.y; sz=dv*u.y+ev*v.y;
            altitude=new V(Reach(du,dv),Reach(eu,ev),Reach(du+eu,dv+ev));
        }
        static float Reach(float dx,float dz) => 1f/Mathf.Sqrt(dx*dx+dz*dz);
        internal float Y(float x,float z) => a.y+(x-a.x)*sx+(z-a.z)*sz;

        // Distances to all three edges, in horizontal metres. A tuft
        // entirely inside one triangle needs only its plane equation even
        // when each blade has a different root. Exact tests at the seams.
        internal float Margin(float x,float z)
        {
            float dx=x-a.x,dz=z-a.z;
            float i=dx*du+dz*dv,j=dx*eu+dz*ev;
            return Mathf.Min(Mathf.Min(i*altitude.x,j*altitude.y),(1f-i-j)*altitude.z);
        }
    }

    sealed class Ground
    {
        internal List<Face> turf, sand, paving;
        internal float bottom=float.MaxValue, top=float.MinValue;

        internal bool Locate(bool soil,float x,float z,out Face face,out float margin)
        {
            face=default; margin=-1f;
            var faces=soil?sand:turf;
            if (faces==null) return false;
            for (int i=0;i<faces.Count;i++)
            {
                var f=faces[i];
                float m=f.Margin(x,z);
                if (m<0f) continue;
                if (paving!=null)
                {
                    // The two KYT1 exclusions are 0.5 m above the ground.
                    // Also veto coincident walk paving and edge kerbs.
                    float y=f.Y(x,z)-.003f;
                    for (int j=0;j<paving.Count;j++)
                    {
                        var pave=paving[j];
                        float gap=-pave.Margin(x,z);
                        if (gap>=.20f || pave.Y(x,z)<y) continue;
                        if (gap<=0f) return false;
                        m=Mathf.Min(m,gap);
                    }
                }
                face=f; margin=m;
                return true;
            }
            return false;
        }
    }

    sealed class Tile
    {
        internal GameObject go;
        internal Mesh mesh;
        internal int count, grains, used, bytes;
        internal void Free()
        {
            if (go) { go.SetActive(false); Obj.Destroy(go); }
            if (mesh) Obj.Destroy(mesh);
        }
    }

    internal KyotoTrackTufts(Transform root,MeshFilter[] sources,Material grass,
                            byte[] turfPlan,byte[] sandPlan,Vector2Int origin,int width,V[] exclusions)
    {
        this.root=root; this.grass=grass;
        this.turfPlan=turfPlan; this.sandPlan=sandPlan;
        this.origin=origin; this.width=width;
        // The surveyed running surfaces are disjoint. Index both before
        // the much larger paving mesh. Add only overlapping paving cells.
        for (int pass=0;pass<3;pass++) foreach (var f in sources)
        {
            string n=f.name;
            bool selected=pass==0 ? (n=="turf_lm00"||n=="turf_lm01") :
                          pass==1 ? (n=="dirt_lm00"||n=="dirt_lm01") :
                                    (n=="base_lm00"||n=="base_lm01");
            if (!selected || !f.sharedMesh || !f.sharedMesh.isReadable) continue;
            Add(f,pass);
        }
        if (TurfFaces==0 || SandFaces==0) throw new InvalidOperationException("Kyoto track surfaces unavailable");
        for (int j=0;j<8;j+=4)
        {
            Index(exclusions[j],exclusions[j+1],exclusions[j+2],2);
            Index(exclusions[j],exclusions[j+2],exclusions[j+3],2);
        }
    }

    static Vector2Int Key(float x,float z) => new Vector2Int(Mathf.FloorToInt(x/Cell),Mathf.FloorToInt(z/Cell));

    void Add(MeshFilter f,int pass)
    {
        Mesh mesh=f.sharedMesh;
        V[] p=mesh.vertices;
        Matrix4x4 m=root.worldToLocalMatrix*f.transform.localToWorldMatrix;
        for (int i=0;i<p.Length;i++) p[i]=m.MultiplyPoint3x4(p[i]);
        int[] ix=mesh.triangles;
        for (int i=0;i<ix.Length;i+=3) Index(p[ix[i]],p[ix[i+1]],p[ix[i+2]],pass);
    }

    void Index(V a,V b,V c,int pass)
    {
        V n=V.Cross(b-a,c-a);
        if (Mathf.Abs(n.y)<.000002f || n.y*n.y<.19f*n.sqrMagnitude) return;
        var face=new Face(a,b,c,-1f/n.y);
        V lo=V.Min(a,V.Min(b,c)), hi=V.Max(a,V.Max(b,c));
        // A centre owns the entire tuft. Include its neighbours even when
        // the outer leaf or sand rim lies across a tile boundary.
        var k=Key(lo.x-.2f,lo.z-.2f); var end=Key(hi.x+.2f,hi.z+.2f);
        if (pass==0) TurfFaces++;
        if (pass==1) SandFaces++;
        for (int z=k.y;z<=end.y;z++) for (int x=k.x;x<=end.x;x++)
        {
            if (face.Margin((x+.5f)*Cell,(z+.5f)*Cell)<-4.53f) continue;
            var key=new Vector2Int(x,z);
            if (!cells.TryGetValue(key,out Ground cell))
            {
                if (pass==2) continue;
                cells.Add(key,cell=new Ground());
            }
            if (pass==2) { (cell.paving ??= new List<Face>()).Add(face); continue; }
            if (pass==0) (cell.turf ??= new List<Face>(4)).Add(face);
            else (cell.sand ??= new List<Face>(4)).Add(face);
            cell.bottom=Mathf.Min(cell.bottom,lo.y);
            cell.top=Mathf.Max(cell.top,hi.y);
        }
    }

    // Same encoded grazing angle and harrow pass as the ground shader.
    // Cell-centred headings vary by less than a degree over a metre on the
    // running bends. The shader applies the continuous nap to each tip.
    V Heading(bool soil,float x,float z,out bool jump)
    {
        var field=soil?sandPlan:turfPlan;
        int u=Mathf.FloorToInt(x)-origin.x, v=Mathf.FloorToInt(z)-origin.y;
        if ((uint)u>=(uint)width || (uint)v>=(uint)(field.Length/(width*4)))
        {
            jump=false;
            return V.zero;
        }
        int i=4*(v*width+u);
        jump=!soil && field[i]==255 && field[i+1]==255;
        return new V(field[i+2]-128f,0f,field[i+3]-128f)*(1f/127f);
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

    void Face3(int a,int b,int c)
    {
        indices.Add(a); indices.Add(b); indices.Add(c);
    }

    void Leaf(V p,V direction,float h,float span,V lean,Color32 tint,float layer,int bends,float twist)
    {
        int i=vertices.Count;
        V side=new V(-direction.z*span*.5f,0,direction.x*span*.5f);
        Point(p,-side,tint,layer,0);
        Point(p,side,tint,layer,255);
        // A short clipped underlayer fills between tall bent leaves.
        // Twist opposite margins at each joint to break flat highlights.
        for (int j=1;j<=bends;j++)
        {
            float t=bends==1? .57f:.35f*j;
            V stem=V.up*(h*t)+lean*(t*t);
            V half=side*(1f-.64f*t*t)+direction*(span*t*twist);
            Point(p,stem-half,tint,layer+t,0);
            Point(p,stem+half,tint,layer+t,255);
            Face3(i,i+1,i+2);
            Face3(i+1,i+3,i+2);
            i+=2;
        }
        Point(p,V.up*h+lean,tint,layer+1f,128);
        Face3(i,i+1,i+2);
    }

    // A loose aggregate, not a boulder. The four irregular skirt points
    // intersect the actual sand plane and the two ridges follow the rake.
    // TEXCOORD.w=4..5 selects the wind-free mineral path in KyotoTrackBlades.
    void Grain(V p,V axis,float length,float h,Color32 tint,ref Pattern rng)
    {
        int i=vertices.Count;
        V a=axis*length,b=new V(-a.z,0,a.x)*(.47f+.41f*rng.Draw());
        Point(p,-a,tint,4f,128);
        Point(p,b-a*.14f,tint,4f,255);
        Point(p,a,tint,4f,128);
        Point(p,-b+a*.21f,tint,4f,0);
        Point(p,V.up*h-a*.27f+b*.09f,tint,5f,153);
        Point(p,V.up*h*(.61f+.32f*rng.Draw())+a*.41f-b*.08f,tint,4.82f,113);
        Face3(i,i+1,i+4); Face3(i+1,i+5,i+4); Face3(i+1,i+2,i+5);
        Face3(i+2,i+3,i+5); Face3(i+3,i+4,i+5); Face3(i+3,i,i+4);
    }

    // Paired with tuftShade in KyotoTrackGround so the little hollows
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

    void Aggregate(Ground cell,float x,float z,Face f,float margin,ref Pattern rng,Tile tile)
    {
        V along=Heading(true,x,z,out _);
        int count=1+(int)(4f*rng.Draw()*rng.Draw());
        for (int j=0;j<count;j++)
        {
            float theta=6.283185f*rng.Draw();
            V scatter=new V(Mathf.Cos(theta),0,Mathf.Sin(theta));
            float r=(j==0?0f:.011f+.025f*rng.Draw());
            float u=x+scatter.x*r,v=z+scatter.z*r;
            float rough=rng.Draw();
            float length=.0028f+.0086f*rough*rough;
            Face baseFace=f;
            if (margin<.051f &&
                (!cell.Locate(true,u,v,out baseFace,out float gap) || gap<length*1.12f)) continue;
            float tint=.71f+.46f*rng.Draw();
            byte red=(byte)(173f*tint);
            var paint=new Color32(red,(byte)(145f*tint),(byte)((99f+13f*rng.Draw())*tint),255);
            var axis=along+scatter*(.27f+.67f*rng.Draw());
            axis=axis.sqrMagnitude<.045f?scatter:axis.normalized;
            float buried=.00037f;
            var p=new V(u,baseFace.Y(u,v)-buried,v);
            Grain(p,axis,length,buried+length*(.31f+.43f*rng.Draw()),paint,ref rng);
            tile.grains++;
        }
    }

    void Tuft(Ground cell,float x,float z,bool fine,Face face,float margin,ref Pattern rng,Tile tile)
    {
        float patch=Mathf.PerlinNoise(x*.48f,z*.53f);
        if (!fine && rng.Draw()>.78f+.32f*patch) return;
        V heading=Heading(false,x,z,out bool jumps);
        float tint=.81f+.205f*rng.Draw()+.15f*patch;
        float heightScale=.84f+.19f*patch+.14f*rng.Draw();
        bool straw=rng.Draw()<.031f;
        float turn=rng.Draw()*6.283185f;
        V axis=new V(Mathf.Cos(turn),0,Mathf.Sin(turn));
        int n=fine?7+(int)(2.99f*rng.Draw()):5;
        for (int j=0;j<n;j++)
        {
            // Golden angle phyllotaxis, one sin/cos pair per tuft.
            axis=new V(-.7373689f*axis.x-.6754903f*axis.z,0,.6754903f*axis.x-.7373689f*axis.z);
            bool low=j>=(fine?4:3);
            float spread=low? .018f+.028f*rng.Draw():.002f+.019f*rng.Draw();
            float u=x+axis.x*spread,v=z+axis.z*spread;
            bool rye=!low && !jumps && rng.Draw()<.31f;
            float h=(low? .022f+.036f*rng.Draw():rye? .076f+.037f*rng.Draw():.051f+.031f*rng.Draw())*heightScale;
            float span=low? .0054f+.0044f*rng.Draw():rye? .0039f+.0028f*rng.Draw():.0048f+.0033f*rng.Draw();
            V lean=axis*(h*(.21f+.48f*rng.Draw()))+heading*(h*(.048f+.16f*rng.Draw()));
            var support=face;
            if (margin<.20f)
            {
                if (!cell.Locate(false,u,v,out support,out _)) continue;
                if (!cell.Locate(false,u+lean.x,v+lean.z,out _,out _)) continue;
            }
            float shade=tint*(.92f+.17f*rng.Draw())*(low? .94f:1f);
            var colour=new Color32((byte)((straw?159:rye?101:93)*shade),
                                   (byte)((straw?147:rye?166:146)*shade),
                                   (byte)((straw?66:rye?77:57)*shade),255);
            var p=new V(u,support.Y(u,v)-.0022f,v);
            int bends=low?0:fine&&j<2?2:1;
            Leaf(p,axis,h,span,lean,colour,fine?2:0,bends,.82f*(rng.Draw()-.5f));
            tile.count++;
        }
    }

    Tile Build(Vector3Int key)
    {
        var tile=new Tile();
        bool fine=key.z==1;
        int size=fine ? Fine : Cell, grid=fine ? 36 : 28;
        float step=(float)size/grid, x0=key.x*size, z0=key.y*size;
        if (!cells.TryGetValue(Key(x0+.5f,z0+.5f),out var cell)) return tile;
        var rng=new Pattern(key);
        vertices.Clear(); colours.Clear(); blade.Clear(); indices.Clear();
        // Fine bound: 36^2 * max(2*7 + 2*5 + 5*3, 4*6) = 50,544
        // vertices. No UInt32 index buffer even in a mixed transition tile.
        for (int row=0;row<grid;row++) for (int col=0;col<grid;col++)
        {
            Vector2 offset=fine ? Jitter(key.x*grid+col,key.y*grid+row) :
                                  new Vector2(.10f+.80f*rng.Draw(),.10f+.80f*rng.Draw());
            float x=x0+(col+offset.x)*step;
            float z=z0+(row+offset.y)*step;
            if (cell.Locate(false,x,z,out var face,out float margin))
                Tuft(cell,x,z,fine,face,margin,ref rng,tile);
            else if (fine && cell.Locate(true,x,z,out face,out margin))
                Aggregate(cell,x,z,face,margin,ref rng,tile);
        }
        if (vertices.Count==0) return tile;
        tile.bytes=vertices.Count*32+indices.Count*2;
        tile.mesh=new Mesh{name="Yodo track microgeometry"};
        tile.mesh.SetVertices(vertices);
        tile.mesh.SetColors(colours);
        tile.mesh.SetUVs(0,blade);
        tile.mesh.SetTriangles(indices,0,true);
        var bounds=tile.mesh.bounds;
        bounds.Expand(.22f);
        tile.mesh.bounds=bounds;
        tile.mesh.UploadMeshData(true);
        tile.go=new GameObject(fine?"Yodo turf and sand":"Yodo turf");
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
            if (!cells.TryGetValue(Key(x,z),out Ground cell) || (!fine && cell.turf==null)) continue;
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
        ActiveGrains=ActiveBlades=ActiveTiles=0;
        foreach (var item in drawn)
        {
            var tile=item.Value;
            bool show=wanted.Contains(item.Key);
            if (tile.go && tile.go.activeSelf!=show) tile.go.SetActive(show);
            if (show)
            {
                tile.used=tick;
                if (tile.go) { ActiveBlades+=tile.count; ActiveGrains+=tile.grains; ActiveTiles++; }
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
            if (tile.go) { ActiveTiles++; ActiveBlades+=tile.count; ActiveGrains+=tile.grains; }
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
            Debug.Log($"[KyotoTufts] active={ActiveTiles} blades={ActiveBlades} grains={ActiveGrains} cached={drawn.Count-ActiveTiles}");
    }

    public void Dispose()
    {
        foreach (var tile in drawn.Values) tile.Free();
        drawn.Clear();
        cells.Clear();
    }
}
