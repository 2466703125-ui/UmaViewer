using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using V=UnityEngine.Vector3;
using RailRun=SapporoWalker.RailRun;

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
    const float WalkFollowDelay=2f, WalkRecenterSeconds=3f;
    const float WalkHomePitch=18f,WalkHomeRadius=4.15f;
    float zoomWait,framingTime,initialYawOffset,yawReturnTime;
    Vector2 framingOffset;
    bool walkFollowing;
    float walkMouseIdle,followVelocity,sideViewOffset;
    bool followBackHeld;
    float reverseRemaining;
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
        if(ExplorationPreview && !walking) ToggleWalk();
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
    internal bool SelectingRunner=>ExplorationPreview;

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
        // A replacement must inherit a real support, never a point in midair.
        if(walker!=null && walker.Jump.Landing.Planned && walker.Jump.Airborne)
        {
            var path=walker.Jump.Landing;
            feet=walker.Jump.TimeInAir-path.Begin<.5f*path.Seconds?path.Start:path.End;
            walkSpeed=0;
        }
        else if(walker!=null && walker.Jump.Pass.Active && !surface.Snap(feet,out _))
        {
            var pass=walker.Jump.Pass;
            if(surface.Snap(pass.At(pass.Elapsed<pass.Seconds*.5f?0:pass.Seconds),out var supported))
            {
                feet=supported;
                walkSpeed=0;
            }
        }
        walker?.Dispose();
        walker=new SapporoWalker(model,cam);
        if(HanshinNativeActive&&surface!=null)surface.SetHanshinBodyScale(model.BodyScale);
        walker.WeatherCoat?.BindFaceLight(model.FaceRenderer,RunnerFaceGain);
        if(KyotoActive)walker.KyotoMask=hanshinClimate.MaskRunner(model.transform);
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
        if(!ExplorationPreview) return;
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
            surface=HanshinNativeActive?new SapporoWalkSurface(hanshin,gateObject,startObject,walker.Model.BodyScale):new SapporoWalkSurface(details,gateObject,startObject);
            Travel(walkSpot);
            // A new keyboard-only session has no recent mouse input to honour.
            if(walkerPlaced) walkMouseIdle=WalkFollowDelay;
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
        if(TokyoActive)ResetTokyoCar();
        if(KyotoActive)hanshin.HideGuide();
        if(HanshinNativeActive&&hanshin.Architecture)hanshin.Architecture.VisionAdvance(0,1,0);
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
        var spots=ActiveWalkSpots;
        // A rear-gallery bookmark must not leak into the four-stop Sapporo list.
        if(index<0||index>=spots.Length)index=0;
        var point=spots[index];
        V landing;
        bool found=(TokyoActive||KyotoActive||ChukyoActive||KawasakiActive)?surface.Snap(point.point,out landing)&&Mathf.Abs(point.point.y-landing.y)<.38f:
            HanshinNativeActive?surface.HanshinTravelSpot(point.point,index,out landing):
            surface.Snap(point.point,out landing)||surface.Snap(point.point+V.left*5,out landing);
        if(!found)
        {
            PhotoNotice(UiLocale.Chinese?"落点受阻":"Landing obstructed");
            if(!walkerPlaced) { StopWalk(); Place(); }
            return;
        }
        if(exportPending) CancelStill();
        ReleaseExposure();
        if(TokyoActive)ResetTokyoCar();
        if(TokyoActive||KyotoActive||ChukyoActive||KawasakiActive)walkPage=index/18;
        walkSpot=index;
        if(HanshinNativeActive&&hanshin.Architecture)hanshin.Architecture.ResetVision();
        feet=landing;
        walkerPlaced=true;
        walkSpeed=turnBank=torsoLean=sprintView=0;
        pace.Stop();
        walker.ResetStride();
        ResetWalkLook();
        heading=yaw=point.heading;
        pitch=WalkHomePitch;
        radius=walkRadius=WalkHomeRadius;
        // Let these viewpoints show their landmarks on arrival.
        // The first forward input uses the normal framing recovery.
        if(selected=="10009" && HanshinNativeActive && index>=18 && index<=23)
        {
            pitch=index==18 ? 1.5f : index==19 ? 2f : 4f;
            radius=walkRadius=5.5f;
        }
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

    void CancelWalkFollow(bool resetIdle=true)
    {
        if(walkFollowing) ResetSteering();
        walkFollowing=false;
        followBackHeld=false;
        reverseRemaining=followVelocity=0;
        if(resetIdle) walkMouseIdle=zoomWait=framingTime=0;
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
        {
            walkMouseIdle=Mathf.Min(WalkFollowDelay,walkMouseIdle+dt);
            zoomWait=Mathf.Max(0,zoomWait-dt);
        }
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
                sideViewOffset=Mathf.DeltaAngle(yaw,heading-moveAngle);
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
        if(scroll!=0)
        {
            // Zooming must not change the steering reference mid-bend.
            zoomWait=WalkFollowDelay;
            framingTime=0;
            walkRadius=Mathf.Clamp(walkRadius*Mathf.Pow(.88f,scroll),1.7f,10);
        }
    }

    void RecenterWalkFraming(bool driving,float dt)
    {
        if(dt<=0) return;
        // An existing blend may finish during run-out. Never start one at rest.
        if(framingTime==0)
        {
            if(!walkFollowing || !driving || zoomWait>0) return;
            framingOffset=new Vector2(pitch-WalkHomePitch,walkRadius-WalkHomeRadius);
            if(framingOffset.sqrMagnitude==0) return;
        }
        framingTime+=dt;
        float remaining=Mathf.SmoothStep(1,0,framingTime/WalkRecenterSeconds);
        pitch=WalkHomePitch+framingOffset.x*remaining;
        walkRadius=WalkHomeRadius+framingOffset.y*remaining;
        if(framingTime>=WalkRecenterSeconds) framingTime=0;
    }

    void NavigateWalk()
    {
        if(!AttachWalker()) { WalkUnavailable(); return; }
        if(TokyoActive){
            LiftKeys();
            if(requestedCabin!=null){
                MoveWalk(Vector2.zero,Mathf.Min(Time.deltaTime,.09f),false);
                return;
            }
        }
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
            // Space is also Unity's submit key. Relinquish a previously
            // selected button when the scene takes the keyboard back.
            var ui=EventSystem.current;
            bool submitting=ui && ui.currentSelectedGameObject;
            if(submitting) ui.SetSelectedGameObject(null);
            if(!submitting && Input.GetKeyDown(KeyCode.Space)) TryWalkJump(axes);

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

    bool TryWalkJump(Vector2 axes=default)
    {
        var ui=UmaViewerUI.Instance;
        if(!walking || walker==null || walkCursorFree || exportPending ||
            (ui && ui.PoseManager && ui.PoseManager.PoseModeOn)) return false;
        // Remember the approach gait even when contact comes after Space.
        var rail=RailRun.None;
        if(axes.sqrMagnitude>0 && (racing || pace.Jogging) && walker.Gait>1 &&
            (walkSpeed<=SapporoWalker.Jog || walker.JogWeight>.9f))
            rail=surface.AtRail(feet,Quaternion.Euler(0,heading,0)*V.forward) ?
                RailRun.Contact : RailRun.Approach;
        float contactStride=axes.sqrMagnitude>0 && walker.PushingWall ?
            (walker.Gait>1 ? SapporoWalker.Jog : SapporoWalker.Walk) : 0;
        if(!surface.Headroom(feet,SapporoWalker.JumpState.Peak(walkSpeed)) ||
            !walker.TryJump(walkSpeed,rail,contactStride)) return false;
        walker.Jump.AimTop=axes.sqrMagnitude>0;
        ReleaseExposure();
        return true;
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

    // S requests one U-turn per press. A/D are continuous steering inputs
    // and never acquire a target angle from the trailing camera.
    void UpdateFollowReverse(Vector2 axes,float target)
    {
        if(axes.y>=0) reverseRemaining=0;
        else if(!followBackHeld)
        {
            // If S was already turning under manual control, finish that turn.
            bool handover=!walkFollowing && (moveAngle==target ||
                (walkSpeed==0 && Mathf.Abs(Mathf.DeltaAngle(heading,yaw))>1f));
            reverseRemaining=handover ? Mathf.DeltaAngle(heading,yaw+sideViewOffset+target)
                :axes.x<0?-180:180;
        }
        else if(axes.x*reverseRemaining<0) reverseRemaining=0;
        followBackHeld=axes.y<0;
        sideViewOffset=0;
    }

    void MoveWalk(Vector2 axes,float dt,bool hasControl=true)
    {
        if(TokyoActive)TokyoDoorsTick(dt);
        const float FullDriveAngle=25f;
        float amount=Mathf.Clamp01(axes.magnitude);
        float target=amount>0?Mathf.Atan2(axes.x,axes.y)*Mathf.Rad2Deg:0;
        if(axes.y==1 || amount==0 || !hasControl) sideViewOffset=0;
        if(!hasControl) { pace.Stop(); CancelWalkFollow(); }
        // A coast can finish an existing follow, never start a delayed orbit.
        if(dt>0 && hasControl && !lookingAround && !walkCursorFree && amount>0 &&
            walkMouseIdle>=WalkFollowDelay && (walkFollowing || axes.y!=1 ||
                Mathf.Abs(Mathf.DeltaAngle(heading,yaw+moveAngle))<1f))
        {
            UpdateFollowReverse(axes,target);
            if(!walkFollowing)
            {
                // Only ease out the angle left by manual control. New bends
                // keep their usual tracking rate throughout the return.
                initialYawOffset=Mathf.DeltaAngle(heading,yaw);
                yawReturnTime=0;
            }
            walkFollowing=true;
            steerReturnProgress=0;
        }
        if(dt>0 && amount==0) { followBackHeld=false; reverseRemaining=0; }
        if(dt>0 && (amount==0 || (!walkFollowing && axes.y!=1))) ResetSteering();
        if(!hasControl || lookingAround) ClearWalkMouse();
        float distance=0;
        // Step can clear Jump at the end of the landing substep. Keep
        // that last sample until Pose has handed off to the ground stride.
        bool blockedRun=walker.Jump.BlockedRun;
        bool obstructed=false;
        bool driving=hasControl && amount>0;
        bool driveStride=driving && (!walker.Jump.Active || walker.Jump.RailJog || walker.Jump.ContactStride>0);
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
            bool steerCoast=amount==0 && before>0 && hasControl && !lookingAround;
            bool reversing=walkFollowing && axes.y<0 && reverseRemaining!=0;
            float angle;
            if(amount==0)
            {
                moveAngle=0;
                angle=steerCoast?Mathf.DeltaAngle(0,pendingCoastTurn+mouseTurn):0;
            }
            else if(walkFollowing)
            {
                moveAngle=axes.y>0?0:target;
                if(reversing)
                {
                    ResetSteering();
                    angle=reverseRemaining;
                }
                else
                {
                    // After the U-turn, S steers like W. Dropping W keeps the
                    // same acceleration ramp without braking for a 90° error.
                    angle=ForwardSteering(axes.x*45,before,step);
                }
            }
            else
            {
                moveAngle=axes.y==1?ForwardSteering(target,before,step):target;
                angle=Mathf.DeltaAngle(heading,yaw+sideViewOffset+moveAngle);
            }
            float fast=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,SapporoWalker.Jog,before));
            // Brake before reversing. At full speed lateral acceleration limits
            // the turn, rather than snapping the body to a new camera bearing.
            float limit=Mathf.Lerp(680,Mathf.Rad2Deg*MaxLateralAcceleration/Mathf.Max(1,before),fast);
            // Keep a low-speed pivot inside the trailing camera's 270°/s cap.
            if(reversing) limit=Mathf.Min(230,limit);
            float turn=Mathf.Clamp(angle,-limit*step,limit*step);
            bool inAir=walker.Jump.Airborne;
            float requested,groundGoal=0;
            // Steering during the run-out never restarts the acceleration ramp.
            if(inAir)
            {
                // Momentum survives a key release. Limit corrections by
                // lateral acceleration, including an attempted U-turn.
                float arc=Mathf.Min(35,2.8f*Mathf.Rad2Deg/Mathf.Max(1,before))*step;
                turn=before>0 && !walker.Jump.Pass.Active?Mathf.Clamp(turn,-arc,arc):0;
                requested=walker.Jump.Speed;
            }
            else if(!hasControl) requested=Mathf.MoveTowards(before,0,31f*step);
            else if(amount==0) requested=pace.Coast(before,step);
            else
            {
                float goal=pace.Step(before,step)*amount*Mathf.InverseLerp(115,FullDriveAngle,Mathf.Abs(angle-turn));
                if(HanshinNativeActive&&!walker.Jump.Active)groundGoal=goal;
                float rate=goal<before?22:(before>=pace.Profile.Run?8:13);
                requested=Mathf.MoveTowards(before,goal,rate*step);
            }
            V direction=Quaternion.Euler(0,heading+turn,0)*V.forward;
            bool hitWall=false;
            // The steering above already resolves camera-relative keys into a
            // world heading. Allow a push along it only while input agrees.
            bool driveIntoRail=driving && Mathf.Abs(angle-turn)<=FullDriveAngle;
            // W aims with the orbit. The body is still subject to the ordinary
            // airborne turn limit, so use the requested bearing to probe a side rail.
            V wish=walker.Jump.FastRun && hasControl && axes.y>0 && !lookingAround && Mathf.Abs(angle-turn)<55 ?
                Quaternion.Euler(0,heading+angle,0)*V.forward : V.zero;
            V next=inAir?surface.MoveAir(feet,direction,step,driveIntoRail,wish,ref walker.Jump,out hitWall):
                surface.MoveGround(feet,direction*(requested*step),step,ref walker.Jump,out hitWall,
                    wish!=V.zero && walker.Jump.UntilTakeoff>0,before<.1f && amount>0 && Mathf.Abs(angle-turn)>12,groundGoal);
            // A running plant can cover several metres after Space. If it
            // finishes underneath a lintel, keep running on the ground.
            if(walker.Jump.UntilTakeoff>0 && walker.Jump.UntilTakeoff<=step+.000001f &&
                !surface.Headroom(next,SapporoWalker.JumpState.Peak(requested))) walker.Jump=default;
            // A rail can interrupt the plant or the first part of the ascent.
            // Preserve the running pose without restarting the jump or bypassing CheckArc.
            if(hitWall && driveIntoRail && walker.Jump.Rail==RailRun.Approach &&
                walker.Jump.BeforeApex && walker.Jump.Pass.Seconds==0 && surface.AtRail(next,direction))
            {
                walker.Jump.Rail=RailRun.Contact;
                driveStride=true;
            }
            V displacement=next-feet;
            displacement.y=0;
            float travel=displacement.magnitude;
            if(inAir && walker.Jump.Pass.Steered && walker.Jump.Pass.Active && travel>.0001f)
                turn=Mathf.DeltaAngle(heading,Mathf.Atan2(displacement.x,displacement.z)*Mathf.Rad2Deg);
            if(hitWall && driving && walker.Jump.Active && !walker.Jump.FastRun && !walker.Jump.Landing.Drop &&
                travel<.98f*requested*step && walker.Gait>.5f)
            {
                walker.Jump.ContactStride=walker.Gait>1 ? SapporoWalker.Jog : SapporoWalker.Walk;
                driveStride=true;
            }
            if(hitWall && walker.Jump.FastRun && travel<.98f*requested*step)
            {
                // Start blending on a partial step. A fast slide can still
                // clear the rail. Only latch a loss of the running stride.
                blockedRun=true;
                if(travel<SapporoWalker.Jog*step) walker.Jump.BlockedRun=true;
            }
            if(!inAir && hitWall && driveStride)
            {
                // The collision frame may still include a fast partial step.
                // Start braking before that step can collapse the cadence.
                obstructed|=travel<.98f*requested*step;
                if(travel<=step*Mathf.Min(.05f/3.6f,.1f*requested)) { next=feet; travel=0; }
            }
            distance+=travel;
            feet=next;
            walkSpeed=travel/step;
            walker.Jump.Step(step,walkSpeed);
            if(HanshinNativeActive && !inAir && walker.Jump.Airborne && walker.Jump.FastRun)
                surface.HanshinTakeoff(feet,direction,ref walker.Jump);
            // Rebuild the pace ramp from the landing velocity, never from
            // a nearly stationary step against the rail.
            if(!inAir && walker.Jump.Airborne && walker.Jump.RailJog) pace.Stop();
            if(inAir && !walker.Jump.Airborne && walker.Jump.Landing.Planned)
            {
                walkSpeed=0;
                pace.Stop();
            }
            // A blocked or completed final step leaves only the camera free.
            if(amount==0 && walkSpeed==0) turn=0;
            heading+=turn;
            if(walkFollowing)
            {
                if(reversing) reverseRemaining-=turn;
                if(walkSpeed>0 || amount>0 || Mathf.Abs(Mathf.DeltaAngle(yaw,heading))>.05f)
                {
                    yawReturnTime=Mathf.Min(WalkRecenterSeconds,yawReturnTime+step);
                    float offset=Mathf.SmoothStep(initialYawOffset,0,yawReturnTime/WalkRecenterSeconds);
                    yaw=Mathf.SmoothDampAngle(yaw,heading+offset,ref followVelocity,.12f,270f,step);
                }
                else CancelWalkFollow(resetIdle:false);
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
        RecenterWalkFraming(amount>0,dt);
        if(walker.Jump.Landing.Planned && walker.Jump.After>=0 && driving)
        {
            // Finish absorbing the impact without freezing a planted shoe.
            driveStride=obstructed=true;
        }
        float poseSpeed=walker.Jump.PoseSpeed(walkSpeed,driveStride);
        int driveGait=driveStride ? (racing || pace.Jogging ? 2 : 1) : 0;
        // Finish the airborne stride even on a key release. On landing,
        // only held input continues the normal sprint-to-wall-jog blend.
        if(blockedRun && (walker.Jump.Airborne || driving))
        {
            poseSpeed=Mathf.Max(poseSpeed,SapporoWalker.Jog);
            driveGait=2;
            obstructed=true;
        }
        walker.Pose(feet,heading,distance,poseSpeed,photoActive && walkSpeed<.001f?0:dt,
            turnBank,torsoLean,pace.Coasting,driveGait,obstructed,KawasakiActive?surface:null);
        if(HanshinNativeActive&&hanshin.Architecture)hanshin.Architecture.VisionAdvance(distance,dt,walkSpeed);
        int atBody=DisplayWeather;
        if(atBody>=2&&HanshinNativeActive&&hanshin.Architecture&&hanshin.Architecture.Sheltered(feet+V.up*(1.76f*walker.Model.BodyScale+walker.Jump.Height)))
            atBody=1;
        walker.WeatherCoat?.Travel(atBody,dt,distance,!walker.Jump.Airborne,feet,surface);
        // Sprint and collision only affect the displayed distance.
        cam.fieldOfView=walkFov+5*sprintView;
        // Pose already includes push-off, flight, the new support height
        // and landing compression. Follow that same root once, this frame.
        // Keep the orbit independent of the animated head and stride.
        focus=walker.Model.transform.position+V.up*((1.07f-.12f*sprintView)*walker.Model.BodyScale);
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
