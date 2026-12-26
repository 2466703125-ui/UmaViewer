using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

internal sealed partial class HanshinArchitecture {
    void LoadConcourse(){
        var file=Resources.Load<TextAsset>("TokyoLamps");
        if(!file)throw new InvalidDataException("Tokyo lamp bake");
        try{
            using(var r=Open(file)){
                if(r.ReadInt32()!=0x314c4b54||r.ReadInt32()!=912||r.ReadInt32()!=112||r.ReadInt32()!=96)
                    throw new InvalidDataException("Tokyo lamp dimensions");
                var levels=Own(new Texture3D(912,112,96,TextureFormat.RGBA32,false){
                    name="Tokyo | Fuji and Memorial illumination",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear});
                levels.SetPixelData(Bytes(r,912*112*96*4),0);
                levels.Apply(false,true);
                mat.SetTexture("_FuchuLux",levels);
                var bridge=Own(new Texture2D(1536,960,TextureFormat.RG16,false,true){
                    name="Tokyo | station bridges",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear});
                bridge.LoadRawTextureData(Bytes(r,1536*960*2));bridge.Apply(false,true);
                mat.SetTexture("_FuchuWalkway",bridge);
            }
        }finally{Resources.UnloadAsset(file);}
    }

    // One functioning bay at each landing. The enclosed car is modelled
    // separately on each level. Its moving leaves share transforms with PhysX.
    internal sealed class TokyoDoor {
        internal const float N=278.675f;
        internal int bank,level;
        internal float h,u,travel;
        internal Transform a,b;
        internal V Point(float n)=>new V(.999390827f*u-.034899497f*n,h,.034899497f*u+.999390827f*n);
        internal void Position(float t){
            travel=t;
            var center=Point(N)+V.up*1.23f;
            var slide=new V(.999390827f,0,.034899497f)*(.455f+.948f*t);
            a.position=center-slide;b.position=center+slide;
        }
        internal string Level=>level==0?"B1":level+"F";
    }
    internal readonly List<TokyoDoor> TokyoDoors=new List<TokyoDoor>(37);
    void CreateLifts(){
        var mesh=Own(new Mesh{name="Tokyo | stainless lift leaf"});
        var vertices=new List<V>();var triangles=new List<int>();var colors=new List<Color32>();
        void Plate(float x,float y,float z,float width,float height,float thick,int rgb,int mode){
            int k=vertices.Count;
            for(int f=0;f<6;f++){
                V n=new[]{V.forward,V.back,V.left,V.right,V.up,V.down}[f];
                V d=Mathf.Abs(n.y)>.5f?V.right:V.up;
                V q=V.Cross(n,d);
                foreach(var p in new[]{n-d-q,n+d-q,n+d+q,n-d+q}){
                    vertices.Add(new V(x,y,z)+V.Scale(new V(width,height,thick),p)*.5f);
                    colors.Add(Color(rgb,mode));
                }
                triangles.AddRange(new[]{k,k+1,k+2,k,k+2,k+3});k+=4;
            }
        }
        Plate(0,0,0,.906f,2.454f,.075f,0x9a9c99,3);
        foreach(float x in new[]{-.443f,.443f})Plate(x,0,-.041f,.016f,2.45f,.009f,0x343532,3);
        Plate(0,-1.158f,-.041f,.887f,.129f,.008f,0x646660,3);
        Plate(0,.29f,-.042f,.887f,.053f,.008f,0x135445,0);
        Plate(0,.332f,-.042f,.887f,.012f,.008f,0xc9ac71,3);
        mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);
        mesh.RecalculateNormals();mesh.RecalculateBounds();mesh.UploadMeshData(true);
        Transform Leaf(){
            var g=new GameObject("Tokyo | EV sliding door");
            g.transform.SetParent(transform,false);g.transform.rotation=Quaternion.Euler(0,-2,0);
            g.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=g.AddComponent<MeshRenderer>();renderer.sharedMaterial=mat;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            return g.transform;
        }
        float[] axes={-279.31f,-193.31f,-105.31f,-32.31f,70.69f,177.69f};
        float[] levels={-4.195f,1.055f,5.305f,9.555f,15.555f,21.555f,27.555f};
        for(int k=0;k<6;k++)for(int f=k==5?0:1;f<=6;f++){
            var door=new TokyoDoor{bank=k,level=f,u=axes[k],h=k==5&&f==1?.055f:levels[f],a=Leaf(),b=Leaf()};
            door.Position(0);TokyoDoors.Add(door);
        }
    }
}

internal sealed partial class SapporoWalkSurface {
    readonly Dictionary<Transform,Transform> tokyoLeaves=new Dictionary<Transform,Transform>();
    internal void TokyoDoors(HanshinArchitecture hall){
        foreach(var d in hall.TokyoDoors){
            foreach(var leaf in new[]{d.a,d.b}){
                var g=Node("Tokyo | lift "+(d.bank+1)+" "+d.Level,leaf,WallLayer);
                g.AddComponent<BoxCollider>().size=new V(.906f,2.454f,.075f);
                tokyoLeaves.Add(leaf,g.transform);
            }
        }
    }
    internal void UpdateLeaf(HanshinArchitecture.TokyoDoor door){
        tokyoLeaves[door.a].position=door.a.position;
        tokyoLeaves[door.b].position=door.b.position;
    }
}

