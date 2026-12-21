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
    SapporoSpeedometer speedometer;
    bool captureSpeedometer;
    bool walking,walkerPlaced;
    bool walkCursorFree,shiftPending;
    SapporoPace pace;
    bool racing=>pace.Gear>0;
    internal bool UsesWalkEscape=>walking && (!walkCursorFree || exportPending);
    int walkSpot;
    V feet;
    float heading,walkRadius,walkFov,walkSpeed,turnBank,torsoLean,sprintView;
    const float LookReturnSeconds=.32f;
    bool lookingAround;
    Vector2 lookOffset,returnOffset;
    float lookReturn,moveAngle;
    const float WalkFollowDelay=2f;
    bool walkFollowing;
    float walkMouseIdle,followBearing,followVelocity,sideViewOffset;
    const float MaxLateralAcceleration=8.4f;
    float mouseInput,mousePending,mouseRate,pendingCoastTurn;
    float steerAngle,steerTime,steerReturnFrom,steerReturnProgress;
    Quaternion WalkRotation=>Quaternion.Euler(Mathf.Clamp(pitch+lookOffset.y,-24,72),yaw+lookOffset.x,0);

    void CycleSpeedometer(bool position)
    {
        speedometer.Cycle(position);
        panel.Refresh();
    }

    void UpdateSpeedometer()
    {
        if(!walking || photoArmed || exportPending || (testing && !captureSpeedometer))
            speedometer.Hide();
        else speedometer.Show(walkSpeed,pace.Gear,walker?.GaitAt(walkSpeed)??0f,captureSpeedometer?cam:null);
    }

    IEnumerator BeginWalk(bool startRacing)
    {
        yield return null;
        if(NaturalPreview && !walking) ToggleWalk();
        if(walking && startRacing && !racing) ToggleRace();
        Debug.Log($"[Walk] started walking={walking} racing={racing} spot={walkSpot}");
    }

    void ToggleRace()
    {
        if(!walking || walker==null) return;
        if(!walker.CanRace)
        {
            PhotoNotice(UiLocale.Chinese?"本地缺少比赛动作，保留探索模式":"Race clips missing. Staying in exploration.",4);
            return;
        }
        pace.ToggleMode(walkSpeed);
        shiftPending=false;
        modeExpires=Time.unscaledTime+6;
        panel.Refresh();
    }

    void OnApplicationQuit()
    {
        StopNavigation();
        // Release the local physics scene before Unity tears down PhysX.
        surface?.Dispose();
    }

    // A loaded explorable course owns the character selection even in free camera.
    // Miniatures need the standalone preview. Reject them before unloading the runner.
    internal bool SelectingRunner=>NaturalPreview;

    internal void BeforePreviewLoad(bool mini)
    {
        if(!SelectingRunner || mini) { ExitCourse(); return; }
        ReleaseExposure();
        walker?.Dispose();
        walker=null;
    }

    internal void AfterPreviewLoad()
    {
        // ToggleWalk can itself request a first local model. In that case or
        // on an in-place replacement, the active walk already owns placement.
        if(!SelectingRunner || walking) return;
        ToggleWalk();
        if(walking) ReleaseWalkPointer();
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
        pace.SetRunner(walker.Profile,walkSpeed);
        modeExpires=Time.unscaledTime+6;
        panel.Refresh();
        if(racing && !walker.CanRace)
        {
            pace.ToggleMode(walkSpeed);
            shiftPending=false;
            panel.Refresh();
            PhotoNotice(UiLocale.Chinese?"本地缺少比赛动作，已返回探索模式":"Race clips missing. Back to exploration.",4);
        }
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
        walkFov=cam.fieldOfView;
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
        ResetWalkLook();
        walkCursorFree=shiftPending=false;
        pace=default;
        speedometer.Hide();
        walkerPlaced=false;
        if(cam) cam.fieldOfView=walkFov;
        walkSpeed=turnBank=torsoLean=sprintView=0;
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
        if(!AttachWalker()) { WalkUnavailable(); return; }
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
        walkSpot=index;
        feet=landing;
        walkerPlaced=true;
        walkSpeed=turnBank=torsoLean=sprintView=0;
        pace.Stop();
        walker.ResetStride();
        ResetWalkLook();
        heading=yaw=point.heading;
        pitch=9;
        radius=walkRadius=4.15f;
        MoveWalk(Vector2.zero,0);
        Place();
        modeExpires=Time.unscaledTime+8;
        panel.Refresh();
    }

    // Esc and focus loss stay released until a scene click. Alt only borrows
    // the pointer, so releasing it never undoes a previous explicit unlock.
    void ReleaseWalkPointer()
    {
        sideViewOffset=0;
        CancelWalkFollow();
        ClearWalkMouse();
        UpdateWalkLook(false,Vector2.zero,0);
        walkCursorFree=true;
        shiftPending=false;
    }

    bool UpdateWalkCapture(bool release,bool temporary,bool sceneClick)
    {
        if(release) ReleaseWalkPointer();
        else if(!temporary && sceneClick) walkCursorFree=false;
        if(temporary) shiftPending=false;
        return !walkCursorFree && !temporary;
    }

    void WalkShift(bool pressed,bool released,bool shortcut)
    {
        // Commit on key-up so Shift+T, Shift+0 etc. can consume the modifier.
        if(pressed) shiftPending=true;
        if(shortcut) shiftPending=false;
        if(!released || !shiftPending) return;
        shiftPending=false;
        pace.Shift(walkSpeed);
        modeExpires=Time.unscaledTime+2;
    }

    void ResetWalkLook()
    {
        CancelWalkFollow();
        ClearWalkMouse();
        lookingAround=false;
        lookReturn=moveAngle=sideViewOffset=0;
        ResetSteering();
        lookOffset=Vector2.zero;
    }

    void ResetSteering()=>steerAngle=steerTime=steerReturnProgress=0;

    void CancelWalkFollow()
    {
        if(walkFollowing) ResetSteering();
        walkFollowing=false;
        walkMouseIdle=followVelocity=0;
    }

    void SetWalkForward(float forward)
    {
        // Move the keyboard reference without moving the orbit in world space.
        lookOffset.x=Mathf.DeltaAngle(forward,yaw+lookOffset.x);
        yaw=forward;
    }

    // The offset only affects the camera. Steering never samples the
    // camera's orbit, including while it is returning to the follow view.
    void UpdateWalkLook(bool held,Vector2 axes,float dt)
    {
        // Finish a free-look turn on the bearing actually reached, even on
        // a short tap or when C and the steering key are released together.
        if(lookingAround && axes.x==0 && axes.y>=0 && steerAngle!=0)
        {
            SetWalkForward(heading);
            moveAngle=steerAngle=steerTime=steerReturnProgress=0;
        }
        if(held!=lookingAround)
        {
            sideViewOffset=0;
            CancelWalkFollow();
            ClearWalkMouse();
            // Freeze the keyboard reference, not the body. Subtract the
            // previous input angle so a held diagonal is not applied twice.
            // On release keep steering through a turn, or recenter behind
            // the runner if the movement keys have been released.
            if(held || axes.sqrMagnitude==0)
                SetWalkForward(held?heading-moveAngle:heading);
            lookingAround=held;
            returnOffset=lookOffset;
            lookReturn=held?0:LookReturnSeconds;
        }
        if(lookReturn>0)
        {
            lookReturn=Mathf.Max(0,lookReturn-dt);
            lookOffset=returnOffset*Mathf.SmoothStep(0,1,lookReturn/LookReturnSeconds);
        }
        if(!held && !walkCursorFree)
            walkMouseIdle=Mathf.Min(WalkFollowDelay,walkMouseIdle+dt);
    }

    void ClearWalkMouse()=>mouseInput=mousePending=mouseRate=pendingCoastTurn=0;

    // Mouse axes are displacement, not angular velocity. Split a frame's
    // input over movement steps and damp only the outstanding turn.
    float StepWalkMouse(float dx,float speed,float dt)
    {
        if(mousePending==0 && (dx==0 || speed<=SapporoWalker.Walk+.01f)) return dx*2.4f;
        float weight=Mathf.InverseLerp(SapporoWalker.Walk,20f,speed);
        weight*=1.6f-.6f*weight;
        mousePending+=dx*Mathf.Lerp(2.4f,1.15f,weight);
        float advance=Mathf.SmoothDamp(0,mousePending,ref mouseRate,.03f+.065f*weight,Mathf.Infinity,dt);
        mousePending-=advance;
        if(Mathf.Abs(mousePending)<.001f)
        {
            advance+=mousePending;
            mousePending=mouseRate=0;
        }
        return advance;
    }

    void OrbitWalk(Vector2 delta,float scroll)
    {
        if(delta.sqrMagnitude>0)
        {
            // Hand the mouse the runner's bearing, not the trailing camera's
            // slightly older angle. Blend out the small visual gap as for C.
            if(walkFollowing && moveAngle!=0)
            {
                // A held side/back key already turned the body. Don't apply
                // that direction a second time when the mouse takes over.
                sideViewOffset=Mathf.DeltaAngle(yaw,followBearing);
            }
            else if(walkFollowing && walkSpeed>0)
            {
                SetWalkForward(heading);
                returnOffset=lookOffset;
                lookReturn=LookReturnSeconds;
            }
            CancelWalkFollow();
        }
        if(lookingAround)
        {
            lookOffset.x=Mathf.DeltaAngle(0,lookOffset.x+delta.x*2.4f);
            lookOffset.y=Mathf.Clamp(lookOffset.y-delta.y*2.4f,-24-pitch,72-pitch);
        }
        else
        {
            if(walkSpeed==0) yaw+=delta.x*2.4f;
            else mouseInput+=delta.x;
            pitch=Mathf.Clamp(pitch-delta.y*2.4f,-24,72);
        }
        walkRadius=Mathf.Clamp(walkRadius*Mathf.Pow(.88f,scroll),1.7f,10);
    }

    void NavigateWalk()
    {
        if(!AttachWalker()) { WalkUnavailable(); return; }
        bool alt=Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
        bool lost=gesture==Gesture.Look && Cursor.lockState!=CursorLockMode.Locked;
        bool click=walkCursorFree && Input.GetMouseButtonDown(0) && cam.pixelRect.Contains(Input.mousePosition) &&
            !(EventSystem.current && EventSystem.current.IsPointerOverGameObject());
        bool dragging=gesture!=Gesture.Look && !walkCursorFree && Input.GetMouseButton(0);
        bool look=UpdateWalkCapture(lost || Input.GetKeyDown(KeyCode.Escape),alt || dragging || exportPending,click);
        var axes=look?new Vector2(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S)):Vector2.zero;
        UpdateWalkLook(look && Input.GetKey(KeyCode.C),axes,Time.unscaledDeltaTime);
        if(!look)
        {
            if(gesture==Gesture.Look) StopNavigation();
        }
        else
        {
            // Ignore the cursor warp on the first frame of each capture.
            if(gesture!=Gesture.Look) BeginLook();
            else OrbitWalk(new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y")),Input.mouseScrollDelta.y);

            bool pressed=Input.GetKeyDown(KeyCode.LeftShift) || Input.GetKeyDown(KeyCode.RightShift);
            bool released=(Input.GetKeyUp(KeyCode.LeftShift) || Input.GetKeyUp(KeyCode.RightShift)) &&
                !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.RightShift);
            bool shortcut=Input.GetKeyDown(KeyCode.T) || Input.GetKeyDown(KeyCode.M) ||
                Input.GetKeyDown(KeyCode.Alpha0) || Input.GetKeyDown(KeyCode.Keypad0) ||
                Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.V);
            WalkShift(pressed,released,shortcut);
        }
        MoveWalk(axes,Mathf.Min(Time.deltaTime,.09f),look);
    }

    // Use the same steering ramp for manual corrections and continuous bends.
    // In follow mode each step turns from the runner's current bearing.
    float ForwardSteering(float target,float speed,float dt)
    {
        float weight=Mathf.InverseLerp(SapporoWalker.Jog,20f,speed);
        if(!walkFollowing && target==0 && speed>2 && steerAngle!=0)
        {
            // Ease the released offset independently of mouse yaw. Small taps
            // need time to settle too. SmoothStep peaks at 1.5 times its mean
            // rate, so leave enough time to respect the lateral limit.
            steerTime=0;
            if(steerReturnProgress==0) steerReturnFrom=steerAngle;
            float atLimit=Mathf.Abs(steerReturnFrom)*Mathf.Deg2Rad*speed/MaxLateralAcceleration;
            float seconds=Mathf.Max(.19f+.05f*weight+1.05f*atLimit,1.5f*atLimit);
            steerReturnProgress=Mathf.MoveTowards(steerReturnProgress,1,dt/seconds);
            steerAngle=Mathf.SmoothStep(steerReturnFrom,0,steerReturnProgress);
            return steerAngle;
        }
        // A new key press immediately takes over at the current offset.
        steerReturnProgress=0;
        if((!walkFollowing && speed<=2) || target==0)
        {
            steerTime=0;
            steerAngle=target;
            return steerAngle;
        }
        bool reversing=target*steerAngle<0;
        steerTime=reversing?0:Mathf.Min(.38f,steerTime+dt);
        float ramp=reversing
            ? Mathf.InverseLerp(.7f,3f,Mathf.Abs(steerAngle)*Mathf.Deg2Rad*speed)
            : Mathf.InverseLerp(.07f,.27f+.1f*weight,steerTime);
        float acceleration=Mathf.SmoothStep(reversing?6.8f:Mathf.Lerp(5f,3.85f,weight),MaxLateralAcceleration,ramp);
        float rate=acceleration*Mathf.Rad2Deg/Mathf.Max(1,speed);
        if(walkFollowing)
        {
            steerAngle=target;
            return Mathf.Sign(target)*Mathf.Min(110f,rate)*dt;
        }
        steerAngle=Mathf.MoveTowards(steerAngle,target,rate*dt);
        return steerAngle;
    }

    void MoveWalk(Vector2 axes,float dt,bool hasControl=true)
    {
        float amount=Mathf.Clamp01(axes.magnitude);
        float target=amount>0?Mathf.Atan2(axes.x,axes.y)*Mathf.Rad2Deg:0;
        if(dt>0 && axes.y!=1) ResetSteering();
        if(axes.y==1 || amount==0 || !hasControl) sideViewOffset=0;
        if(!hasControl) { pace.Stop(); CancelWalkFollow(); }
        // Let a standing start face a manually orbited camera first.
        if(!walkFollowing && walkMouseIdle>=WalkFollowDelay && walkSpeed>0 && dt>0 &&
            (axes.y!=1 || Mathf.Abs(Mathf.DeltaAngle(heading,yaw+moveAngle))<1f))
        {
            // Keep a world-space reference for A/D alone and S. Feeding the
            // moving camera back into those keys would cause endless spins.
            followBearing=yaw+sideViewOffset;
            sideViewOffset=0;
            walkFollowing=true;
            steerReturnProgress=0;
        }
        if(!hasControl || lookingAround) ClearWalkMouse();
        float distance=0;
        int steps=Mathf.Max(1,Mathf.CeilToInt(dt*60));
        float step=dt/steps;
        float dx=mouseInput/steps;
        if(dt>0) mouseInput=0;
        // Integrate in short steps so braking and turn radius survive frame drops.
        for(int i=0;i<steps && step>0;i++)
        {
            float before=walkSpeed;
            float mouseTurn=StepWalkMouse(dx,before,step);
            yaw+=mouseTurn;
            bool followForward=walkFollowing && axes.y==1;
            float steering=axes.y==1?ForwardSteering(target,before,step):target;
            moveAngle=followForward?0:steering;
            // Releasing a diagonal or backpedalling must not pull the runner
            // toward the camera. Steer relative to the actual exit heading.
            bool steerCoast=amount==0 && before>0 && hasControl && !lookingAround;
            float basis=walkFollowing?followBearing:yaw+sideViewOffset;
            float angle=followForward?steering
                :amount>0?Mathf.DeltaAngle(heading,basis+moveAngle)
                :steerCoast?Mathf.DeltaAngle(0,pendingCoastTurn+mouseTurn):0;
            float fast=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,SapporoWalker.Jog,before));
            // Brake before reversing. At full speed lateral acceleration limits
            // the turn, rather than snapping the body to a new camera bearing.
            float limit=Mathf.Lerp(680,Mathf.Rad2Deg*MaxLateralAcceleration/Mathf.Max(1,before),fast);
            float turn=Mathf.Clamp(angle,-limit*step,limit*step);
            float requested;
            // Steering during the run-out never restarts the acceleration ramp.
            if(!hasControl) requested=Mathf.MoveTowards(before,0,31f*step);
            else if(amount==0) requested=pace.Coast(before,step);
            else
            {
                float goal=pace.Step(before,step)*amount*Mathf.InverseLerp(115,25,Mathf.Abs(angle-turn));
                float rate=goal<before?22:(before>=pace.Profile.Run?8:13);
                requested=Mathf.MoveTowards(before,goal,rate*step);
            }
            V next=surface.Move(feet,Quaternion.Euler(0,heading+turn,0)*V.forward*(requested*step));
            V displacement=next-feet;
            displacement.y=0;
            float travel=displacement.magnitude;
            distance+=travel;
            feet=next;
            walkSpeed=travel/step;
            // A blocked or completed final step leaves only the camera free.
            if(amount==0 && walkSpeed==0) turn=0;
            heading+=turn;
            if(walkFollowing)
            {
                if(followForward || amount==0) followBearing=heading;
                if(walkSpeed>0 || amount>0)
                    yaw=Mathf.SmoothDampAngle(yaw,heading,ref followVelocity,.12f,270f,step);
                else CancelWalkFollow();
            }
            pendingCoastTurn=steerCoast && walkSpeed>0?angle-turn:0;
            // Pushing into a barrier must not charge up a stationary sprint.
            if(requested>.03f && (walkSpeed<.01f || (amount==0 && requested-walkSpeed>.03f))) pace.Stop();
            float lateral=walkSpeed*turn*Mathf.Deg2Rad/step;
            float bank=Mathf.Clamp(lateral*.72f,-14,14)*Mathf.InverseLerp(3,10,walkSpeed);
            turnBank=Mathf.Lerp(turnBank,bank,1-Mathf.Exp(-step*11));
            float push=Mathf.Clamp((walkSpeed-before)/step*.45f,-8,6)*Mathf.InverseLerp(0,4,walkSpeed);
            torsoLean=Mathf.Lerp(torsoLean,push,1-Mathf.Exp(-step*12));
            float rush=Mathf.InverseLerp(pace.Profile.Run,pace.Profile.Sprint,walkSpeed);
            sprintView=Mathf.MoveTowards(sprintView,rush,step*2.8f);
        }
        walker.Pose(feet,heading,distance,walkSpeed,photoActive && walkSpeed<.001f?0:dt,turnBank,torsoLean,pace.Coasting);
        // Keep the user's zoom independent of the temporary sprint pullback.
        cam.fieldOfView=walkFov+5*sprintView;
        focus=feet+V.up*((1.07f-.12f*sprintView)*walker.Model.BodyScale);
        V back=WalkRotation*V.back;
        float clearance=surface.CameraDistance(focus,back,walkRadius+.45f*sprintView);
        radius=clearance<radius ? clearance : Mathf.MoveTowards(radius,clearance,dt*8);
        UpdateSpeedometer();
    }

    // Project a few short trails into the periphery. They stream sideways
    // in profile and outwards from behind. Leave photo captures clean.
    void DrawAirflow()
    {
        var motion=cam.transform.InverseTransformDirection(Quaternion.Euler(0,heading,0)*V.forward);
        var saved=GUI.matrix;
        var tint=GUI.color;
        var center=new Vector2(Screen.width,Screen.height)*.5f;
        for(int i=0;i<12;i++)
        {
            float t=Mathf.Repeat(Time.time*2.4f+i*.618f,1);
            float a=i*2.4f;
            var edge=new Vector2(Mathf.Cos(a)*center.x,Mathf.Sin(a)*center.y);
            var direction=(edge*motion.z+new Vector2(-motion.x,motion.y)*center.y).normalized;
            var p=center+edge*.89f+direction*((t-.5f)*center.y*.38f);
            GUI.color=new Color(1,1,1,.19f*sprintView*Mathf.Sin(t*Mathf.PI));
            GUIUtility.RotateAroundPivot(Mathf.Atan2(direction.y,direction.x)*Mathf.Rad2Deg,p);
            GUI.DrawTexture(new Rect(p.x,p.y,center.y*.095f,Mathf.Max(1,Screen.height/900f)),Texture2D.whiteTexture);
            GUI.matrix=saved;
        }
        GUI.color=tint;
    }
}
