using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene
{
    static readonly (string zh,string en,V point,float heading)[] WalkSpots={
        ("草地直道","Turf",new V(68,0,103),-90),
        ("砂地跑道","Dirt",new V(68,0,76),-90),
        ("内场公园","Infield",new V(-84,0,-35),-20),
        ("入口广场","Plaza",new V(97,0,133),0)
    };
    (V point,float heading,float angle,float distance) previousView;
    SapporoWalkSurface surface;
    SapporoWalker walker;
    bool walking,walkerPlaced;
    int walkSpot;
    V feet,walkVelocity;
    float heading,walkRadius;
    const float WalkPace=1.62f,RunPace=5.7f;

    IEnumerator BeginWalk()
    {
        yield return null;
        if(NaturalPreview && !walking) ToggleWalk();
    }

    void OnApplicationQuit()
    {
        // Release the local physics scene before Unity tears down PhysX.
        surface?.Dispose();
    }

    // Preserve the course only for normal body replacements while walking.
    // Ordinary character previews (including minis) keep the viewer's exit path.
    internal void BeforePreviewLoad(bool mini)
    {
        if(!walking || mini) { ExitCourse(); return; }
        ReleaseExposure();
        walker?.Dispose();
        walker=null;
    }

    void LoadFirstLocalModel()
    {
        var main=UmaViewerMain.Instance;
        foreach(var character in main.Characters.OrderBy(c=>c.Id))
        {
            string name=$"bdy{character.Id}_00";
            if(!main.AbList.TryGetValue(UmaDatabaseController.BodyPath+name+"/pfb_"+name,out var entry) ||
               !File.Exists(entry.ReadPath)) continue;
            // The regular preview builder is synchronous. No secondary model
            // catalog, copied assets or per-spawn bundle preloads.
            var build=UmaViewerBuilder.Instance.LoadUma(character,"00",false);
            while(build.MoveNext()) {}
            return;
        }
    }

    bool AttachWalker()
    {
        var model=UmaViewerBuilder.Instance.CurrentUMAContainer;
        if(!model || model.IsMini || !model.Body || !model.Head || !model.UmaAnimator) return false;
        if(walker!=null && walker.Model==model) return true;
        walker?.Dispose();
        walker=new SapporoWalker(model,cam);
        if(!walker.Animated) PhotoNotice(UiLocale.Chinese?"本地缺少动作，沿用预览姿势":"Local motion unavailable. Using preview pose.");
        return true;
    }

    void ToggleWalk()
    {
        if(!NaturalPreview) return;
        if(walking) { StopWalk(); Place(); return; }
        if(exportPending) CancelStill();
        ReleaseExposure();
        StopNavigation();
        previousView=(focus,yaw,pitch,radius);
        walking=true;
        try
        {
            if(!UmaViewerBuilder.Instance.CurrentUMAContainer) LoadFirstLocalModel();
            if(!AttachWalker()) { WalkUnavailable(); return; }
            surface=new SapporoWalkSurface(details,gateObject,startObject);
            Travel(walkSpot);
        }
        catch(Exception e)
        {
            Debug.LogException(e);
            WalkUnavailable();
        }
    }

    void WalkUnavailable()
    {
        StopWalk();
        Place();
        PhotoNotice(UiLocale.Chinese?"探索不可用，请先在角色页加载普通模型":"Load a full-size character before exploring",5);
    }

    void StopWalk()
    {
        if(!walking) return;
        walking=false;
        walkerPlaced=false;
        if(exportPending) CancelStill();
        ReleaseExposure();
        StopNavigation();
        walker?.Dispose();
        walker=null;
        surface?.Dispose();
        surface=null;
        (focus,yaw,pitch,radius)=previousView;
        panel.Refresh();
    }

    void Travel(int index)
    {
        if(!walking) { walkSpot=index; ToggleWalk(); return; }
        var point=WalkSpots[index];
        if(!surface.Snap(point.point,out var landing) &&
           !surface.Snap(point.point+V.left*5,out landing))
        {
            PhotoNotice(UiLocale.Chinese?"落点受阻":"Landing obstructed");
            if(!walkerPlaced) { StopWalk(); Place(); }
            return;
        }
        if(exportPending) CancelStill();
        ReleaseExposure();
        StopNavigation();
        walkSpot=index;
        feet=landing;
        walkerPlaced=true;
        walkVelocity=V.zero;
        heading=yaw=point.heading;
        pitch=9;
        radius=walkRadius=4.15f;
        MoveWalk(Vector2.zero,false,0);
        Place();
        modeExpires=Time.unscaledTime+8;
        panel.Refresh();
    }

    void NavigateWalk()
    {
        if(!AttachWalker()) { WalkUnavailable(); return; }
        bool pointer=cam.pixelRect.Contains(Input.mousePosition) &&
            !(EventSystem.current && EventSystem.current.IsPointerOverGameObject());
        if(gesture==Gesture.Look && (!Input.GetMouseButton(1) || Cursor.lockState!=CursorLockMode.Locked ||
            Input.GetKeyDown(KeyCode.Escape))) StopNavigation();
        if(pointer && Input.GetMouseButtonDown(1)) BeginLook();
        if(gesture==Gesture.Idle && pointer && Input.GetMouseButtonDown(0)) gesture=Gesture.Orbit;
        if(gesture==Gesture.Orbit && !Input.GetMouseButton(0)) StopNavigation();
        if((gesture==Gesture.Look || gesture==Gesture.Orbit) &&
            !Input.GetMouseButtonDown(1) && !Input.GetMouseButtonDown(0))
        {
            yaw+=Input.GetAxisRaw("Mouse X")*2.4f;
            pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2.4f,-24,72);
        }
        if(pointer || gesture==Gesture.Look)
            walkRadius=Mathf.Clamp(walkRadius*Mathf.Pow(.88f,Input.mouseScrollDelta.y),1.7f,10);
        var axes=new Vector2(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S));
        MoveWalk(axes,Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift),
            Mathf.Min(Time.deltaTime,.09f));
    }

    void MoveWalk(Vector2 axes,bool running,float dt)
    {
        var input=Quaternion.Euler(0,yaw,0)*V.ClampMagnitude(new V(axes.x,0,axes.y),1);
        var target=input*(running?RunPace:WalkPace);
        walkVelocity=V.MoveTowards(walkVelocity,target,dt*(input==V.zero?30:21));
        if(input!=V.zero) heading=Mathf.MoveTowardsAngle(heading,Mathf.Atan2(input.x,input.z)*Mathf.Rad2Deg,680*dt);
        V next=surface.Move(feet,walkVelocity*dt);
        float speed=dt>0 ? V.Distance(feet,next)/dt : 0;
        feet=next;
        walker.Pose(feet,heading,speed,photoActive && speed<.001f ? 0 : dt);
        // Aim slightly above the waist so the whole silhouette remains visible.
        focus=feet+V.up*(1.07f*walker.Model.BodyScale);
        V back=Quaternion.Euler(pitch,yaw,0)*V.back;
        float limit=surface.CameraDistance(focus,back,walkRadius);
        radius=limit<radius ? limit : Mathf.MoveTowards(radius,limit,dt*8);
    }
}
