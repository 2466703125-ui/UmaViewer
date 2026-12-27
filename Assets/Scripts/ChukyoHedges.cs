using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// Chukyo's three distinct planting islands. Preserve the complete native
// meshes for collision, jumps, gates, course changes and the stock F8 view.
internal sealed partial class HanshinArchitecture {
    Material chukyoLeafSkin,chukyoShoots;
    V hedgeEye=new V(9000,0,0);
    struct LeafFace {
        public V a,b,c,n;
        public Color32 rgb;
        public float area;
    }
    sealed class HedgeCell {
        internal Bounds bounds;
        internal List<LeafFace> faces=new List<LeafFace>();
        internal MeshRenderer leaves;
    }
    readonly Dictionary<Vector2Int,HedgeCell> hedgeCells=new Dictionary<Vector2Int,HedgeCell>();

    void PrepareChukyoLeaves(){
        if(chukyoLeafSkin)return;
        var data=Resources.Load<TextAsset>("ChukyoHedgeLeaf");
        var core=Resources.Load<Shader>("ChukyoHedge");
        if(!data||!core||!core.isSupported)throw new InvalidDataException("Missing Chukyo leafy surface");
        try{
            var leaf=Own(new Texture2D(512,512,TextureFormat.RGBA32,true,true){
                wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear,anisoLevel=4,name="Chukyo evergreen shoots"
            });
            using(var source=new MemoryStream(data.bytes))
            using(var stream=new BinaryReader(new GZipStream(source,CompressionMode.Decompress))){
                var pixels=stream.ReadBytes(512*512*4);
                if(pixels.Length!=512*512*4||stream.BaseStream.ReadByte()!=-1)
                    throw new InvalidDataException("Chukyo lamina extent");
                leaf.SetPixels32(LeafColours(pixels));
                leaf.Apply(true,true);
            }
            chukyoLeafSkin=Own(new Material(core){mainTexture=leaf,name="Chukyo garden and grove"});
            var shoots=Resources.Load<Shader>("ChukyoHedgeSprays");
            if(SystemInfo.supportsGeometryShaders&&shoots&&shoots.isSupported)
                chukyoShoots=Own(new Material(shoots){name="Chukyo spring flush"});
            else Debug.LogWarning("[ChukyoHedges] Leaf relief only on this graphics device");
        }finally{Resources.UnloadAsset(data);}
    }
    static Color32[] LeafColours(byte[] src){
        var p=new Color32[src.Length/4];
        for(int i=0,k=0;i<p.Length;i++,k+=4)p[i]=new Color32(src[k],src[k+1],src[k+2],src[k+3]);
        return p;
    }
    static int HedgeIsland(Vector2 uv){
        float x=uv.x*2048f,y=(1-uv.y)*2048f;
        if(x>=-2&&x<=545&&y>=1405&&y<=1538)return 1;
        if(x>=-2&&x<=282&&y>=1533&&y<=2050)return 2;
        if(x>=1241&&x<=1388&&y>=1803&&y<=1938)return 3;
        return 0;
    }
    // Long native rectangles span up to 21 m. Bisect their longest edge,
    // sharing the midpoint and its normal across seams and shoulder strips.
    sealed class HedgeSkin {
        readonly Dictionary<Vector3Int,int> anchors=new Dictionary<Vector3Int,int>();
        readonly Dictionary<long,int> split=new Dictionary<long,int>();
        readonly List<float> h=new List<float>();
        readonly Batch b;
        readonly bool slope;
        internal HedgeSkin(Batch view,bool slope=false){b=view;this.slope=slope;}
        internal int Vertex(V p,Vector2 uv,int island){
            var key=Vector3Int.RoundToInt(2000*p);
            if(anchors.TryGetValue(key,out int i))return i;
            var px=uv.x*2048f;var py=(1-uv.y)*2048f;
            float relative=slope?(p.y+.059f)/3.259f:island==1?(1530-py)/108f:island==2?(257-px)/208f:(1931-py)/101f;
            anchors[key]=i=Add(p,Mathf.Clamp01(relative));
            return i;
        }
        int Add(V p,float height){
            int id=b.p.Count;
            b.p.Add(p);b.norm.Add(V.zero);h.Add(height);return id;
        }
        internal void Split(int x,int y,int z,V n){
            var p=b.p;
            float ab=(p[x]-p[y]).sqrMagnitude,bc=(p[y]-p[z]).sqrMagnitude,ca=(p[z]-p[x]).sqrMagnitude;
            float span=Mathf.Max(ab,Mathf.Max(bc,ca));
            if(span>1.98f){
                if(bc>ab&&bc>=ca)(x,y,z)=(y,z,x);
                else if(ca>ab&&ca>bc)(x,y,z)=(z,x,y);
                long key=((long)Math.Min(x,y)<<32)|(uint)Math.Max(x,y);
                if(!split.TryGetValue(key,out int w))
                    split[key]=w=Add((p[x]+p[y])*.5f,(h[x]+h[y])*.5f);
                Split(x,w,z,n);Split(w,y,z,n);
                return;
            }
            b.norm[x]+=n;b.norm[y]+=n;b.norm[z]+=n;
            b.ix.Add(x);b.ix.Add(y);b.ix.Add(z);
        }
        internal void Finish(){
            for(int i=0;i<b.p.Count;i++){
                V p=b.p[i],normal=b.norm[i].normalized;
                if(normal.sqrMagnitude<.8f)normal=Y;
                float tip=h[i],sky=Mathf.Clamp01(normal.y);
                float patch=Mathf.PerlinNoise(.56f*p.x+p.y*.17f, .69f*p.z-p.y*.45f);
                float size=(.017f+.026f*patch)+sky*(.033f+.052f*patch);
                b.p[i]=p+normal*size*Mathf.Lerp(.42f,1,Mathf.Clamp01(tip*4));
                b.norm[i]=normal;
                float value=.56f+.30f*Mathf.Sqrt(tip)+.19f*sky+.13f*patch;
                b.color.Add(new Color32((byte)((56+21*tip+8*patch)*value),
                    (byte)((94+30*tip+7*patch)*value),(byte)((54+6*patch)*value),(byte)(slope?125:20+100*tip)));
            }
        }
    }
    void LoadChukyoHedges(HanshinDetail d,MeshFilter[] native){
        PrepareChukyoLeaves();
        int faces=0,skin=0;
        foreach(var f in native){
            if(!f||(f.name!="base01"&&f.name!="base02"&&f.name!="base03"&&f.name!="base04"))continue;
            var m=f.sharedMesh;var r=f.GetComponent<Renderer>();
            if(!m||!m.isReadable||!r||!r.enabled||r.forceRenderingOff)continue;
            var uv=m.uv;var verts=m.vertices;var ix=m.triangles;
            if(verts.Length!=uv.Length)continue;
            var toLocal=transform.worldToLocalMatrix*f.transform.localToWorldMatrix;
            if(f.name=="base03")PlantChukyoBeds(uv,verts,ix,toLocal);
            var sector=new Sector();
            var surface=new HedgeSkin(sector.view);
            for(int i=0;i<ix.Length;i+=3){
                int a=ix[i],b=ix[i+1],c=ix[i+2];
                int id=HedgeIsland(uv[a]);
                if(id==0||HedgeIsland(uv[b])!=id||HedgeIsland(uv[c])!=id)continue;
                V x=toLocal.MultiplyPoint3x4(verts[a]),y=toLocal.MultiplyPoint3x4(verts[b]),z=toLocal.MultiplyPoint3x4(verts[c]);
                V n=V.Cross(y-x,z-x).normalized;
                if(n.sqrMagnitude<.5f)continue;
                surface.Split(surface.Vertex(x,uv[a],id),surface.Vertex(y,uv[b],id),surface.Vertex(z,uv[c],id),n);
                faces++;
            }
            surface.Finish();
            skin+=sector.view.ix.Count/3;
            IndexSprays(sector.view);
            Flush("Chukyo | clipped garden "+f.name,sector,false,chukyoLeafSkin);
        }
        if(faces!=6402)Debug.LogWarning("[ChukyoHedges] Recheck local planting UV count "+faces);
        Debug.Log($"[ChukyoHedges] native={faces} skin={skin} geometry={chukyoShoots!=null}");
    }

