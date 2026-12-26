using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// Native seat UVs and original facade vertices provide the surveyed anchor.
// Rear public area is an explicitly approximate reconstruction from JRA's
// facility plan / photos, where the game's race-facing mesh has no back.
internal sealed partial class HanshinArchitecture:MonoBehaviour {
    internal readonly List<(Mesh mesh,bool floor)> WalkMeshes=new List<(Mesh,bool)>();
    readonly List<UnityEngine.Object> owned=new List<UnityEngine.Object>();
    readonly List<MeshRenderer> near=new List<MeshRenderer>();
    Material mat,contactMat;Transform venue;
    static readonly V U=new V(.95246f,0,-.30465f),N=new V(.30465f,0,.95246f),Y=V.up;
    const int Concrete=0xa7a9a7,Trim=0x737e81,Steel=0xb5c2bd,Dark=0x34454b,Tiles=0x9d9990,Wall=0xc5c4bc;
    public int SeatBlocks,Seats,Steps,StairFlights,Mullions,RearBays,PaddockRails;
    public int Tris;
    T Own<T>(T a)where T:UnityEngine.Object{owned.Add(a);return a;}
    static V Coord(float u,float n,float y=0)=>U*u+N*n+Y*y;
    static Color32 Color(int rgb,float kind=0)=>new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,(byte)Mathf.Clamp(Mathf.RoundToInt(kind),0,255));
    // Independent explicit render / collision batches. All collider triangles
    // are actual visible objects or flat tread tops, never whole-seat-row boxes.
    sealed class Batch {
        internal readonly List<V> p=new List<V>(),norm=new List<V>();
        internal readonly List<Color32> color=new List<Color32>();
        internal readonly List<int> ix=new List<int>();
        internal void Tri(V a,V b,V c,Color32 col,V outward=default){
            V n=V.Cross(b-a,c-a);if(n.sqrMagnitude<1e-10f)return;
            if(outward!=V.zero&&V.Dot(n,outward)<0)(b,c)=(c,b);n=V.Cross(b-a,c-a).normalized;
            int k=p.Count;p.Add(a);p.Add(b);p.Add(c);norm.Add(n);norm.Add(n);norm.Add(n);color.Add(col);color.Add(col);color.Add(col);ix.Add(k);ix.Add(k+1);ix.Add(k+2);
        }
        internal void Quad(V a,V b,V c,V d,Color32 col,V outward=default){
            V n=V.Cross(b-a,c-a);if(n.sqrMagnitude<1e-10f)return;
            if(outward!=V.zero&&V.Dot(n,outward)<0)(b,d)=(d,b);
            n=V.Cross(b-a,c-a).normalized;int k=p.Count;p.Add(a);p.Add(b);p.Add(c);p.Add(d);
            for(int j=0;j<4;j++){norm.Add(n);color.Add(col);}ix.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
        internal void Box(V centre,V x,V z,float w,float d,float h,Color32 c){
            x=x.normalized*w*.5f;z=z.normalized*d*.5f;V y=Y*h*.5f;
            V a=centre-x-z-y,b=centre+x-z-y,cc=centre+x+z-y,e=centre-x+z-y;
            V f=a+2*y,g=b+2*y,j=cc+2*y,l=e+2*y;
            Quad(f,g,j,l,c,Y);Quad(a,e,cc,b,c,-Y);Quad(a,b,g,f,c,-z);Quad(e,l,j,cc,c,z);
            Quad(a,f,l,e,c,-x);Quad(b,cc,j,g,c,x);
        }
        internal void Beam(V a,V b,float w,float d,Color32 c){
            V along=(b-a).normalized;if(along.sqrMagnitude<.9f)return;
            V x=V.Cross(along,Mathf.Abs(along.y)>.92f?N:Y).normalized*w*.5f;
            V y=V.Cross(x,along).normalized*d*.5f;
            V p0=a-x-y,p1=a+x-y,p2=a+x+y,p3=a-x+y;
            V q0=b-x-y,q1=b+x-y,q2=b+x+y,q3=b-x+y;
            Quad(p0,p1,p2,p3,c,-along);Quad(q0,q1,q2,q3,c,along);
            Quad(p0,q0,q1,p1,c,-y);Quad(p1,q1,q2,p2,c,x);Quad(p2,q2,q3,p3,c,y);Quad(p3,q3,q0,p0,c,-x);
        }
        internal void Tube(V a,V b,float radius,int sides,Color32 c,bool caps=true){
            V along=(b-a).normalized;if(along.sqrMagnitude<.9f||radius<.001f)return;
            V x=V.Cross(along,Mathf.Abs(along.y)>.93f?N:Y).normalized,y=V.Cross(along,x);
            V R(int k){float angle=2*Mathf.PI*k/sides;return radius*(Mathf.Cos(angle)*x+Mathf.Sin(angle)*y);}
            for(int k=0;k<sides;k++){
                V r=R(k),s=R(k+1);Quad(a+r,a+s,b+s,b+r,c,r+s);
                if(caps){Tri(a,a+s,a+r,c,-along);Tri(b,b+r,b+s,c,along);}
            }
        }
        internal void Chamfer(V centre,V x,V z,float w,float d,float h,float cut,Color32 c,V rise){
            // Eight-sided moulded shell, with actual bevels not just a decal.
            x=x.normalized;z=z.normalized;rise=rise.normalized;
            float hw=w*.5f,hd=d*.5f;cut=Mathf.Min(cut,Mathf.Min(hw,hd)*.72f);
            var coords=new[]{new Vector2(-hw+cut,-hd),new Vector2(hw-cut,-hd),new Vector2(hw,-hd+cut),new Vector2(hw,hd-cut),new Vector2(hw-cut,hd),new Vector2(-hw+cut,hd),new Vector2(-hw,hd-cut),new Vector2(-hw,-hd+cut)};
            var a=new V[8];var b=new V[8];
            for(int i=0;i<8;i++){V off=x*coords[i].x+z*coords[i].y;a[i]=centre+off-rise*h*.5f;b[i]=centre+off*.94f+rise*h*.5f;}
            for(int i=0;i<8;i++){int j=(i+1)%8;Quad(a[i],a[j],b[j],b[i],c,(a[i]+a[j])*.5f-centre);Tri(centre-rise*h*.5f,a[j],a[i],c,-rise);Tri(centre+rise*h*.5f,b[i],b[j],c,rise);}
        }
        // A smoothly moulded shell: one shared, analytic surface (not
        // a stack of faceted boxes). The second skin closes its thin edge.
        internal void SmoothShell(Func<float,float,V> shape,V facing,float thickness,int cols,int rows,Color32 c){
            int start=p.Count;var pos=new V[(cols+1)*(rows+1)];var ns=new V[pos.Length];
            for(int j=0;j<=rows;j++)for(int i=0;i<=cols;i++){
                float u=i/(float)cols,v=j/(float)rows;int k=j*(cols+1)+i;
                V q=shape(u,v),du=shape(Mathf.Min(1,u+.003f),v)-shape(Mathf.Max(0,u-.003f),v),
                    dv=shape(u,Mathf.Min(1,v+.003f))-shape(u,Mathf.Max(0,v-.003f));
                V n=V.Cross(du,dv).normalized;if(V.Dot(n,facing)<0)n=-n;if(n.sqrMagnitude<.9f)n=facing;
                pos[k]=q;ns[k]=n;p.Add(q);norm.Add(n);color.Add(c);
            }
            int back=p.Count;for(int i=0;i<pos.Length;i++){p.Add(pos[i]-ns[i]*thickness);norm.Add(-ns[i]);color.Add(c);}
            void Face(int a,int b,int z,int d,V normal){
                V n=V.Cross(p[b]-p[a],p[z]-p[a]);if(V.Dot(n,normal)<0)(b,d)=(d,b);
                ix.AddRange(new[]{a,b,z,a,z,d});
            }
            for(int j=0;j<rows;j++)for(int i=0;i<cols;i++){
                int k=j*(cols+1)+i,g=k+cols+1;
                Face(start+k,start+k+1,start+g+1,start+g,ns[k]);
                Face(back+k,back+k+1,back+g+1,back+g,-ns[k]);
            }
            void Join(int a,int b){V outward=((pos[a]+pos[b])*.5f-shape(.5f,.5f)).normalized;Quad(pos[a],pos[b],pos[b]-ns[b]*thickness,pos[a]-ns[a]*thickness,c,outward);}
            for(int i=0;i<cols;i++){Join(i,i+1);int k=rows*(cols+1)+i;Join(k,k+1);}
            for(int j=0;j<rows;j++){int k=j*(cols+1);Join(k,k+cols+1);Join(k+cols,k+2*cols+1);}
        }
        internal Mesh Mesh(string label,bool visual){
            var m=new Mesh{name=label,indexFormat=p.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16};
            m.SetVertices(p);if(visual){m.SetNormals(norm);m.SetColors(color);}m.SetTriangles(ix,0);return m;
        }
    }
    sealed class Sector {
        internal readonly Batch view=new Batch(),floor=new Batch(),wall=new Batch();
        internal readonly List<V> shade=new List<V>();
        internal readonly List<Vector2> shadeUv=new List<Vector2>();
        internal readonly List<int> shadeIx=new List<int>();
        internal void SeatContact(V p,V wide,V back,float depth){
            int k=shade.Count;V d=back*(depth*.65f),x=wide*.29f;p+=Y*.008f;
            shade.Add(p-x-d);shade.Add(p+x-d);shade.Add(p+x+d);shade.Add(p-x+d);
            shadeUv.Add(Vector2.zero);shadeUv.Add(Vector2.right);shadeUv.Add(Vector2.one);shadeUv.Add(Vector2.up);
            shadeIx.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});
        }
    }
    readonly Dictionary<int,Sector> sectors=new Dictionary<int,Sector>();
    Sector Cell(V p){int id=Mathf.FloorToInt(V.Dot(p,U)/26);if(!sectors.TryGetValue(id,out var s))sectors[id]=s=new Sector();return s;}
    void Flush(string title,Sector s,bool close=false,Material finish=null){
        if(s.view.ix.Count>0){
            var m=Own(s.view.Mesh(title,true));Tris+=s.view.ix.Count/3;m.UploadMeshData(true);
            var go=new GameObject(title);go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=m;var r=go.AddComponent<MeshRenderer>();r.sharedMaterial=finish?finish:mat;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
            if(close)near.Add(r);
        }
        if(contactMat&&s.shadeIx.Count>0){
            var m=Own(new Mesh{name=title+" contact",indexFormat=IndexFormat.UInt32});m.SetVertices(s.shade);m.SetUVs(0,s.shadeUv);m.SetTriangles(s.shadeIx,0);m.UploadMeshData(true);
            var go=new GameObject("Hanshin seat contact "+title);go.transform.SetParent(transform,false);go.AddComponent<MeshFilter>().sharedMesh=m;
            var mr=go.AddComponent<MeshRenderer>();mr.sharedMaterial=contactMat;mr.shadowCastingMode=ShadowCastingMode.Off;mr.receiveShadows=false;
            if(close)near.Add(mr);
        }
        foreach(var (b,f) in new[]{(s.floor,true),(s.wall,false)})if(b.ix.Count>0){var m=Own(b.Mesh(title+(f?" floors":" solids"),false));WalkMeshes.Add((m,f));}
    }
    public static HanshinArchitecture Make(HanshinDetail detail,Transform venue){
        var go=new GameObject("Hanshin surveyed architecture");go.transform.SetParent(detail.transform,false);
        var a=go.AddComponent<HanshinArchitecture>();a.venue=venue;
        try{a.Build();return a;}catch(Exception ex){Debug.LogWarning("[HanshinArchitecture] layer unavailable: "+ex);go.SetActive(false);Destroy(go);return null;}
    }
    sealed class Face {
        internal V[] p;internal Vector2[] uv;internal V normal;internal float area;
        internal Vector2 lo,hi;
        internal V Centre=>(p[0]+p[1]+p[2])/3;
        internal float High=>Mathf.Max(p[0].y,p[1].y,p[2].y);
        internal float Low=>Mathf.Min(p[0].y,p[1].y,p[2].y);
    }
    sealed class Patch {
        internal V a,b,c,d;
        internal V Point(float x,float y)=>V.Lerp(V.Lerp(a,b,x),V.Lerp(d,c,x),y);
        internal V Centre=>(a+b+c+d)*.25f;
        internal float Width=>(V.Distance(a,b)+V.Distance(d,c))*.5f;
        internal float Run=>(V.ProjectOnPlane(d-a,Y).magnitude+V.ProjectOnPlane(c-b,Y).magnitude)*.5f;
        internal float Rise=>(d.y+c.y-a.y-b.y)*.5f;
    }
    static string PointKey(V p)=>$"{Mathf.RoundToInt(p.x*1000)}/{Mathf.RoundToInt(p.y*1000)}/{Mathf.RoundToInt(p.z*1000)}";
    List<Face> Faces(MeshFilter src){
        var m=src.sharedMesh;var v=m.vertices;var uv=m.uv;var t=m.triangles;var list=new List<Face>();if(uv.Length!=v.Length)return list;
        var matrix=transform.worldToLocalMatrix*src.transform.localToWorldMatrix;
        for(int i=0;i<t.Length;i+=3){
            var a=matrix.MultiplyPoint3x4(v[t[i]]);var b=matrix.MultiplyPoint3x4(v[t[i+1]]);var c=matrix.MultiplyPoint3x4(v[t[i+2]]);
            V normal=V.Cross(b-a,c-a);float area=normal.magnitude*.5f;if(area<.0001f)continue;
            var x=uv[t[i]];var y=uv[t[i+1]];var z=uv[t[i+2]];
            list.Add(new Face{p=new[]{a,b,c},uv=new[]{x,y,z},normal=normal.normalized,area=area,lo=Vector2.Min(x,Vector2.Min(y,z)),hi=Vector2.Max(x,Vector2.Max(y,z))});
        }
        return list;
    }
    IEnumerable<Patch> Patches(IEnumerable<Face> faces){
        var list=faces.ToArray();var table=new Dictionary<string,List<int>>();
        for(int i=0;i<list.Length;i++)foreach(var p in list[i].p){string key=PointKey(p);if(!table.TryGetValue(key,out var x))table[key]=x=new List<int>();x.Add(i);}
        var used=new HashSet<int>();
        for(int i=0;i<list.Length;i++){
            if(used.Contains(i))continue;var f=list[i];var shares=new Dictionary<int,int>();
            foreach(var p in f.p)foreach(int j in table[PointKey(p)])if(j!=i&&!used.Contains(j))shares[j]=shares.TryGetValue(j,out var n)?n+1:1;
            int other=-1;foreach(var q in shares)if(q.Value==2&&(f.lo-list[q.Key].lo).sqrMagnitude<.000018f&&(f.hi-list[q.Key].hi).sqrMagnitude<.000018f){other=q.Key;break;}
            if(other<0)continue;var g=list[other];var corners=new V[4];var have=new bool[4];
            void Corners(Face h){for(int k=0;k<3;k++){
                float x=Mathf.InverseLerp(f.lo.x,f.hi.x,h.uv[k].x),y=Mathf.InverseLerp(f.hi.y,f.lo.y,h.uv[k].y); // v max is front in usual native bank
                if(Mathf.Min(x,1-x)>.06f||Mathf.Min(y,1-y)>.06f)continue;
                int c=y<.5f?(x<.5f?0:1):(x<.5f?3:2);corners[c]=h.p[k];have[c]=true;
            }}
            Corners(f);Corners(g);if(!have.All(x=>x))continue;
            var pch=new Patch{a=corners[0],b=corners[1],c=corners[2],d=corners[3]};
            if(pch.Rise<0){(pch.a,pch.d)=(pch.d,pch.a);(pch.b,pch.c)=(pch.c,pch.b);}
            if(pch.Width<.65f||pch.Run<.7f||pch.Rise<.18f)continue;
            used.Add(i);used.Add(other);yield return pch;
        }
    }
    void Build(){
        var shader=Resources.Load<Shader>("HanshinArchitecture");if(!shader||!shader.isSupported)throw new InvalidOperationException("Architecture shader missing");
        mat=Own(new Material(shader));var shadow=Resources.Load<Shader>("HanshinSeatContact");if(shadow&&shadow.isSupported)contactMat=Own(new Material(shadow));
        var source=Array.Find(venue.GetComponentsInChildren<MeshFilter>(),f=>f.name=="base04"&&f.sharedMesh&&f.sharedMesh.isReadable);
        if(!source)throw new InvalidOperationException("Missing real base04");
        var faces=Faces(source);
        bool Seat(Face f)=>f.normal.y>.90f&&f.area>1&&f.High<4&&f.lo.x>.799f&&f.hi.x<.930f&&f.lo.y>.868f&&f.hi.y<.995f&&Mathf.Min((f.hi-f.lo).x,(f.hi-f.lo).y)>.05f;
        foreach(var patch in Patches(faces.Where(Seat))){
            if(patch.Width<2||patch.Width>12||patch.Run<3.7f||patch.Run>8||patch.Rise>1.5f)continue;
            Seating(patch,Cell(patch.Centre));
        }
        if(SeatBlocks<40)throw new InvalidOperationException("Unexpected native seat geometry");
        // Native tiled narrow steep flights adjacent to the seat bays. Wide
        // slope/door ramps are deliberately left as ramps, not blocked by stairs.
        var stair=faces.Where(f=>f.normal.y>.80f&&f.area>1&&f.High<4.3f&&f.High-f.Low>.25f&&f.lo.x>.798f&&f.hi.x<.931f&&f.lo.y>.652f&&f.hi.y<.868f&&V.Dot(f.Centre,N)>206&&V.Dot(f.Centre,N)<235);
        foreach(var patch in Patches(stair))if(patch.Width>=1.1f&&patch.Width<2.7f&&patch.Run<12&&patch.Rise>.25f){
            int rows=Mathf.Clamp(Mathf.CeilToInt(patch.Rise/.18f),2,18);var s=Cell(patch.Centre);
            StairFlights++;Terrace(patch,s,rows,false);
            // Edge railing only at the actual narrow stair boundary, ends stay open.
            V a=patch.Point(.035f,0)+Y*.80f,b=patch.Point(.035f,1)+Y*.80f;
            Rail(s,a,b,.035f,true,1.6f);V c=patch.Point(.965f,0)+Y*.80f,d=patch.Point(.965f,1)+Y*.80f;Rail(s,c,d,.035f,true,1.6f);
        }
        foreach(var pair in sectors)Flush("Hanshin original seat blocks "+pair.Key,pair.Value,true);
        LoadNigawa();FitLobby(faces);
        var facade=new Sector();Facade(faces,facade);Flush("Hanshin surveyed fascia and window frames",facade);
        Scoreboard();Rear();CloseSeams(faces);BuildPublicConnections(source);
        Debug.Log($"[HanshinArchitecture] realSeatPatches={SeatBlocks} seats={Seats} treadSteps={Steps} nativeStairFlights={StairFlights} frameBars={Mullions} rearBays={RearBays} paddockRailSpans={PaddockRails} renderTriangles={Tris} solid/floorMeshes={WalkMeshes.Count}");
    }
    // Tread top equals actual visible simple floor; the shader's floor is
    // only shading, the separate PHY mesh is built from these same quads.
    void Terrace(Patch patch,Sector s,int rows,bool seats){
        for(int row=0;row<rows;row++){
            float t0=(float)row/rows,t1=(float)(row+1)/rows;
            V a=patch.Point(0,t0),b=patch.Point(1,t0),c=patch.Point(1,t1),d=patch.Point(0,t1);
            float oldA=a.y,oldB=b.y;a.y=d.y+.012f;b.y=c.y+.012f;c.y+=.012f;d.y+=.012f;
            s.view.Quad(a,b,c,d,Color(Concrete,1),Y);s.floor.Quad(a,b,c,d,Color(0),Y);
            V belowA=a,belowB=b;belowA.y=oldA+.011f;belowB.y=oldB+.011f;
            s.view.Quad(belowA,belowB,b,a,Color(0x8e9694,1),-N);
            Steps++;
            if(!seats)continue;
            V wide=V.ProjectOnPlane(b-a,Y).normalized,back=V.ProjectOnPlane(d-a,Y).normalized;
            int cols=Mathf.Max(2,Mathf.FloorToInt((patch.Width-.23f)/.57f));
            // Continuous rail directly under the front mouldings. This lets
            // glancing motion follow the alignment, instead of snagging the
            // individual shell corners through the gap between two chairs.
            float panDepth=Mathf.Min(.46f,patch.Run/rows*.62f);
            if(panDepth>=.30f){
                V P(float side)=>V.Lerp(V.Lerp(a,b,side),V.Lerp(d,c,side),.59f)
                    -back*(panDepth*.5f-.053f)+Y*.406f;
                V left=P(.012f),right=P(.988f);
                s.view.Beam(left,right,.092f,.078f,Color(0x526467,3));
                s.wall.Beam(left,right,.092f,.078f,Color(0));
                s.view.Beam(a+Y*.004f+back*.035f,b+Y*.004f+back*.035f,.042f,.008f,Color(0x646f72));
            }
            for(int k=0;k<cols;k++){
                float x=(k+.5f)/cols;V p=V.Lerp(V.Lerp(a,b,x),V.Lerp(d,c,x),.59f);
                float maxDepth=Mathf.Min(.46f,patch.Run/rows*.62f);
                if(maxDepth<.30f)continue;
                Chair(s,p,wide,back,maxDepth,Seats++);s.SeatContact(p,wide,back,maxDepth);
            }
        }
        CloseTerrace(patch,rows,seats);
    }
    void Seating(Patch p,Sector s){
        SeatBlocks++;int rows=Mathf.Max(7,Mathf.CeilToInt(p.Rise/.195f));Terrace(p,s,rows,true);
    }
    void Chair(Sector s,V p,V wide,V back,float depth,int i){
        // Muted moulded shells on an individual steel support, as on the
        // actual outdoor stand. Size/spacing follow an adult seat, not pixels.
        // Neutral gray/charcoal moulded seats are visible in the current
        // real stand. Vary whole seating sections plus subtle weathering,
        // instead of randomly colouring each individual chair.
        int[] colors={0x90999a,0xb4b0a0,0xb6b9ae,0x98a69e,0xbab3a1};
        int block=Mathf.Abs(Mathf.FloorToInt(V.Dot(p,U)/18))%colors.Length;
        Color32 c=Color(colors[block],2);float k=.94f+.10f*((uint)i*2654435761u>>28)/15f;
        c.r=(byte)(c.r*k);c.g=(byte)(c.g*k);c.b=(byte)(c.b*k);var metal=Color(Dark,3);
        V pan=p+Y*.458f;
        float Rounded(float v){return 1-.09f*Mathf.Pow(Mathf.Abs(v),8);}
        s.view.SmoothShell((u,v)=>{
            float x=2*u-1,z=2*v-1;
            float width=.24f*Rounded(z),d=depth*.5f*Rounded(x);
            float bend=.021f*x*x-.033f*Mathf.Pow(Mathf.Max(0,-z),5)+.016f*Mathf.Pow(Mathf.Max(0,z),3);
            return pan+wide*(x*width)+back*(z*d)+Y*bend;
        },Y,.038f,6,4,c);
        s.wall.Box(pan-Y*.022f,wide,back,.45f,depth-.02f,.071f,Color(0));
        V rear=p+back*(depth*.5f-.018f)+Y*.665f;
        s.view.SmoothShell((u,v)=>{
            float x=2*u-1,z=2*v-1;
            float width=.227f*(.88f+.12f*Mathf.SmoothStep(0,1,(z+1)*.5f))*Rounded(z);
            float bend=.043f*(1-x*x)+.058f*z;
            return rear+wide*(x*width)+Y*(.224f*z)+back*bend;
        },-back,.032f,6,5,c);
        // Small solid proxy follows the curved shell thickness rather than
        // occupying the full space between rows or the access aisle.
        s.wall.Box(rear+back*.024f,wide,back,.43f,.12f,.43f,Color(0));
        for(int side=-1;side<=1;side+=2){
            V foot=p+wide*(side*.17f)-back*.06f,top=foot+Y*.395f+back*.07f;
            s.view.Beam(foot+Y*.012f,top,.038f,.044f,metal);
            s.wall.Beam(foot+Y*.018f,top,.035f,.039f,Color(0));
        }
        // Recessed dark backing for the seat reference tab.
        s.view.Box(rear+Y*.113f+back*.048f,wide,back,.093f,.026f,.049f,Color(0x334c59));
        s.view.Beam(pan-wide*.20f-Y*.06f,pan+wide*.20f-Y*.06f,.054f,.054f,metal);
    }
    void Rail(Sector s,V a,V b,float r,bool physical,float span=1.6f){
        int n=Mathf.Max(1,Mathf.CeilToInt(V.Distance(a,b)/span));
        s.view.Tube(a,b,r,8,Color(Steel,3));
        if(physical)s.wall.Tube(a,b,r,6,Color(0));
        for(int k=0;k<=n;k++){
            V p=V.Lerp(a,b,(float)k/n),lo=p-Y*.78f;
            s.view.Tube(lo,p,.031f,8,Color(Steel,3));
            if(physical)s.wall.Tube(lo,p,.029f,6,Color(0));
        }
    }
    void Facade(List<Face> faces,Sector s){
        var seen=new HashSet<string>();
        bool Glass(Face f)=>Mathf.Abs(f.normal.y)<.15f&&Mathf.Abs(V.Dot(f.normal,N))>.90f&&V.Dot(f.Centre,N)>213&&V.Dot(f.Centre,N)<260&&f.Low>2.7f&&f.lo.x>.5001f&&f.hi.x<.664f&&
            ((f.lo.y>.947f&&f.hi.y<.9998f)||(f.lo.y>.814f&&f.hi.y<.867f)||(f.lo.y>.746f&&f.hi.y<.800f));
        foreach(var f in faces.Where(f=>Glass(f)&&!IsPublicStairPanel(f))){
            V outward=V.Dot(f.normal,N)>0?-f.normal:f.normal;
            for(int col=1;col<=9;col++){
                float u=.5009f+.01612f*col;if(u<=f.lo.x+.00018f||u>=f.hi.x-.00018f)continue;
                var hits=new List<V>();
                for(int k=0;k<3;k++){int j=(k+1)%3;float x=f.uv[k].x,y=f.uv[j].x;if((u-x)*(u-y)>0||Mathf.Abs(x-y)<.00001f)continue;
                    var p=V.Lerp(f.p[k],f.p[j],(u-x)/(y-x));if(!hits.Any(t=>(t-p).sqrMagnitude<.0000001f))hits.Add(p);}
                if(hits.Count!=2||V.Distance(hits[0],hits[1])<.10f)continue;
                bool main=col%3==2;
                float proud=main?.087f:.036f;
                V a0=hits[0]+outward*proud,a1=hits[1]+outward*proud;
                s.view.Beam(a0,a1,main?.092f:.045f,main?.169f:.069f,Color(main?0x394851:0x64777f,3));
                if(main)s.view.Beam(a0+outward*.084f,a1+outward*.084f,.058f,.022f,Color(0xb5b7ae,3));
                Mullions++;
            }
            // Native horizontal window head/sill, never a diagonal triangle seam.
            for(int k=0;k<3;k++){
                int j=(k+1)%3;V a=f.p[k],b=f.p[j];float length=V.Distance(a,b);
                if(length<.4f||Mathf.Abs(a.y-b.y)>.055f)continue;
                string key=PointKey((a+b)*.5f)+"/"+Mathf.RoundToInt(length*100);
                if(!seen.Add(key))continue;
                s.view.Beam(a+outward*.052f,b+outward*.052f,.065f,.09f,Color(Trim,3));
                if(a.y>f.Centre.y+.51f){
                    V transom=outward*.061f-Y*.527f;
                    s.view.Beam(a+transom,b+transom,.109f,.057f,Color(0x415058,3));
                    s.view.Beam(a+transom+Y*.03f,b+transom+Y*.03f,.112f,.019f,Color(0x929997,3));
                }
            }
        }
        // The shell's four actual ledge edges. A shallow drip fascia and
        // structural soffit ribs add silhouette detail underneath each slab.
        float[] heights={8.3f,13.9f,19.4f,24.9f};
        foreach(var f in faces){
            var ordered=f.p.OrderByDescending(p=>p.y).ToArray();V a=ordered[0],b=ordered[1],c=ordered[2],mid=(a+b)*.5f;
            float m=V.Dot(mid,N),length=V.Distance(a,b);
            if(!heights.Any(h=>Mathf.Abs(a.y-h)<.09f)||Mathf.Abs(a.y-b.y)>.05f||a.y-c.y<.25f||m<214||m>259||length<2||length>30||Mathf.Abs(V.Dot((b-a).normalized,U))<.92f)continue;
            string key=PointKey(mid)+"/"+Mathf.RoundToInt(length*100);if(!seen.Add(key))continue;
            s.view.Beam(a-N*.048f-Y*.18f,b-N*.048f-Y*.18f,.14f,.16f,Color(0xb6bdba,3));
            s.view.Beam(a-N*.055f-Y*.301f,b-N*.055f-Y*.301f,.116f,.091f,Color(0x29373c,3));
            int count=Mathf.Max(1,Mathf.CeilToInt(length/3.5f));
            for(int k=0;k<count;k++){
                V p=V.Lerp(a,b,(k+.5f)/count);
                s.view.Beam(p-N*.015f-Y*.21f,p+N*.78f-Y*.42f,.075f,.14f,Color(0x737f80,3));
                s.view.Beam(p+N*.20f-Y*.23f,p+N*.58f-Y*.24f,.11f,.065f,Color(0xffebbb,9));
            }
        }
    }
    void WalkQuad(Sector s,V a,V b,V c,V d,int rgb,int mode=1){
        s.view.Quad(a,b,c,d,Color(rgb,mode),Y);s.floor.Quad(a,b,c,d,Color(0),Y);
    }
    void Box(Sector s,V p,float w,float d,float h,int rgb,int kind=0,bool solid=true){
        s.view.Box(p,U,N,w,d,h,Color(rgb,kind));if(solid)s.wall.Box(p,U,N,w,d,h,Color(0));
    }
    void Scoreboard(){
        var filters=venue.GetComponentsInChildren<MeshFilter>();
        var monitor=Array.Find(filters,f=>f.name=="monitor_A"&&f.sharedMesh&&f.sharedMesh.isReadable);
        if(!monitor)return;var matrix=transform.worldToLocalMatrix*monitor.transform.localToWorldMatrix;
        var points=monitor.sharedMesh.vertices.Select(p=>matrix.MultiplyPoint3x4(p)).Distinct().OrderBy(p=>p.y).ToArray();
        if(points.Length!=4)return;
        V bottom0=points[0],bottom1=points[1],horizontal=V.ProjectOnPlane(bottom1-bottom0,Y);
        float width=horizontal.magnitude,height=points.Max(p=>p.y)-points.Min(p=>p.y);
        if(width<25||height<6)return;
        V x=horizontal.normalized,front=V.Cross(x,Y).normalized;if(front.z<0)front=-front;
        V center=(points[0]+points[1]+points[2]+points[3])*.25f;
        FitVision(center,front);
        var planes=new Dictionary<int,(float area,float depth)>();
        foreach(var filter in filters){
            if(!filter.sharedMesh||!filter.sharedMesh.isReadable||!(filter.name=="base01"||filter.name=="base02"||filter.name=="base03"||filter.name=="base04"))continue;
            foreach(var f in Faces(filter)){
                V k=f.Centre-center;float depth=-V.Dot(k,front);
                if(depth<.16f||depth>9||Mathf.Abs(V.Dot(k,x))>width*.55f||Mathf.Abs(k.y)>height*.6f||Mathf.Abs(V.Dot(f.normal,front))<.91f)continue;
                int id=Mathf.RoundToInt(depth*5);
                if(planes.TryGetValue(id,out var value))planes[id]=(value.area+f.area,value.depth+f.area*depth);
                else planes[id]=(f.area,f.area*depth);
            }
        }
        if(planes.Count==0)return;
        var best=planes.Values.OrderByDescending(a=>a.area).First();
        if(best.area<width*height*.12f)return;
        float dep=best.depth/best.area;V rear=center-front*(dep+.055f),z=-front;
        var s=new Sector();
        // Real native scoreboard rear skin: add bolted vertical panel seams,
        // louvers, visible diagonal service braces and a maintenance ladder.
        int panels=Mathf.Max(6,Mathf.RoundToInt(width/3.8f));
        for(int i=0;i<=panels;i++){
            V p=rear+x*((i/(float)panels-.5f)*width*.96f);
            s.view.Beam(p-Y*(height*.455f),p+Y*(height*.455f),.085f,.095f,Color(0x85928e,3));
        }
        for(int side=-1;side<=1;side+=2){
            V baseP=rear+x*side*width*.44f;
            for(int k=0;k<8;k++)s.view.Beam(baseP+x*side*.60f+Y*(height*.19f+k*.13f),baseP-x*side*.60f+Y*(height*.19f+k*.13f),.075f,.05f,Color(0x49595b,3));
        }
        for(int k=0;k<3;k++){
            V a=rear+Y*(-height*.42f+k*height*.32f)-x*width*.48f,b=rear+Y*(-height*.42f+k*height*.32f)+x*width*.48f;
            s.view.Beam(a,b,.07f,.105f,Color(0x778684,3));
        }
        // The outdoor build supplies two conforming caged ladders.
        if(!Nigawa){
        V ladder=rear+x*width*.37f+z*.14f-Y*height*.44f;
        for(int side=-1;side<=1;side+=2)s.view.Tube(ladder+x*.24f*side,ladder+x*.24f*side+Y*(height*.85f),.026f,8,Color(Steel,3));
        for(int row=0;row<Mathf.FloorToInt(height*.85f/.30f);row++){
            V p=ladder+Y*(row*.30f);s.view.Tube(p-x*.24f,p+x*.24f,.021f,7,Color(Steel,3));
        }
        }
        Flush("Hanshin original Turf Vision rear details",s);
        Debug.Log($"[HanshinArchitecture] native scoreboard width={width:F2} height={height:F2} rearDepth={dep:F2} measuredPanelArea={best.area:F1}");
    }
    void Rear(){
        var b=new Sector();
        // The published venue plan has the paddock behind the main stand,
        // and a wide outdoor public concourse. No location-specific branding
        // or invented off-site roads; built volume only in the missing shell.
        // Anchor to the rear edge of the native high canopy (N about 254–256).
        float lo=12,hi=SeamsEnabled?326.7f:346,rear=258.4f;float bay=(hi-lo)/24;
        // No invisible rectangle across the exterior: actual walk surface is
        // tiled open ground. The low apron frontage overlaps the original
        // terrain below its surface to meet grade without z-fighting.
        if(Nigawa){
            // Keep the public hall level over the shallow original sill.
            // Split the rear slab around the open end of the ramp.
            void Deck(float l,float r,float a,float z,float depth=.36f){
                float y=a==236?-.045f:0;
                Slab(b,Coord(l,a,y),Coord(r,a,y),Coord(r,z,0),Coord(l,z,0),depth,
                     a==236?0xb4ada0:0xb5aa9b,true,true,1);
            }
            Deck(-2,166.7f,236,243);Deck(166.7f,171.62f,236,243,.142f);Deck(171.62f,360,236,243);
            Deck(-2,360,243,298.3f);Deck(-2,118,298.3f,303.1f);
            Deck(154,360,298.3f,303.1f);Deck(-2,360,303.1f,345);
        }else{
        if(SeamsEnabled)Slab(b,Coord(-2,236,-.045f),Coord(360,236,-.045f),Coord(360,243,0),Coord(-2,243,0),.36f,0xb4ada0,true,true,1);else WalkQuad(b,Coord(-2,236,-.045f),Coord(360,236,-.045f),Coord(360,243,0),Coord(-2,243,0),0xb4ada0,1);
        if(SeamsEnabled)Slab(b,Coord(-2,243,0),Coord(360,243,0),Coord(360,345,0),Coord(-2,345,0),.36f,0xb5aa9b,true,true,1);else WalkQuad(b,Coord(-2,243,0),Coord(360,243,0),Coord(360,345,0),Coord(-2,345,0),0xb5aa9b,1);
        }
        // Garden strips indicate the actual site boundary instead of an
        // abrupt, invisible perimeter. Only visible curbs have solid faces.
        if(SeamsEnabled)Slab(b,Coord(-2,345,.012f),Coord(360,345,.012f),Coord(360,353,.012f),Coord(-2,353,.012f),.36f,0x73895a,true,true,4);else WalkQuad(b,Coord(-2,345,.012f),Coord(360,345,.012f),Coord(360,353,.012f),Coord(-2,353,.012f),0x73895a,4);
        for(int i=0;i<=24;i++){
            float u=lo+bay*i;
            Box(b,Coord(u,rear-.25f,16.1f),.58f,.92f,32.2f,0xbab9b0,0);
        }
        for(int i=0;i<24;i++){
            float u=lo+bay*(i+.5f);bool passage=i==0||i==11||i==12||i==23;
            if(!passage){
                Box(b,Coord(u,rear-.18f,2.48f),bay-.60f,.42f,4.95f,0xa8acaa,7);
                // Two leaf service/entrance doors; the original drawing gives
                // no precise individual doors, so these are visual approximations.
                float dw=Mathf.Min(3.2f,bay*.26f);float half=dw*.5f;
                for(int k=-1;k<=1;k+=2){
                   Box(b,Coord(u+k*dw*.25f,rear+.06f,1.40f),half-.035f,.09f,2.8f,0x50636c,5,false);
                   Box(b,Coord(u+k*.10f,rear+.125f,1.15f),.034f,.12f,.30f,0xbec8c2,3,false);
                }
                foreach(int sign in new[]{-1,1})Box(b,Coord(u+dw*.5f*sign,rear+.11f,1.43f),.08f,.12f,2.90f,0x81908f,3,false);
                Box(b,Coord(u,rear+.13f,2.87f),dw+.16f,.12f,.08f,0x81908f,3,false);
                Box(b,Coord(u,rear+.55f,3.28f),dw+1.12f,1.15f,.15f,0x8b9693,7,false);
                Box(b,Coord(u,rear+.12f,3.38f),dw*.52f,.12f,.19f,0xc4cdc2,0,false);
            }else{
                // Central/side open concourse, real door-sized clear opening;
                // solid pier and lintel only, no collider spanning the portal.
                Box(b,Coord(u,rear-.22f,5.05f),bay-.60f,.42f,.74f,0xb5b6ae,7);
                // A real overhead concourse and lintels, with no wall in the
                // open passage. Leave four metres of clear headroom.
                Box(b,Coord(u,rear-9.3f,5.06f),bay-.60f,18.6f,.28f,0xb8b9b0,0);
                for(int row=1;row<=4;row++)Box(b,Coord(u,rear-row*3.9f,4.83f),bay-.7f,.17f,.21f,0xa1a6a1,3,false);
                float pier=Nigawa&&(i==11||i==12)?bay*.476f:bay*.39f;
                Box(b,Coord(u-pier,rear+.03f,2.18f),.60f,.72f,4.35f,0xbcbdb5,1);
                Box(b,Coord(u+pier,rear+.03f,2.18f),.60f,.72f,4.35f,0xbcbdb5,1);
                for(int k=0;k<4;k++)Box(b,Coord(u+(k-1.5f)*2.1f,rear-2.8f,4.77f),.76f,.30f,.075f,0xe1dfca,0,false);
            }
            // Continuous first roof/spandrel closes the strip above the
            // entrance and service doors, no sky seen through thin facade.
            Box(b,Coord(u,rear-.02f,5.25f),bay-.50f,.40f,.68f,0xb7bbb3,7);
            for(int f=1;f<=5;f++){
                float y=f*5.55f;
                // Rear bay 17 opens onto the measured 8.32 m slab. Retain
                // opaque spandrels below the sill and at the storey head.
                // Upper opening of the two-storey main public gate. The
                // landing and the door jambs are authored together in Blender.
                if(Nigawa&&i==12&&f==1){
                    Box(b,Coord(u,rear-.05f,10.08f),bay-.50f,.40f,2.42f,0xbcc0ba,7);
                    continue;
                }
                if(Nigawa&&i==16&&f==1){
                    Box(b,Coord(u,rear-.05f,6.92f),bay-.50f,.40f,2.74f,0xbcc0ba,7);
                    Box(b,Coord(u,rear+.04f,10.94f),bay-.49f,.45f,.66f,0xb2b9b3,7);
                    continue;
                }
                Box(b,Coord(u,rear-.29f,y+2.98f),bay-.52f,.14f,3.96f,0x4b5d65,5,false);
                Box(b,Coord(u,rear-.05f,y+.51f),bay-.50f,.40f,1.04f,0xbcc0ba,7);
                // Seven individually glazed panels, recessed where their
                // metal mullions and horizontal transom project in relief.
                float pitch=(bay-.54f)/7;
                for(int k=0;k<7;k++){
                    float x=u-bay*.5f+.27f+pitch*(k+.5f);
                    int[] panes={0x647c85,0x6c8490,0x57717e,0x6f858c};
                    Box(b,Coord(x,rear-.045f,y+2.98f),pitch-.044f,.34f,3.94f,panes[(i+2*f+k)%panes.Length],5);
                    Box(b,Coord(x+pitch*.5f-.02f,rear+.18f,y+2.98f),.055f,.12f,3.94f,0x788e94,3,false);
                    Box(b,Coord(x,rear+.18f,y+2.16f),pitch-.06f,.085f,.045f,0x82959b,3,false);
                }
                Box(b,Coord(u,rear+.04f,y+5.18f),bay-.49f,.45f,.77f,0xb2b9b3,7);
                Box(b,Coord(u,rear+.28f,y+4.88f),bay-.46f,.70f,.14f,0xaab1ad,3,false);
            }
            RearBays++;
        }
        // Visible roof lip and capped rear elevation, attached from actual
        // surveyed upper canopy height; no new whole-building hitbox.
        Box(b,Coord((lo+hi)*.5f,rear-2.0f,33.15f),hi-lo+1.5f,5.0f,.38f,0x7a8483,3);
        // Roof connection and edge flanges end at the actual high canopy.
        foreach(int side in new[]{-1,1}){
            float u=side<0?lo:hi;Box(b,Coord(u,rear-2.2f,16.0f),.32f,4.3f,32.0f,0xb3b5ae,7);
        }
        // An outdoor walkway with visible contrasting paving (a public
        // path shown on the JRA map), shallow curb/planted breaks and seats.
        WalkQuad(b,Coord(5,272,.015f),Coord(348,272,.015f),Coord(348,277,.015f),Coord(5,277,.015f),0xb6a392,8);
        for(int i=0;i<12;i++){
            float u=20+i*28;
            if(u>150&&u<(Nigawa?270:240))continue;
            float n=264.7f;
            Box(b,Coord(u,n,.24f),4.2f,1.18f,.48f,0xb1aa98,1);
            for(int j=0;j<9;j++){
                V p=Coord(u-1.8f+j*.45f,n,.74f);
                b.view.Chamfer(p,U,N,.72f,1.04f,.54f,.19f,Color(0x587848,4),Y);
            }
            b.wall.Box(Coord(u,n,.70f),U,N,4.02f,.99f,.50f,Color(0));
            Box(b,Coord(u,n+1.43f,.43f),2.1f,.52f,.12f,0x8a7561,0);
            for(int j=-1;j<=1;j+=2)Box(b,Coord(u+j*.72f,n+1.43f,.20f),.085f,.45f,.40f,0x4e5b5e,3);
        }
        WalkQuad(b,Coord(-2,346,.035f),Coord(360,346,.035f),Coord(360,349,.035f),Coord(-2,349,.035f),0x9d9a90,1);
        Flush("Hanshin rear elevation and public concourse",b);
        Paddock();
    }
    void Paddock(){
        var s=new Sector();const float cu=204,cn=304,innerA=24,innerB=9.8f,outerA=29.4f,outerB=15.2f;
        const int count=112;
        V Ring(float a,float b,float t,float y)=>Coord(cu+a*Mathf.Cos(t),cn+b*Mathf.Sin(t),y);
        var center=Coord(cu,cn,.045f);float turn=2*Mathf.PI/count;
        for(int k=0;k<count;k++){
            float a=k*turn,b=(k+1)*turn;
            V i0=Ring(innerA,innerB,a,.045f),i1=Ring(innerA,innerB,b,.045f),o0=Ring(outerA,outerB,a,.055f),o1=Ring(outerA,outerB,b,.055f);
            s.view.Tri(center,i0,i1,Color(0x578e78,4),Y);s.floor.Tri(center,i0,i1,Color(0),Y);
            WalkQuad(s,i0,i1,o1,o0,0xb58063,6);
            // Spectator apron with three actual rising viewing terraces,
            // based on the real paddock photo. Long-axis access lanes remain
            // flat and open. These are new measured-proportion geometry.
            bool gap=Mathf.Abs(Mathf.Sin(a+turn*.5f))<.13f;
            V a0=Ring(outerA+1.15f,outerB+1.15f,a,.074f),a1=Ring(outerA+1.15f,outerB+1.15f,b,.074f);
            WalkQuad(s,o0,o1,a1,a0,0xc3bcad,1);
            for(int row=0;row<3;row++){
                float r0=1.15f+1.24f*row,r1=r0+1.24f,oldY=.074f+(gap?0:.165f*row),y=.074f+(gap?0:.165f*(row+1));
                V p=Ring(outerA+r0,outerB+r0,a,y),q=Ring(outerA+r0,outerB+r0,b,y),rr=Ring(outerA+r1,outerB+r1,b,y),z=Ring(outerA+r1,outerB+r1,a,y);
                if(SeamsEnabled&&!gap)Slab(s,p,q,rr,z,.185f,0xb9b5ab,true);
                else WalkQuad(s,p,q,rr,z,0xb9b5ab,1);
                if(!gap&&!SeamsEnabled)s.view.Quad(p+Y*(oldY-y),q+Y*(oldY-y),q,p,Color(0x9fa39c,7));
            }
            if(!gap){
                V p=Ring(outerA+4.87f,outerB+4.87f,a,1.39f),q=Ring(outerA+4.87f,outerB+4.87f,b,1.39f);
                s.view.Tube(p,q,.040f,9,Color(0xbeccc5,3),false);s.wall.Tube(p,q,.037f,7,Color(0),false);
                if(k%4==0){s.view.Tube(p-Y*.81f,p,.038f,9,Color(Steel,3));s.wall.Tube(p-Y*.81f,p,.035f,7,Color(0));}
                V e=Ring(outerA+4.87f,outerB+4.87f,a,.569f),f=Ring(outerA+4.87f,outerB+4.87f,b,.569f);
                V edgeTop=SeamsEnabled?e-Y*.185f:e,edgeEnd=SeamsEnabled?f-Y*.185f:f;
                s.view.Quad(edgeTop,edgeEnd,f-Y*.54f,e-Y*.54f,Color(0xa9aaa1,7));s.wall.Quad(edgeTop,e-Y*.54f,f-Y*.54f,edgeEnd,Color(0));
            }
            // Inner/outer steel rails retain the two actual open gate lanes.

            foreach(bool inside in new[]{true,false}){
                float aa=inside?innerA:outerA,bb=inside?innerB:outerB;
                if(gap)continue;
                V p0=Ring(aa,bb,a,.98f),p1=Ring(aa,bb,b,.98f);
                s.view.Tube(p0,p1,.031f,8,Color(0xe1e4df,3),false);s.wall.Tube(p0,p1,.029f,6,Color(0),false);
                s.view.Tube(p0-Y*.48f,p1-Y*.48f,.023f,7,Color(0xdce1d9,3),false);s.wall.Tube(p0-Y*.48f,p1-Y*.48f,.021f,6,Color(0),false);
                if(k%3==0){s.view.Tube(p0-Y*.90f,p0,.029f,8,Color(0xe7e8df,3));s.wall.Tube(p0-Y*.90f,p0,.027f,6,Color(0));}
                PaddockRails++;
            }
        }
        if(Nigawa){
            Flush("Hanshin paddock oval and physical apron",s);
            return; // The deep display and membrane replace the old rim only.
        }
        // Rear scoreboard housing, matching the public paddock photo's
        // gray rectangular enclosure and raised dark information screen.
        Box(s,Coord(cu,cn+outerB+5.5f,5.35f),19.4f,1.8f,6.2f,0xb9bcb6,1);
        Box(s,Coord(cu,cn+outerB+4.56f,5.5f),15.2f,.13f,4.8f,0x27353d,5,false);
        foreach(int side in new[]{-1,1}){
            Box(s,Coord(cu+side*7.79f,cn+outerB+4.45f,5.5f),.30f,.24f,5.08f,0x80908e,3,false);
            Box(s,Coord(cu,cn+outerB+4.45f,5.5f+side*2.52f),15.88f,.24f,.22f,0x80908e,3,false);
        }
        for(int k=0;k<12;k++)Box(s,Coord(cu-8.4f+k*1.52f,cn+outerB+6.42f,7.0f),.83f,.13f,.055f,0x4c5a5d,3,false);
        Box(s,Coord(cu-8.1f,cn+outerB+5.5f,1.22f),1.1f,1.25f,2.44f,0xb1b3ab,1);
        Box(s,Coord(cu+8.1f,cn+outerB+5.5f,1.22f),1.1f,1.25f,2.44f,0xb1b3ab,1);
        // Open-centre steel canopy/walkway from the real paddock imagery,
        // rather than a fictitious entire internal building. Repeated rim
        // truss chords, triangulated ribs and physical pillar supports.
        const int ribs=32;float dt=2*Mathf.PI/ribs;
        for(int k=0;k<ribs;k++){
            float a=k*dt,b=(k+1)*dt;if(Mathf.Sin(a+dt*.5f)<-.3f||Mathf.Abs(Mathf.Sin(a+dt*.5f))<.09f)continue;
            V p=Ring(outerA+5.1f,outerB+5.1f,a,6.15f),q=Ring(outerA+5.1f,outerB+5.1f,b,6.15f);
            V t=Ring(outerA+.95f,outerB+.95f,a,7.18f),u=Ring(outerA+.95f,outerB+.95f,b,7.18f);
            s.view.Quad(p,q,u,t,Color(0xc7ceca,3),Y);
            if(SeamsEnabled){
                V skinDrop=Y*.095f;s.view.Quad(p-skinDrop,t-skinDrop,u-skinDrop,q-skinDrop,Color(0xa0aba5,3),-Y);
                s.view.Quad(p,q,q-skinDrop,p-skinDrop,Color(0x85938d,3));
                s.view.Quad(t,u,u-skinDrop,t-skinDrop,Color(0x85938d,3));
                s.view.Quad(p,t,t-skinDrop,p-skinDrop,Color(0x85938d,3));
                s.view.Quad(q,u,u-skinDrop,q-skinDrop,Color(0x85938d,3));
            }
            s.view.Beam(p,q,.20f,.18f,Color(0x879797,3));s.view.Beam(t,u,.20f,.18f,Color(0xa0aead,3));
            s.view.Beam(p,t,.15f,.17f,Color(0x999f9e,3));s.view.Beam(p,u,.085f,.10f,Color(0x889997,3));
            V drop=t-Y*.48f;s.view.Beam(drop,u-Y*.48f,.10f,.12f,Color(0xb4bfb8,3));
            s.view.Beam(drop,p,.075f,.09f,Color(0x82928e,3));
            if(k%3==0){V baseP=p;baseP.y=.08f;s.view.Tube(baseP,p,.22f,14,Color(0xb0bcb7,3));s.wall.Tube(baseP,p,.20f,10,Color(0));
                s.view.Beam(p-Y*.94f,t,.12f,.16f,Color(0x8a9994,3));
                s.view.Beam(p-Y*1.02f,q,.11f,.12f,Color(0x8a9994,3));
            }
        }
        // Planting boxes in the surrounding circulation space. Their
        // visible walls, not a single solid ellipse, constrain movement.
        for(int side=-1;side<=1;side+=2)for(int k=0;k<5;k++){
            float u=cu+side*(outerA+9+k*3.5f),n=cn+side*6.0f;
            if(u<15||u>342)continue;
            Box(s,Coord(u,n,.23f),2.6f,1.25f,.46f,0x9a9c8e,1);
            for(int j=0;j<6;j++){V p=Coord(u-1.02f+j*.41f,n,.67f);s.view.Chamfer(p,U,N,.63f,1.03f,.46f,.18f,Color(0x638353,4),Y);}
            s.wall.Box(Coord(u,n,.66f),U,N,2.42f,.98f,.42f,Color(0));
        }
        Flush("Hanshin paddock oval and steel canopy",s);
    }
    V lastDetailEye=new V(float.PositiveInfinity,0,0);

    internal void UpdateDetail(V eye){
        // The 245m seating LOD cannot benefit from duplicate per-frame
        // renderer bounds tests from both the stage and its camera climate.
        if((lastDetailEye-eye).sqrMagnitude<.75f*.75f)return;
        lastDetailEye=eye;
        UpdateField(eye);
        // The first close shot / camera cut must not wait for a delayed
        // LOD tick. A few static sector bounds are much cheaper than a stall.
        // Original painted seating remains the distant LOD. The collider is
        // still the actual chair at exploration range, not a switchable wall.
        foreach(var r in near)if(r){bool on=r.bounds.SqrDistance(eye)<245f*245f;if(r.enabled!=on)r.enabled=on;}
    }
    void LateUpdate(){var cam=Camera.main;if(cam)UpdateDetail(cam.transform.position);}
    void OnDestroy(){RestoreNativeStairMesh();foreach(var o in owned)if(o)Destroy(o);WalkMeshes.Clear();}
}
