using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// Hanshin only: sample the original turf and the exact original planted atlas
// triangles. No replacement terrain, height field, track spline or collider.
internal sealed class HanshinNature:MonoBehaviour {
    const float Cell=8f, GrassRadius=27f, LeafRadius=24f, PlantRadius=34f;
    const int Grid=32, BladeCount=4, MaxCells=44, MaxPlants=30;
    const float FineCell=2f,FineRadius=8f; const int FineGrid=23,FineBlades=5,MaxFine=40;
    enum HitKind { Turf,Dirt,Paving,Leaves }
    struct Triangle {
        internal V a,b,c,n;
        internal Vector2 ta,tb,tc;
        internal float area,den;
        internal int seed;
        internal Triangle(V a,V b,V c,int seed){
            this.a=a;this.b=b;this.c=c;this.seed=seed;ta=tb=tc=Vector2.zero;
            var cross=V.Cross(b-a,c-a);area=cross.magnitude*.5f;n=cross.normalized;
            den=(b.z-c.z)*(a.x-c.x)+(c.x-b.x)*(a.z-c.z);
        }
        internal bool Height(float x,float z,out float y){
            y=0;
            if(Mathf.Abs(den)<1e-7f)return false;
            float u=((b.z-c.z)*(x-c.x)+(c.x-b.x)*(z-c.z))/den;
            float v=((c.z-a.z)*(x-c.x)+(a.x-c.x)*(z-c.z))/den;
            float w=1-u-v;
            if(u<-.00001f||v<-.00001f||w<-.00001f)return false;
            y=u*a.y+v*b.y+w*c.y;return true;
        }
        internal V Sample(float u,float v){
            if(u+v>1){u=1-u;v=1-v;}
            return a+(b-a)*u+(c-a)*v;
        }
        internal Vector2 SampleUV(float u,float v){if(u+v>1){u=1-u;v=1-v;}return ta+(tb-ta)*u+(tc-ta)*v;}
    }
    sealed class Geometry {
        internal readonly List<V> p=new List<V>(),normal=new List<V>(),delta=new List<V>();
        internal readonly List<Vector2> tags=new List<Vector2>(), nativeUV=new List<Vector2>();
        internal readonly List<Color32> colors=new List<Color32>();
        internal readonly List<int> ix=new List<int>();
        internal void Point(V q,V n,Color32 c,V anchor,float sway,float kind,Vector2 atlas=default){
            p.Add(q);normal.Add(n);colors.Add(c);tags.Add(new Vector2(sway,kind));nativeUV.Add(atlas);delta.Add(q-anchor);
        }
        internal void Triangle(V a,V b,V c,V anchor,float sway,float kind,Color32 col,Vector2 atlas=default){
            V n=V.Cross(b-a,c-a);if(n.sqrMagnitude<1e-12f)return;n.Normalize();
            int k=p.Count;Point(a,n,col,anchor,sway,kind,atlas);Point(b,n,col,anchor,sway,kind,atlas);Point(c,n,col,anchor,sway,kind,atlas);
            ix.Add(k);ix.Add(k+1);ix.Add(k+2);
        }
        internal void Blade(V root,V side,V axis,float h,float width,float lean,Color32 baseColor,Color32 tipColor,float kind=0){
            V n=V.Cross(side,V.up).normalized;int i=p.Count;
            var middle=root+V.up*(h*.59f)+axis*(lean*.24f);
            var tip=root+V.up*h+axis*lean;
            Point(root-side*width*.5f,n,baseColor,root,0,kind);
            Point(root+side*width*.5f,n,baseColor,root,0,kind);
            Point(middle-side*width*.36f,n,tipColor,root,.44f,kind);
            Point(middle+side*width*.36f,n,tipColor,root,.44f,kind);
            Point(tip,n,tipColor,root,1,kind);
            ix.Add(i);ix.Add(i+1);ix.Add(i+2);ix.Add(i+1);ix.Add(i+3);ix.Add(i+2);ix.Add(i+2);ix.Add(i+3);ix.Add(i+4);
        }
        // Folded four-triangle leaf. The central rib protrudes above both
        // lobes so a close oblique or rainy view still has actual depth.
        internal void Leaf(V p0,V outward,V direction,float length,float width,Color32 c,float kind,Vector2 atlas=default){
            direction=V.ProjectOnPlane(direction,outward).normalized;
            if(direction.sqrMagnitude<.1f)direction=V.Cross(outward,Mathf.Abs(outward.y)>.9f?V.right:V.up).normalized;
            V across=V.Cross(outward,direction).normalized;
            // Rounded, tapered outline and subtly raised midrib: no hard,
            // detached diamond/paper triangles on the hedge.
            V root=p0-direction*length*.50f,tip=p0+direction*length*.50f+outward*length*.06f;
            V rear=p0-direction*length*.23f,front=p0+direction*length*.19f;
            V left0=rear-across*width*.39f,left1=front-across*width*.46f;
            V right0=rear+across*width*.39f,right1=front+across*width*.46f;
            V rib=p0+outward*width*.13f;
            Triangle(root,left0,rib,p0,.5f,kind,Shade(c,.98f),atlas);
            Triangle(left0,left1,rib,p0,.6f,kind,c,atlas);
            Triangle(left1,tip,rib,p0,.78f,kind,Shade(c,1.04f),atlas);
            Triangle(root,rib,right0,p0,.5f,kind,Shade(c,.95f),atlas);
            Triangle(right0,rib,right1,p0,.6f,kind,Shade(c,.97f),atlas);
            Triangle(right1,rib,tip,p0,.78f,kind,c,atlas);
        }
        internal void Tube(V a,V b,float ra,float rb,int sides,Color32 c){
            V along=(b-a).normalized;if(along.sqrMagnitude<.5f)return;
            V x=V.Cross(along,Mathf.Abs(along.y)>.91f?V.right:V.up).normalized,z=V.Cross(along,x).normalized;
            for(int i=0;i<sides;i++){
                float t=i*Mathf.PI*2/sides,u=(i+1)*Mathf.PI*2/sides;
                V n0=x*Mathf.Cos(t)+z*Mathf.Sin(t),n1=x*Mathf.Cos(u)+z*Mathf.Sin(u);
                V p0=a+n0*ra,p1=a+n1*ra,p2=b+n1*rb,p3=b+n0*rb;
                // wood does not move or fade
                Triangle(p0,p1,p2,a,0,3,c);Triangle(p0,p2,p3,a,0,3,c);
            }
            // actual caps (no open cylinder cross-section near the avatar)
            for(int i=0;i<sides;i++){
                float t=i*Mathf.PI*2/sides,u=(i+1)*Mathf.PI*2/sides;
                V n0=x*Mathf.Cos(t)+z*Mathf.Sin(t),n1=x*Mathf.Cos(u)+z*Mathf.Sin(u);
                Triangle(a,a+n1*ra,a+n0*ra,a,0,3,c);
                Triangle(b,b+n0*rb,b+n1*rb,b,0,3,c);
            }
        }
        internal void Crown(V center,V radii,int seed,int rings,int sides,Color32 c,int leafCount){
            rings=Mathf.Min(12,rings+3);sides=Mathf.Min(17,sides+5);var r=new System.Random(seed);var v=new V[rings+1,sides];
            float phase=Range(r,0,6.283f);
            for(int j=0;j<=rings;j++)for(int i=0;i<sides;i++){
                float angle=(j/(float)rings-.5f)*Mathf.PI,a=i*2*Mathf.PI/sides+phase;
                V n=new V(Mathf.Cos(angle)*Mathf.Cos(a),Mathf.Sin(angle),Mathf.Cos(angle)*Mathf.Sin(a));
                float k=j==0||j==rings?1:Range(r,.88f,1.055f);v[j,i]=center+V.Scale(n,radii)*k;
            }
            for(int j=0;j<rings;j++)for(int i=0;i<sides;i++){
                int k=(i+1)%sides;
                void Smooth(V a,V b,V d){
                    if(V.Cross(b-a,d-a).sqrMagnitude<1e-10f)return;int first=p.Count;
                    foreach(V q in new[]{a,b,d}){
                        V x=q-center,n=new V(x.x/Mathf.Max(.01f,radii.x*radii.x),x.y/Mathf.Max(.01f,radii.y*radii.y),x.z/Mathf.Max(.01f,radii.z*radii.z)).normalized;
                        Point(q,n,Shade(c,.91f+.09f*n.y+.025f*Mathf.Sin(q.x*3.5f+q.z*2.2f)),center,.17f,2.2f);
                    }
                    if(V.Dot(V.Cross(b-a,d-a),normal[first])<0)ix.AddRange(new[]{first,first+2,first+1});else ix.AddRange(new[]{first,first+1,first+2});
                }
                Smooth(v[j,i],v[j,k],v[j+1,k]);Smooth(v[j,i],v[j+1,k],v[j+1,i]);
            }
            // Crown skin has layered foliage, plus the individual folded
            // leaves, with all geometry kept inside the source tree envelope.
            for(int i=0;i<Mathf.Min(480,leafCount*4);i++){
                float y=Range(r,-.64f,1),a=Range(r,0,6.283f),xz=Mathf.Sqrt(1-y*y);
                V outwards=new V(Mathf.Cos(a)*xz,y,Mathf.Sin(a)*xz);
                float jt=(Mathf.Asin(y)/Mathf.PI+.5f)*rings,it=Mathf.Repeat((a-phase)/(2*Mathf.PI),1)*sides;
                int j0=Mathf.Clamp(Mathf.FloorToInt(jt),0,rings-1),i0=Mathf.Clamp(Mathf.FloorToInt(it),0,sides-1),i1=(i0+1)%sides;
                V surface=V.Lerp(V.Lerp(v[j0,i0],v[j0,i1],Mathf.Repeat(it,1)),V.Lerp(v[j0+1,i0],v[j0+1,i1],Mathf.Repeat(it,1)),Mathf.Clamp01(jt-j0));
                V root=surface+outwards*Range(r,.008f,.035f);
                var random=new V(Range(r,-1,1),Range(r,-.5f,.6f),Range(r,-1,1));
                float size=Mathf.Clamp(radii.magnitude*.055f,.045f,.20f)*Range(r,.65f,1.35f);
                Leaf(root,outwards,random,size,size*Range(r,.42f,.7f),Shade(c,Range(r,.92f,1.45f)),2);
            }
        }
    }
    sealed class Patch {internal readonly List<Triangle>[] t={new List<Triangle>(),new List<Triangle>(),new List<Triangle>(),new List<Triangle>()};}
    sealed class Chunk {internal GameObject go;internal Mesh mesh;internal int triangles,vertices,tufts,blades,leaves;}
    sealed class Plant {internal Renderer source;internal V center;internal float width,height;internal bool bush,forced;internal GameObject go;internal Mesh mesh;internal int triangles,vertices;}
    readonly Dictionary<Vector2Int,Patch> patches=new Dictionary<Vector2Int,Patch>();
    readonly Dictionary<Vector2Int,List<(V a,V b)>> rails=new Dictionary<Vector2Int,List<(V a,V b)>>();
    readonly Dictionary<Vector2Int,Chunk> chunks=new Dictionary<Vector2Int,Chunk>();
    readonly Dictionary<Vector2Int,Chunk> fineChunks=new Dictionary<Vector2Int,Chunk>();
    readonly List<Plant> plants=new List<Plant>();
    Material material;
    bool pending; Camera lastCamera; V lastEye=new V(float.PositiveInfinity,0,0);
    internal int TurfTriangles{get;private set;}
    internal int OriginalLeafTriangles{get;private set;}
    internal int NativePlantCount=>plants.Count;
    internal int ActiveCells=>chunks.Count+fineChunks.Count;
    internal int FineCells=>fineChunks.Count;
    internal int ActivePlants=>plants.Count(p=>p.go);
    internal int ActiveTriangles=>chunks.Values.Sum(c=>c.triangles)+fineChunks.Values.Sum(c=>c.triangles)+plants.Sum(p=>p.go?p.triangles:0);
    internal int ActiveVertices=>chunks.Values.Sum(c=>c.vertices)+fineChunks.Values.Sum(c=>c.vertices)+plants.Sum(p=>p.go?p.vertices:0);
    internal int ActiveGrassBlades=>chunks.Values.Sum(c=>c.blades)+fineChunks.Values.Sum(c=>c.blades);
    internal int ActiveLeafCards=>chunks.Values.Sum(c=>c.leaves)+fineChunks.Values.Sum(c=>c.leaves);
    internal float BufferMib=>(ActiveVertices*64f+ActiveTriangles*3*4)/1048576f; // upper estimate of mesh streams
    static float Range(System.Random r,float a,float b)=>a+(b-a)*(float)r.NextDouble();
    static Color32 Shade(Color32 c,float s)=>new Color32((byte)Mathf.Clamp(c.r*s,0,255),(byte)Mathf.Clamp(c.g*s,0,255),(byte)Mathf.Clamp(c.b*s,0,255),255);
    static Color32 ColorOf(int rgb)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);
    static int Seed(int x,int y,int salt)=>unchecked(x*73856093^y*19349663^salt*83492791);
    static Vector2Int Key(float x,float z)=>new Vector2Int(Mathf.FloorToInt(x/Cell),Mathf.FloorToInt(z/Cell));
    static Vector2Int Key(V p)=>Key(p.x,p.z);
    static float CellDistance(Vector2Int k,V p){
        float x=Mathf.Max(k.x*Cell-p.x,0,p.x-(k.x+1)*Cell);
        float z=Mathf.Max(k.y*Cell-p.z,0,p.z-(k.y+1)*Cell);
        return x*x+z*z;
    }
    static float PlantDistance(Plant p,V q){
        float x=Mathf.Max(0,Mathf.Abs(p.center.x-q.x)-p.width*.5f);
        float z=Mathf.Max(0,Mathf.Abs(p.center.z-q.z)-p.width*.5f);
        float y=Mathf.Max(0,Mathf.Abs(p.center.y-q.y)-p.height*.5f);
        return x*x+y*y+z*z;
    }
    internal static HanshinNature Make(HanshinDetail owner,Transform venue){
        var g=new GameObject("Hanshin native nature detail");g.transform.SetParent(owner.transform,false);
        var n=g.AddComponent<HanshinNature>();
        try{n.Build(venue);n.IndexRails(owner);return n;}
        catch(Exception e){Debug.LogWarning("[HanshinNature] retained original vegetation: "+e);g.SetActive(false);Destroy(g);return null;}
    }
    void Build(Transform venue){
        var shader=Resources.Load<Shader>("HanshinNature");
        if(!shader||!shader.isSupported)throw new InvalidOperationException("nature shader absent");
        material=new Material(shader){name="Hanshin world anchored leaves"};
        int salt=0;
        foreach(var f in venue.GetComponentsInChildren<MeshFilter>()){
            var r=f.GetComponent<Renderer>();var m=f.sharedMesh;if(!r||!m||!r.enabled||r.forceRenderingOff||!m.isReadable||f.transform.IsChildOf(transform))continue;
            string n=f.name;
            HitKind kind;
            if(n=="turf_lm00"||n=="turf_lm01")kind=HitKind.Turf;
            else if(n=="dirt_lm00"||n=="dirt_lm01")kind=HitKind.Dirt;
            else if(n=="base_lm00"||n=="base_lm01")kind=HitKind.Paving;
            else if(n=="base01"||n=="base02"||n=="base03"||n=="base04")kind=HitKind.Leaves;
            else {
                // Use actual active billboard envelopes: no arbitrary tree
                // layout or additions to the running lanes. Big individual
                // trees already upgraded by HanshinDetail are not replaced.
                if(n.TrimStart('_').StartsWith("tree_",StringComparison.OrdinalIgnoreCase)){
                    Bounds b=r.bounds;float h=b.size.y,w=Mathf.Sqrt(b.size.x*b.size.x+b.size.z*b.size.z);
                    bool bush=h>=.65f&&h<3f,thicket=n.Contains("thicket")&&h>=3&&h<=25;
                    if((bush||thicket)&&w>=.45f&&w<=32)
                        plants.Add(new Plant{source=r,center=transform.InverseTransformPoint(b.center),width=w,height=h,bush=bush,forced=r.forceRenderingOff});
                }
                continue;
            }
            var v=m.vertices;var uv=m.uv;var tr=m.triangles;
            if(kind==HitKind.Leaves&&(uv.Length!=v.Length||!r.sharedMaterial||!r.sharedMaterial.mainTexture||r.sharedMaterial.mainTexture.name!="tex_env_race10009_0000_112_base00"))continue;
            if(kind==HitKind.Leaves)material.SetTexture("_PlantAtlas",r.sharedMaterial.mainTexture);
            Matrix4x4 mx=transform.worldToLocalMatrix*f.transform.localToWorldMatrix;int s=++salt;
            int accepted=0;
            for(int i=0;i<tr.Length;i+=3){
                int a=tr[i],b=tr[i+1],c=tr[i+2];
                if(kind==HitKind.Leaves&&!SameFoliage(uv[a],uv[b],uv[c]))continue;
                var t=new Triangle(mx.MultiplyPoint3x4(v[a]),mx.MultiplyPoint3x4(v[b]),mx.MultiplyPoint3x4(v[c]),Seed(s,i,10009));
                if(t.area<.0009f||(kind==HitKind.Leaves?t.n.y<-.32f:Mathf.Abs(t.n.y)<.28f))continue;
                if(kind==HitKind.Leaves){t.ta=uv[a];t.tb=uv[b];t.tc=uv[c];}
                V low=V.Min(t.a,V.Min(t.b,t.c)),high=V.Max(t.a,V.Max(t.b,t.c));
                Vector2Int k=Key(low),end=Key(high);
                // Native terrain triangles can be very long, but are bounded
                // to the actual race map. Refuse accidental huge triangles.
                if((long)(end.x-k.x+1)*(end.y-k.y+1)>6400)continue;
                for(int x=k.x;x<=end.x;x++)for(int z=k.y;z<=end.y;z++){
                    var key=new Vector2Int(x,z);if(!patches.TryGetValue(key,out var patch))patches[key]=patch=new Patch();
                    patch.t[(int)kind].Add(t);
                }
                accepted++;
                if(kind==HitKind.Turf)TurfTriangles++;
                if(kind==HitKind.Leaves)OriginalLeafTriangles++;
            }
            Debug.Log($"[HanshinNature] {n} selected native {kind} triangles={accepted}");
        }
        if(TurfTriangles<100)throw new InvalidOperationException("actual readable turf missing");
        Debug.Log($"[HanshinNature] terrain cells={patches.Count} turfTriangles={TurfTriangles} nativeLeafFaces={OriginalLeafTriangles} nativeShrubThicketSprites={plants.Count}; no collider");
    }
    // Pixel rectangles measured in the original 2048x2048 base00 atlas,
    // not approximate world boxes. All three UVs must occupy the SAME
    // foliage island. 2px tolerance permits atlas edge filtering only.
    static bool SameFoliage(Vector2 a,Vector2 b,Vector2 c){
        bool Inside(Vector2 t,int x,int y,int X,int Y){float px=t.x*2048f,py=(1-t.y)*2048f;return px>=x-2&&px<=X+2&&py>=y-2&&py<=Y+2;}
        bool Island(int x,int y,int X,int Y)=>Inside(a,x,y,X,Y)&&Inside(b,x,y,X,Y)&&Inside(c,x,y,X,Y);
        return Island(1021,926,1638,1025)||Island(636,1028,899,1604)||Island(1424,134,1637,268)||Island(1476,839,1524,926)||Island(1439,1503,1665,1664);
    }
    void IndexRails(HanshinDetail owner){
        // Actual authored rail spans, used only to vary blade density/color
        // within 1.4m of the native boundary; no added rail geometry.
        foreach(var r in owner.WalkRailTops){
            V a=transform.InverseTransformPoint(owner.transform.TransformPoint(r.a)),b=transform.InverseTransformPoint(owner.transform.TransformPoint(r.b));
            V lo=V.Min(a,b)-V.one*1.6f,hi=V.Max(a,b)+V.one*1.6f;
            var k=Key(lo);var end=Key(hi);
            for(int x=k.x;x<=end.x;x++)for(int z=k.y;z<=end.y;z++){
                var cell=new Vector2Int(x,z);if(!rails.TryGetValue(cell,out var list))rails[cell]=list=new List<(V,V)>();list.Add((a,b));
            }
        }
    }
    float EdgeWear(float x,float z){
        if(!rails.TryGetValue(Key(x,z),out var ss))return 0;
        float d2=2.56f;foreach(var s in ss){
            float dx=s.b.x-s.a.x,dz=s.b.z-s.a.z,tt=Mathf.Clamp01(((x-s.a.x)*dx+(z-s.a.z)*dz)/Mathf.Max(.00001f,dx*dx+dz*dz));
            float xx=x-s.a.x-tt*dx,zz=z-s.a.z-tt*dz;d2=Mathf.Min(d2,xx*xx+zz*zz);
        }
        float irregular=Mathf.PerlinNoise(x*.48f,z*.68f)*.65f+Mathf.PerlinNoise(x*1.81f,z*1.57f)*.35f;
        return (1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.28f,1.6f,Mathf.Sqrt(d2))))*Mathf.Clamp01((irregular-.34f)*2.5f);
    }
    bool Top(float x,float z,HitKind kind,out float y){
        y=-9999;
        if(!patches.TryGetValue(Key(x,z),out var p))return false;
        foreach(var t in p.t[(int)kind])if(t.Height(x,z,out float yy)&&yy>y)y=yy;
        return y>-9998;
    }
    bool Turf(float x,float z,out float y){
        if(!Top(x,z,HitKind.Turf,out y))return false;
        // The dirt strip wins if the meshes overlap at a seam. Existing
        // terrain above native turf (walkway/berm) also wins. No blades on
        // the sand, rail apron, or other paved surface.
        if(Top(x,z,HitKind.Dirt,out float d)&&d>=y-.014f)return false;
        if(Top(x,z,HitKind.Paving,out float p)&&p>y+.024f)return false;
        return true;
    }
    void MakeChunk(Vector2Int k){
        if(chunks.ContainsKey(k)||!patches.TryGetValue(k,out var patch))return;
        var batch=new Geometry();int tufts=0,blades=0,leafCards=0;
        var ran=new System.Random(Seed(k.x,k.y,10009));
        if(patch.t[(int)HitKind.Turf].Count>0){
            float pitch=Cell/Grid;
            for(int z=0;z<Grid;z++)for(int x=0;x<Grid;x++){
                float px=k.x*Cell+(x+Range(ran,.12f,.88f))*pitch,pz=k.y*Cell+(z+Range(ran,.12f,.88f))*pitch;
                if(!Turf(px,pz,out _))continue;
                // Low-scale random density; directional mowing in color,
                // never in the physical track. Winter oversown rye is mixed
                // with the shorter traffic-tolerant noshiba.
                float stripe=.5f+.5f*Mathf.Sin((px*.95f-pz*.31f)*1.21f);
                float local=.86f+.14f*Mathf.Sin(px*.19f+pz*.27f);
                float wear=EdgeWear(px,pz);
                if(ran.NextDouble()>local*(1-.46f*wear))continue;
                Color32 tip=Shade(ColorOf(ran.NextDouble()<.26?0x789743:0x67883a),Range(ran,.81f,1.09f)*(.91f+.15f*stripe));
                tip=Color32.Lerp(tip,ColorOf(0x9a873d),wear*.54f);
                Color32 root=Shade(tip,.90f);
                float phase=Range(ran,0,Mathf.PI*2);int made=0;
                // Tufts shared underfoot, each blade anchored via its own
                // barycentric sample so curves/slopes have the right height.
                for(int j=0;j<BladeCount;j++){
                    float a=phase+j*2.399963f+Range(ran,-.42f,.42f);
                    V axis=new V(Mathf.Cos(a),0,Mathf.Sin(a)),side=new V(-axis.z,0,axis.x);
                    float r=Range(ran,.008f,.048f),xx=px+axis.x*r,zz=pz+axis.z*r;
                    if(!Turf(xx,zz,out float yy))continue;
                    bool rye=ran.NextDouble()<.32;
                    float h=rye?Range(ran,.10f,.14f):Range(ran,.060f,.080f);
                    float w=rye?Range(ran,.004f,.0065f):Range(ran,.0045f,.0075f);
                    batch.Blade(new V(xx,yy-.002f,zz),side,axis,h,w,h*Range(ran,.38f,.79f),root,Shade(tip,Range(ran,.94f,1.12f)));
                    made++;blades++;
                }
                if(made>0)tufts++;
            }
        }
        // Surface anchored leaf cards add relief to existing box/sphere hedge
        // volume. Do NOT replace an entire base mesh containing buildings.
        foreach(var t in patch.t[(int)HitKind.Leaves]){
            int count=Mathf.Clamp(Mathf.CeilToInt(t.area*36),2,1800);
            var r=new System.Random(t.seed);
            for(int i=0;i<count;i++){
                float u=(float)r.NextDouble(),v=(float)r.NextDouble();V p=t.Sample(u,v);var atlas=t.SampleUV(u,v);
                float a=Range(r,0,6.283f),h=Range(r,.035f,.088f),w=h*Range(r,.42f,.66f);
                V dir=new V(Mathf.Cos(a),Range(r,-.75f,.75f),Mathf.Sin(a));
                Color32 col=Shade(ColorOf(r.NextDouble()<.24?0x81a94b:0x61913e),Range(r,.90f,1.13f));
                if(Key(p)!=k)continue;
                p+=t.n*Range(r,.008f,.029f);
                batch.Leaf(p,t.n,dir,h,w,col,1,atlas);leafCards++;
            }
        }
        if(batch.ix.Count==0){chunks[k]=new Chunk();return;}
        var go=Part($"Hanshin nature cell {k.x},{k.y}",batch,out var mesh);
        chunks[k]=new Chunk{go=go,mesh=mesh,triangles=batch.ix.Count/3,vertices=batch.p.Count,tufts=tufts,leaves=leafCards,blades=blades};
    }
    GameObject Part(string label,Geometry geometry,out Mesh mesh){
        mesh=new Mesh{name=label,indexFormat=geometry.p.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
        mesh.SetVertices(geometry.p);mesh.SetNormals(geometry.normal);mesh.SetColors(geometry.colors);
        mesh.SetUVs(0,geometry.tags);mesh.SetUVs(1,geometry.delta);mesh.SetUVs(2,geometry.nativeUV);mesh.SetTriangles(geometry.ix,0);mesh.RecalculateBounds();
        var bounds=mesh.bounds;bounds.Expand(.35f);mesh.bounds=bounds; // wind at tips
        mesh.UploadMeshData(true);
        var g=new GameObject(label);g.transform.SetParent(transform,false);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=material;
        // Small grass blades do not flood shadow maps or DXR; their actual
        // opaque depth feeds the existing climate pass. No physics objects.
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        return g;
    }
    static Vector2Int FineKey(V p)=>new Vector2Int(Mathf.FloorToInt(p.x/FineCell),Mathf.FloorToInt(p.z/FineCell));
    struct LeafPoint {internal V p;internal Vector2 uv;internal LeafPoint(V p,Vector2 uv){this.p=p;this.uv=uv;}}
    static void Clip(List<LeafPoint> poly,int axis,float edge,bool greater){
        if(poly.Count==0)return;var output=new List<LeafPoint>(poly.Count+2);
        var prior=poly[poly.Count-1];float prev=axis==0?prior.p.x:prior.p.z;
        bool inside=greater?prev>=edge:prev<=edge;
        foreach(var point in poly){
            float val=axis==0?point.p.x:point.p.z;bool keep=greater?val>=edge:val<=edge;
            if(keep!=inside){float t=(edge-prev)/(val-prev);output.Add(new LeafPoint(V.Lerp(prior.p,point.p,t),Vector2.Lerp(prior.uv,point.uv,t)));}
            if(keep)output.Add(point);prior=point;prev=val;inside=keep;
        }
        poly.Clear();poly.AddRange(output);
    }
    void MakeFineChunk(Vector2Int k){
        if(fineChunks.ContainsKey(k))return;
        float x0=k.x*FineCell,z0=k.y*FineCell; V center=new V(x0+FineCell*.5f,0,z0+FineCell*.5f);
        if(!patches.TryGetValue(Key(center),out var patch)){fineChunks[k]=new Chunk();return;}
        var batch=new Geometry();int tufts=0,blades=0,leaves=0;
        var r=new System.Random(Seed(k.x,k.y,72831));
        if(patch.t[0].Count>0){
            float pitch=FineCell/FineGrid,phase=Range(r,0,6.283f);
            for(int z=0;z<FineGrid;z++)for(int x=0;x<FineGrid;x++){
                float px=x0+(x+Range(r,.07f,.93f))*pitch,pz=z0+(z+Range(r,.07f,.93f))*pitch;
                if(!Turf(px,pz,out _))continue;
                float wear=EdgeWear(px,pz);
                if(r.NextDouble()>.95f-.38f*wear)continue;
                float patchTint=.5f+.5f*Mathf.Sin(px*1.3f+Mathf.Sin(pz*.9f)*1.45f);
                Color32 tip=Shade(ColorOf(r.NextDouble()<.25?0x92ae53:0x769744),Range(r,.86f,1.10f)*(.92f+.12f*patchTint));
                tip=Color32.Lerp(tip,ColorOf(0xad9750),wear*.57f);
                Color32 root=Shade(tip,.82f);
                float turn=phase+x*1.713f+z*2.61f+Range(r,-.3f,.3f);
                int made=0;
                for(int j=0;j<FineBlades;j++){
                    float a=turn+j*2.399963f+Range(r,-.38f,.38f);V axis=new V(Mathf.Cos(a),0,Mathf.Sin(a)),side=new V(-axis.z,0,axis.x);
                    float spread=Range(r,.003f,.039f),xx=px+axis.x*spread,zz=pz+axis.z*spread;
                    if(!Turf(xx,zz,out float yy))continue;
                    bool rye=r.NextDouble()<.19;
                    // Mown dense layer: shorter leaves and buried bases,
                    // some rye lifts to 10-14cm. The regular outer LOD
                    // retains the more conspicuous taller blades.
                    float h=rye?Range(r,.09f,.138f):Range(r,.042f,.078f);
                    float width=rye?Range(r,.0045f,.007f):Range(r,.005f,.009f);
                    batch.Blade(new V(xx,yy-.002f,zz),side,axis,h,width,h*Range(r,.35f,.91f),root,Shade(tip,Range(r,.91f,1.13f)),.25f);
                    made++;blades++;
                }
                if(made>0)tufts++;
            }
        }
        // Extra close hedge foliage: clip the actual 3D native triangle by
        // the fine tile's x/z bounds. This is cheap even for long hedge
        // strips and exact for vertical walls; no duplicate area sampling.
        foreach(var t in patch.t[3]){
            var poly=new List<LeafPoint>{new LeafPoint(t.a,t.ta),new LeafPoint(t.b,t.tb),new LeafPoint(t.c,t.tc)};
            Clip(poly,0,x0,true);Clip(poly,0,x0+FineCell,false);Clip(poly,1,z0,true);Clip(poly,1,z0+FineCell,false);
            if(poly.Count<3)continue;
            var rr=new System.Random(Seed(k.x,k.y,t.seed));
            for(int j=1;j+1<poly.Count;j++){
                var A=poly[0];var B=poly[j];var C=poly[j+1];
                float area=V.Cross(B.p-A.p,C.p-A.p).magnitude*.5f;
                if(area<.00003f)continue;
                int count=Mathf.Min(2500,Mathf.CeilToInt(area*340));
                for(int i=0;i<count;i++){
                    float u=(float)rr.NextDouble(),v=(float)rr.NextDouble();if(u+v>1){u=1-u;v=1-v;}
                    V p=A.p+(B.p-A.p)*u+(C.p-A.p)*v;
                    Vector2 atlas=A.uv+(B.uv-A.uv)*u+(C.uv-A.uv)*v;
                    float a=Range(rr,0,6.283f),h=Range(rr,.045f,.092f),w=h*Range(rr,.55f,.78f);
                    V dir=new V(Mathf.Cos(a),Range(rr,-.75f,.75f),Mathf.Sin(a));
                    Color32 col=Shade(ColorOf(rr.NextDouble()<.23?0x82a34b:0x659143),Range(rr,.87f,1.15f));
                    p+=t.n*Range(rr,.004f,.032f);
                    batch.Leaf(p,t.n,dir,h,w,col,1.25f,atlas);leaves++;
                }
            }
        }
        if(batch.ix.Count==0){fineChunks[k]=new Chunk();return;}
        var go=Part($"Hanshin fine nature {k.x},{k.y}",batch,out var mesh);
        fineChunks[k]=new Chunk{go=go,mesh=mesh,triangles=batch.ix.Count/3,vertices=batch.p.Count,tufts=tufts,leaves=leaves,blades=blades};
    }
    void UpdateFine(V eye,bool warp){
        var want=new List<(Vector2Int key,float d)>();
        if(eye.y<8&&eye.y>-7){
            var p=FineKey(eye);int range=Mathf.CeilToInt(FineRadius/FineCell)+1;
            for(int x=p.x-range;x<=p.x+range;x++)for(int z=p.y-range;z<=p.y+range;z++){
                var k=new Vector2Int(x,z); V c=new V((x+.5f)*FineCell,eye.y,(z+.5f)*FineCell);
                if(!patches.TryGetValue(Key(c),out var patch)||patch.t[0].Count==0&&patch.t[3].Count==0)continue;
                float dx=Mathf.Max(0,Mathf.Abs(c.x-eye.x)-FineCell*.5f),dz=Mathf.Max(0,Mathf.Abs(c.z-eye.z)-FineCell*.5f),d=dx*dx+dz*dz;
                if(d<FineRadius*FineRadius)want.Add((k,d));
            }
        }
        want.Sort((a,b)=>a.d.CompareTo(b.d));
        if(want.Count>MaxFine)want.RemoveRange(MaxFine,want.Count-MaxFine);
        var keep=new HashSet<Vector2Int>(want.Select(a=>a.key));
        foreach(var k in fineChunks.Keys.Where(k=>!keep.Contains(k)).ToArray())RemoveFine(k);
        int budget=warp?MaxFine:4;
        foreach(var w in want)if(!fineChunks.ContainsKey(w.key)){if(budget-->0)MakeFineChunk(w.key);else pending=true;}
    }
    void RemoveFine(Vector2Int k){
        if(!fineChunks.TryGetValue(k,out var c))return;
        if(c.go){c.go.SetActive(false);Destroy(c.go);}if(c.mesh)Destroy(c.mesh);fineChunks.Remove(k);
    }
    void MakePlant(Plant p){
        if(!p.source||!p.source.enabled||p.source.forceRenderingOff)return;
        var b=new Geometry();int seed=Seed(Mathf.RoundToInt(p.center.x*10),Mathf.RoundToInt(p.center.z*10),342);
        var r=new System.Random(seed);float w=p.width,h=p.height;V baseP=p.center-V.up*(h*.5f);
        Color32 bark=ColorOf(0x645240);
        if(p.bush){
            // Rounded broadleaf bush matching the actual near billboard
            // footprint. The old far sprite returns as the camera recedes.
            b.Tube(baseP,baseP+V.up*h*.55f,h*.028f,h*.012f,7,bark);
            b.Crown(baseP+V.up*h*.49f,new V(w*.40f,h*.43f,w*.34f),seed,7,10,ColorOf(0x426e31),100);
            for(int j=0;j<7;j++){
                float a=j*2.39996f;V off=new V(Mathf.Cos(a)*w*.23f,h*Range(r,.43f,.67f),Mathf.Sin(a)*w*.19f);
                b.Crown(baseP+off,new V(w*.22f,h*.25f,w*.19f),seed+j+1,5,8,Shade(ColorOf(0x54823b),Range(r,.83f,1.14f)),38);
            }
        }else{
            // Directionally broad collection of crowns from original thicket
            // envelope; not a flat billboard or a single hard polygon.
            int count=Mathf.Clamp(Mathf.RoundToInt(w/(h*.43f)),2,4);
            for(int j=0;j<count;j++){
                float at=(j+.5f)/count-.5f,angle=Range(r,0,6.283f);
                V stem=baseP+new V(at*w*.75f,0,Mathf.Sin(angle)*w*.13f);float ht=h*Range(r,.80f,.98f);
                b.Tube(stem,stem+V.up*ht*.64f,ht*.017f,ht*.006f,7,bark);
                V radius=new V(w/count*.56f,ht*.31f,w*.22f);
                b.Crown(stem+V.up*ht*.66f,radius,seed+31*j,7,10,Shade(ColorOf(0x53733e),Range(r,.84f,1.12f)),85);
                for(int q=0;q<5;q++){
                    float a=angle+q*2.39996f;
                    V branch=stem+new V(Mathf.Cos(a)*radius.x*.59f,ht*Range(r,.51f,.79f),Mathf.Sin(a)*radius.z*.54f);
                    b.Tube(stem+V.up*ht*.33f,branch,ht*.009f,ht*.0035f,6,bark);
                    b.Crown(branch,new V(radius.x*.54f,radius.y*.64f,radius.z*.57f),seed+j*19+q+100,5,8,Shade(ColorOf(0x5c8046),Range(r,.78f,1.11f)),32);
                }
            }
        }
        p.go=Part("Hanshin near volumetric "+p.source.name,b,out p.mesh);
        p.triangles=b.ix.Count/3;p.vertices=b.p.Count;
        p.forced=p.source.forceRenderingOff;p.source.forceRenderingOff=true;
    }
    void RemovePlant(Plant p){
        if(!p.go)return;
        if(p.source)p.source.forceRenderingOff=p.forced;
        p.go.SetActive(false);Destroy(p.go);Destroy(p.mesh);p.go=null;p.mesh=null;p.vertices=p.triangles=0;
    }
    void RemoveChunk(Vector2Int k){
        if(!chunks.TryGetValue(k,out var c))return;
        if(c.go){c.go.SetActive(false);Destroy(c.go);}if(c.mesh)Destroy(c.mesh);chunks.Remove(k);
    }
    // Called by HanshinClimate.ApplyFrame before the camera renders, so a
    // verification camera placed at a new position also gets genuine geometry.
    internal void UpdateForCamera(Camera camera){
        if(!isActiveAndEnabled||!material||!camera)return;
        V eye=transform.InverseTransformPoint(camera.transform.position);
        bool warp=lastCamera!=camera||float.IsInfinity(lastEye.x)||(lastEye-eye).sqrMagnitude>15*15;
        if(!pending&&!warp&&(lastEye-eye).sqrMagnitude<.85f*.85f)return;
        lastCamera=camera;lastEye=eye;pending=false;UpdateFine(eye,warp);
        float altitude=eye.y; // disable expensive grass from overview views
        var wanted=new List<(Vector2Int key,float d)>();
        if(altitude<29&&altitude> -8){
            var p=Key(eye);int radius=Mathf.CeilToInt(GrassRadius/Cell)+1;
            for(int x=p.x-radius;x<=p.x+radius;x++)for(int z=p.y-radius;z<=p.y+radius;z++){
                var k=new Vector2Int(x,z);
                if(!patches.TryGetValue(k,out var patch)||patch.t[0].Count==0&&patch.t[3].Count==0)continue;
                float d=CellDistance(k,eye);
                if(d<=GrassRadius*GrassRadius)wanted.Add((k,d));
            }
        }
        wanted.Sort((a,b)=>a.d.CompareTo(b.d));
        if(wanted.Count>MaxCells)wanted.RemoveRange(MaxCells,wanted.Count-MaxCells);
        var keep=new HashSet<Vector2Int>(wanted.Select(w=>w.key));
        foreach(var k in chunks.Keys.Where(k=>!keep.Contains(k)).ToArray())RemoveChunk(k);
        int budget=warp?MaxCells:3;
        foreach(var w in wanted)if(!chunks.ContainsKey(w.key)){if(budget-->0)MakeChunk(w.key);else pending=true;}
        var visible=plants.Where(p=>p.source&&p.source.gameObject.activeInHierarchy&&(p.go||p.source.enabled&&!p.source.forceRenderingOff)&&PlantDistance(p,eye)<PlantRadius*PlantRadius)
            .OrderBy(p=>PlantDistance(p,eye)).Take(MaxPlants).ToArray();
        var visibleSet=new HashSet<Plant>(visible);
        foreach(var p in plants)if(p.go&&!visibleSet.Contains(p))RemovePlant(p);
        budget=warp?MaxPlants:3;
        foreach(var p in visible)if(!p.go){if(budget-->0)MakePlant(p);else pending=true;}
        if(warp)Debug.Log($"[HanshinNature] camera cell={Key(eye)} chunks={ActiveCells} fine={FineCells} grassBlades={ActiveGrassBlades} foldedLeaves={ActiveLeafCards} nearPlants={ActivePlants}, tris={ActiveTriangles}, buffers<={BufferMib:F1} MiB");
    }
    void OnDisable(){
        foreach(var p in plants)RemovePlant(p);
        foreach(var k in chunks.Keys.ToArray())RemoveChunk(k);
        foreach(var k in fineChunks.Keys.ToArray())RemoveFine(k);
        lastCamera=null;lastEye=new V(float.PositiveInfinity,0,0);
    }
    void OnDestroy(){OnDisable();if(material)Destroy(material);}
}
