using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

internal sealed partial class HanshinDetail {
    internal bool Kyoto { get; private set; }
    internal (string zh,string en,V point,float heading)[] KyotoStops;
    KyotoTrack kyotoTrack;
    readonly List<(Renderer r,bool on)> yodoHidden=new List<(Renderer,bool)>();
    readonly List<(MeshFilter f,Mesh m)> yodoOriginals=new List<(MeshFilter,Mesh)>();

    internal static HanshinDetail MakeKyoto(Transform course){
        var go=new GameObject("京都 10008 ・ 淀");
        go.transform.SetParent(course,false);
        var detail=go.AddComponent<HanshinDetail>();
        try{detail.OpenKyoto(course);return detail;}
        catch{go.SetActive(false);Destroy(go);throw;}
    }

    // The source bundles and the original render/collision meshes remain intact.
    // Only use the signed list of faces if the source agrees with the local survey.
    [Serializable] sealed class YodoTrim { public string mesh;public int count;public int[] spans;public float[] anchor; }
    [Serializable] sealed class YodoMap { public Stop[] places;public YodoTrim[] trim,rails; }
    void OpenKyoto(Transform root){
        Kyoto=true;
        var config=Resources.Load<TextAsset>("KyotoBinding");
        var binding=JsonUtility.FromJson<YodoMap>(config.text);
        Resources.UnloadAsset(config);
        foreach(var r in binding.rails)YodoRails.Add(r.mesh,(r.count,r.spans));
        KyotoStops=binding.places.Select(p=>(p.zh,p.en,new V(p.x,p.y,p.z),p.heading)).ToArray();
        var filters=root.GetComponentsInChildren<MeshFilter>(true);
        foreach(var cut in binding.trim){
            var f=filters.Single(item=>item.name==cut.mesh);
            var m=f.sharedMesh;
            if(!m.isReadable||m.subMeshCount!=1||m.GetIndexCount(0)!=cut.count*3)
                throw new InvalidDataException("Kyoto revision "+cut.mesh);
            var tri=m.triangles;var v=m.vertices;
            int cursor=0;var keep=new List<int>(tri.Length);
            for(int i=0;i<cut.spans.Length;i+=2){
                int begin=cut.spans[i]*3,end=(cut.spans[i+1]+1)*3;
                int j=i*3/2;
                var a=new V(cut.anchor[j],cut.anchor[j+1],cut.anchor[j+2]);
                if(begin<cursor||end>tri.Length||end<=begin||V.Distance(a,f.transform.TransformPoint(v[tri[begin]]))>.024f)
                    throw new InvalidDataException("Kyoto mismatched segment "+cut.mesh+" "+begin);
                for(;cursor<begin;cursor++)keep.Add(tri[cursor]);
                cursor=end;
            }
            for(;cursor<tri.Length;cursor++)keep.Add(tri[cursor]);
            var copy=Own(Instantiate(m));copy.name=m.name+" Yodo retained";
            copy.SetTriangles(keep,0);yodoOriginals.Add((f,m));f.sharedMesh=copy;
        }
        foreach(var f in filters){
            string n=f.name;
            if(n=="monitor_a_screen"||n=="monitor_b_screen"||n.StartsWith("tree",StringComparison.Ordinal)||
               n.StartsWith("grass",StringComparison.Ordinal)||n.StartsWith("audience",StringComparison.Ordinal)||n.StartsWith("pond_")||n.EndsWith("_far")){
                var r=f.GetComponent<Renderer>();if(r){yodoHidden.Add((r,r.enabled));r.enabled=false;}
            }
        }
        foreach(var obj in root.GetComponentsInChildren<Transform>(true)){
            var n=obj.name;
            if(n.Length==8&&n.StartsWith("rachi_")&&int.TryParse(n.Substring(6),out int number))
                movable.Add((obj.gameObject,number,obj.gameObject.activeSelf));
        }
        ArrangeKyoto(false,0);
        StandFocus=new V(-50,19,207);RailFocus=new V(21,1.25f,112);
        BoardFocus=new V(-78.67435f,8.96323f,49.61893f);TreeFocus=new V(-121,3,-13);
        ResurfaceKyoto(filters);
        kyotoTrack=new KyotoTrack(root);
        WalkRailTops.AddRange(kyotoTrack.RailTops);
        Architecture=HanshinArchitecture.MakeKyoto(this,root);
        kyotoTrack.BindSurface(Architecture.YodoBounce,Architecture.YodoFiber);
        foreach(var entry in yodoFinishes){
            var material=entry.renderer.sharedMaterial;
            material.SetTexture("_YodoBounce",Architecture.YodoBounce);
            material.SetTexture("_YodoFiber",Architecture.YodoFiber);
        }
        Debug.Log($"[Kyoto] cuts={yodoOriginals.Count} rails={WalkRailTops.Count} variants={movable.Count} stops={KyotoStops.Length} triangles={Architecture.Tris}");
    }
    internal void KyotoImmediate(Camera camera)=>kyotoTrack?.UpdateForCamera(camera,true);
    internal void KyotoFrame(Camera camera,int weather,int hour){
        if(kyotoTrack==null)return;
        if(weather!=lastWeather||hour!=lastTime){kyotoTrack.SetWeather(weather,hour);lastWeather=weather;lastTime=hour;}
        kyotoTrack.UpdateForCamera(camera);
    }
    void RestoreKyoto(){
        kyotoTrack?.Dispose();kyotoTrack=null;
        RestoreYodoSurfaces();YodoRails.Clear();
        foreach(var item in movable)if(item.obj)item.obj.SetActive(item.on);
        foreach(var item in yodoHidden)if(item.r)item.r.enabled=item.on;
        foreach(var item in yodoOriginals)if(item.f)item.f.sharedMesh=item.m;
        movable.Clear();yodoHidden.Clear();yodoOriginals.Clear();
    }
}