    HedgeCell SprigTile(V p){
        var key=new Vector2Int(Mathf.FloorToInt(p.x/13f),Mathf.FloorToInt(p.z/13f));
        if(!hedgeCells.TryGetValue(key,out var tile))
            hedgeCells[key]=tile=new HedgeCell{bounds=new Bounds(p,V.zero)};
        return tile;
    }
    // The flower clock and the sloping display below the flagpoles occupy
    // two small native islands separate from the clipped hedge patterns.
    void PlantChukyoBeds(Vector2[] uv,V[] verts,int[] ix,Matrix4x4 mx){
        var bed=new Sector();
        var clockFace=new Sector();
        var bank=new HedgeSkin(bed.view,true);
        uint seed=77471;
        int slopes=0,dial=0,blossoms=0;
        Vector2 Pixel(int k)=>new Vector2(uv[k].x,1-uv[k].y)*2048f;
        bool OnClock(Vector2 q)=>q.x>=411&&q.x<=546&&q.y>=675&&q.y<=809;
        bool OnBank(Vector2 q)=>q.x>=433&&q.x<=823&&q.y>=844&&q.y<=941;
        for(int i=0;i<ix.Length;i+=3){
            int a=ix[i],b=ix[i+1],c=ix[i+2];
            var s=Pixel(a);var t=Pixel(b);var u=Pixel(c);
            bool clock=OnClock(s)&&OnClock(t)&&OnClock(u);
            if(!clock&&!(OnBank(s)&&OnBank(t)&&OnBank(u)))continue;
            V x=mx.MultiplyPoint3x4(verts[a]),y=mx.MultiplyPoint3x4(verts[b]),z=mx.MultiplyPoint3x4(verts[c]);
            V mid=(x+y+z)/3f;
            var cross=V.Cross(y-x,z-x);
            var n=cross.normalized;
            if(!clock){
                if(mid.x< -19.3f||mid.x>10.4f||mid.z< -58.6f||mid.z> -51.6f||mid.y>3.3f)continue;
                bank.Split(bank.Vertex(x,uv[a],4),bank.Vertex(y,uv[b],4),bank.Vertex(z,uv[c],4),n);
                slopes++;continue;
            }
            if(mid.x<65.2f||mid.x>75.5f||mid.z< -74.2f||mid.z> -63.8f||mid.y>.68f||n.y<.65f)continue;
            dial++;
            var plate=clockFace.view;
            void ClockPoint(V p,Vector2 pixel){
                Vector2 a0=(pixel-new Vector2(478.72f,742.37f))*1.86f;
                plate.ix.Add(plate.p.Count);
                plate.p.Add(p+Y*.009f);plate.norm.Add(n);
                plate.color.Add(new Color32((byte)Mathf.RoundToInt(128+a0.x),(byte)Mathf.RoundToInt(128+a0.y),0,14));
            }
            ClockPoint(x,s);ClockPoint(y,t);ClockPoint(z,u);
            int count=(int)(cross.magnitude*51f+ChukyoSample(ref seed));
            for(int j=0;j<count;j++){
                float l=ChukyoSample(ref seed),r=ChukyoSample(ref seed);
                if(l+r>1){l=1-l;r=1-r;}
                var q=s+(t-s)*l+(u-s)*r-new Vector2(478.72f,742.37f);
                float radius=q.magnitude;
                // Preserve the dial, both hands and their surrounding
                // clearance. Plant only in the original gold/red beds.
                bool digit=Mathf.Max(Mathf.Abs(q.x),Mathf.Abs(q.y))>35f&&Mathf.Min(Mathf.Abs(q.x),Mathf.Abs(q.y))<10f;
                bool hand=q.y<0&&(Mathf.Abs(q.x)<3.6f||Mathf.Abs(q.x+.84f*q.y)<4.6f);
                if(radius<8.5f||(radius<52.6f&&(digit||hand)))continue;
                V p=x+(y-x)*l+(z-x)*r+Y*.011f;
                bool red=Mathf.Sin(Mathf.Atan2(q.x,-q.y)*4)>0;
                bool rim=radius>52.6f;
                Color32 rgb=Color(rim?0x517633:red?0xb73137:0xe5ae29,rim?103:134);
                var tile=SprigTile(p);
                tile.bounds.Encapsulate(p);
                tile.faces.Add(new LeafFace{a=p,n=n,rgb=rgb});
                if(!rim)blossoms++;
            }
        }
        if(dial==56){
            Flush("Chukyo | radial flower beds",clockFace,false,chukyoLeafSkin);
            ChukyoClockwork();
        }
        bank.Finish();IndexSprays(bed.view);
        Flush("Chukyo | flagpole bed",bed,false,chukyoLeafSkin);
        Debug.Log($"[ChukyoBeds] bank={slopes} dial={dial} flowers={blossoms}");
    }