public sealed partial class CourseScene {
    HanshinArchitecture.TokyoDoor cabin,requestedCabin;
    int floorChoice;
    float tripSeconds;
    bool liftReady;
    void ResetTokyoCar(){
        cabin=null;requestedCabin=null;tripSeconds=0;liftReady=false;
        if(!TokyoActive||!hanshin.Architecture)return;
        bool dirty=false;
        foreach(var d in hanshin.Architecture.TokyoDoors)if(d.travel>0){
            d.Position(0);surface?.UpdateLeaf(d);dirty=true;
        }
        if(dirty)Physics.SyncTransforms();
    }
    // Start opening before the passenger reaches the sill, including at
    // running speed. While straddling the threshold the passenger holds it open.
    void TokyoDoorsTick(float dt){
        var hall=hanshin.Architecture;
        float u=feet.x*.999390827f+feet.z*.034899497f,n=feet.z*.999390827f-feet.x*.034899497f;
        HanshinArchitecture.TokyoDoor near=null;
        bool dirty=false;
        foreach(var d in hall.TokyoDoors){
            bool present=Mathf.Abs(u-d.u)<1.32f&&n>275.65f&&n<282.15f&&Mathf.Abs(d.h-feet.y)<.26f;
            if(present)near=d;
            bool open=present&&requestedCabin==null;
            float t=Mathf.MoveTowards(d.travel,open?1:0,dt*(open?2.75f:1.96f));
            if(t==d.travel)continue;
            d.Position(t);surface.UpdateLeaf(d);dirty=true;
        }
        if(dirty)Physics.SyncTransforms();
        if(requestedCabin!=null){
            tripSeconds+=dt;
            if(tripSeconds>.73f+.15f*Mathf.Abs(requestedCabin.level-cabin.level)){
                // Change supports only while the doors are closed. Keep the
                // local position in the car. No simulated fall or race metres.
                var target=feet;target.y=requestedCabin.h;
                if(surface.Snap(target,out var safe)&&Mathf.Abs(safe.y-target.y)<.1f&&surface.ClearBody(safe)){
                    feet=safe;walker.ResetStride();cabin=requestedCabin;
                    heading=yaw=178f;pitch=8;radius=.8f;
                }else PhotoNotice(UiLocale.Chinese?"目标层受阻":"Landing obstructed");
                requestedCabin=null;floorChoice=cabin.level;tripSeconds=0;
            }
            return;
        }
        if(near!=cabin){cabin=near;if(near!=null)floorChoice=near.level<6?near.level+1:1;}
        liftReady=near!=null&&Mathf.Abs(u-near.u)<.72f&&n>=279.57f&&n<=281.96f;
    }
    bool TokyoLiftRequest(int target){
        if(cabin==null||requestedCabin!=null||!liftReady||walker.Jump.Airborne||walker.Jump.Height>.01f||cabin.level==target)return false;
        requestedCabin=hanshin.Architecture.TokyoDoors.Find(d=>d.bank==cabin.bank&&d.level==target);
        if(requestedCabin==null)return false;
        floorChoice=target;pace.Stop();walkSpeed=0;tripSeconds=0;walker.Jump=default;
        return true;
    }
    void LiftKeys(){
        if(cabin==null||requestedCabin!=null||!liftReady||walkCursorFree)return;
        int min=cabin.bank==5?0:1;
        int shift=Input.GetKeyDown(KeyCode.PageUp)?1:Input.GetKeyDown(KeyCode.PageDown)?-1:0;
        if(shift!=0){
            do{
                floorChoice+=shift;
                if(floorChoice>6)floorChoice=min;
                if(floorChoice<min)floorChoice=6;
            }while(floorChoice==cabin.level);
        }
        if(Input.GetKeyDown(KeyCode.E))TokyoLiftRequest(floorChoice);
    }
    void DrawTokyoCar(){
        if(cabin==null||!TokyoActive||!walking||testing||photoArmed||exportPending)return;
        bool zh=UiLocale.Chinese;
        string dest=floorChoice==0?"B1":floorChoice+"F";
        string text=cabin.Level+"    "+(requestedCabin!=null?(zh?"前往 ":"To ")+dest:
            liftReady?(zh?"电梯    PgUp / PgDn  选层      E  前往 ":"Lift     PgUp / PgDn    E   →  ")+dest:
            (zh?"进入左侧电梯选层":"Enter the left lift"));
        var style=new GUIStyle(GUI.skin.box){fontSize=Mathf.Clamp(Screen.height/58,15,25),alignment=TextAnchor.MiddleCenter};
        style.normal.textColor=UnityEngine.Color.white;
        float w=Mathf.Min(Screen.width-30,style.CalcSize(new GUIContent(text)).x+52);
        var rect=new Rect((Screen.width-w)*.5f,Screen.height*.106f,w,48);
        var color=GUI.color;GUI.color=new UnityEngine.Color(.035f,.16f,.14f,.91f);
        GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=color;
        GUI.Label(rect,text,style);
    }
}