internal sealed partial class HanshinArchitecture {
    internal bool Yodo {get;private set;}
    internal static HanshinArchitecture MakeKyoto(HanshinDetail d, Transform root){
        var g=new GameObject("淀 · ゴールサイド / ステーションサイド / 馬場内");
        g.transform.SetParent(d.transform,false);
        var a=g.AddComponent<HanshinArchitecture>();a.venue=root;a.Yodo=true;a.LoadKyoto();
        return a;
    }
    internal Texture2D YodoBounce {get;private set;}
    internal Texture2D YodoFiber {get;private set;}
    Texture2D LoadYodoField(string key,int width,bool compressed){
        var file=Resources.Load<TextAsset>(key);
        if(!file)throw new InvalidDataException(key+" not installed");
        try{
            byte[] data;
            if(compressed){
                using(var r=Open(file)){
                    data=Bytes(r,width*width*4);
                    if(r.BaseStream.ReadByte()!=-1)throw new InvalidDataException(key+" trailing bytes");
                }
            }else data=file.bytes;
            if(data.Length!=width*width*4)throw new InvalidDataException(key+" dimensions");
            var map=Own(new Texture2D(width,width,TextureFormat.RGBA32,!compressed,true) {
                name=key,wrapMode=compressed?TextureWrapMode.Clamp:TextureWrapMode.Repeat,
                filterMode=compressed?FilterMode.Bilinear:FilterMode.Trilinear,
                anisoLevel=compressed?1:8 });
            map.SetPixelData(data,0);
            map.Apply(!compressed,true);
            return map;
        }finally{Resources.UnloadAsset(file);}
    }
    void LoadKyoto(){
        var shader=Resources.Load<Shader>("HanshinArchitecture");
        var glass=Resources.Load<Shader>("KyotoViewingGlass");
        if(!shader||!shader.isSupported||!glass||!glass.isSupported)throw new InvalidDataException("Yodo shader");
        mat=Own(new Material(shader));
        var file=Resources.Load<TextAsset>("KyotoYodo");var atlas=Resources.Load<TextAsset>("KyotoCover");
        if(!file||!atlas)throw new InvalidDataException("Yodo architecture missing");
        try{
            using(var r=Open(atlas)){
                var tex=Bytes(r,MapWidth*MapHeight*4);

                shelter=new byte[MapWidth*MapHeight];for(int i=0;i<shelter.Length;i++)shelter[i]=tex[i*4];
                Roof=Own(new Texture2D(MapWidth,MapHeight,TextureFormat.RGBA32,false,true){name="Yodo canopy and shadows",wrapMode=TextureWrapMode.Clamp});
                Roof.LoadRawTextureData(tex);Roof.Apply(false,true);
                mat.SetTexture("_FieldDepth",Roof);mat.SetFloat("_FieldActive",3);
            }
            var leaves=Resources.Load<TextAsset>("KyotoLeaves");
            var pixels=leaves?leaves.bytes:null;
            if(pixels==null||pixels.Length!=1024*1024*4)throw new InvalidDataException("Kyoto folded leaf map");
            var tile=Own(new Texture2D(1024,1024,TextureFormat.RGBA32,true,true){
                name="Yodo | folded leaf normals and occlusion",filterMode=FilterMode.Trilinear,
                anisoLevel=4,wrapMode=TextureWrapMode.Repeat});
            tile.SetPixelData(pixels,0);tile.Apply(true,true);
            mat.SetTexture("_YodoLeaves",tile);Resources.UnloadAsset(leaves);
            YodoBounce=LoadYodoField("KyotoBounce",3072,true);
            YodoFiber=LoadYodoField("KyotoFiber",1536,false);
            mat.SetTexture("_YodoBounce",YodoBounce);
            mat.SetTexture("_YodoFiber",YodoFiber);
            var glazing=Own(new Material(glass));
            var sky=Resources.Load<Texture2D>("SapporoStudy/kloofendal_48d_partly_cloudy_puresky_4k");
            if(!sky||glazing.renderQueue<=2999||glazing.renderQueue>=3042)
                throw new InvalidDataException("Kyoto glazing must follow climate and precede rain");
            glazing.SetTexture("_Dome",sky);
            glazing.SetTexture("_YodoFiber",YodoFiber);
            Debug.Log($"[KyotoLight] sky={sky.width} glassQueue={glazing.renderQueue} bounce={YodoBounce.width} microsurface={YodoFiber.width}");
            ReadDistrict(file,glazing);
        }finally{Resources.UnloadAsset(file);Resources.UnloadAsset(atlas);}
        YodoVision();
        Debug.Log($"[Kyoto] field groups {FieldSections}, tread faces {FieldTreads}, solid faces {FieldWalls}, LOD {fieldDetail.Count}");
    }
    float KyotoCover(V head,bool soften){
        if(shelter==null)return 0;
        float x=(head.x+768)*(MapWidth/1536f)-.5f,z=(head.z+360)*(MapHeight/960f)-.5f;
        float threshold=(head.y+7.34f)/.30f;
        bool Blocked(int a,int b)=>(uint)a<MapWidth&&(uint)b<MapHeight&&shelter[b*MapWidth+a]>threshold;
        if(!soften)return Blocked(Mathf.RoundToInt(x),Mathf.RoundToInt(z))?1:0;
        int ix=Mathf.FloorToInt(x),iz=Mathf.FloorToInt(z);
        float sum=0;
        for(int j=iz-1;j<=iz+2;j++)for(int i=ix-1;i<=ix+2;i++)
            if(Blocked(i,j))sum+=(2-Mathf.Abs(z-j))*(2-Mathf.Abs(x-i));
        return Mathf.SmoothStep(0,1,sum/16);
    }
    void YodoVision(){
        var shader=Resources.Load<Shader>("HanshinVision");
        var sheet=Resources.Load<TextAsset>("KyotoVisionAtlas");
        if(!shader||!shader.isSupported||!sheet)throw new InvalidDataException("Kyoto vision data");
        var atlas=Own(new Texture2D(2,2,TextureFormat.RGBA32,true,false){name="淀・区間計時",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4});
        if(!atlas.LoadImage(sheet.bytes,true))throw new InvalidDataException("Yodo display");
        Resources.UnloadAsset(sheet);vision=Own(new Material(shader){mainTexture=atlas});
        void Board(V p,float angle,float width,float left,float height=11.2f){
            float a=angle*Mathf.Deg2Rad;
            V dir=new V(Mathf.Cos(a),0,Mathf.Sin(a)),front=V.Cross(dir,V.up),x=dir*(width*.5f),y=Y*(height*.5f),c=p+front*.115f;
            var mesh=Own(new Mesh{name="Kyoto LED "+width+"m"});
            mesh.vertices=new[]{c+x-y,c+x+y,c-x+y,c-x-y};
            mesh.uv=new[]{new Vector2(left,0),new Vector2(left,1),Vector2.one,Vector2.right};
            mesh.triangles=new[]{0,1,2,2,3,0};mesh.RecalculateBounds();mesh.UploadMeshData(true);
            var g=new GameObject(mesh.name);g.transform.SetParent(transform,false);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=vision;r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        }
        Board(new V(-78.67435f,8.96323f,49.61893f),-9,64,0,10.8f);
        Board(new V(-269.1555f,8.44919f,74.4168f),-9,22f,1056f/2048,10.8f);
        ResetVision();
    }
}

