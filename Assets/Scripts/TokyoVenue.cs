using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

internal sealed partial class HanshinDetail {
    internal bool Tokyo { get; private set; }
    internal (string zh,string en,V point,float heading)[] TokyoStops;
    TokyoTrack tokyoTrack;
    readonly List<(Renderer renderer,bool state)> hiddenFuchu=new List<(Renderer,bool)>();
    readonly List<(MeshFilter filter,Mesh original)> fuchuBase=new List<(MeshFilter,Mesh)>();
    readonly List<(GameObject obj,int number,bool on)> movable=new List<(GameObject,int,bool)>();
    [Serializable] sealed class Stop { public string zh,en; public float x,y,z,heading; }
    [Serializable] sealed class Cut { public string mesh; public int count; public int[] spans; }
    [Serializable] sealed class Binding { public Stop[] places; public Cut[] trim; }
    void BuildTokyo(Transform root){
        Tokyo=true;
        var binding=JsonUtility.FromJson<Binding>(Resources.Load<TextAsset>("TokyoBinding").text);
        TokyoStops=binding.places.Select(p=>(p.zh,p.en,new V(p.x,p.y,p.z),p.heading)).Concat(new[]{
            ("砂地西口","Dirt west",FuchuLane(-247,153.56f,-1.295f),88f),
            ("砂地东口","Dirt east",FuchuLane(-151,154.8f,-.43f),-92f),
            ("内场西廊","West walk",FuchuLane(-127,58.21f,-2.041f),-92f),
            ("内场东廊","East walk",FuchuLane(214,94.7f,-1.036f),-92f),
            ("花园台阶","Rose steps",FuchuLane(-18.56f,52.67f,-3.452f),-149f),
            ("花园缓坡","Rose ramp",FuchuLane(-42.03f,51.9f,-3.419f),88f),
            ("内场南口","South",FuchuLane(-56.1f,-64,-1.913f),178f),
            ("东侧马道","East chute",FuchuLane(327,231,-2.406f),88f),
            ("马道入口","Horse gate",FuchuLane(-111,225.505f,-.906f),-92f),
            ("地下马道","Horseway",FuchuLane(-190,257,-5.27f),-2f),
            ("亮相圈马道","Paddock ramp",FuchuLane(-122.46f,310.25f,1.122f),-92f)
        }).ToArray();
        var surfaces=root.GetComponentsInChildren<MeshFilter>(true);
        foreach(var f in surfaces){
            if(!f.sharedMesh)continue;
            string n=f.name;
            var r=f.GetComponent<Renderer>();
            if(n=="monitor_A"||n=="monitor_B"||n.StartsWith("tree",StringComparison.Ordinal)||n=="center_tree"||n.StartsWith("audience")){
                if(r){hiddenFuchu.Add((r,r.enabled));r.enabled=false;}
            }
            if(n.StartsWith("rachi_") && n.Length>=8 && int.TryParse(n.Substring(6,2),out int tag))
                movable.Add((f.gameObject,tag,f.gameObject.activeSelf));
        }
        // Guard the original topology. A new resource revision may have
        // different triangle indices. Do not cut into unknown geometry.
        foreach(var cut in binding.trim){
            var filter=surfaces.Single(f=>f.name==cut.mesh);
            var mesh=filter.sharedMesh;
            if(!mesh.isReadable||mesh.subMeshCount!=1||mesh.GetIndexCount(0)!=3*cut.count)
                throw new InvalidDataException("Changed Tokyo topology "+cut.mesh);
            var tris=mesh.triangles;var remove=new bool[cut.count];
            var verts=mesh.vertices;
            for(int j=0;j<cut.spans.Length;j+=3){
                for(int k=cut.spans[j];k<=cut.spans[j+1];k++){
                    if(cut.spans[j+2]==1){
                        V m=filter.transform.TransformPoint((verts[tris[3*k]]+verts[tris[3*k+1]]+verts[tris[3*k+2]])/3);
                        float u=.999391f*m.x+.034899f*m.z;
                        if(u< -345||u>220||.999391f*m.z-.034899f*m.x<234)
                            throw new InvalidDataException("Tokyo seating alignment "+m);
                    }
                    remove[k]=true;
                }
            }
            if(cut.mesh=="base_lm01"){
                // Check the two measured end faces on the uncropped stock
                // mesh and retire them with the other reversible cutouts.
                var b=new Bounds(filter.transform.TransformPoint(verts[tris[770*3]]),V.zero);
                for(int k=770*3;k<772*3;k++)b.Encapsulate(filter.transform.TransformPoint(verts[tris[k]]));
                if((b.center-FuchuLane(-179.855f,225.505f,-2.5f)).magnitude>.07f||Mathf.Abs(b.size.y-5)>.06f)
                    throw new InvalidDataException("Fuchu horse gate "+b);
                remove[770]=remove[771]=true;
            }
            InfieldOpenings(filter,remove,true);
            var kept=new List<int>(tris.Length);
            for(int k=0;k<cut.count;k++)if(!remove[k]){kept.Add(tris[k*3]);kept.Add(tris[k*3+1]);kept.Add(tris[k*3+2]);}
            var clone=Own(Instantiate(mesh));clone.name=mesh.name+" Fuchu retained";
            clone.SetTriangles(kept,0);fuchuBase.Add((filter,mesh));filter.sharedMesh=clone;
        }
        ArrangeTokyo(false,0);
        StandFocus=new V(-92,18,255);RailFocus=new V(-215,1,179);BoardFocus=new V(-90.41872f,7.6f,86.61323f);TreeFocus=new V(346.53f,10,46.95f);
        tokyoTrack=new TokyoTrack(root);
        WalkRailTops.AddRange(tokyoTrack.RailTops);
        Architecture=HanshinArchitecture.MakeTokyo(this,root);
        Debug.Log($"[Tokyo] occupied={fuchuBase.Count} rails={WalkRailTops.Count} switches={movable.Count} stops={TokyoStops.Length} triangles={Architecture.Tris}");
    }
    internal void ArrangeTokyo(bool dirt,int distance){
        // Only the temporary route barriers are switched. CourseOptions
        // stops the walker before a route change; the next PhysX world is
        // built from the currently active render objects including shadows.
        foreach(var item in movable){
            int n=item.number;
            bool stow=dirt&&distance==1600?n==4||n==6||n==8:
                !dirt&&distance==2000?n==7||n==5:
                !dirt&&distance==1600?n==5:n==1||n==5;
            item.obj.SetActive(item.on&&!stow);
        }
    }
    internal void TokyoImmediate(Camera camera)=>tokyoTrack?.UpdateForCamera(camera,true);
    int lastWeather=-1,lastTime=-1;
    internal void TokyoFrame(Camera camera,int weather,int hour){
        if(tokyoTrack==null)return;
        if(weather!=lastWeather||hour!=lastTime){tokyoTrack.SetWeather(weather,hour);lastWeather=weather;lastTime=hour;}
        tokyoTrack.UpdateForCamera(camera);
    }
    void RestoreTokyo(){
        tokyoTrack?.Dispose();tokyoTrack=null;
        foreach(var item in movable)if(item.obj)item.obj.SetActive(item.on);
        foreach(var item in hiddenFuchu)if(item.renderer)item.renderer.enabled=item.state;
        foreach(var item in fuchuBase)if(item.filter)item.filter.sharedMesh=item.original;
        movable.Clear();hiddenFuchu.Clear();fuchuBase.Clear();
    }
}

