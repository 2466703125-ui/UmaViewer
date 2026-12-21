using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene
{
    // Deterministic capture for inspecting gait and camera motion in the
    // standalone player. Explicit opt-in only, never used for frame timings.
    IEnumerator ExploreReel(CheckFrames frames,string output)
    {
        const int fps=30;
        int oldRate=Time.captureFramerate,frameIndex=0;
        string dir=Path.Combine(output,"Frames");
        Directory.CreateDirectory(dir);
        Time.captureFramerate=fps;
        try
        {
            for(int sequence=0;sequence<5;sequence++)
            {
                if(sequence==4) RoadView();
                else Travel(sequence);
                if(walking && racing!=(sequence==1)) ToggleRace();
                if(sequence==0 || sequence==2) pace.Shift(walkSpeed);
                if(sequence==1) for(int i=0;i<3;i++) pace.Shift(walkSpeed);
                SwitchTo(selected,sequence==3?2:0);
                ChangeTime(sequence==1?2:sequence==4?3:1);
                float direction=yaw;
                int length=sequence==0?450:sequence==1?120:90;
                for(int f=sequence==1?-200:-55;f<length;f++)
                {
                    yield return null;
                    float u=Mathf.Clamp01(f/(float)(length-1));
                    float blend=Mathf.SmoothStep(0,1,u);
                    if(walking)
                    {
                        if(sequence==0)
                        {
                            if(f==60 || f==375) ToggleRace();
                            if(f==135 || f==189 || f==243 || f==309) WalkShift(true,true,false);
                        }
                        float arc=sequence==0?88*blend:sequence==1?-100*(1-blend):sequence==2?22*blend:-66*blend;
                        yaw=direction+arc;
                        pitch=sequence==1?5:sequence==3?10:8;
                        walkRadius=sequence<2?3.65f:4.5f;
                        // S-turn on the dirt straight, then release input and coast to a stop.
                        float bend=sequence==1 && f>=27 && f<87 ? 16*Mathf.Sin((f-27)*Mathf.PI/30) : 0;
                        var d=Quaternion.Euler(0,bend-arc,0)*V.forward;
                        Vector2 move=new Vector2(d.x,d.z);
                        if((sequence==0 && (f<6 || f>=436)) || (sequence==1 && f>=95) ||
                           (sequence>1 && f<0) || (sequence==3 && f>44))
                            move=Vector2.zero;
                        MoveWalk(move,1f/fps);
                    }
                    else yaw=-64+14*blend;
                    Place();
                    yield return new WaitForEndOfFrame();
                    frames.Draw();
                    if(f<0) continue;
                    var shot=frames.Capture();
                    File.WriteAllBytes(Path.Combine(dir,$"shot-{frameIndex++:D4}.jpg"),shot.EncodeToJPG(96));
                    Destroy(shot);
                }
            }
            Debug.Log($"[ExploreCheck] captured {frameIndex} frames at {fps} fps");
        }
        finally { Time.captureFramerate=oldRate; }
    }

    IEnumerator CheckExplore()
    {
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        yield return new WaitForSecondsRealtime(.6f);
        int failed=0;
        void Expect(bool ok,string label)
        {
            if(!ok) failed++;
            Debug.Log($"[ExploreCheck] {(ok?"PASS":"FAIL")} {label}");
        }
        var loaded=course;
        V saved=cam.transform.position;
        panel.Show();
        yield return null;
        panel.Click("Explore");
        yield return null;
        panel.Click("Walk");
        yield return null;
        Expect(walking && walker!=null && walker.Animated,"walk button + clips");
        if(!walking || walker==null) { Application.Quit(3); yield break; }
        // Exercise the same input transitions without sending OS input from
        // a hidden player. No mouse button is involved in orbiting.
        Expect(UpdateWalkCapture(false,false,false) && UsesWalkEscape,"start with mouse look");
        float baseYaw=yaw,basePitch=pitch,baseRadius=walkRadius;
        OrbitWalk(new Vector2(6,-3),1);
        Expect(yaw>baseYaw && pitch>basePitch && walkRadius<baseRadius && heading==baseYaw,"mouse orbit independent of heading");
        OrbitWalk(new Vector2(-6,100),-1);
        Expect(Mathf.Abs(yaw-baseYaw)<.01f && pitch==-24 && Mathf.Abs(walkRadius-baseRadius)<.01f,"orbit limits and zoom");
        yaw=baseYaw; pitch=basePitch; walkRadius=baseRadius;
        Expect(!UpdateWalkCapture(false,true,false) && UpdateWalkCapture(false,false,false),"Alt releases then resumes");
        Expect(!UpdateWalkCapture(true,false,false) && !UsesWalkEscape &&
            !UpdateWalkCapture(false,true,true) && !UpdateWalkCapture(false,false,false) &&
            UpdateWalkCapture(false,false,true),"Esc stays free until scene click");
        WalkShift(true,false,false);
        OnApplicationFocus(false);
        WalkShift(false,true,false);
        Expect(!pace.Jogging && !UpdateWalkCapture(false,false,false) && UpdateWalkCapture(false,false,true),
            "focus loss cancels pending Shift and releases mouse");
        WalkShift(true,false,false);
        WalkShift(false,false,true);
        WalkShift(false,true,false);
        Expect(!pace.Jogging,"Shift shortcuts leave pace unchanged");
        void TapShift()
        {
            WalkShift(true,false,false);
            WalkShift(false,true,false);
        }
        using var frames=new CheckFrames(cam,true);
        string dir=Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Explore8"));
        Directory.CreateDirectory(dir);
        void Shot(string name)
        {
            frames.Draw();
            var frame=frames.Capture();
            File.WriteAllBytes(Path.Combine(dir,name+".png"),frame.EncodeToPNG());
            Destroy(frame);
            Debug.Log($"[Explore] {name} eye={cam.transform.position} feet={feet} actor={walker?.Model.transform.position} time={worldSeconds:F2} water={residualWater:F2}");
        }
        V start=feet;
        var wall=surface.Move(start,V.forward*24);
        var inside=surface.Move(start,V.back*24);
        var gate=surface.Move(new V(85,0,103),V.forward*30);
        float boom=surface.CameraDistance(start+V.up,V.down,5);
        Expect(wall.z>114 && wall.z<115.72f && inside.z>89.74f && inside.z<91,$"rails z={wall.z}/{inside.z}");
        Expect(gate.z>129,$"passage {gate}");
        Expect(boom>.4f && boom<1,$"camera clearance {boom}");
        for(int i=0;i<4;i++)
        {
            panel.Click("Travel"+i);
            yield return null;
            Expect(walkSpot==i && V.Distance(feet,WalkSpots[i].point)<.4f,$"landing {i} {feet}");
        }
        panel.Click("Wind2");
        yield return null;
        panel.Click("PauseWorld");
        yield return null;
        V car=details.LeadCar;
        float frozen=worldSeconds;
        for(int i=0;i<6;i++) { yield return null; Place(); }
        Expect(pauseWorld && worldSeconds==frozen && car==details.LeadCar && windMode==2,"environment hold");
        panel.Click("PauseWorld");
        yield return null;
        panel.Click("Wind1");
        yield return null;
        panel.Click("Travel0");
        yield return null;
        panel.Click("Race");
        yield return null;
        Expect(racing && walker.CanRace && walker.RunningType==1,"race panel + local race clips");
        Expect(pace.Gear==1,"race starts at regular pace");
        TapShift();
        panel.Click("Race");
        yield return null;
        Expect(!racing && walking && course==loaded && !pace.Jogging,"explore pace independent of race gear");
        captureSpeedometer=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-speed-check")>=0;
        if(captureSpeedometer)
        {
            // Each button rebuilds the panel. Wait for its replacement to
            // join the UI raycaster before sending the next pointer event.
            panel.Click("SpeedStyle");
            yield return null;
            panel.Click("SpeedPosition");
            yield return null;
            Expect(speedometer.Style==SapporoSpeedometer.Face.Bar &&
                speedometer.Position==SapporoSpeedometer.Corner.Centre,"speedometer panel");
            for(int i=0;i<3;i++) { panel.Click("SpeedStyle"); yield return null; }
            for(int i=0;i<2;i++) { panel.Click("SpeedPosition"); yield return null; }
            var viewer=UmaViewerUI.Instance;
            viewer.ToggleUIPanel(viewer.SceneList.transform.parent.gameObject);
            yield return null;
        }
        Expect(panel.Misses==0,$"UI misses={panel.Misses}");
        foreach(var canvas in FindObjectsOfType<Canvas>()) canvas.enabled=false;
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-explore-reel")>=0)
        {
            yield return ExploreReel(frames,dir);
            ExitCourse();
            Application.Quit(failed==0?0:3);
            yield break;
        }
        // Measure real displacement on the straight, including substeps and
        // collisions. Repeat without rendering at different input frame rates.
        foreach(int fps in new[]{30,60,144})
        {
            Travel(0);
            void Ramp(float kmh,float seconds)
            {
                int count=Mathf.RoundToInt(fps*seconds);
                float initial=walkSpeed*3.6f,mid=0,sign=Mathf.Sign(kmh-initial);
                bool smooth=true;
                for(int frame=1;frame<=count;frame++)
                {
                    float old=walkSpeed;
                    MoveWalk(Vector2.up,1f/fps);
                    float change=(walkSpeed-old)*sign;
                    smooth&=change>-.005f && change<14f/fps+.005f;
                    if(frame==count/2) mid=walkSpeed*3.6f;
                }
                float fraction=Mathf.InverseLerp(initial,kmh,mid);
                Expect(smooth && fraction>.2f && fraction<.85f && Mathf.Abs(walkSpeed*3.6f-kmh)<.1f,
                    $"ramp {fps}fps {seconds:F1}s {initial:F1} -> {mid:F1} -> {walkSpeed*3.6f:F1} km/h");
            }
            TapShift();
            Ramp(20.52f,1.2f);
            ToggleRace();
            Ramp(45,2);
            TapShift(); TapShift(); TapShift();
            Ramp(52,1.5f);
            Ramp(59,1.5f);
            Ramp(66,1.5f);
            TapShift();
            Ramp(45,1.8f);
            ToggleRace();
            Ramp(20.52f,2);
            TapShift();
            yield return null;
        }
        Travel(0);
        IEnumerator Advance(int steps,bool move=false)
        {
            var ankle=move?walker.Model.GetHumanBones().Find(t=>t.name=="Ankle_L"):null;
            float low=float.PositiveInfinity,high=float.NegativeInfinity;
            for(int i=0;i<steps;i++)
            {
                yield return null;
                if(walking) MoveWalk(move?Vector2.up:Vector2.zero,1f/60);
                Place();
                frames.Draw();
                if(move && ankle && i>10)
                {
                    yield return new WaitForEndOfFrame();
                    float z=walker.Model.transform.InverseTransformPoint(ankle.position).z;
                    low=Mathf.Min(low,z);
                    high=Mathf.Max(high,z);
                }
            }
            if(move && steps>44) Expect(high-low>.22f,$"ankle Z gear={pace.Gear} [{low:F2},{high:F2}]");
        }
        yield return Advance(18);
        if(captureSpeedometer) Expect(speedometer.Visible && speedometer.Tenths==0,"speedometer at rest");
        Shot("turf");
        yield return Advance(54,true);
        Expect(feet.x<start.x-1 && walker.Gait>.9f && walker.Gait<1.1f,"walk + blend");
        Shot("walk");
        WalkShift(true,false,false);
        for(int i=0;i<60;i++) WalkShift(false,false,false);
        WalkShift(false,true,false);
        yield return Advance(84,true);
        Expect(feet.x<start.x-5 && Mathf.Abs(walkSpeed-5.7f)<.02f && Mathf.Abs(walker.Gait-2)<.02f && course==loaded,"jog + blend");
        Shot("run");
        float follow=yaw;
        yaw+=67;
        MoveWalk(Vector2.zero,0);
        Place();
        Shot("profile");
        yaw=follow;
        Expect(details.CarsOnRoad==110 && details.LeadCar!=car && worldSeconds>frozen,"traffic + clock advance");
        yaw+=130;
        yield return Advance(16);
        Expect(pace.Jogging,"jog persists after braking");
        TapShift();
        Expect(!pace.Jogging,"second Shift tap returns to walk");
        Shot("turn");
        // Keep the gait sample fixed, but let both physics and late IK run
        // as the camera orbits behind, beside and in front of the model.
        IEnumerator CheckGaze()
        {
            var model=walker.Model;
            var head=model.HeadBone.transform;
            var face=model.FaceDrivenKeyTarget;
            float aim=0,turn=0,drift=0,eyes=0;
            V first=V.zero;
            float savedYaw=yaw;
            foreach(float offset in new[]{0f,90f,180f,-90f})
            {
                yaw=heading+offset;
                MoveWalk(Vector2.zero,0);
                Place();
                yield return new WaitForFixedUpdate();
                yield return new WaitForEndOfFrame();
                V target=model.TrackTarget.position;
                V gaze=target-head.position-head.up*model.EyeHeight;
                aim=Mathf.Max(aim,V.Angle(gaze,model.transform.forward));
                turn=Mathf.Max(turn,V.Angle(head.forward,model.transform.forward));
                if(offset==0) first=head.forward;
                drift=Mathf.Max(drift,V.Angle(head.forward,first));
                var expected=face.GetEyeTrackRotation(target);
                eyes=Mathf.Max(eyes,Vector2.Distance(expected,new Vector2(face.LeftEyeXrange.weight,face.LeftEyeYrange.weight)));
                eyes=Mathf.Max(eyes,Vector2.Distance(expected,new Vector2(face.RightEyeXrange.weight,-face.RightEyeYrange.weight)));
            }
            Expect(aim<1 && turn<15 && drift<1 && eyes<.01f,
                $"forward gaze {model.name} heading={heading:F0} aim={aim:F2} head={turn:F2} drift={drift:F2} eyes={eyes:F3}");
            yaw=savedYaw;
            Place();
        }
        yield return CheckGaze();
        yield return Advance(15,true);
        yield return Advance(16);
        yield return CheckGaze();
        Travel(0);
        ToggleRace();
        Expect(pace.Gear==1,"race always re-enters in first gear");
        yield return Advance(15,true);
        Expect(walkSpeed>2 && walkSpeed<5 && torsoLean>0 && walker.Model.GetHumanBones().Any(t=>t.name=="Spine"),"gradual push-off");
        yield return Advance(105,true);
        float Kmh(V from,int ticks)=>V.Distance(from,feet)*60/ticks*3.6f;
        var from=feet;
        yield return Advance(30,true);
        Expect(Mathf.Abs(Kmh(from,30)-45)<.15f && Mathf.Abs(walker.Gait-3)<.01f,$"run {Kmh(from,30):F2} km/h");
        if(captureSpeedometer) Expect(speedometer.Tenths==450,"speedometer 45");
        Shot("race");
        for(int gear=2;gear<=4;gear++)
        {
            TapShift();
            yield return Advance(90,true);
            Expect(pace.Gear==gear && Mathf.Abs(walkSpeed*3.6f-(45+7*(gear-1)))<.1f &&
                (!captureSpeedometer || speedometer.Gear==gear),$"gear {gear} at {walkSpeed*3.6f:F2} km/h");
        }
        from=feet;
        yield return Advance(30,true);
        Expect(Mathf.Abs(Kmh(from,30)-66)<.15f && walker.Gait>3.99f && cam.fieldOfView>walkFov+4 &&
            radius>walkRadius+.35f,$"sprint {Kmh(from,30):F2} km/h FOV={cam.fieldOfView:F1}");
        Shot("sprint");
        if(captureSpeedometer)
        {
            // Render the nine combinations without moving the camera or the runner.
            Expect(speedometer.Tenths==660,"speedometer 66");
            for(int i=0;i<3;i++)
            {
                for(int j=0;j<3;j++)
                {
                    UpdateSpeedometer();
                    Canvas.ForceUpdateCanvases();
                    Shot($"speed-{i}-{j}");
                    speedometer.Cycle(true);
                }
                speedometer.Cycle(false);
            }
            UpdateSpeedometer();
            Expect(!speedometer.Visible,"speedometer disabled");
            speedometer.Cycle(false);
            UpdateSpeedometer();
        }
        yield return CheckGaze();
        yaw=heading+90;
        MoveWalk(Vector2.zero,0);
        Place();
        yield return new WaitForEndOfFrame();
        Shot("sprint-side");
        var oldHeading=heading;
        yield return Advance(9,true);
        float turn=Mathf.DeltaAngle(oldHeading,heading);
        Expect(turn>3 && turn<25 && turnBank>2 && walkSpeed<18.3f,$"turn={turn:F2} bank={turnBank:F2}");
        Shot("bend");
        from=feet;
        yield return Advance(7);
        Expect(walkSpeed>0 && torsoLean<0,"braking");
        yield return Advance(50);
        Expect(walkSpeed<.01f && walker.Gait<.01f && V.Distance(from,feet)<6 && cam.fieldOfView==walkFov,"settle after sprint");
        Travel(0);
        heading=yaw=0;
        for(int i=0;i<30;i++) MoveWalk(Vector2.up,.09f);
        Expect(feet.z>114 && feet.z<115.72f && walkSpeed<.05f && walker.Gait<.05f,$"blocked sprint {feet.z:F2} speed={walkSpeed:F2}");
        if(captureSpeedometer) Expect(speedometer.Tenths==0,"speedometer blocked");
        Travel(1);
        Expect(pace.Gear==4 && walkSpeed==0 && walker.Gait==0 && cam.fieldOfView==walkFov,"travel resets momentum and keeps pace");
        ChangeTime(2);
        yield return new WaitForSecondsRealtime(1.7f);
        yield return Advance(120,true);
        Expect(Mathf.Abs(walkSpeed*3.6f-45)<.1f,"standing fourth gear still ramps via 45");
        yield return Advance(270,true);
        Shot("dirt");
        ToggleRace();
        yield return Advance(60,true);
        Expect(!racing && walkSpeed>9 && walkSpeed<11 && torsoLean<0,"smooth slowdown on leaving top gear");
        yield return Advance(62,true);
        Expect(!racing && Mathf.Abs(walkSpeed-SapporoWalker.Walk)<.02f && cam.fieldOfView==walkFov,"race to walk without travel");
        Travel(2);
        ChangeTime(1);
        yield return new WaitForSecondsRealtime(1.7f);
        yield return Advance(18,true);
        Shot("infield");
        Travel(3);
        yaw=-20;
        SwitchTo(selected,2);
        yield return new WaitForSecondsRealtime(1.4f);
        yield return Advance(18);
        Shot("plaza-rain");
        SwitchTo(selected,0);
        yield return new WaitForSecondsRealtime(1.4f);
        yield return Advance(12);
        Shot("plaza-drying");
        Expect(residualWater>.2f && residualWater<1 && Shader.GetGlobalVector(ClimateId).y==0,"drying after rain");
        if(details.LightPass!=null && !details.LightPass.Failed)
        {
            TogglePhoto();
            yield return new WaitForSecondsRealtime(.5f);
            yield return Advance(3);
            frozen=worldSeconds;
            car=details.LeadCar;
            var drift=Shader.GetGlobalVector(DriftId);
            yield return Advance(9);
            Expect(photoActive && frozen==worldSeconds && car==details.LeadCar && drift==Shader.GetGlobalVector(DriftId),"photo holds weather, cars, wind");
            if(captureSpeedometer) Expect(!speedometer.Visible,"photo hides speedometer");
            TogglePhoto();
        }
        V location=feet;
        ToggleRace();
        var previous=walker.Model;
        var ui=UmaViewerUI.Instance;
        var option=ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true).First(x=>x.Id=="1002");
        option.Button.onClick.Invoke();
        yield return null;
        ui.CostumeList.content.GetChild(0).GetComponent<UmaUIContainer>().Button.onClick.Invoke();
        yield return null;
        Expect(walking && AttachWalker() && racing && walker.CanRace && walker.Model!=previous && course==loaded && feet==location,"change character in place");
        if(walker==null) { Application.Quit(3); yield break; }
        yield return Advance(15);
        Shot("plaza");
        yield return CheckGaze();
        option=ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true).First(x=>x.Id=="1003");
        option.Button.onClick.Invoke();
        yield return null;
        ui.CostumeList.content.GetChild(0).GetComponent<UmaUIContainer>().Button.onClick.Invoke();
        yield return null;
        Expect(AttachWalker() && racing && walker.RunningType==3 && feet==location,"switch to running type 3");
        if(walker==null) { Application.Quit(3); yield break; }
        Travel(0);
        TapShift(); TapShift(); TapShift();
        yield return Advance(390,true);
        Expect(Mathf.Abs(walkSpeed*3.6f-66)<.15f && walker.Gait>3.99f,"type 3 sprint");
        bool widened=cam.fieldOfView>walkFov;
        ReleaseWalkPointer();
        ToggleWalk();
        Expect(!walkCursorFree && !shiftPending && !pace.Jogging && !racing && !UsesWalkEscape,"exit clears walk input");
        var restored=UmaViewerBuilder.Instance.CurrentUMAContainer;
        if(captureSpeedometer) Expect(!speedometer.Visible,"exit hides speedometer");
        Expect(widened && !walking && !racing && cam.fieldOfView==walkFov && walker==null && surface==null && cam.transform.position==saved &&
            restored && restored.UmaAnimator.runtimeAnimatorController && restored.transform.position.sqrMagnitude<.01f,"restore camera + model");
        bool tracking=restored.EnableEyeTracking;
        restored.SetEyeTracking(false);
        var previewTarget=restored.TrackTarget.localPosition;
        var previewFace=restored.FaceDrivenKeyTarget;
        var previewEyes=new Vector4(previewFace.LeftEyeXrange.weight,previewFace.LeftEyeYrange.weight,
            previewFace.RightEyeXrange.weight,previewFace.RightEyeYrange.weight);
        ToggleWalk();
        yield return CheckGaze();
        ToggleWalk();
        Expect(!restored.EnableEyeTracking && restored.TrackTarget.localPosition==previewTarget &&
            previewEyes==new Vector4(previewFace.LeftEyeXrange.weight,previewFace.LeftEyeYrange.weight,
                previewFace.RightEyeXrange.weight,previewFace.RightEyeYrange.weight),"restore manual gaze");
        restored.SetEyeTracking(tracking);
        RoadView();
        ChangeTime(3);
        yield return new WaitForSecondsRealtime(1.7f);
        yield return Advance(16);
        Shot("ring-night");
        ToggleWalk();
        ToggleDetails();
        Expect(!walking && surface==null && !worldReady && Shader.GetGlobalVector(WindId)==Vector4.zero &&
            details.CarsOnRoad==0,"stock restore");
        ToggleDetails();
        Expect(details.CarsOnRoad>0 && course==loaded,"reactivate");
        ExitCourse();
        Expect(!course && !worldReady && Shader.GetGlobalVector(DriftId)==Vector4.zero,"cleanup");
        Debug.Log("[ExploreCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }
}