internal sealed partial class SapporoWalkSurface {
    void KyotoBuilding(MeshFilter f,HanshinDetail detail){
        var mesh=f.sharedMesh;var v=mesh.vertices;var t=mesh.triangles;
        var rail=new List<int>();
        bool split=detail.YodoRails.TryGetValue(f.name,out var spans);
        if(split&&spans.count*3!=t.Length)throw new InvalidDataException("Kyoto parade rail "+f.name);
        int cursor=0;
        var matrix=f.transform.localToWorldMatrix;var ground=new List<int>();var fixedParts=new List<int>();
        for(int i=0;i<t.Length;i+=3){
            V a=matrix.MultiplyPoint3x4(v[t[i]]),b=matrix.MultiplyPoint3x4(v[t[i+1]]),c=matrix.MultiplyPoint3x4(v[t[i+2]]);
            V normal=V.Cross(b-a,c-a).normalized;
            // Split upward-facing paving, walkways and terrace tops. A roof,
            // raised equipment or foliage cannot become a ground-plane bridge.
            bool floor=normal.y>.82f && Mathf.Max(a.y,Mathf.Max(b.y,c.y))<2.35f;
            while(split&&cursor<spans.indices.Length&&i/3>spans.indices[cursor+1])cursor+=2;
            bool beam=split&&cursor<spans.indices.Length&&i/3>=spans.indices[cursor];
            var list=beam?rail:floor?ground:fixedParts;
            list.Add(t[i]);list.Add(t[i+1]);list.Add(t[i+2]);
        }
        void Part(List<int> ids,string label,int layer){
            if(ids.Count==0)return;
            var m=Own(new Mesh{name="Kyoto "+f.name+label,indexFormat=mesh.indexFormat});
            m.vertices=v;m.SetTriangles(ids,0);Node(m.name,f.transform,layer).AddComponent<MeshCollider>().sharedMesh=m;
        }
        Part(rail," parade rail",RailLayer);
        Part(ground," terraces",FloorLayer);Part(fixedParts," structures",WallLayer);
    }
}
public sealed partial class CourseScene {
    // Return part of the ambient weather loss on the skin pass alone.
    // Snow reflects more diffuse light at the apron. Under a canopy the
    // old gain already approached 1, so reduce the remaining loss gently.
    static float KyotoBaseFaceGain(float air,float cover,float snow,float night){
        float fill=(.25f+.06f*Mathf.Clamp01(snow))*(1f-.30f*Mathf.Clamp01(night));
        // Bound the relative boost even during a dusk or weather blend.
        float open=Mathf.Min(air*1.098f,Mathf.Lerp(air,1f,fill));
        return Mathf.Lerp(open,1f,.89f*Mathf.Clamp01(cover));
    }