    // Local tangent frame of the surveyed clock face. The dial is a
    // stationary garden display; keep the indicated hand positions.
    void ChukyoClockwork(){
        var s=new Sector();
        var b=s.view;
        var ivory=Color(0xfff5d6,2);var metal=Color(0x896541,3);
        V x=new V(-.54825f,0,.83632f),y=new V(-.83632f,.052f,-.54825f);
        V normal=V.Cross(y,x).normalized;
        V P(float a,float z,float h)=>new V(70.37554f,.42963f,-69.01604f)+x*a+y*z+normal*h;
        V Mark(float u,float v)=>P(u,v,.108f);
        void Stroke(params V[] points){
            for(int i=1;i<points.Length;i++)b.Tube(points[i-1],points[i],.071f,10,ivory);
        }
        void Curve(V a,V via,V c){
            var prev=a;
            for(int i=1;i<=7;i++){
                float t=i/7f;
                var p=V.Lerp(V.Lerp(a,via,t),V.Lerp(via,c,t),t);
                b.Tube(prev,p,.071f,9,ivory);prev=p;
            }
        }
        // Four raised hour labels, fitted inside the measured 4.1 m radius.
        Stroke(Mark(-.63f,3.56f),Mark(-.37f,3.79f),Mark(-.37f,2.91f));
        Stroke(Mark(-.56f,2.91f),Mark(-.19f,2.91f));
        Curve(Mark(.05f,3.56f),Mark(.12f,3.94f),Mark(.50f,3.76f));
        Curve(Mark(.50f,3.76f),Mark(.84f,3.56f),Mark(.06f,2.91f));
        Stroke(Mark(.06f,2.91f),Mark(.66f,2.91f));
        Curve(Mark(3.08f,.34f),Mark(3.60f,.67f),Mark(3.61f,.24f));
        Curve(Mark(3.61f,.24f),Mark(3.60f,.05f),Mark(3.30f,.03f));
        Curve(Mark(3.30f,.03f),Mark(3.78f,-.01f),Mark(3.58f,-.34f));
        Curve(Mark(3.58f,-.34f),Mark(3.42f,-.58f),Mark(3.06f,-.33f));
        void RoundDigit(float u,float v,int sign){
            V Q(float a,float z)=>Mark(u+a*sign,v+z*sign);
            V loop=Q(-.258f,-.17f);
            Curve(loop,Q(-.26f,.63f),Q(.24f,.391f));
            for(int i=1;i<=18;i++){
                float a=i*(2*Mathf.PI/18);
                V p=Q(-.258f*Mathf.Cos(a),-.17f+.25f*Mathf.Sin(a));
                b.Tube(loop,p,.071f,9,ivory);loop=p;
            }
        }
        RoundDigit(0,-3.36f,1);RoundDigit(-3.36f,0,-1);
        void Hand(float a,float z,float r,float width,float h){
            V side=(x*z-y*a)*width;
            var start=P(-.43f*a,-.43f*z,h);
            var end=P(r*a,r*z,h);
            b.Quad(start-side,start+side,end+side*.38f,end-side*.38f,ivory,normal);
            b.Quad(start-side-normal*.045f,start+side-normal*.045f,end+side*.38f-normal*.045f,end-side*.38f-normal*.045f,metal,normal);
            foreach(int sign in new[]{-1,1})
                b.Tube(start+side*sign-normal*.022f,end+side*(sign*.38f)-normal*.022f,.026f,7,metal);
        }
        b.Tube(P(0,0,.012f),P(0,0,.16f),.53f,32,metal);
        b.Tube(P(0,0,.16f),P(0,0,.182f),.49f,32,ivory);
        Hand(0,1,2.986f,.177f,.218f);
        Hand(.65f,.76f,2.14f,.226f,.291f);
        b.Tube(P(0,0,.182f),P(0,0,.333f),.168f,20,metal);
        b.Tube(P(0,0,.333f),P(0,0,.361f),.114f,20,ivory);
        Flush("Chukyo | raised hour marks",s);
    }