internal sealed partial class HanshinArchitecture {
    internal bool Fuchu {get;private set;}
    internal static HanshinArchitecture MakeTokyo(HanshinDetail d, Transform root){
        var g=new GameObject("府中・富士ビュースタンド / メモリアル60 / 馬場内");
        g.transform.SetParent(d.transform,false);
        var a=g.AddComponent<HanshinArchitecture>();a.venue=root;a.Fuchu=true;a.LoadTokyo();
        return a;
    }
    const int MapWidth=4096,MapHeight=2560;
    void LoadTokyo(){
        var shader=Resources.Load<Shader>("HanshinArchitecture");
        var glass=Resources.Load<Shader>("HanshinViewingGlass");
        if(!shader||!shader.isSupported||!glass||!glass.isSupported)throw new InvalidDataException("Fuchu shader");
        mat=Own(new Material(shader));
        var file=Resources.Load<TextAsset>("TokyoFuchu");var atlas=Resources.Load<TextAsset>("TokyoCover");
        if(!file||!atlas)throw new InvalidDataException("Fuchu architecture missing");
        try{
            using(var r=Open(atlas)){
                var tex=Bytes(r,MapWidth*MapHeight*4);
                OpenCourtSky(tex);
                shelter=new byte[MapWidth*MapHeight];for(int i=0;i<shelter.Length;i++)shelter[i]=tex[i*4];
                Roof=Own(new Texture2D(MapWidth,MapHeight,TextureFormat.RGBA32,false,true){name="Fuchu canopy and shadows",wrapMode=TextureWrapMode.Clamp});
                Roof.LoadRawTextureData(tex);Roof.Apply(false,true);
                mat.SetTexture("_FieldDepth",Roof);mat.SetFloat("_FieldActive",2);
            }
            var glazing=Own(new Material(glass));
            ReadDistrict(file,glazing);
            HorseLayer(glazing);
        }finally{Resources.UnloadAsset(file);Resources.UnloadAsset(atlas);}
        LoadConcourse();
        FuchuVision();
        CreateLifts();
        Debug.Log($"[Tokyo] field groups {FieldSections}, tread faces {FieldTreads}, solid faces {FieldWalls}, LOD {fieldDetail.Count}");
    }
    float FuchuCover(V head,bool soften){
        if(shelter==null)return 0;
        float x=(head.x+960)*(MapWidth/1536f)-.5f,z=(head.z+288)*(MapHeight/960f)-.5f;
        float threshold=(head.y+7.34f)/.30f;
        bool Blocked(int a,int b)=>(uint)a<MapWidth&&(uint)b<MapHeight&&shelter[b*MapWidth+a]>threshold;
        if(!soften)return Blocked(Mathf.RoundToInt(x),Mathf.RoundToInt(z))?1:0;
        int ix=Mathf.FloorToInt(x),iz=Mathf.FloorToInt(z);
        float sum=0;
        for(int j=iz-1;j<=iz+2;j++)for(int i=ix-1;i<=ix+2;i++)
            if(Blocked(i,j))sum+=(2-Mathf.Abs(z-j))*(2-Mathf.Abs(x-i));
        return Mathf.SmoothStep(0,1,sum/16);
    }
    // Both screens use one material. The smaller eastern board displays
    // the timer and split columns at approximately the original aspect.
    void FuchuVision(){
        var shader=Resources.Load<Shader>("HanshinVision");
        var sheet=Resources.Load<TextAsset>("TokyoVisionAtlas");
        if(!shader||!shader.isSupported||!sheet)throw new InvalidDataException("Tokyo vision data");
        var atlas=Own(new Texture2D(2,2,TextureFormat.RGBA32,true,false){name="府中・区間計時",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4});
        if(!atlas.LoadImage(sheet.bytes,true))throw new InvalidDataException("Fuchu display");
        Resources.UnloadAsset(sheet);vision=Own(new Material(shader){mainTexture=atlas});
        void Board(V p,float angle,float width,float left,float height=11.2f){
            float a=angle*Mathf.Deg2Rad;
            V dir=new V(Mathf.Cos(a),0,Mathf.Sin(a)),front=V.Cross(dir,V.up),x=dir*(width*.5f),y=Y*(height*.5f),c=p+front*.115f;
            var mesh=Own(new Mesh{name="Tokyo LED "+width+"m"});
            mesh.vertices=new[]{c+x-y,c+x+y,c-x+y,c-x-y};
            mesh.uv=new[]{new Vector2(left,0),new Vector2(left,1),Vector2.one,Vector2.right};
            mesh.triangles=new[]{0,1,2,2,3,0};mesh.RecalculateBounds();mesh.UploadMeshData(true);
            var g=new GameObject(mesh.name);g.transform.SetParent(transform,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=vision;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }
        Board(new V(-90.41872f,7.6f,86.61323f),6,66.4f,0);
        Board(new V(129.90335f,8,98.096f),2,26.4f,1056f/2048);
        Board(new V(188.217938f,-2.295f,254.924004f),2,7.2f,.482f,2.32f);
        ResetVision();
    }
}

internal sealed partial class SapporoWalkSurface {
    void TokyoBuilding(MeshFilter f){
        var mesh=f.sharedMesh;var v=mesh.vertices;var t=mesh.triangles;
        var matrix=f.transform.localToWorldMatrix;var ground=new List<int>();var fixedParts=new List<int>();
        for(int i=0;i<t.Length;i+=3){
            V a=matrix.MultiplyPoint3x4(v[t[i]]),b=matrix.MultiplyPoint3x4(v[t[i+1]]),c=matrix.MultiplyPoint3x4(v[t[i+2]]);
            V normal=V.Cross(b-a,c-a).normalized;
            // Split upward-facing paving, walkways and terrace tops. A roof,
            // raised equipment or foliage cannot become a ground-plane bridge.
            bool floor=normal.y>.82f && Mathf.Max(a.y,Mathf.Max(b.y,c.y))<2.35f;
            var list=floor?ground:fixedParts;
            list.Add(t[i]);list.Add(t[i+1]);list.Add(t[i+2]);
        }
        void Part(List<int> ids,string label,int layer){
            if(ids.Count==0)return;
            var m=Own(new Mesh{name="Tokyo "+f.name+label,indexFormat=mesh.indexFormat});
            m.vertices=v;m.SetTriangles(ids,0);Node(m.name,f.transform,layer).AddComponent<MeshCollider>().sharedMesh=m;
        }
        Part(ground," terraces",FloorLayer);Part(fixedParts," structures",WallLayer);
    }
    void TokyoPlantings(HanshinDetail detail){
        foreach(var f in detail.transform.parent.GetComponentsInChildren<MeshFilter>()){
            if(f.name=="halon_base"&&f.sharedMesh)Node(f.name,f.transform,WallLayer).AddComponent<MeshCollider>().sharedMesh=f.sharedMesh;
        }
    }
}

public sealed partial class CourseScene {
    void TokyoView(int slot){
        if(slot==0){focus=hanshin.StandFocus;yaw=-19;pitch=6;radius=123;}
        if(slot==1){focus=hanshin.RailFocus;yaw=-71;pitch=4;radius=9;}
        if(slot==2){focus=hanshin.BoardFocus;yaw=172;pitch=4;radius=62;}
        if(slot==3){focus=hanshin.TreeFocus;yaw=135;pitch=4;radius=45;}
        Place();hanshinClimate.SyncCamera();
    }
}