    static float KyotoFaceGain(float air,float cover,Vector3 climate,Vector4 daylight){
        float snow=Mathf.Clamp01(climate.z);
        float gain=KyotoBaseFaceGain(air,cover,snow,daylight.z);
        // The face has its own weather attenuation in addition to the shared
        // sky grade. Soften only that residual loss in diffuse daylight.
        // Rain, overhead cover and fading daylight smoothly remove the fill.
        float diffuse=(1f-Mathf.Clamp01(climate.y))*(1f-Mathf.Clamp01(cover))*(1f-Mathf.Clamp01(daylight.w));
        float lift=Mathf.Min((1f-gain)*Mathf.Lerp(.31f,.37f,snow),.065f*gain);
        return gain+lift*diffuse;
    }

    bool enhancedKyoto=true;
    bool KyotoActive=>selected=="10008"&&HanshinNativeActive;
    void KyotoView(int view){
        switch(view){
        case 1:focus=hanshin.RailFocus;yaw=99;pitch=5;radius=12;break;
        case 2:focus=hanshin.BoardFocus;yaw=189;pitch=5;radius=86;break;
        case 3:focus=hanshin.TreeFocus;yaw=-29;pitch=20;radius=75;break;
        default:focus=hanshin.StandFocus;yaw=18;pitch=4;radius=146;break;
        }
        Place();
    }
}