    // Only camera-near sectors acquire a point buffer. Each sample grows a
    // folded, branched shoot in the vertex/geometry path. No CPU wind update.
    void IndexSprays(Batch b){
        if(!chukyoShoots)return;
        for(int i=0;i<b.ix.Count;i+=3){
            int a=b.ix[i],j=b.ix[i+1],k=b.ix[i+2];
            var tone=b.color[a];
            if(tone.a<10||tone.a>=241)continue;
            V x=b.p[a],y=b.p[j],z=b.p[k],p=(x+y+z)/3f;
            V normal=(b.norm[a]+b.norm[j]+b.norm[k]).normalized;
            if(normal.sqrMagnitude<.75f)continue;
            float area=V.Cross(y-x,z-x).magnitude*.5f;
            if(area<.0001f)continue;
            var tile=SprigTile(p);
            tile.bounds.Encapsulate(x);tile.bounds.Encapsulate(y);tile.bounds.Encapsulate(z);
            tile.faces.Add(new LeafFace{a=x,b=y,c=z,n=normal,rgb=tone,area=area});
        }
    }
    static float ChukyoSample(ref uint s){
        s^=s<<13;s^=s>>17;s^=s<<5;
        return (s&0xffffff)*(1f/16777216f);
    }
    void Sprout(HedgeCell src,Vector2Int key){
        uint seed=unchecked((uint)(key.x*73856093^key.y*19349663^17059))|1u;
        var p=new List<V>();var n=new List<V>();var tone=new List<Color32>();
        foreach(var t in src.faces){
            if(t.area==0){p.Add(t.a);n.Add(t.n);tone.Add(t.rgb);continue;}
            bool tree=t.rgb.a>128;
            float density=tree?6.0f:52f+12f*Mathf.Clamp01(t.n.y);
            int count=(int)(density*t.area+ChukyoSample(ref seed));
            for(int j=0;j<count;j++){
                float u=ChukyoSample(ref seed),v=ChukyoSample(ref seed);
                if(u+v>1){u=1-u;v=1-v;}
                p.Add(t.a+(t.b-t.a)*u+(t.c-t.a)*v);
                tone.Add(t.rgb);n.Add(t.n);
            }
        }
        src.faces=null;
        if(p.Count==0)return;
        var mesh=Own(new Mesh{name="Chukyo | fresh leaf growth",indexFormat=p.Count>65000?IndexFormat.UInt32:IndexFormat.UInt16});
        var ids=new int[p.Count];
        for(int j=0;j<ids.Length;j++)ids[j]=j;
        mesh.SetVertices(p);mesh.SetNormals(n);mesh.SetColors(tone);
        mesh.SetIndices(ids,MeshTopology.Points,0,false);
        var box=src.bounds;box.Expand(1.2f);mesh.bounds=box;mesh.UploadMeshData(true);
        var o=new GameObject("Chukyo | sprigs "+key);o.transform.SetParent(transform,false);
        o.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=src.leaves=o.AddComponent<MeshRenderer>();r.sharedMaterial=chukyoShoots;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
    }
    internal void ChukyoHedgeFrame(Camera camera){
        if(!chukyoShoots||!camera)return;
        V eye=transform.InverseTransformPoint(camera.transform.position);
        if((eye-hedgeEye).sqrMagnitude<1f)return;
        hedgeEye=eye;
        foreach(var q in hedgeCells){
            var tile=q.Value;
            bool active=tile.bounds.SqrDistance(eye)<19f*19f;
            if(active&&tile.faces!=null)Sprout(tile,q.Key);
            if(tile.leaves&&tile.leaves.enabled!=active)tile.leaves.enabled=active;
        }
    }
}
