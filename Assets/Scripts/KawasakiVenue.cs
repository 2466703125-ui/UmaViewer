using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

// The selector still instantiates the user's course. Keep its anchor, gates,
// camera and resource ownership. Only the displayed site layer is reversible.
internal sealed partial class HanshinDetail {
    [Serializable] sealed class KawasakiSite {
        [Serializable] public sealed class Location { public string zh,en; public float x,y,z,heading; }
        public Location[] places;
        public V[] railEnds;
        public V[] views;
    }
    internal bool Kawasaki { get; private set; }
    internal (string zh,string en,V point,float heading)[] KawasakiStops;
    internal V[] KawasakiViews;
    readonly List<(Renderer r,bool enabled)> kawasakiStock = new List<(Renderer,bool)>();

    internal static HanshinDetail MakeKawasaki(Transform root, GameObject sky, GameObject goal, GameObject stalls) {
        var stage=new GameObject("川崎 10103 ・ 川崎スパーキングナイター");
        stage.transform.SetParent(root,false);
        var d=stage.AddComponent<HanshinDetail>();
        d.Kawasaki=true;
        try {
            bool Belongs(Renderer r,GameObject parent)=>parent&&r.transform.IsChildOf(parent.transform);
            var source=root.GetComponentsInChildren<Renderer>(true);
            var anchor=root.GetComponentsInChildren<Transform>(true).Single(t=>t.name=="pos_goal_dirt");
            if(V.Distance(anchor.position,new V(-120,0,87.15f))>.12f||
               source.Count(r=>r.name=="dirt_lm00"||r.name=="dirt_lm01")!=2)
                throw new InvalidDataException("Kawasaki local course alignment changed");
            var asset=Resources.Load<TextAsset>("KawasakiSite");
            var site=JsonUtility.FromJson<KawasakiSite>(asset.text);
            Resources.UnloadAsset(asset);
            d.KawasakiStops=site.places.Select(s=>(s.zh,s.en,new V(s.x,s.y,s.z),s.heading)).ToArray();
            d.KawasakiViews=site.views;
            d.StandFocus=site.views[1];d.RailFocus=site.views[3];d.BoardFocus=site.views[5];d.TreeFocus=site.views[7];
            for(int i=0;i<site.railEnds.Length;i+=2)d.WalkRailTops.Add((site.railEnds[i],site.railEnds[i+1]));
            d.Architecture=HanshinArchitecture.MakeKawasaki(d,root);
            foreach(var r in source){
                if(Belongs(r,sky)||Belongs(r,goal)||Belongs(r,stalls))continue;
                d.kawasakiStock.Add((r,r.enabled));
                r.enabled=false;
            }
            Debug.Log($"[Kawasaki] 10103 | stops={d.KawasakiStops.Length} rail spans={d.WalkRailTops.Count} stock={d.kawasakiStock.Count}");
            return d;
        } catch {
            stage.SetActive(false);
            Destroy(stage);
            throw;
        }
    }
    void RestoreKawasaki(){
        foreach(var p in kawasakiStock)if(p.r)p.r.enabled=p.enabled;
        kawasakiStock.Clear();
    }
}

