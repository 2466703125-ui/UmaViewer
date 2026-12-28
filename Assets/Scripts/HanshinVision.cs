using UnityEngine;
using UnityEngine.Rendering;
using V=UnityEngine.Vector3;

internal sealed partial class HanshinArchitecture {
    // These are alternate physical switch rails, not permanent fencing.
    // Surveyed crossings along the inside-edge + 5 m polylines:
    // 03 both at ~300 m, 02/04/05 inner and 01 outer. Groups include
    // posts, the top bar and its stock shadow. Build PhysX *after* selection.
    readonly GameObject[] switches=new GameObject[6];
    readonly bool[] original=new bool[6];
    bool foundSwitches;
    int selectedLoop;
    internal void ChooseLine(int loop){
        if(!foundSwitches){
            foreach(var f in venue.GetComponentsInChildren<MeshFilter>(true)){
                var p=f.transform.parent;
                if(!p||!p.name.StartsWith("rachi_0")||!f.name.EndsWith("_H"))continue;
                if(!int.TryParse(p.name.Substring(7),out int j)||j<1||j>5)continue;
                switches[j]=p.gameObject;original[j]=p.gameObject.activeSelf;
            }
            foundSwitches=true;
        }
        selectedLoop=loop;
        ApplyLine(false);
    }
    void ApplyLine(bool restore){
        if(!foundSwitches)return;
        for(int j=1;j<=5;j++){
            // Unspecified practice and the two-loop event keep both lines
            // open. Branch guides 06–08 and every fixed fence stay installed.
            bool keep=j==1?selectedLoop==2:j!=3&&selectedLoop==3;
            if(switches[j])switches[j].SetActive(original[j]&&(restore||keep));
        }
    }
    Material vision;
    readonly int runId=Shader.PropertyToID("_Run");
    readonly int splitsId=Shader.PropertyToID("_Splits");
    readonly int courseId=Shader.PropertyToID("_Event");
    Vector4 data,events,intervals;
    double metres,moving,lastSplit;
    int next;
    internal bool HasScreen=>vision && vision.mainTexture;
    internal Vector4 VisionRun=>data;
    internal Vector4 VisionCourse=>events;
    internal Vector4 VisionSplits=>intervals;
    // The native rectangle is an oversize socket. Keep it intact as fallback.
    void FitVision(V center,V front){
        var shader=Resources.Load<Shader>("HanshinVision");
        var sheet=Resources.Load<TextAsset>("HanshinVisionAtlas");
        if(!shader||!shader.isSupported||!sheet)return;
        var atlas=Own(new Texture2D(2,2,TextureFormat.RGBA32,true,false){
            name="Hanshin • train and time",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Trilinear,anisoLevel=4});
        if(!atlas.LoadImage(sheet.bytes,true))return;
        V x=V.Cross(front,V.up).normalized*23.2f,y=V.up*5.6f,c=center+front*.098f;
        var mesh=Own(new Mesh{name="46.4 × 11.2 m LED"});
        mesh.vertices=new[]{c-x-y,c-x+y,c+x+y,c+x-y};
        mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        mesh.triangles=new[]{0,1,2,2,3,0};
        mesh.RecalculateBounds();mesh.UploadMeshData(true);
        vision=Own(new Material(shader){mainTexture=atlas});
        var g=new GameObject("Hanshin Turf Vision");g.transform.SetParent(transform,false);
        g.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=vision;
        r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;
        ResetVision();
    }
    internal void VisionEvent(int distance,int type){
        if(!vision)return;
        events.x=distance;events.y=type;
        vision.SetVector(courseId,events);
    }
    internal void VisionWeather(int w){
        if(!vision||events.z==w)return;
        events.z=w;vision.SetVector(courseId,events);
    }
    internal void ResetVision(){
        if(!vision)return;
        metres=moving=lastSplit=0;next=100;
        data=Vector4.zero;intervals=-Vector4.one;
        vision.SetVector(runId,data);vision.SetVector(splitsId,intervals);
    }
    // Only the controller's resolved horizontal travel counts. Stopped time,
    // spawn offsets, blocked input, camera movement and teleports add nothing.
    internal void VisionAdvance(float travel,float step,float speed){
        if(!vision||step<=0)return;
        if(travel>0){
            while(metres+travel>=next){
                double end=moving+step*((next-metres)/travel);
                intervals=new Vector4((float)(end-lastSplit),intervals.x,intervals.y,0);
                lastSplit=end;next+=100;
                vision.SetVector(splitsId,intervals);
            }
            metres+=travel;moving+=step;
        }
        var state=new Vector4((float)metres,3.6f*speed,(int)(moving/60)%100,(int)moving%60);
        if(state!=data){data=state;vision.SetVector(runId,data);}
    }
}

public sealed partial class CourseScene {
    void UpdateVisionCourse(){
        if(!hanshin||!hanshin.Architecture||!DetailedVenue(selected)||gates==null)return;
        var list=Choices;
        if((uint)gateIndex>=list.Length)return;
        var gate=list[gateIndex];
        var route=gate.Multiple?((uint)routeIndex<gate.routes.Length?gate.routes[routeIndex]:null):gate.routes[0];
        if(selected=="10008"){
            hanshin.ArrangeKyoto(gate.dirt,route?.distance??0,route?.loop??0);
        }else if(selected=="10007"){
            hanshin.ArrangeChukyo(gate.dirt,route?.distance??0);
        }else if(selected=="10006"){
            hanshin.ArrangeTokyo(gate.dirt,route?.distance??0);
        }else if(selected=="10009")hanshin.Architecture.ChooseLine(gate.dirt?0:route?.loop??0);
        hanshin.Architecture.VisionEvent(route?.distance??-1,gate.dirt?3:selected=="10006"||selected=="10007"?0:route?.loop==2?1:route?.loop==3?2:0);
    }
}