internal sealed partial class HanshinArchitecture {
    internal bool KawasakiField {get;private set;}
    internal Material KawasakiGlazing {get;private set;}
    internal static HanshinArchitecture MakeKawasaki(HanshinDetail detail,Transform root){
        var go=new GameObject("川崎競馬場 ・ 本馬場 / スタンド / 内馬場");
        go.transform.SetParent(detail.transform,false);
        var a=go.AddComponent<HanshinArchitecture>();
        a.venue=root;
        a.KawasakiField=true;
        a.LoadKawasaki();
        return a;
    }
    void LoadKawasaki(){
        var shader=Resources.Load<Shader>("HanshinArchitecture");
        var glass=Resources.Load<Shader>("KawasakiGlass");
        var field=Resources.Load<TextAsset>("KawasakiGrounds");
        var depth=Resources.Load<TextAsset>("KawasakiCanopy");
        if(!shader||!shader.isSupported||!glass||!glass.isSupported||!field||!depth)
            throw new InvalidDataException("Missing Kawasaki structure, shaders or cover");
        try {
            mat=Own(new Material(shader));
            // Same metres-per-texel, encoding and bounds as the existing Fuchu
            // sampler. All four channels are baked solely from Kawasaki faces.
            using(var r=Open(depth)){
                var bytes=Bytes(r,MapWidth*MapHeight*4);
                shelter=new byte[MapWidth*MapHeight];
                for(int i=0;i<shelter.Length;i++)shelter[i]=bytes[i*4];
                Roof=Own(new Texture2D(MapWidth,MapHeight,TextureFormat.RGBA32,false,true)
                    {name="Kawasaki roof and light",wrapMode=TextureWrapMode.Clamp});
                Roof.LoadRawTextureData(bytes);
                Roof.Apply(false,true);
            }
            mat.SetTexture("_KawasakiSand",Resources.Load<Texture2D>("SapporoStudy/raked_dirt_diff_1k"));
            mat.SetTexture("_KawasakiLawn",Resources.Load<Texture2D>("SapporoStudy/grass_ground_diff_1k"));
            mat.SetTexture("_KawasakiLawnNormal",Resources.Load<Texture2D>("SapporoStudy/grass_ground_nor_gl_1k"));
            mat.SetTexture("_FieldDepth",Roof);mat.SetFloat("_FieldActive",2);
            mat.SetFloat("_KawasakiSite",1);
            KawasakiGlazing=Own(new Material(glass));
            ReadDistrict(field,KawasakiGlazing);
            if(FieldTreads==0||FieldWalls==0)throw new InvalidDataException("Kawasaki collision streams");
            KawasakiGrass();
            KawasakiVision();
        }finally{Resources.UnloadAsset(field);Resources.UnloadAsset(depth);}
        Debug.Log($"[Kawasaki] sections={FieldSections} tris={Tris} treads={FieldTreads} solids={FieldWalls} LOD={fieldDetail.Count}");
    }
    void KawasakiVision(){
        var shader=Resources.Load<Shader>("HanshinVision");
        var sheet=Resources.Load<TextAsset>("KawasakiVisionAtlas");
        var atlas=Own(new Texture2D(2,2,TextureFormat.RGBA32,true,false)
            {name="川崎・走行計測",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4});
        if(!sheet||!shader||!shader.isSupported||!atlas.LoadImage(sheet.bytes,true))
            throw new InvalidDataException("Kawasaki screen");
        Resources.UnloadAsset(sheet);
        vision=Own(new Material(shader){mainTexture=atlas});
        var m=Own(new Mesh{name="Kawasaki LED 72 x 16"});
        V p=new V(-101.5f,11.55f,-102.30f),x=36*V.right,y=8*V.up;
        m.vertices=new[]{p+x-y,p+x+y,p-x+y,p-x-y};
        m.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        m.triangles=new[]{0,1,2,2,3,0};m.RecalculateBounds();m.UploadMeshData(true);
        var g=new GameObject(m.name);g.transform.SetParent(transform,false);
        g.AddComponent<MeshFilter>().sharedMesh=m;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=vision;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        ResetVision();
    }
}

public sealed partial class CourseScene {
    void KawasakiView(int i){
        V eye=hanshin.KawasakiViews[2*i];
        focus=hanshin.KawasakiViews[2*i+1];V d=focus-eye;
        radius=d.magnitude;yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
        pitch=-Mathf.Asin(d.y/radius)*Mathf.Rad2Deg;
        Place();
    }
}

internal sealed partial class SapporoWalkSurface {
    void KawasakiPhysics(HanshinDetail detail,GameObject finish,GameObject stalls){
        var a=detail.Architecture;
        foreach(var item in a.WalkMeshes){
            string id=item.mesh.name;
            bool rail=id.StartsWith("Kawasaki | KRail ",StringComparison.Ordinal);
            if(item.floor&&id.StartsWith("Kawasaki | KDirt ",StringComparison.Ordinal))id="dirt_"+id;
            int layer=item.floor?FloorLayer:rail?RailLayer:WallLayer;
            Node(id,a.transform,layer).AddComponent<MeshCollider>().sharedMesh=item.mesh;
        }
        foreach(var span in detail.WalkRailTops){
            V p=a.transform.TransformPoint(span.a),q=a.transform.TransformPoint(span.b);
            var lo=TopCell(V.Min(p,q)-V.one*.12f);var hi=TopCell(V.Max(p,q)+V.one*.12f);
            for(int i=lo.x;i<=hi.x;i++)for(int j=lo.y;j<=hi.y;j++){
                var cell=new Vector2Int(i,j);
                if(!tops.TryGetValue(cell,out var list))tops.Add(cell,list=new List<(V,V,bool)>());
                list.Add((p,q,true));
            }
        }
        AddGate(finish);AddGate(stalls);
        Debug.Log($"[KawasakiWalk] parts={a.WalkMeshes.Count} railTops={detail.WalkRailTops.Count}");
    }
}
