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

    // Optional batches exercise each installed body, its actual mixer and
    // ground displacement. Limit the range to bound Unity's bundle cache.
    IEnumerator CheckRunners(int first,int last)
    {
        var main=UmaViewerMain.Instance;
        var builder=UmaViewerBuilder.Instance;
        int tested=0,failed=0,skipped=0;
        bool Installed(string path)=>main.AbList.TryGetValue(path,out var entry) && File.Exists(entry.ReadPath);
        foreach(var c in main.Characters.Where(c=>c.Id>=first && c.Id<=last).OrderBy(c=>c.Id))
        {
            var data=UmaDatabaseController.ReadCharaData(c);
            string body=$"bdy{c.Id}_00";
            string outfit=Installed(UmaDatabaseController.BodyPath+body+"/pfb_"+body)?"00":"0002_00_00";
            if(!Installed(UmaDatabaseController.HeadPath+$"chr{c.Id}_00/pfb_chr{c.Id}_00") ||
               (outfit!="00" && !Installed(UmaDatabaseController.BodyPath+
                $"bdy0002_00/pfb_bdy0002_00_00_{data["height"]}_{data["shape"]}_{data["bust"]}")))
            {
                Debug.Log($"[RunnerCheck] SKIP {c.Id} no local body/head");
                skipped++;
                continue;
            }
            builder.UnloadUma();
            yield return builder.LoadUma(c,outfit,false);
            bool ok=AttachWalker() && walker.CanRace && walker.RunningType==System.Convert.ToInt32(data["race_running_type"]);
            if(ok)
            {
                Travel(0);
                if(racing) ToggleRace();
                ToggleRace();
                var p=walker.Profile;
                bool real=c.Id<2000 || c.Id==2004 || (c.Id>=9046 && c.Id<=9048);
                ok=p.id==(real?c.Id:0) && p==pace.Profile;
                for(int gear=1;gear<=4;gear++)
                {
                    if(gear>1) pace.Shift(walkSpeed);
                    for(int f=0;f<(gear==1?60:45);f++) MoveWalk(Vector2.up,1f/30);
                    ok&=Mathf.Abs(walkSpeed*3.6f-p.GearKmh(gear))<.1f;
                    ok&=Mathf.Abs(walker.Gait-(3f+(gear-1)/3f))<.01f;
                }
                ok&=cam.fieldOfView>walkFov+4;
            }
            tested++;
            if(!ok) failed++;
            Debug.Log($"[RunnerCheck] {(ok?"PASS":"FAIL")} {c.Id} outfit={outfit} type={walker?.RunningType} actual={walkSpeed*3.6f:F2} target={pace.Profile.kmh:F2}");
            yield return null;
        }
        Debug.Log($"[RunnerCheck] tested={tested} skipped={skipped} failed={failed}");
        ExitCourse();
        Application.Quit(failed==0 && tested>0?0:3);
    }

    // Run the same look -> mouse -> locomotion sequence as NavigateWalk.
    void CheckWalkFollow(int fps,System.Action<bool,string> expect)
    {
        float dt=1f/fps;
        void Frame(Vector2 keys,float dx=0,float dy=0,bool held=false,float scroll=0)
        {
            UpdateWalkLook(held,keys,dt);
            OrbitWalk(new Vector2(dx,dy),scroll);
            MoveWalk(keys,dt);
        }
        void Run(Vector2 keys,float seconds)
        {
            for(int n=0;n<Mathf.RoundToInt(seconds*fps);n++) Frame(keys);
        }
        var w=Vector2.up;
        var right=w+Vector2.right;
        // The wheel changes framing only, even when holding a turn at speed.
        Travel(0);
        Run(w,7);
        Run(right,.1f);
        float wheelEntry=heading;
        Frame(right,scroll:2);
        float close=walkRadius;
        Run(right,.25f);
        bool steering=walkFollowing && heading-wheelEntry>5 && close<WalkHomeRadius;
        Run(w,1.6f);
        expect(steering && walkFollowing && walkRadius==close,
            $"wheel keeps steering and delays zoom return {fps}fps");
        // Turn back down the straight to keep the longer blend clear of the rail.
        Run(w+Vector2.left,.36f);
        Run(w,3f);
        expect(walkRadius==WalkHomeRadius && pitch==WalkHomePitch && radius>walkRadius+.35f &&
            cam.fieldOfView>walkFov+4 && pace.Gear==4,
            $"framing preserves sprint pullback {fps}fps distance={radius:F2}");

        // Check actual displacement, including the first frame after releasing
        // the steering key. A camera that merely looks right can mask a swerve.
        foreach(float side in new[]{-1f,1f})
        {
            Travel(0);
            Run(w,7);
            float entry=heading;
            Run(new Vector2(side,1),1);
            float exit=heading,turn=side*Mathf.DeltaAngle(entry,exit);
            float lag=side*Mathf.DeltaAngle(yaw,exit);
            var atExit=feet;
            Run(w,.6f);
            Place();
            var line=Quaternion.Euler(0,exit,0)*V.forward;
            float error=Mathf.Abs(Mathf.DeltaAngle(exit,cam.transform.eulerAngles.y));
            expect(walkFollowing && pace.Gear==4 && turn>18 && turn<29 && lag>0 && lag<4.5f &&
                Mathf.Abs(Mathf.DeltaAngle(exit,heading))<.01f && error<.05f &&
                V.Dot((feet-atExit).normalized,line)>.9999f && walkSpeed>17,
                $"follow bend {fps}fps side={side} turn={turn:F2} lag={lag:F2} exit={exit:F2} heading={heading:F2} cameraError={error:F3}");
            Frame(w,side*3);
            Run(w,.6f);
            expect(!walkFollowing && side*Mathf.DeltaAngle(exit,heading)>3,
                $"mouse takes over after follow {fps}fps side={side}");

            // Keep the same steering key down across W key-up. Treating it
            // as a fresh 90-degree error used to halve the speed in .4 s.
            Travel(0);
            Run(w,7);
            Run(new Vector2(side,1),.4f);
            float speed=walkSpeed,begin=heading,slowest=speed;
            for(int n=0;n<Mathf.RoundToInt(.4f*fps);n++)
            {
                Frame(new Vector2(side,0));
                slowest=Mathf.Min(slowest,walkSpeed);
            }
            float continued=side*Mathf.DeltaAngle(begin,heading);
            expect(slowest>speed-.1f && continued>9 && continued<13 && side*Mathf.DeltaAngle(yaw,heading)>0,
                $"W release keeps bend {fps}fps side={side} turn={continued:F2} minKmh={slowest*3.6f:F2}");
        }

        // A jog fits a half-turn between the two turf rails. The unwrapped
        // heading crosses -180 while the camera must keep turning left.
        Travel(0);
        ToggleRace();
        Run(w,2.5f);
        float start=heading;
        bool smooth=true;
        for(int i=0;i<Mathf.RoundToInt(2.3f*fps);i++)
        {
            float last=yaw;
            Frame(w+Vector2.left);
            float change=Mathf.DeltaAngle(last,yaw);
            smooth&=change<=.001f && change>=-90f*dt;
        }
        float finish=heading;
        Run(w,.65f);
        expect(smooth && start-finish>170 && start-finish<195 && heading==finish &&
            Mathf.Abs(Mathf.DeltaAngle(yaw,finish))<.05f && Mathf.Abs(walkSpeed-SapporoWalker.Jog)<.015f,
            $"follow half-turn {fps}fps angle={start-finish:F2} exit={finish:F2} heading={heading:F2} yaw={yaw:F2}");

        // Hold only A/D for more than a lap at a jog. Check every frame so
        // neither a 90-degree cutoff nor a pause at the yaw wrap can pass.
        foreach(float side in new[]{-1f,1f})
        {
            Travel(0);
            Run(w,2.5f);
            float entry=heading;
            bool continuous=true;
            var key=new Vector2(side,0);
            for(int n=0;n<5*fps;n++)
            {
                float body=heading,priorYaw=yaw;
                Frame(key);
                float turn=side*(heading-body);
                continuous&=turn>40*dt && turn<90*dt && side*(yaw-priorYaw)>0 &&
                    Mathf.Abs(heading-yaw)<12 && Mathf.Abs(walkSpeed-SapporoWalker.Jog)<.04f;
            }
            float exit=heading,total=side*(exit-entry);
            var point=feet;
            Run(Vector2.zero,.7f);
            var line=Quaternion.Euler(0,exit,0)*V.forward;
            expect(continuous && total>400 && total<430 && heading==exit && Mathf.Abs(exit-yaw)<.05f &&
                V.Dot((feet-point).normalized,line)>.999f,
                $"continuous side key {fps}fps side={side} turn={total:F2} exitDrift={heading-exit:F3} lag={exit-yaw:F3}");
        }

        WalkShift(true,false,false);
        WalkShift(false,true,false);
        // Test both directions, including the longest zoom return. Verify the
        // final rendered orbit as well as the base values used by collision.
        foreach(float sign in new[]{-1f,1f})
        {
            Travel(0);
            Run(w,2.3f);
            Frame(w,dy:sign>0?-12:6,scroll:sign*9);
            float tilted=pitch,adjusted=walkRadius;
            Run(w,1.9f);
            bool delayed=pitch==tilted && walkRadius==adjusted && !walkFollowing;
            bool gradual=true;
            float afterOne=0,afterTwo=0;
            for(int i=0;i<fps*3.3f;i++)
            {
                float p=pitch,z=walkRadius;
                Frame(w);
                float moved=(pitch-tilted)/(WalkHomePitch-tilted);
                float zoomed=(walkRadius-adjusted)/(WalkHomeRadius-adjusted);
                gradual&=sign*(p-pitch)>=-.0001f && Mathf.Abs(p-pitch)<=15f*dt &&
                    sign*(walkRadius-z)>=-.0001f && Mathf.Abs(walkRadius-z)<=3f*dt &&
                    Mathf.Abs(moved-zoomed)<.001f;
                if(i+1==Mathf.RoundToInt(1.1f*fps)) afterOne=moved;
                if(i+1==Mathf.RoundToInt(2.1f*fps)) afterTwo=moved;
            }
            Place();
            float angle=cam.transform.eulerAngles.x,dist=V.Distance(cam.transform.position,focus);
            expect(afterOne>.23f && afterOne<.30f && afterTwo>.71f && afterTwo<.78f,
                $"three second recenter {fps}fps progress={afterOne:F3}/{afterTwo:F3}");
            expect(delayed && gradual && walkFollowing && pitch==WalkHomePitch && walkRadius==WalkHomeRadius &&
                Mathf.Abs(angle-18)<.01f && Mathf.Abs(dist-4.15f)<.01f && Mathf.Abs(heading-yaw)<.01f,
                $"framing returns {fps}fps pitch={tilted:F2}->{angle:F2} distance={adjusted:F2}->{dist:F2}");
        }
        Travel(0);
        Frame(w,dy:-8,scroll:3);
        Run(w,2.25f);
        float partialPitch=pitch;
        Frame(w,scroll:-1);
        float newZoom=walkRadius;
        Run(w,1.8f);
        expect(partialPitch>WalkHomePitch && partialPitch<WalkHomePitch+19.2f && pitch==partialPitch &&
            walkRadius==newZoom && walkFollowing,$"wheel interrupts framing {fps}fps");
        Run(w,.5f);
        Frame(w,dy:1);
        float manualPitch=pitch,manualRadius=walkRadius;
        Run(w,1.8f);
        Run(Vector2.zero,1);
        expect(!walkFollowing && pitch==manualPitch && walkRadius==manualRadius && walkSpeed==0,
            $"mouse interrupts framing and coast cannot start it {fps}fps");
        for(int n=0;n<3*fps;n++) Frame(w,held:true);
        expect(pitch==manualPitch && walkRadius==manualRadius && !walkFollowing,$"C holds framing {fps}fps");
        Run(w,5.2f);
        expect(pitch==WalkHomePitch && walkRadius==WalkHomeRadius && walkFollowing,$"framing after C {fps}fps");
        Travel(0);
        Run(w,1.4f);
        Frame(w,0,-1);
        float savedPitch=pitch,savedYaw=yaw;
        Run(w,1.6f);
        Run(right,.25f);
        expect(!walkFollowing && yaw==savedYaw && pitch==savedPitch && Mathf.DeltaAngle(savedYaw,heading)>20,
            $"mouse restarts follow delay {fps}fps");
        Run(right,.8f);
        Frame(right,scroll:1);
        float bearing=heading,zoom=walkRadius,interruptedPitch=pitch;
        Run(w,.7f);
        float yawGap=Mathf.Abs(Mathf.DeltaAngle(yaw,bearing));
        expect(walkFollowing && Mathf.DeltaAngle(savedYaw,bearing)>90 && heading==bearing &&
            yawGap>20 && yawGap<36 && pitch==interruptedPitch && zoom<WalkHomeRadius && walkRadius==zoom,
            $"continuous walk turn and zoom {fps}fps turn={Mathf.DeltaAngle(savedYaw,bearing):F2} yawGap={yawGap:F2}");
        Run(w,2.4f);
        expect(Mathf.Abs(Mathf.DeltaAngle(yaw,bearing))<.05f && heading==bearing,
            $"yaw recenters after manual diagonal {fps}fps");
        Run(Vector2.left,1.6f);
        float handover=heading;
        Frame(Vector2.left,0,1);
        Run(Vector2.left,1.6f);
        expect(!walkFollowing && Mathf.Abs(heading-handover)<.05f,
            $"mouse handover with held A {fps}fps");
        Run(Vector2.left,.6f);
        float resumed=heading;
        Run(w,3.25f);
        expect(walkFollowing && bearing-handover>165 && handover-resumed>15 && handover-resumed<28 &&
            heading==resumed && Mathf.Abs(Mathf.DeltaAngle(heading,yaw))<.1f,
            $"held A resumes after mouse {fps}fps initial={bearing-handover:F2} resumed={handover-resumed:F2}");
        bearing=heading;
        Run(Vector2.down,1.8f);
        Run(w,.5f);
        expect(walkFollowing && Mathf.Abs(Mathf.DeltaAngle(bearing+180,heading))<.05f &&
            Mathf.Abs(Mathf.DeltaAngle(heading,yaw))<.05f,$"held S turns once {fps}fps");
        Run(Vector2.down,1.8f);
        foreach(float side in new[]{-1f,1f})
        {
            float entry=heading,viewStart=yaw;
            Run(new Vector2(side,-1),.3f);
            float exit=heading,viewTurn=side*Mathf.DeltaAngle(viewStart,yaw);
            var point=feet;
            Run(Vector2.down,.55f);
            float turn=side*Mathf.DeltaAngle(entry,exit);
            var line=Quaternion.Euler(0,exit,0)*V.forward;
            expect(turn>25 && turn<41 && viewTurn>10 && Mathf.Abs(Mathf.DeltaAngle(exit,heading))<.05f &&
                Mathf.Abs(Mathf.DeltaAngle(exit,yaw))<.1f && V.Dot((feet-point).normalized,line)>.999f,
                $"S steer and release {fps}fps side={side} turn={turn:F2} camera={viewTurn:F2}");
        }
        float SwitchToBack(bool gap)
        {
            Travel(0);
            Run(w,2.3f);
            Run(Vector2.right,1.4f);
            float before=heading;
            if(gap) Frame(Vector2.zero);
            Run(Vector2.down,1.6f);
            return Mathf.Abs(Mathf.DeltaAngle(before,heading));
        }
        float direct=SwitchToBack(false),withGap=SwitchToBack(true);
        expect(Mathf.Abs(direct-180)<.1f && Mathf.Abs(withGap-direct)<.1f,
            $"D to S with or without gap {fps}fps direct={direct:F2} gap={withGap:F2}");
        Run(Vector2.zero,.6f);
        float stopped=yaw;
        Run(Vector2.left,.3f);
        expect(walkFollowing && Mathf.DeltaAngle(stopped,yaw)<-10 && Mathf.Abs(Mathf.DeltaAngle(yaw,heading))<16,
            $"follow on restart {fps}fps yawDelta={Mathf.DeltaAngle(stopped,yaw):F2}");
        // An actual mouse movement still buys a full manual interval. Never
        // start a new orbit if that interval expires during a hands-off coast.
        Frame(w,0,1);
        Run(w,1.8f);
        Run(Vector2.left,.13f);
        float coastView=yaw;
        Run(Vector2.zero,.45f);
        expect(!walkFollowing && yaw==coastView && walkSpeed==0,
            $"no delayed camera orbit on coast {fps}fps");
        Run(w,1.2f);
        Frame(w,45,0,true);
        float locked=yaw+lookOffset.x;
        for(int i=0;i<3*fps;i++) Frame(w,held:true);
        expect(!walkFollowing && Mathf.Abs(Mathf.DeltaAngle(locked,yaw+lookOffset.x))<.05f,
            $"C blocks automatic follow {fps}fps");
        Run(w,2.2f);
        Run(right,.2f);
        bearing=heading;
        Frame(w,0,1);
        Run(w,.5f);
        expect(!walkFollowing && Mathf.Abs(Mathf.DeltaAngle(heading,bearing))<.01f,
            $"pitch takeover preserves exit direction {fps}fps");
        Run(w,2);
        ReleaseWalkPointer();
        expect(!walkFollowing && walkMouseIdle==0 && followVelocity==0,
            $"pointer release clears follow {fps}fps");
        UpdateWalkCapture(false,false,true);
        Travel(0);
        Frame(Vector2.zero,40,-5,scroll:2);
        float view=yaw,parkPitch=pitch,parkZoom=walkRadius;
        Run(Vector2.zero,3);
        expect(!walkFollowing && yaw==view && heading!=view && pitch==parkPitch && walkRadius==parkZoom,
            $"no follow at rest {fps}fps");
        Run(w,.6f);
        expect(Mathf.Abs(Mathf.DeltaAngle(view,heading))<.05f,$"stationary orbit sets next start {fps}fps");
    }

    // -1 is standing, 0 walking, 1 jogging, 2..5 the four race gears.
    Vector2 ApproachJump(int mode,int fps)
    {
        pace=default;
        pace.SetRunner(walker.Profile,0);
        Travel(0);
        if(mode==1) pace.Shift(0);
        if(mode>=2)
        {
            pace.ToggleMode(0);
            for(int g=2;g<mode;g++) pace.Shift(0);
        }
        var keys=mode<0?Vector2.zero:Vector2.up;
        int seconds=mode<0?4:mode<=1?2:7;
        for(int i=0;i<fps*seconds;i++) MoveWalk(keys,1f/fps);
        return keys;
    }

    void CheckJumpSupport(int fps,System.Action<bool,string> expect)
    {
        var bones=walker.Model.GetHumanBones();
        Transform Bone(string name)=>bones.Find(b=>b && b.name==name);
        var left=Bone("Toe_L"); var right=Bone("Toe_R");
        var heel=Bone("Ankle_L"); var otherHeel=Bone("Ankle_R"); var hip=Bone("Thigh_L");
        float scale=walker.Model.BodyScale;
        float Toe()=>Mathf.Min(left.position.y,right.position.y)-feet.y;
        float dt=1f/fps;
        var keys=ApproachJump(-1,fps);
        var foot=left.position;
        var other=right.position;
        float standing=hip.position.y;
        TryWalkJump();
        float low=standing,drift=0,flat=0,otherFlat=0;
        bool locked=!TryWalkJump();
        for(int i=0;i<fps && walker.Jump.UntilTakeoff>0;i++)
        {
            MoveWalk(keys,Mathf.Min(dt,walker.Jump.UntilTakeoff));
            low=Mathf.Min(low,hip.position.y);
            if(walker.Jump.Bend>.85f && walker.Jump.Drive<.32f)
            {
                flat=heel.position.y-left.position.y;
                otherFlat=otherHeel.position.y-right.position.y;
            }
            drift=Mathf.Max(drift,V.Distance(foot,left.position),V.Distance(other,right.position));
        }
        float heelRise=heel.position.y-left.position.y-flat;
        float otherRise=otherHeel.position.y-right.position.y-otherFlat;
        expect(locked && standing-low>.135f*scale && hip.position.y-low>.16f*scale &&
            drift<.022f*scale && flat>0 && otherFlat>0 && Mathf.Min(heelRise,otherRise)>-.004f &&
            Mathf.Max(heelRise,otherRise)>.018f*scale,
            $"jump support {fps}fps dip={standing-low:F3} drift={drift:F3} heels={heelRise:F3}/{otherRise:F3}");
        void FinishFlight()
        {
            float duration=walker.Jump.Duration;
            for(float t=0;t<duration-.000001f;)
            {
                float step=Mathf.Min(dt,duration-t);
                MoveWalk(keys,step);
                t+=step;
            }
        }
        FinishFlight();
        float hit=hip.position.y,min=hit,minToe=Toe();
        for(int i=0;i<fps && walker.Jump.Active;i++)
        {
            MoveWalk(keys,dt);
            min=Mathf.Min(min,hip.position.y);
            minToe=Mathf.Min(minToe,Toe());
        }
        expect(hit-min>.15f*scale && minToe>.021f*scale && minToe<.07f*scale &&
            hip.position.y-min>.13f*scale,
            $"jump catch {fps}fps compression={hit-min:F3} shoe={minToe:F3}");
        if(fps!=60) return;
        // Enter at quarter-stride intervals so each foot takes a turn.
        foreach(int mode in new[]{0,1,5})
        {
            float lowest=1,highest=0;
            bool valid=true;
            for(int n=0;n<4;n++)
            {
                keys=ApproachJump(mode,fps);
                for(int i=0;i<n*(mode==0?15:mode==1?10:8);i++) MoveWalk(keys,dt);
                valid&=TryWalkJump();
                for(int i=0;i<fps && walker.Jump.UntilTakeoff>0;i++)
                {
                    MoveWalk(keys,Mathf.Min(dt,walker.Jump.UntilTakeoff));
                    lowest=Mathf.Min(lowest,Toe());
                }
                valid&=walker.Jump.Airborne;
                highest=Mathf.Max(highest,Toe());
                FinishFlight();
                highest=Mathf.Max(highest,Toe());
                for(int i=0;i<fps && walker.Jump.Active;i++)
                {
                    MoveWalk(keys,dt);
                    if(walker.Jump.Active) lowest=Mathf.Min(lowest,Toe());
                }
                valid&=!walker.Jump.Active;
            }
            expect(valid && lowest>.018f*scale && highest<.09f*scale,
                $"jump strides {mode} samples=4 min={lowest:F3} contact={highest:F3}");
        }
    }

    // Sample both sides of toe-off and touchdown without frame rounding.
    void CheckJumpVelocity(float speed,System.Action<bool,string> expect)
    {
        var state=new SapporoWalker.JumpState();
        state.Begin(speed);
        const float dt=.001f;
        float scale=walker.Model.BodyScale;
        float Velocity()
        {
            float from=state.Offset(scale);
            state.Step(dt,speed);
            return (state.Offset(scale)-from)/dt;
        }
        state.Step(state.UntilTakeoff-dt,speed);
        float push=Velocity(),up=Velocity();
        state.Step(state.Duration-dt*2,speed);
        float down=Velocity(),catching=Velocity();
        expect(push>3 && down< -3 && Mathf.Abs(push-up)<.10f && Mathf.Abs(down-catching)<.10f,
            $"jump seams {speed:F2}m/s lift={push:F3}/{up:F3} hit={down:F3}/{catching:F3}");
    }

    void CheckJumpMotion(System.Action<bool,string> expect)
    {
        const float dt=1f/60;
        var bones=walker.Model.GetHumanBones();
        Transform Bone(string name)=>bones.Find(b=>b && b.name==name);
        var left=Bone("Wrist_L"); var right=Bone("Wrist_R");
        var armL=Bone("Arm_L"); var armR=Bone("Arm_R");
        var kneeL=Bone("Knee_L"); var kneeR=Bone("Knee_R");
        var toeL=Bone("Toe_L"); var toeR=Bone("Toe_R");
        float scale=walker.Model.BodyScale;
        V Forward()=>Quaternion.Euler(0,heading,0)*V.forward;
        foreach(int mode in new[]{-1,1,2,3,4,5})
        {
            var keys=ApproachJump(mode,60);
            bool valid=true;
            float reach=0,spread=1,advance=0,backtrack=0,plant=0;
            // Vary the entry point. Starting close to contact used to
            // rewind the clip or snap the supporting toe forward.
            int samples=mode<0?1:12;
            for(int n=0;n<samples;n++)
            {
                if(n>0 && n%4==0) keys=ApproachJump(mode,60);
                if(mode>0)
                {
                    float target=n/(float)samples+.01f;
                    int i=0;
                    while(i++<48 && Mathf.Repeat(walker.StridePhase-target,1)>.035f) MoveWalk(keys,dt);
                    valid&=i<=48;
                }
                valid&=TryWalkJump();
                bool crossed=false;
                for(int i=0;i<75 && walker.Jump.Active;i++)
                {
                    float previous=walker.StridePhase;
                    var f=Forward();
                    float toe=V.Dot(toeL.position-feet,f),other=V.Dot(toeR.position-feet,f);
                    MoveWalk(keys,dt);
                    float step=Mathf.DeltaAngle(360*previous,360*walker.StridePhase)/360;
                    advance=Mathf.Max(advance,step);
                    backtrack=Mathf.Min(backtrack,step);
                    f=Forward();
                    if(mode<0)
                    {
                        float together=.5f*V.Dot(left.position-armL.position+right.position-armR.position,f);
                        reach=Mathf.Max(reach,Mathf.Abs(together)/scale);
                    }
                    else if(walker.Jump.UntilTakeoff>0)
                    {
                        if(toeL.position.y-feet.y<.11f*scale) plant=Mathf.Max(plant,(V.Dot(toeL.position-feet,f)-toe)/scale);
                        if(toeR.position.y-feet.y<.11f*scale) plant=Mathf.Max(plant,(V.Dot(toeR.position-feet,f)-other)/scale);
                    }
                    else if(walker.Jump.Airborne && !crossed && walker.Jump.Progress>=.5f)
                    {
                        float hands=V.Dot(left.position-right.position,f)/scale;
                        float knees=V.Dot(kneeL.position-kneeR.position,f)/scale;
                        valid&=hands*knees<0;
                        spread=Mathf.Min(spread,Mathf.Abs(hands),Mathf.Abs(knees));
                        crossed=true;
                    }
                }
                valid&=!walker.Jump.Active && (mode<0 || crossed);
            }
            if(mode<0) expect(valid && reach<.23f,$"jump resting arms reach={reach:F3}");
            else expect(valid && spread>.20f && backtrack>-.0001f && advance<.09f && plant<.13f,
                $"jump motion {mode} x{samples} opposition={spread:F3} phase={backtrack:F4}..{advance:F4} plant={plant:F3}");
        }
    }

    void CheckBlockedSteps(int fps,System.Action<bool,string> expect)
    {
        float dt=1f/fps;
        var bones=walker.Model.GetHumanBones();
        var left=bones.Find(b=>b && b.name=="Toe_L");
        var right=bones.Find(b=>b && b.name=="Toe_R");
        foreach(int mode in new[]{0,1,2,3,4,5})
        {
            var keys=ApproachJump(mode,fps);
            heading=yaw=0;
            bool ok=surface.Snap(new V(68,0,114.95f),out feet);
            int contact=-1;
            float settled=-1,rate=0;
            for(int i=0;i<fps*1.3f;i++)
            {
                float weight=walker.FastRunWeight,phase=walker.StridePhase,prior=walker.Gait;
                MoveWalk(keys,dt);
                // Crossing into contact must never snap the clip or stall a step.
                float tick=Mathf.DeltaAngle(phase*360,walker.StridePhase*360)/360;
                ok&=Mathf.Abs(walker.FastRunWeight-weight)<=dt*6 && tick>dt*.4f && tick<dt*3;
                if(contact<0 && walkSpeed==0) contact=i;
                if(contact<0) continue;
                ok&=walkSpeed==0;
                rate=tick*fps;
                float elapsed=(i-contact+1)*dt;
                if(mode==5)
                {
                    ok&=walker.Gait<=prior+.001f;
                    if(elapsed>.40f && elapsed<.55f) ok&=walker.Gait>2.5f && walker.Gait<3.4f;
                }
                if(settled<0 && walker.Gait<=2.001f && walker.FastRunWeight<.001f) settled=elapsed;
            }
            float poseKmh=rate*walker.JogMetres*3.6f;
            if(mode>0)
                expect(settled>0 && settled<=1.06f && (mode!=5 || settled>=.90f) &&
                    (mode!=1 || settled<=.35f) && Mathf.Abs(poseKmh-20)<.1f,
                    $"wall deceleration {fps}fps mode={mode} seconds={settled:F3} poseKmh={poseKmh:F2}");
            V anchor=feet;
            float low=100,high=-100,maxGait=0,minGait=5,drift=0,top=0;
            int side=0,swaps=0;
            for(int i=0;i<fps*4;i++)
            {
                MoveWalk(keys,dt);
                ok&=walker.FastRunWeight==0 && walker.JogWeight==(mode==0?0:1);
                float lift=left.position.y-right.position.y;
                if(Mathf.Abs(lift)>.025f && side!=Mathf.Sign(lift)) { side=lift>0?1:-1; swaps++; }
                low=Mathf.Min(low,lift);
                high=Mathf.Max(high,lift);
                maxGait=Mathf.Max(maxGait,walker.Gait);
                minGait=Mathf.Min(minGait,walker.Gait);
                top=Mathf.Max(top,walkSpeed);
                drift=Mathf.Max(drift,V.Distance(feet,anchor));
            }
            float wanted=mode==0?1:2;
            expect(ok && anchor.z>115 && anchor.z<115.75f && drift<.002f && top<.001f &&
                minGait>wanted-.1f && maxGait<=wanted+.001f && swaps>=(mode==0?6:8) && walker.PersonalWeight==0,
                $"footwork mode={mode} {fps}fps z={anchor.z:F3} drift={drift:F4} speed={top:F3} gait={minGait:F2}..{maxGait:F2} toes={low:F3}..{high:F3} swaps={swaps}");
            if(mode==5)
            {
                bool jump=TryWalkJump(keys) && walker.Jump.Speed==0 && walkSpeed==0 && walker.Jump.Run>.7f;
                for(int i=0;i<2*fps && walker.Jump.Active;i++)
                {
                    MoveWalk(keys,dt);
                    jump&=walker.Gait>=1.95f && (walker.Jump.UntilTakeoff==0 || walkSpeed==0);
                }
                expect(jump && !walker.Jump.Active && feet.z>116.15f && feet.z<119.25f && pace.Gear==4 &&
                    walkSpeed>=SapporoWalker.Jog-.05f && walkSpeed<SapporoWalker.Jog+1.65f,
                    $"jump from blocked fourth gear {fps}fps end={feet.z:F2}");
                continue;
            }
            bool noRace=true;
            for(int i=0;i<fps/3;i++)
            {
                MoveWalk(Vector2.zero,dt);
                noRace&=walker.FastRunWeight==0;
            }
            expect(noRace && feet==anchor && walkSpeed==0 && walker.Gait==0 && !pace.Coasting,
                $"release at rail {fps}fps mode={mode}");
            if(mode==1)
            {
                for(int i=0;i<fps;i++) MoveWalk(keys,dt);
                bool turning=true;
                for(int i=0;i<fps*2;i++)
                {
                    float phase=walker.StridePhase;
                    MoveWalk(Vector2.down,dt);
                    float tick=Mathf.DeltaAngle(phase*360,walker.StridePhase*360)/360;
                    turning&=tick>0 && tick<dt*3 && (walkSpeed>0 || walker.FastRunWeight==0);
                }
                expect(turning,$"continuous steps while turning from rail {fps}fps");
                expect(feet.z<110 && Mathf.Abs(walkSpeed-SapporoWalker.Jog)<.02f,$"turn away from rail {fps}fps z={feet.z:F2}");
            }
        }
        var w=ApproachJump(1,fps);
        heading=yaw=25;
        bool edge=surface.Snap(new V(68,0,114.95f),out feet);
        for(int i=0;i<fps;i++) MoveWalk(w,dt);
        var from=feet;
        // An oblique contact still moves the capsule. The held input keeps
        // the upright jog in sync across both a slide and a complete stop.
        float cycles=0;
        for(int i=0;i<2*fps;i++)
        {
            if(i==fps/2) yaw=0;
            if(i==fps) yaw=25;
            float phase=walker.StridePhase;
            MoveWalk(w,dt);
            if(i==fps-1) edge&=walkSpeed==0;
            float tick=Mathf.DeltaAngle(phase*360,walker.StridePhase*360)/360;
            edge&=tick>dt*.8f && tick<dt*1.6f && walker.FastRunWeight==0;
            cycles+=tick;
        }
        float travelled=V.Distance(from,feet);
        expect(edge && travelled>.06f && feet.z<115.75f && walkSpeed>0 && walker.Gait==2,
            $"oblique rail {fps}fps actual={travelled:F4} cycles={cycles:F3}");
        ApproachJump(1,fps);
        heading=yaw=1;
        bool straight=surface.Snap(new V(68,0,114.95f),out feet);
        for(int i=0;i<fps;i++) MoveWalk(w,dt);
        expect(straight && walkSpeed==0 && walker.Gait==2,$"near-normal rail {fps}fps speed={walkSpeed:F4}");
        ApproachJump(-1,fps);
        heading=yaw=180;
        bool solid=surface.Snap(new V(68,0,60.96f),out feet);
        for(int i=0;i<fps;i++) MoveWalk(w,dt);
        expect(solid && walkSpeed==0 && walker.Gait==1,$"walk into wall {fps}fps pos={feet} gait={walker.Gait:F2}");
        pace.Shift(0);
        for(int i=0;i<fps/2;i++) MoveWalk(w,dt);
        expect(walkSpeed==0 && walker.Gait==2,$"switch to jog against wall {fps}fps");
        for(int i=0;i<fps/3;i++) MoveWalk(Vector2.zero,dt,false);
        expect(walkSpeed==0 && walker.Gait==0,$"lost control at wall {fps}fps");
    }

    void CheckCameraRelativeVault(int fps,System.Action<bool,string> expect)
    {
        float dt=1f/fps;
        // Look along the fence, then approach it from both sides using one key.
        foreach(int sign in new[]{-1,1})
        foreach(var keys in new[]{Vector2.up,Vector2.left,Vector2.right,Vector2.down})
        {
            ApproachJump(1,fps);
            float normal=walker.JogWeight;
            bool started=TryWalkJump(Vector2.up);
            var flat=walker.Jump;
            Travel(0);
            heading=yaw=sign>0?0:180;
            bool ok=surface.Snap(new V(70,0,sign>0?112.4f:119.4f),out feet);
            float bearing=Mathf.Atan2(keys.x,keys.y)*Mathf.Rad2Deg;
            OrbitWalk(new Vector2(-bearing/2.4f,0),0);
            for(int i=0;i<fps*1.32f;i++)
            {
                UpdateWalkLook(false,keys,dt);
                MoveWalk(keys,dt);
            }
            float held=walker.JogWeight;
            string key=keys.x<0?"A":keys.x>0?"D":keys.y<0?"S":"W";
            expect(normal>.99f && held>.99f,$"identical jog {key} {sign} {fps}fps flat={normal:F3} blocked={held:F3}");
            float start=feet.z;
            ok&=walkSpeed<.01f && TryWalkJump(keys);
            float land=0,low=walker.JogWeight,touch=0;
            float run=walker.Jump.Run,load=walker.Jump.Load;
            bool continuous=started && Mathf.Abs(flat.Run-run)<.001f && Mathf.Abs(flat.Load-load)<.001f;
            bool assisted=false;
            for(int i=0;i<2*fps && walker.Jump.Active;i++)
            {
                bool air=walker.Jump.Airborne;
                UpdateWalkLook(false,keys,dt);
                MoveWalk(keys,dt);
                assisted|=walker.Jump.Pass.Assisted;
                if(air && !walker.Jump.Airborne) { land=feet.z; touch=walkSpeed; }
                if(walker.Jump.UntilTakeoff>0) continuous&=walkSpeed<.01f;
                low=Mathf.Min(low,walker.JogWeight);
            }
            // Keep holding through the next strides, including the frame the jump ends.
            for(int k=0;k<fps/4;k++)
            {
                UpdateWalkLook(false,keys,dt);
                MoveWalk(keys,dt);
                low=Mathf.Min(low,walker.JogWeight);
            }
            expect(continuous && low>.95f && Mathf.Abs(touch-SapporoWalker.Jog)<.08f &&
                Mathf.Abs(walkSpeed-SapporoWalker.Jog)<.08f,
                $"running vault {key} {sign} {fps}fps run={run:F3}/{flat.Run:F3} load={load:F3}/{flat.Load:F3} minJog={low:F3} touch={touch*3.6f:F2} exit={walkSpeed*3.6f:F2}");
            expect(ok && assisted && land>0 && sign*(land-115.75f)>.39f && !walker.Jump.Active,
                $"side vault {key} {sign} {fps}fps start={start:F3} land={land:F3} assisted={assisted}");
        }
    }

    void CheckRailTiming(int fps,System.Action<bool,string> expect)
    {
        // Space before contact. At a jog the first collision can occur
        // during loading, early in the air, or not at all on a clean arc.
        float dt=1f/fps;
        foreach(var keys in new[]{Vector2.up,Vector2.left,Vector2.right,Vector2.down})
        foreach(var (gap,angle,needsHelp) in new[]{(.45f,0,true),(1.15f,0,true),(1.85f,0,false),(2.25f,65,true)})
        {
            ApproachJump(1,fps);
            heading=180+angle;
            bool ok=surface.Snap(new V(68,0,96.5f),out var ground);
            var wall=surface.Move(ground,V.back*7.5f);
            ok&=surface.Snap(wall-Quaternion.Euler(0,heading,0)*V.forward*gap,out feet);
            CancelWalkFollow();
            yaw=heading-Mathf.Atan2(keys.x,keys.y)*Mathf.Rad2Deg;
            ok&=TryWalkJump(keys) && !walker.Jump.RailJog;
            float minJog=walker.JogWeight,touch=0;
            bool assisted=false;
            for(int i=0;i<fps*2 && walker.Jump.Active;i++)
            {
                bool air=walker.Jump.Airborne;
                UpdateWalkLook(false,keys,dt);
                MoveWalk(keys,dt);
                minJog=Mathf.Min(minJog,walker.JogWeight);
                assisted|=walker.Jump.Pass.Assisted;
                if(air && !walker.Jump.Airborne) touch=walkSpeed;
            }
            expect(ok && !walker.Jump.Active && feet.z<wall.z-.8f && assisted==needsHelp &&
                minJog>.94f && Mathf.Abs(touch-SapporoWalker.Jog)<.1f,
                $"approach vault {fps}fps keys={keys} gap={gap:F2} angle={angle} assist={assisted} jog={minJog:F3} touch={touch*3.6f:F2}");
        }
    }

    void CheckRaceSidePass(int fps,System.Action<bool,string> expect)
    {
        float dt=1f/fps;
        // Different launch distances change the takeoff stride. In second
        // gear at 144 fps the 2-degree probe hits a seam on the straight.
        for(int gear=2;gear<=4;gear++)
        foreach(int side in new[]{-1,1})
        foreach(var (angle,drag,cross) in new[]{(0,0,false),(2,0,false),(5,0,true),(15,0,true),(0,16,true),(0,-16,false)})
        {
            var keys=ApproachJump(gear+1,fps);
            heading=yaw=side*(90+angle);
            CancelWalkFollow();
            bool ok=surface.Snap(new V(30,0,96.5f),out var ground);
            var wall=surface.Move(ground,V.back*7.5f);
            ok&=surface.Snap(wall+V.forward*.2f,out feet);
            float entry=walkSpeed,landing=feet.z,touch=0,height=0;
            int count=0,frames=Mathf.RoundToInt(.15f*fps);
            ok&=TryWalkJump(keys);
            for(int i=0;i<2*fps && walker.Jump.Active;i++)
            {
                bool air=walker.Jump.Airborne;
                V last=feet;
                UpdateWalkLook(false,keys,dt);
                if(air && drag!=0 && count++<frames)
                    OrbitWalk(new Vector2(side*drag/(float)frames,0),0);
                MoveWalk(keys,dt);
                if(last.z>wall.z-.38f && feet.z<=wall.z-.38f) height=walker.Jump.Height;
                if(air && !walker.Jump.Airborne) {landing=feet.z; touch=walkSpeed;}
            }
            ok&=cross ? landing<wall.z-.77f && height>.86f && touch>.85f*entry : landing>=wall.z-.04f && height==0;
            expect(ok && !walker.Jump.Active && surface.Snap(feet,out _),
                $"race side pass {fps}fps gear={gear} side={side} angle={angle} drag={drag} z={landing:F2} top={height:F2} touch={touch*3.6f:F2}");
        }
    }

    void CheckDiagonalVault(int fps,System.Action<bool,string> expect)
    {
        float dt=1f/fps;
        // Slide on the dirt track's inner rail in either direction. A jog
        // around 20 degrees used to collapse to a walk in the air.
        foreach(int side in new[]{-1,1})
        foreach(int angle in new[]{8,15,20,25,35})
        {
            var keys=ApproachJump(1,fps);
            heading=yaw=180+side*(90-angle);
            bool ok=surface.Snap(new V(-55,0,64.89f),out feet);
            for(int i=0;i<fps;i++) { UpdateWalkLook(false,keys,dt); MoveWalk(keys,dt); }
            V start=feet;
            float entry=walkSpeed,low=walker.JogWeight,touch=0,clearance=0;
            bool crossed=false;
            ok&=TryWalkJump(keys);
            for(int i=0;i<fps*2 && walker.Jump.Active;i++)
            {
                bool air=walker.Jump.Airborne;
                V prev=feet;
                UpdateWalkLook(false,keys,dt);
                MoveWalk(keys,dt);
                crossed|=walker.Jump.Pass.Assisted;
                if(air && !walker.Jump.Airborne) touch=walkSpeed;
                if(prev.z>64.26f && feet.z<=64.26f) clearance=walker.Jump.Height;
                low=Mathf.Min(low,walker.JogWeight);
                if(air) ok&=side*(prev.x-feet.x)>0 && walkSpeed<7.4f;
            }
            bool across=angle>8;
            ok&=crossed==across && surface.Snap(feet,out _) && !walker.Jump.Active &&
                (across ? clearance>.86f && feet.z<63.86f : Mathf.Abs(feet.z-start.z)<.03f);
            expect(ok && low>.94f && touch>5.45f,
                $"diagonal vault {fps}fps side={side} angle={angle} start={entry*3.6f:F2} minJog={low:F3} clearance={clearance:F3} touch={touch*3.6f:F2} crossed={crossed}");
        }
    }

    void CheckBlockedRunJump(int fps,System.Action<bool,string> expect)
    {
        // The low rail at the infield park. Vary the impact time relative to
        // toe-off rather than assuming the same preparation on either foot.
        float dt=1f/fps;
        foreach(var (delay,release) in new[]{(.04f,false),(.10f,true),(.53f,false)})
        {
            var keys=ApproachJump(5,fps);
            heading=yaw=90;
            CancelWalkFollow();
            bool ok=surface.Snap(new V(-237,0,26.4f),out var start);
            var rail=surface.Move(start,V.right*23);
            ok&=surface.AtRail(rail,V.right) && TryWalkJump(keys);
            ok&=surface.Snap(rail-V.right*(walkSpeed*(walker.Jump.UntilTakeoff+delay)),out feet);
            float hit=-1,lowest=walker.Gait,touch=-1;
            for(int i=0;i<2*fps;i++)
            {
                bool air=walker.Jump.Airborne;
                float phase=walker.StridePhase,gait=walker.Gait;
                if(release && hit>=0) keys=Vector2.zero;
                UpdateWalkLook(false,keys,dt);
                MoveWalk(keys,dt);
                if(hit<0 && walker.Jump.Airborne && walkSpeed<.05f) hit=walker.Jump.Progress;
                if(air && !walker.Jump.Airborne) touch=walker.Gait;
                if(!release && hit>=0) ok&=Mathf.Abs(gait-walker.Gait)<3*dt;
                if(walker.Jump.Airborne || !release) lowest=Mathf.Min(lowest,walker.Gait);
                if(air && walker.Jump.Airborne)
                    ok&=Mathf.Abs(Mathf.DeltaAngle(phase*360,walker.StridePhase*360))<45;
                ok&=feet.x<=rail.x+.01f && !walker.Jump.Pass.Assisted;
            }
            ok&=hit>0 && (delay<.3f ? hit<.5f : hit>.5f) && lowest>=1.98f && touch>=1.8f;
            ok&=!walker.Jump.Active && walkSpeed<.01f && Mathf.Abs(feet.x-rail.x)<.01f &&
                Mathf.Abs(walker.Gait-(release?0:2))<.02f;
            expect(ok,$"blocked run jump {fps}fps delay={delay:F2} release={release} hit={hit:F2} min={lowest:F2} touch={touch:F2} final={walker.Gait:F2} x={feet.x:F2}");
        }
    }

    void CheckJumpRails(int fps,System.Action<bool,string> expect)
    {
        CheckCameraRelativeVault(fps,expect);
        CheckRailTiming(fps,expect);
        CheckRaceSidePass(fps,expect);
        CheckBlockedRunJump(fps,expect);
        CheckDiagonalVault(fps,expect);
        const float rail=115.75f;
        float dt=1f/fps;
        bool PlaceJump(float x,float z,float facing)
        {
            heading=yaw=facing;
            return surface.Snap(new V(x,0,z),out feet) && TryWalkJump();
        }
        foreach(int mode in new[]{-1,0,1,2,3,4,5})
        {
            var keys=ApproachJump(mode,fps);
            float speed=walkSpeed;
            bool ok=PlaceJump(68,mode<0?115.33f:114.7f,0);
            if(mode>0) ok&=surface.Snap(new V(68,0,rail-speed*(walker.Jump.Load+.30f)),out feet);
            float start=feet.z,peak=0,crossing=0,step=0,landing=0;
            for(int i=0;i<2*fps && walker.Jump.Active;i++)
            {
                if(mode<0 && walker.Jump.Airborne) keys=Vector2.up;
                var prev=feet;
                bool air=walker.Jump.Airborne;
                MoveWalk(keys,dt);
                step=Mathf.Max(step,Mathf.Abs(feet.z-prev.z));
                peak=Mathf.Max(peak,walker.Jump.Height);
                if(prev.z<rail && feet.z>=rail) crossing=walker.Jump.Height;
                if(air && !walker.Jump.Airborne) landing=feet.z;
            }
            ok&=crossing>.86f && peak>1.07f && landing>116.15f && !walker.Jump.Active &&
                step<=(Mathf.Max(8.55f,speed)+.08f)*dt && surface.Snap(feet,out _);
            if(mode>0) ok&=Mathf.Abs(walkSpeed-speed)<.05f;
            expect(ok,$"vault {mode} {fps}fps start={start:F2} top={peak:F3} atRail={crossing:F3} landed={landing:F3} end={feet.z:F2} maxStep={step:F3}");
        }
        ApproachJump(-1,fps);
        bool vertical=PlaceJump(68,115.33f,0);
        V still=feet;
        for(int i=0;i<2*fps;i++) MoveWalk(Vector2.zero,dt);
        expect(vertical && V.Distance(still,feet)<.002f && !walker.Jump.Active,"vertical by rail "+fps);
        void Test(float x,float z,float facing,int mode,bool cross,string kind)
        {
            ApproachJump(mode,fps);
            bool valid=PlaceJump(x,z,facing);
            float direction=facing==0?1:-1;
            float from=feet.z,apex=0;
            bool passed=false;
            for(int i=0;i<2*fps && walker.Jump.Active;i++)
            {
                MoveWalk(Vector2.up,dt);
                apex=Mathf.Max(apex,walker.Jump.Height);
                passed|=walker.Jump.Pass.Seconds>0;
            }
            valid&=apex>1.07f && !walker.Jump.Active && passed==cross && surface.Snap(feet,out _) &&
                (cross?(feet.z-from)*direction>.79f:Mathf.Abs(feet.z-from)<.85f);
            expect(valid,$"rail {kind} {fps}fps crossed={passed} z={from:F3}..{feet.z:F3}");
        }
        Test(68,115.33f,0,-1,true,"from rest");
        Test(68,116.78f,180,-1,true,"reverse");
        Test(68,90.18f,180,-1,true,"inner brace");
        Test(68,85.9f,180,-1,true,"dirt");
        Test(-75,115.32f,0,-1,false,"blocked exit");
        Test(42,115.32f,0,-1,false,"planter wall");
        Test(68,60.96f,180,-1,false,"solid wall");
        Test(68,115.02f,0,5,false,"late sprint");

        foreach(bool sprint in new[]{false,true})
        {
            ApproachJump(sprint?5:-1,fps);
            bool ok=PlaceJump(299.96f,0,90);
            if(sprint) ok&=surface.Snap(new V(300.78f-walkSpeed*(walker.Jump.Load+.30f),0,0),out feet);
            float h=0,from=feet.x;
            for(int i=0;i<2*fps && walker.Jump.Active;i++)
            {
                float x=feet.x;
                MoveWalk(Vector2.up,dt);
                if(x<300.78f && feet.x>=300.78f) h=walker.Jump.Height;
            }
            expect(ok && !walker.Jump.Active && h>.85f && feet.x>301.2f && surface.Snap(feet,out _),
                $"rail bend sprint={sprint} {fps}fps atRail={h:F3} x={from:F3}..{feet.x:F3}");
        }
        ApproachJump(-1,fps);
        bool angled=PlaceJump(68,114.9f,30);
        float railHeight=0;
        for(int i=0;i<2*fps && walker.Jump.Active;i++)
        {
            float z=feet.z;
            MoveWalk(walker.Jump.Pass.Active?Vector2.zero:Vector2.up,dt);
            if(z<rail && feet.z>=rail) railHeight=walker.Jump.Height;
        }
        expect(angled && feet.x>68.5f && feet.z>116.15f && railHeight>.86f && surface.Snap(feet,out _),
            $"rail angled release {fps}fps atRail={railHeight:F3} end={feet}");

        var w=ApproachJump(5,fps);
        bool garden=PlaceJump(42,107.8f,0);
        for(int i=0;i<2*fps && walker.Jump.Active;i++) MoveWalk(w,dt);
        expect(garden && feet.z>115 && feet.z<115.68f && walkSpeed<.05f && surface.Snap(feet,out _),$"rail sprint blocked by planter {fps}fps z={feet.z:F3}");
        w=ApproachJump(5,fps);
        bool early=PlaceJump(68,103.65f,0);
        for(int i=0;i<2*fps && walker.Jump.Active;i++) MoveWalk(w,dt);
        expect(early && feet.z>114 && feet.z<115.68f && !walker.Jump.Active && walkSpeed<.05f,
            $"jump rail early {fps}fps z={feet.z:F3} v={walkSpeed:F3}");
    }

    void CheckWalkJump(int fps,System.Action<bool,string> expect)
    {
        var saved=pace;
        float dt=1f/fps;
        CheckJumpSupport(fps,expect);
        if(fps==60) CheckJumpMotion(expect);
        for(int mode=-1;mode<=5;mode++)
        {
            var keys=ApproachJump(mode,fps);
            float speed=walkSpeed;
            if(fps==60) CheckJumpVelocity(speed,expect);
            bool started=TryWalkJump();
            float maximum=0,rise=0,baseFocus=focus.y-feet.y;
            for(int i=0;i<fps && walker.Jump.UntilTakeoff>0;i++)
                MoveWalk(keys,Mathf.Min(dt,walker.Jump.UntilTakeoff));
            var origin=feet;
            bool single=walker.Jump.Airborne && !TryWalkJump();
            float flight=walker.Jump.Duration,tip=walker.Jump.Tip;
            for(float elapsed=0;elapsed<flight-.000001f;)
            {
                float step=Mathf.Min(dt,flight-elapsed);
                MoveWalk(keys,step);
                elapsed+=step;
                maximum=Mathf.Max(maximum,walker.Model.transform.position.y-feet.y);
                rise=Mathf.Max(rise,focus.y-feet.y-baseFocus);
            }
            var delta=feet-origin;
            float distance=-delta.x;
            single&=!TryWalkJump();
            for(int i=0;i<fps && walker.Jump.Active;i++) MoveWalk(keys,dt);
            float target=.64f-.034f*Mathf.InverseLerp(SapporoWalker.Jog,18,speed);
            bool landed=!walker.Jump.Active && V.Distance(walker.Model.transform.position,feet)<.001f;
            expect(started && single && landed && Mathf.Abs(flight-target)<.001f &&
                Mathf.Abs(maximum-3f*target*target-walker.Model.BodyScale*tip)<.008f && Mathf.Abs(rise-maximum)<.001f &&
                Mathf.Abs(walkSpeed-speed)<.02f && Mathf.Abs(delta.z)<.01f &&
                Mathf.Abs(distance-speed*flight)<.012f && walker.PersonalWeight==0,
                $"jump {mode} {fps}fps v={speed*3.6f:F2} time={flight:F3} apex={maximum:F3} camera={rise:F3} range={distance:F3} single={single} landed={landed}");
        }
        var w=ApproachJump(5,fps);
        float entry=walkSpeed;
        float bearing=heading;
        TryWalkJump();
        for(int i=0;i<fps && walker.Jump.UntilTakeoff>0;i++)
            MoveWalk(w,Mathf.Min(dt,walker.Jump.UntilTakeoff));
        for(int i=0;i<Mathf.RoundToInt(.32f*fps);i++) MoveWalk(Vector2.down,dt);
        expect(walker.Jump.Airborne && Mathf.Abs(walkSpeed-entry)<.03f &&
            Mathf.Abs(Mathf.DeltaAngle(bearing,heading))<4,"jump limited reversal "+fps);
        for(int i=0;i<fps;i++) MoveWalk(Vector2.zero,dt);
        expect(!walker.Jump.Active && pace.Coasting && walkSpeed>0 && walkSpeed<entry,"jump release to coast "+fps);
        CheckBlockedSteps(fps,expect);
        CheckJumpRails(fps,expect);
        Travel(0);
        ReleaseWalkPointer();
        expect(!TryWalkJump(),"jump blocked with free cursor "+fps);
        UpdateWalkCapture(false,false,true);
        TryWalkJump();
        MoveWalk(Vector2.zero,.36f);
        var mid=walker.Model.transform.position;
        SuspendNavigation();
        expect(mid.y-feet.y>.60f && V.Distance(mid,walker.Model.transform.position)<.001f,
            "jump retained on focus loss "+fps);
        UpdateWalkCapture(false,false,true);
        pace=saved;
        Travel(0);
        expect(!walker.Jump.Active && walker.Model.transform.position==feet && pace.Gear==saved.Gear,
            "jump cancelled by travel "+fps);
    }

    // Opt-in views of the same playable graph and movement used by Space.
    IEnumerator JumpShots(System.Action<string> shot)
    {
        bool reel=System.Environment.GetCommandLineArgs().Contains("-jump-reel");
        int oldRate=Time.captureFramerate,frame=0;
        Time.captureFramerate=60;
        foreach(int mode in new[]{-1,1,5})
        {
            const int fps=60;
            var keys=ApproachJump(mode,fps);
            var samples=mode==5?new[]{2,6,15,21,26,30,33,36,40}:mode==1?new[]{3,7,16,24,34,41,44,48,53}:new[]{1,6,11,18,29,43,47,52,62};
            int index=0;
            for(int i=-24;i<84;i++)
            {
                yield return null;
                if(i==0)
                {
                    TryWalkJump();
                    if(mode==5)
                    {
                        int shift=Mathf.RoundToInt((walker.Jump.Load-.12f)*fps);
                        for(int j=0;j<samples.Length;j++) samples[j]+=shift;
                    }
                    Debug.Log($"[JumpView] mode={mode} load={walker.Jump.Load:F4}");
                }
                MoveWalk(keys,1f/fps);
                Place();
                bool sample=index<samples.Length && i==samples[index];
                if(!sample && !reel) continue;
                yield return new WaitForEndOfFrame();
                string name=$"jump-{mode}-{index}";
                if(sample && index==4) shot(name+"-play");
                if(reel && frame%2==0) shot($"play-{frame/2:D4}");
                var centre=feet+V.up*(1.19f+.34f*walker.Jump.Height);
                cam.transform.position=centre+Quaternion.Euler(-7,heading+(mode<0?39:69),0)*V.forward*3.61f;
                cam.transform.LookAt(centre);
                if(sample) { shot(name); index++; }
                if(reel) shot($"side-{frame++:D4}");
                Place();
            }
        }
        if(reel)
        {
            var keys=ApproachJump(5,60);
            for(int i=0;i<168;i++)
            {
                yield return null;
                if(i==18 || i==65 || i==118) TryWalkJump();
                MoveWalk(keys,1f/60);
                Place();
                yield return new WaitForEndOfFrame();
                var centre=feet+V.up*1.05f;
                cam.transform.position=centre+Quaternion.Euler(-5,heading-90,0)*V.forward*3.16f;
                cam.transform.LookAt(centre);
                shot($"stride-{i:D4}");
                Place();
            }
        }

        Time.captureFramerate=oldRate;
    }

    // Side views use the same arrival point as playing into each obstacle.
    // Keep these separate from the user's photo mode and its saved settings.
    IEnumerator CollisionViews(System.Action<bool,string> expect)
    {
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Collision"));
        Directory.CreateDirectory(folder);
        foreach(var canvas in FindObjectsOfType<Canvas>()) canvas.enabled=false;
        using var frames=new CheckFrames(cam,true);
        foreach(var (label,x,z,angle,distance,offset) in new[]{
            ("rail",68f,114f,0f,3f,new V(-3.8f,1.55f,-.68f)),
            ("shrub",-62.45f,-20.0688f,90f,1.6f,new V(-.65f,1.8f,-4.35f)),
            ("hedge",-3.9f,50.942f,0f,1.3f,new V(-4.3f,1.83f,-1.3f)),
            ("bench",106f,136.85f,0f,2.8f,new V(3.9f,1.72f,-1.1f)),
            ("entrance",22.875f,141f,0f,14f,new V(3.9f,2.3f,-5.9f)),
            ("door",78.855f,141f,0f,18.1f,new V(.34f,1.64f,-4f)),
            ("stairs",33.95f,141f,0f,13f,new V(1.2f,2.2f,-5.2f))})
        {
            if(!surface.Snap(new V(x,0,z),out var start)) continue;
            heading=yaw=angle;
            V dir=Quaternion.Euler(0,heading,0)*V.forward;
            feet=surface.Move(start,dir*distance);
            walker.ResetStride();
            for(int i=0;i<3;i++)
            {
                MoveWalk(Vector2.zero,1f/60);
                Place();
                yield return null;
            }
            yield return new WaitForEndOfFrame();
            cam.transform.position=feet+offset;
            cam.transform.LookAt(feet+V.up*.97f+dir*.4f);
            frames.Draw();
            var frame=frames.Capture();
            File.WriteAllBytes(Path.Combine(folder,label+".png"),frame.EncodeToPNG());
            Destroy(frame);
            Debug.Log($"[CollisionView] {label} feet={feet:F3}");
        }
        CheckTopRoute(60,expect,label=>{
            var offset=label=="small"?new V(2.21f,1.67f,-3.06f):new V(-3.1f,1.73f,-2.17f);
            cam.transform.position=feet+offset;
            cam.transform.LookAt(feet+V.up*.74f);
            frames.Draw();
            var frame=frames.Capture();
            File.WriteAllBytes(Path.Combine(folder,"top-"+label+".png"),frame.EncodeToPNG());
            Destroy(frame);
        });
    }

    void CheckLandings(int fps,System.Action<bool,string> expect)
    {
        float dt=1f/fps;
        Vector2 keys=Vector2.up;
        foreach(var (label,x,z,angle,top) in new[]{
            ("planter end",-8f,117.17f,90f,.386f),
            ("planter side",42f,116.29f,0f,.386f),
            ("service rail",68.8f,120.15f,-90f,.824f),
            ("course rail",68f,114f,0f,.84f),
            ("plaza bed",91f,131f,180f,.2335f),
            ("solid wall",68f,60.96f,180f,0f)})
        {
            ApproachJump(1,fps);
            heading=yaw=angle;
            bool ok=surface.Snap(new V(x,0,z),out feet);
            void Frame(Vector2 input)
            {
                UpdateWalkLook(false,input,dt);
                MoveWalk(input,dt);
            }
            for(int i=0;i<fps;i++) Frame(keys);
            V start=feet;
            bool ready=ok && walkSpeed<.05f && walker.Gait>1.95f && TryWalkJump(keys);
            float low=walker.Gait;
            V touch=start;
            bool landed=false;
            for(int i=0;i<2*fps && walker.Jump.Active;i++)
            {
                bool air=walker.Jump.Airborne;
                // Let go during the white rail push to select its crest.
                Frame(landed || label=="course rail"?Vector2.zero:keys);
                if(!landed) low=Mathf.Min(low,walker.Gait);
                if(air && !walker.Jump.Airborne) { touch=feet; landed=true; }
            }
            for(int i=0;i<fps/2;i++) Frame(Vector2.zero);
            expect(ready && landed && low>=1.9f,
                $"edge stride {label} {fps}fps from={start:F3} ready={ready} minGait={low:F2}");
            expect(ready && landed && Mathf.Abs(touch.y-top)<.025f && V.Distance(feet,touch)<.045f &&
                walker.Gait<.01f && !walker.Jump.Active && surface.Snap(feet,out var stood) && V.Distance(stood,feet)<.01f,
                $"edge landing {label} {fps}fps touch={touch:F3} stop={feet:F3} expectedY={top:F3}");
        }
        Travel(0);
    }

    // Follow the whole route with the same Space and camera-relative commands
    // as live play. No teleport onto a perch after the first ground spawn.
    void CheckTopRoute(int fps,System.Action<bool,string> expect,System.Action<string> shot=null)
    {
        float dt=1f/fps;
        var w=Vector2.up;
        float maxError=0,offset=0;
        void Frame(Vector2 input)
        {
            UpdateWalkLook(false,input,dt);
            MoveWalk(input,dt);
            Place();
            V anchor=walker.Model.transform.position+V.up*((1.07f-.12f*sprintView)*walker.Model.BodyScale);
            offset=Mathf.Max(offset,V.Distance(focus,anchor));
            V pixel=cam.WorldToViewportPoint(anchor);
            maxError=Mathf.Max(maxError,pixel.z<=cam.nearClipPlane?1:
                Vector2.Distance(new Vector2(pixel.x,pixel.y),new Vector2(.5f,.5f)));
        }
        void Approach(float x,float z,float angle,int mode)
        {
            ApproachJump(mode,fps);
            heading=yaw=angle;
            bool valid=surface.Snap(new V(x,0,z),out feet);
            for(int i=0;i<fps;i++) Frame(w);
            expect(valid && walkSpeed<.06f,$"approach top {fps}fps start={feet:F3}");
        }
        void JumpTo(string label,float expected,bool hold=true)
        {
            bool ok=TryWalkJump(hold?w:Vector2.zero),air=false;
            float maxStep=0,peak=feet.y;
            V start=feet;
            int contact=0;
            for(int i=0;i<2*fps && walker.Jump.Active;i++)
            {
                bool flying=walker.Jump.Airborne;
                V previous=walker.Model.transform.position;
                Frame(hold && !air?w:Vector2.zero);
                maxStep=Mathf.Max(maxStep,V.Distance(previous,walker.Model.transform.position));
                peak=Mathf.Max(peak,walker.Model.transform.position.y);
                if(flying && !walker.Jump.Airborne) {air=true; contact++;}
            }
            V landed=feet;
            for(int i=0;i<fps;i++) Frame(Vector2.zero);
            expect(ok && air && contact==1 && Mathf.Abs(feet.y-expected)<.025f && V.Distance(landed,feet)<.01f &&
                surface.Snap(feet,out var supported) && V.Distance(supported,feet)<.01f &&
                peak-start.y>1.12f && maxStep<12f*dt && !walker.Jump.Active,
                $"top route {label} {fps}fps start={start:F3} end={feet:F3} peak={peak:F3} step={maxStep:F3}");
            shot?.Invoke(label);
        }
        void WalkOff(string label,float angle)
        {
            CancelWalkFollow();
            heading=yaw=angle;
            V origin=feet;
            float maxDrop=0;
            bool dropped=false;
            for(int i=0;i<fps*2;i++)
            {
                float y=feet.y;
                Frame(dropped?Vector2.zero:w);
                dropped|=walker.Jump.Landing.Drop;
                maxDrop=Mathf.Max(maxDrop,y-feet.y);
            }
            expect(dropped && !walker.Jump.Active && Mathf.Abs(feet.y)<.07f && maxDrop<9.2f*dt &&
                surface.Snap(feet,out var supported) && V.Distance(supported,feet)<.01f,
                $"walk down {label} {fps}fps from={origin:F3} to={feet:F3} maxDrop={maxDrop:F3}");
        }
        Approach(42,116.29f,0,1);
        JumpTo("flowers",.386f);
        JumpTo("mesh",1.378f);
        V entry=feet;
        JumpTo("vertical",1.378f,false);
        expect(V.Distance(entry,feet)<.002f,"vertical on fence "+fps);
        CancelWalkFollow();
        for(int i=0;i<fps;i++) Frame(Vector2.right);
        for(int i=0;i<fps;i++) Frame(Vector2.zero);
        shot?.Invoke("along");
        expect(feet.x>entry.x+2 && Mathf.Abs(entry.z-feet.z)<.05f && Mathf.Abs(feet.y-1.378f)<.01f,
            $"walk along mesh {fps}fps from={entry:F3} to={feet:F3}");
        WalkOff("mesh",0);
        Approach(68.2f,120.15f,-90,0);
        JumpTo("small",.824f);
        WalkOff("small",90);
        Approach(42,114,0,1);
        JumpTo("white",.84f);
        JumpTo("from-white",.386f);
        WalkOff("bed",180);
        expect(maxError<.001f && offset<.001f,$"camera lock {fps}fps error={maxError:P3} offset={offset:F4}m");
        Travel(0);
    }

    void CheckHeldLanding(int fps,System.Action<bool,string> expect)
    {
        // The recording shows a held jog both before Space and after impact.
        // Include the recovery phase, not just the ballistic part of the jump.
        float dt=1f/fps;
        var w=ApproachJump(1,fps);
        heading=yaw=90;
        bool ok=surface.Snap(new V(-8f,0,117.17f),out feet);
        for(int i=0;i<fps;i++) MoveWalk(w,dt);
        ok&=walkSpeed<.06f && TryWalkJump(w);
        float low=walker.Gait,minTick=1;
        float from=feet.x;
        for(int i=0;i<fps*1.5f;i++)
        {
            float previous=walker.StridePhase;
            MoveWalk(w,dt);
            low=Mathf.Min(low,walker.Gait);
            if(!walker.Jump.Active || walker.Jump.After>.05f)
                minTick=Mathf.Min(minTick,Mathf.DeltaAngle(previous*360,walker.StridePhase*360)/360);
        }
        expect(ok && feet.x>from+1.5f && feet.y>.37f && low>1.15f && minTick>0,
            $"continuous planter stride {fps}fps from={from:F3} end={feet:F3} minGait={low:F2} minTick={minTick:F5}");
        Travel(0);
    }

    // Idle views from the two sides of the apron. Average small patches
    // so isolated grass tips and stochastic lighting samples don't count
    // as a flash across a whole strip of the image.
    IEnumerator CheckWalkLighting(System.Action<bool,string> expect,bool views)
    {
        foreach(var canvas in FindObjectsOfType<Canvas>()) canvas.enabled=false;
        string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Views/Follow"));
        Directory.CreateDirectory(folder);
        using var frames=new CheckFrames(cam,true);
        foreach(var (label,x,y,z,bearing,tilt) in new[]{
            ("finish",61f,0f,116.30f,0f,18f),
            ("stand",62.3f,0f,116.37f,2.3f,24.8f),
            ("corner",66.9825f,.824f,126.6f,151f,12f)})
        {
            Travel(0);
            heading=yaw=bearing;
            pitch=tilt;
            bool ready=surface.Snap(new V(x,y,z),out feet);
            walker.ResetStride();
            MoveWalk(Vector2.zero,0);
            Place();
            Debug.Log($"[LightTest] {label} start={feet:F3} valid={ready} eye={cam.transform.position:F3} pitch={pitch} fov={cam.fieldOfView} MSAA={QualitySettings.antiAliasing} mode={reconstructionMode}");
            float worst=0;
            int flashes=0,peak=-1;
            const int cols=24,rows=36;
            var prev=new float[cols*rows];
            for(int i=-12;i<120;i++)
            {
                yield return null;
                MoveWalk(Vector2.zero,1f/60);
                Place();
                yield return new WaitForEndOfFrame();
                frames.Draw();
                if(i<0) continue;
                var frame=frames.Capture();
                int width=frame.width,height=frame.height;
                var pixels=frame.GetRawTextureData<byte>();
                float score=0;
                int row=-1;
                for(int r=0;r<rows;r++)
                {
                    float sum=0;
                    for(int c=0;c<cols;c++)
                    {
                        int value=0;
                        for(int dy=0;dy<6;dy++)
                        for(int dx=0;dx<10;dx++)
                        {
                            int u=(10*c+dx)*width/(cols*10),v=(6*r+dy)*height/(rows*6);
                            value+=pixels[(u+v*width)*3+1];
                        }
                        int k=r*cols+c;
                        float green=value/60f;
                        if(i>0) sum+=Mathf.Abs(green-prev[k]);
                        prev[k]=green;
                    }
                    if(sum/cols>score) {score=sum/cols;row=r;}
                }
                if(i==0) ready&=prev.Max()-prev.Min()>24;
                if(views && (i==0 || score>worst && score>9 && flashes<3))
                    File.WriteAllBytes(Path.Combine(folder,label+"-"+i+".png"),frame.EncodeToPNG());
                Destroy(frame);
                if(score>9)
                {
                    if(flashes<6) Debug.Log($"[Band] view={label} frame={i} diff={score:F2} row={row}");
                    flashes++;
                }
                if(score>worst){worst=score;peak=i;}
            }
            bool temporal=reconstruction?.Temporal==true;
            bool dxr=SapporoQuality.SupportsRays && trace;
            expect(ready && worst<9 && details.RayActive==dxr &&
                (reconstructionMode!=1 && reconstructionMode!=2 || temporal),
                $"stable {label} taa={temporal} dxr={details.RayActive} frames=120 flashes={flashes} peak={peak} delta={worst:F3}");
        }
        if(!views) yield break;
        // Sample the actual playable camera, without replacing it with a
        // side view. The last capture is after the landing recovery.
        Travel(0);
        var w=ApproachJump(1,60);
        heading=yaw=0;
        pitch=24.8f;
        bool valid=surface.Snap(new V(62.3f,0,114),out feet);
        for(int i=0;i<60;i++) MoveWalk(w,1f/60);
        int captured=0;
        for(int tick=-6;tick<=68;tick++)
        {
            yield return null;
            if(tick==0) valid&=TryWalkJump(w);
            MoveWalk(tick<0 || walker.Jump.Airborne || walker.Jump.UntilTakeoff>0 ? w : Vector2.zero,1f/60);
            Place();
            yield return new WaitForEndOfFrame();
            frames.Draw();
            if(tick!=-1 && tick!=15 && tick!=27 && tick!=34 && tick!=42 && tick!=68) continue;
            var frame=frames.Capture();
            File.WriteAllBytes(Path.Combine(folder,"crest-"+captured+".png"),frame.EncodeToPNG());
            Destroy(frame);
            captured++;
        }
        expect(valid && captured==6 && !walker.Jump.Active && Mathf.Abs(feet.y-.84f)<.025f,
            $"white rail camera sequence frames={captured} landing={feet:F3}");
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
        var ui=UmaViewerUI.Instance;
        var loaded=course;
        var args=System.Environment.GetCommandLineArgs();
        if(args.Contains("-stand-check"))
        {
            yield return CheckStanding();
            yield break;
        }
        if(args.Contains("-summer-costume-check"))
        {
            yield return CheckSummerCostume();
            yield break;
        }
        bool selectionCheck=System.Array.IndexOf(args,"-speed-check")>=0;
        if(selectionCheck)
        {
            // Start with no model and enter through the same outfit button as the viewer.
            Overview();
            Place();
            var aerial=cam.transform.position;
            int skyMode=DisplayWeather;
            if(!ui.SelectCharacterPannel.activeSelf) ui.ToggleUIPanel(ui.SelectCharacterPannel);
            yield return null;
            ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true)
                .First(x=>x.Id=="1001").Button.onClick.Invoke();
            yield return null;
            Expect(!walking && course==loaded && cam.transform.position==aerial,"selection list keeps panorama");
            ui.CostumeList.content.GetChild(0).GetComponent<UmaUIContainer>().Button.onClick.Invoke();
            yield return null;
            Expect(walking && walker?.Profile.id==1001 && course==loaded && DisplayWeather==skyMode &&
                walkCursorFree && V.Distance(feet,WalkSpots[0].point)<.4f,"selection panorama to track with free pointer");
            if(!walking || walker==null) { Application.Quit(3); yield break; }
            var original=walker.Model;
            var locationBefore=feet;
            ui.CostumeList.content.GetChild(1).GetComponent<UmaUIContainer>().Button.onClick.Invoke();
            yield return null;
            Expect(AttachWalker() && walker.Model!=original && feet==locationBefore && course==loaded &&
                walkCursorFree && UpdateWalkCapture(false,false,true),"selection outfit stays on track and click resumes");
            var dress=walker.Model.VarCostumeIdLong;
            ui.HeadCostumeList.content.GetComponentsInChildren<UmaUIContainer>(true)
                .First(x=>x.Id=="30").Button.onClick.Invoke();
            yield return null;
            Expect(AttachWalker() && walker.Model.Head.name.StartsWith("pfb_chr1001_30") &&
                walker.Model.VarCostumeIdLong==dress && feet==locationBefore && course==loaded,
                "selection head keeps outfit and position");
            var fullSize=walker.Model;
            // Mini rows use BindCharacter for their label but have no separate Id.
            ui.MiniCharactersList.content.GetChild(0).GetComponent<UmaUIContainer>().Button.onClick.Invoke();
            yield return null;
            var miniOutfit=ui.MiniCostumeList.content.GetComponentsInChildren<UmaUIContainer>(true).FirstOrDefault();
            if(miniOutfit) miniOutfit.Button.onClick.Invoke();
            yield return null;
            Expect(miniOutfit && walking && course==loaded && walker?.Model==fullSize &&
                UmaViewerBuilder.Instance.CurrentUMAContainer==fullSize,"selection mini keeps current runner");
            ToggleWalk();
            Expect(!walking && course==loaded && cam.transform.position==aerial,"selection V restores panorama");
        }
        V saved=cam.transform.position;
        panel.Show();
        yield return null;
        panel.Click("Explore");
        yield return null;
        panel.Click("Walk");
        yield return null;
        Expect(walking && walker!=null && walker.Animated,"walk button + clips");
        if(!walking || walker==null) { Application.Quit(3); yield break; }
        if(args.Contains("-follow-check"))
        {
            UpdateWalkCapture(false,false,true);
            foreach(int fps in new[]{30,60,144}) CheckTopRoute(fps,Expect);
            yield return CheckWalkLighting(Expect,args.Contains("-follow-views"));
            Debug.Log($"[ExploreCheck] failed={failed}");
            ExitCourse();
            Application.Quit(failed==0?0:3);
            yield break;
        }
        if(args.Contains("-collision-check"))
        {
            surface.CheckCourseGeometry(details,Expect);
            int routes=System.Array.IndexOf(args,"-walk-routes");
            if(routes>=0 && routes+1<args.Length) surface.CheckRoutes(args[routes+1],Expect);
            surface.CheckStandGeometry(Expect);
            surface.CheckFittings(Expect);
            surface.CheckPlants(details,Expect);
            UpdateWalkCapture(false,false,true);
            foreach(int fps in new[]{30,60,144})
            {
                CheckLandings(fps,Expect);
                CheckTopRoute(fps,Expect);
                CheckHeldLanding(fps,Expect);
            }
            if(args.Contains("-collision-views")) yield return CollisionViews(Expect);
            Debug.Log($"[ExploreCheck] failed={failed}");
            ExitCourse();
            Application.Quit(failed==0?0:3);
            yield break;
        }
        int batch=System.Array.IndexOf(args,"-runner-check");
        if(batch>=0 && batch+2<args.Length && int.TryParse(args[batch+1],out int lowId) && int.TryParse(args[batch+2],out int highId))
        {
            yield return CheckRunners(lowId,highId);
            yield break;
        }
        const float peak=2160f/34.2f;
        float Target(int g)=>peak*(45+7*(g-1))/66f;
        Expect(pace.Profile.id==1001 && Mathf.Abs(pace.Profile.kmh-peak)<.001f,"Special Week 1999 Tenno Sho 600 m");
        Expect(SapporoRaceProfile.For(1120).kmh==75 && SapporoRaceProfile.For(1120).kind=="leader" &&
            Mathf.Abs(SapporoRaceProfile.For(1138).kmh-43.96f*1.609344f)<.001f,"sectional and tracked mph");
        var sample=new SapporoPace();
        Expect(sample.Profile.kmh==66 && SapporoRaceProfile.For(2001).GearKmh(1)==45,"unmatched model keeps original targets");
        sample.SetRunner(SapporoRaceProfile.For(1120),0);
        sample.ToggleMode(0);
        for(int i=0;i<3;i++) sample.Shift(0);
        float speed=0;
        for(int i=0;i<390;i++) speed=sample.Step(speed,1f/60);
        sample.SetRunner(SapporoRaceProfile.For(1052),speed);
        float next=sample.Step(speed,1f/60);
        Expect(Mathf.Abs(speed*3.6f-75)<.01f && next<speed && speed-next<.01f,"retarget without snapping");
        for(int i=1;i<90;i++) next=sample.Step(next,1f/60);
        Expect(sample.Gear==4 && Mathf.Abs(next*3.6f-4680f/85.4f)<.01f,"changing to Haru Urara keeps gear");
        // Exercise the same input transitions without sending OS input from
        // a hidden player. No mouse button is involved in orbiting.
        Expect(UpdateWalkCapture(false,false,false) && UsesWalkEscape,"start with mouse look");
        float baseYaw=yaw,basePitch=pitch,baseRadius=walkRadius;
        OrbitWalk(new Vector2(6,-3),1);
        Expect(yaw>baseYaw && pitch>basePitch && walkRadius<baseRadius && heading==baseYaw,"mouse orbit independent of heading");
        OrbitWalk(new Vector2(-6,100),-1);
        Expect(Mathf.Abs(yaw-baseYaw)<.01f && pitch==-24 && Mathf.Abs(walkRadius-baseRadius)<.01f,"orbit limits and zoom");
        yaw=baseYaw; pitch=basePitch; walkRadius=baseRadius;
        var parked=feet;
        UpdateWalkLook(true,Vector2.zero,0);
        OrbitWalk(new Vector2(75,-8),1);
        MoveWalk(Vector2.zero,1f/60);
        Place();
        Expect(feet==parked && heading==baseYaw && pitch==basePitch && walkRadius<baseRadius &&
            Quaternion.Angle(cam.transform.rotation,Quaternion.Euler(basePitch+19.2f,baseYaw+180,0))<.1f,
            "C looks back and zooms without moving a stationary runner");
        UpdateWalkLook(false,Vector2.zero,.1f);
        var partway=WalkRotation;
        UpdateWalkLook(true,Vector2.zero,1f/60);
        Expect(Quaternion.Angle(partway,WalkRotation)<.05f && lookReturn==0,"C re-grab during recenter");
        Expect(!UpdateWalkCapture(false,true,false) && UpdateWalkCapture(false,false,false),"Alt releases then resumes");
        Expect(!UpdateWalkCapture(true,false,false) && !UsesWalkEscape &&
            !UpdateWalkCapture(false,true,true) && !UpdateWalkCapture(false,false,false) &&
            UpdateWalkCapture(false,false,true),"Esc stays free until scene click");
        WalkShift(true,false,false);
        UpdateWalkLook(true,Vector2.up,0);
        OnApplicationFocus(false);
        WalkShift(false,true,false);
        Expect(!lookingAround && !pace.Jogging && !UpdateWalkCapture(false,false,false) && UpdateWalkCapture(false,false,true),
            "focus loss cancels C and pending Shift and releases mouse");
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
            if(i==0) Expect(lookOffset==Vector2.zero && lookReturn==0 && !lookingAround,"travel resets C orbit");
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
        captureSpeedometer=selectionCheck;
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
        var canvases=FindObjectsOfType<Canvas>().Where(c=>c.enabled).ToArray();
        foreach(var canvas in canvases) canvas.enabled=false;
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-explore-reel")>=0)
        {
            yield return ExploreReel(frames,dir);
            ExitCourse();
            Application.Quit(failed==0?0:3);
            yield break;
        }
        if(args.Contains("-jump-check"))
        {
            yield return JumpShots(Shot);
            foreach(int fps in new[]{30,60,144}) CheckWalkJump(fps,Expect);
            Debug.Log($"[ExploreCheck] failed={failed}");
            ExitCourse();
            Application.Quit(failed==0?0:3);
            yield break;
        }
        // Measure real displacement on the straight, including substeps and
        // collisions. Repeat without rendering at different input frame rates.
        foreach(int fps in new[]{30,60,144})
        {
            // Each equal speed increment needs a longer additional run-out.
            float previousStop=0,previousGap=0;
            foreach(float release in new[]{6f,11f,16f,21f})
            {
                var coast=new SapporoPace();
                int framesToStop=0;
                for(float v=release;v>0 && framesToStop<7*fps;framesToStop++)
                    v=coast.Coast(v,1f/fps);
                float seconds=framesToStop/(float)fps;
                float gap=seconds-previousStop;
                Expect(!coast.Coasting && seconds<7 && gap>previousGap,
                    $"run-out {fps}fps from={release}m/s time={seconds:F2}s");
                if(previousStop>0) previousGap=gap;
                previousStop=seconds;
            }
            Travel(0);
            // Look behind, then walk and steer with the keyboard. Count
            // changes of the leading foot on the live rig, not clip time.
            UpdateWalkLook(true,Vector2.zero,0);
            OrbitWalk(new Vector2(75,0),0);
            Place();
            var rearView=cam.transform.rotation;
            for(int i=0;i<fps;i++) MoveWalk(Vector2.up,1f/fps);
            var bones=walker.Model.GetHumanBones();
            var left=bones.Find(t=>t.name=="Ankle_L");
            var right=bones.Find(t=>t.name=="Ankle_R");
            var walkFrom=feet;
            int lead=0,changes=0,firstStep=0,lastStep=0;
            for(int i=0;i<5*fps;i++)
            {
                MoveWalk(Vector2.up,1f/fps);
                if(!left || !right) continue;
                float gap=V.Dot(left.position-right.position,walker.Model.transform.forward);
                if(Mathf.Abs(gap)<.06f) continue;
                int ahead=gap>0?1:-1;
                if(lead!=0 && ahead!=lead)
                {
                    if(changes++==0) firstStep=i;
                    lastStep=i;
                }
                lead=ahead;
            }
            float cadence=changes>1?(changes-1)*fps/(float)(lastStep-firstStep):0;
            float walkingKmh=(walkFrom.x-feet.x)*3.6f/5;
            Expect(walkingKmh>3.8f && walkingKmh<4.2f && cadence>1.7f && cadence<2.1f,
                $"walk facing forward under C at {fps}fps {walkingKmh:F2} km/h {cadence:F2} steps/s");
            foreach(var axis in new[]{Vector2.left,Vector2.down,Vector2.right,Vector2.up+Vector2.right})
            {
                for(int i=0;i<fps/2;i++) MoveWalk(axis,1f/fps);
                var beforeTurn=feet;
                for(int i=0;i<fps/2;i++) MoveWalk(axis,1f/fps);
                Place();
                var expected=new V(-axis.y,0,axis.x).normalized;
                Expect(V.Dot(feet-beforeTurn,expected)>.47f && V.Dot(walker.Model.transform.forward,expected)>.99f &&
                    Quaternion.Angle(rearView,cam.transform.rotation)<.1f,
                    $"C steers {axis} at {fps}fps without rotating the view");
            }
            var diagonal=Vector2.up+Vector2.right;
            var onCourse=walker.Model.transform.forward;
            for(int i=0;i<fps;i++)
            {
                UpdateWalkLook(i>=fps/2,diagonal,1f/fps);
                MoveWalk(diagonal,1f/fps);
            }
            Expect(V.Dot(onCourse,walker.Model.transform.forward)>.999f && Mathf.Abs(walkSpeed-1.1f)<.02f,
                $"held diagonal survives C release and re-entry at {fps}fps");
            Travel(0);
            UpdateWalkLook(true,Vector2.left,0);
            for(int i=0;i<fps;i++) MoveWalk(Vector2.left,1f/fps);
            Expect(feet.z<walkFrom.z-.65f && V.Dot(walker.Model.transform.forward,V.back)>.99f,
                $"C + A starts left from rest at {fps}fps");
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
            // Keep W down. Measure the body heading throughout the release,
            // including how much of the offset remains after the first 100 ms.
            void CheckReturn(float minimum,float maximum)
            {
                float forward=yaw,initial=Mathf.DeltaAngle(forward,heading);
                float previous=1,early=0,elapsed=0,speed=walkSpeed;
                bool smooth=Mathf.Abs(initial)>.1f;
                for(int i=1;i<=Mathf.CeilToInt((maximum+.05f)*fps);i++)
                {
                    MoveWalk(Vector2.up,1f/fps);
                    float ratio=Mathf.DeltaAngle(forward,heading)/initial;
                    float acceleration=Mathf.Abs(initial*(previous-ratio))*Mathf.Deg2Rad*speed*fps;
                    smooth&=ratio>=-.001f && ratio<=previous+.001f && Mathf.Abs(speed-walkSpeed)<.1f &&
                        acceleration<(minimum<.3f?6f:MaxLateralAcceleration+.1f);
                    if(i==Mathf.RoundToInt(.1f*fps)) early=ratio;
                    if(elapsed==0 && Mathf.Abs(ratio)<.001f) elapsed=i/(float)fps;
                    previous=ratio;
                }
                Expect(smooth && early>.5f && early<1 && yaw==forward && elapsed>=minimum &&
                    elapsed<=maximum && Mathf.Abs(previous)<.001f,
                    $"steer return {fps}fps gear={pace.Gear} angle={initial:F2} after100ms={early:P0} time={elapsed:F3}s");
            }
            float previousMouseTurn=14.4f,previousKeyTurn=10f;
            // Straight runs along -X. Record a short key press and all of its
            // carry after release, including any unintended change of speed.
            void CheckCorrections()
            {
                int press=Mathf.RoundToInt(.1f*fps);
                foreach(int side in new[]{-1,1})
                {
                    float z=feet.z,forward=yaw,initial=walkSpeed,slowest=initial;
                    float last=0,lateral=0,accel=0;
                    for(int i=0;i<press;i++)
                    {
                        float before=feet.z;
                        MoveWalk(new Vector2(side,1),1f/fps);
                        float speed=(feet.z-before)*fps*side;
                        lateral=Mathf.Max(lateral,speed);
                        accel=Mathf.Max(accel,Mathf.Abs(speed-last)*fps);
                        last=speed;
                        slowest=Mathf.Min(slowest,walkSpeed);
                    }
                    float keyTurn=side*Mathf.DeltaAngle(forward,heading);
                    if(side==1)
                    {
                        Expect(keyTurn>.9f && keyTurn<previousKeyTurn,
                            $"steer sensitivity {fps}fps gear={pace.Gear} angle={keyTurn:F2}");
                        previousKeyTurn=keyTurn;
                    }
                    CheckReturn(.22f,.31f);
                    float shift=(feet.z-z)*side;
                    Expect(shift>.025f && shift<.10f && lateral>.3f && lateral<.9f && accel<11 &&
                        initial-slowest<.1f && yaw==forward && Mathf.Abs(Mathf.DeltaAngle(heading,forward))<.05f,
                        $"steer tap {fps}fps gear={pace.Gear} side={side} shift={shift:F3}m peak={lateral:F2}m/s accel={accel:F1}m/s2");
                }
                // Replay equal mouse displacement at each speed. Measure both
                // the camera and actual runner so an undamped body cannot pass.
                var origin=feet;
                float startYaw=yaw,entry=walkSpeed,turnAtRelease=0;
                foreach(int side in new[]{1,-1})
                {
                    for(int i=0;i<press;i++)
                    {
                        OrbitWalk(new Vector2(side*6f/press,0),0);
                        MoveWalk(Vector2.up,1f/fps);
                    }
                    if(side==1) turnAtRelease=Mathf.DeltaAngle(startYaw,yaw);
                    for(int i=0;i<fps/2;i++) MoveWalk(Vector2.up,1f/fps);
                    if(side==1)
                    {
                        float final=Mathf.DeltaAngle(startYaw,yaw);
                        Expect(turnAtRelease>1 && turnAtRelease<final*.9f && final>6 && final<previousMouseTurn &&
                            Mathf.Abs(Mathf.DeltaAngle(yaw,heading))<.02f && Mathf.Abs(walkSpeed-entry)<.02f,
                            $"mouse sensitivity {fps}fps gear={pace.Gear} atRelease={turnAtRelease:F2} final={final:F2} body={Mathf.DeltaAngle(startYaw,heading):F2}");
                        previousMouseTurn=final;
                    }
                }
                Expect(Mathf.Abs(Mathf.DeltaAngle(startYaw,yaw))<.02f && Mathf.Abs(Mathf.DeltaAngle(startYaw,heading))<.02f,
                    $"mouse reverse {fps}fps gear={pace.Gear}");
                // Leave the same length of straight for subsequent checks.
                feet=origin;
                heading=yaw=startYaw;
            }
            TapShift();
            Ramp(20.52f,1.2f);
            CheckCorrections();
            ToggleRace();
            Ramp(Target(1),2);
            CheckCorrections();
            TapShift(); TapShift(); TapShift();
            Ramp(Target(2),1.5f);
            Ramp(Target(3),1.5f);
            Ramp(Target(4),1.5f);
            CheckCorrections();
            // Sustained mouse input approximating a broad bend at race speed.
            var bendStart=feet;
            float bendYaw=yaw;
            for(int i=0;i<fps;i++)
            {
                OrbitWalk(new Vector2(8f/fps,0),0);
                MoveWalk(Vector2.up,1f/fps);
            }
            float bendTurn=Mathf.DeltaAngle(bendYaw,heading);
            Expect(bendTurn>8 && bendTurn<11 && Mathf.Abs(Mathf.DeltaAngle(yaw,heading))<.05f &&
                Mathf.Abs(walkSpeed*3.6f-peak)<.1f,$"mouse bend {fps}fps angle={bendTurn:F2} km/h={walkSpeed*3.6f:F1}");
            UpdateWalkLook(true,Vector2.up,0);
            UpdateWalkLook(false,Vector2.up,0);
            Expect(mousePending==0 && mouseRate==0,$"C clears buffered mouse input {fps}fps");
            feet=bendStart;
            heading=yaw=bendYaw;
            for(int i=0;i<Mathf.RoundToInt(.6f*fps);i++) MoveWalk(Vector2.up+Vector2.left,1f/fps);
            CheckReturn(.65f,.83f);
            for(int i=0;i<fps;i++) MoveWalk(diagonal,1f/fps);
            CheckReturn(1.2f,1.42f);
            Expect(Mathf.Abs(walkSpeed*3.6f-peak)<.1f,$"steer return keeps sprint {fps}fps");
            TapShift();
            Ramp(Target(1),1.8f);
            ToggleRace();
            Ramp(20.52f,2);
            TapShift();

            // Always measure the real ground speed, including the last few
            // centimetres where a short frame can round off the displacement.
            void Release(float seconds,float metres,int minSteps)
            {
                var origin=feet;
                float initial=walkSpeed,direction=heading,early=0,one=0,two=0,three=0,four=0;
                float previousStep=0,firstStride=0,lastStride=0;
                int gear=pace.Gear,ticks=0,ahead=0,steps=0,shortSteps=0;
                bool smooth=true;
                yaw+=50;
                while(walkSpeed>0 && ticks<fps*7)
                {
                    float old=walkSpeed;
                    MoveWalk(Vector2.zero,1f/fps);
                    smooth&=walkSpeed<=old+.003f && old-walkSpeed<14f/fps+.005f;
                    if(++ticks==Mathf.RoundToInt(.25f*fps)) early=walkSpeed;
                    if(ticks==fps) one=walkSpeed;
                    if(ticks==2*fps) two=walkSpeed;
                    if(ticks==3*fps) three=walkSpeed;
                    if(ticks==4*fps) four=walkSpeed;
                    if(!left || !right) continue;
                    float gap=V.Dot(left.position-right.position,walker.Model.transform.forward);
                    if(Mathf.Abs(gap)<.06f) continue;
                    int foot=gap>0?1:-1;
                    if(ahead!=0 && ahead!=foot)
                    {
                        steps++;
                        float travelled=V.Distance(origin,feet);
                        if(steps==2) firstStride=travelled-previousStep;
                        if(steps>=2) lastStride=travelled-previousStep;
                        previousStep=travelled;
                        if(walkSpeed<3) shortSteps++;
                    }
                    ahead=foot;
                }
                yaw=direction;
                float distance=V.Distance(origin,feet);
                if(gear==4)
                    Expect(one-two>2*(initial-one) && one-two>2*(three-four) && four>0,
                        $"sprint braking {fps}fps each second km/h={one*3.6f:F1}, {two*3.6f:F1}, {three*3.6f:F1}, {four*3.6f:F1}");
                Expect(smooth && heading==direction && pace.Gear==gear && walkSpeed==0 &&
                    Mathf.Abs(ticks/(float)fps-seconds)<.06f && Mathf.Abs(distance-metres)<.4f &&
                    steps>=minSteps && (minSteps==0 || shortSteps>=1) &&
                    (gear==0 || (early>.9f*initial && lastStride>0 && lastStride<firstStride*.5f)),
                    $"release {fps}fps {initial*3.6f:F1} km/h -> stop {ticks/(float)fps:F2}s {distance:F2}m steps={steps} short={shortSteps} step={firstStride:F2}->{lastStride:F2}m");
            }
            // Drive through the same mouse path as NavigateWalk. Test the first
            // correction, the last short step and camera-only input at rest.
            void SteerAfterRelease(float kmh,float side,float seconds)
            {
                Travel(0);
                float dt=1f/fps;
                for(int i=0;i<7*fps && walkSpeed*3.6f<kmh-.02f;i++) MoveWalk(Vector2.up,dt);
                if(kmh<5)
                    for(int i=0;i<fps/10;i++) MoveWalk(diagonal,dt);
                float exit=heading;
                bool ok=Mathf.Abs(walkSpeed*3.6f-kmh)<.1f;
                MoveWalk(Vector2.zero,dt);
                ok&=heading==exit && pace.Coasting;
                if(pace.Gear==4)
                {
                    UpdateWalkLook(true,Vector2.zero,dt);
                    OrbitWalk(new Vector2(45,0),0);
                    MoveWalk(Vector2.zero,dt);
                    Expect(heading==exit && Mathf.Abs(lookOffset.x)>90,$"coast C orbit {fps}fps");
                    UpdateWalkLook(false,Vector2.zero,dt);
                }
                var origin=feet;
                OrbitWalk(new Vector2(3*side,0),0);
                int ticks=pace.Gear==4?2:1;
                float bent=0,lateSpeed=0;
                while(walkSpeed>0 && ticks<7*fps)
                {
                    float before=walkSpeed,prior=heading;
                    if(before<.35f && lateSpeed==0)
                    {
                        bent=heading;
                        lateSpeed=before;
                        OrbitWalk(new Vector2(-side,0),0);
                    }
                    MoveWalk(Vector2.zero,dt);
                    ok&=walkSpeed<=before+.005f;
                    if(before>=SapporoWalker.Jog+.1f)
                        ok&=Mathf.Abs(Mathf.DeltaAngle(prior,heading))*Mathf.Deg2Rad*before/dt<MaxLateralAcceleration+.15f;
                    ticks++;
                }
                float drift=side*V.Dot(feet-origin,Quaternion.Euler(0,exit,0)*V.right);
                float first=side*Mathf.DeltaAngle(exit,bent),last=side*Mathf.DeltaAngle(bent,heading);
                Expect(ok && first>3 && first<8 && drift>.004f && lateSpeed>0 && Mathf.Abs(last+2.4f)<.05f &&
                    walkSpeed==0 && Mathf.Abs(ticks*dt-seconds)<.06f,
                    $"coast steering {fps}fps {kmh:F1} km/h turn={first:F2} drift={drift:F3}m late={last:F2} at {lateSpeed:F3}m/s stop={ticks*dt:F2}s");
                var resting=feet;
                float fixedHeading=heading,view=yaw;
                OrbitWalk(new Vector2(10,0),0);
                MoveWalk(Vector2.zero,dt);
                Expect(heading==fixedHeading && feet==resting && Mathf.Abs(yaw-view-24)<.01f,
                    $"stationary orbit after coasting {fps}fps {kmh:F1} km/h");
            }
            void Resume(float pause,float recover)
            {
                float initial=walkSpeed;
                int gear=pace.Gear;
                for(int n=0;n<Mathf.RoundToInt(pause*fps);n++) MoveWalk(Vector2.zero,1f/fps);
                float remaining=walkSpeed;
                bool smooth=remaining>0 && remaining<initial;
                int frames=Mathf.CeilToInt(recover*fps);
                float middle=remaining;
                for(int n=0;n<frames;n++)
                {
                    float old=walkSpeed;
                    MoveWalk(Vector2.up,1f/fps);
                    smooth&=walkSpeed>=old-.005f && walkSpeed-old<14f/fps+.005f;
                    if(n==0) smooth&=walkSpeed>remaining && !pace.Coasting;
                    if(n+1==frames/2) middle=walkSpeed;
                }
                // A deep release used to queue lower gears. By halfway through
                // the recovery most of the lost speed should already be back.
                if(gear>1 && initial-remaining>.5f)
                {
                    float fraction=Mathf.InverseLerp(remaining,initial,middle);
                    smooth&=fraction>.70f && fraction<.96f;
                }
                Expect(smooth && pace.Gear==gear && Mathf.Abs(walkSpeed-initial)<.025f,
                    $"resume {fps}fps gear {gear} after {pause:F2}s at {remaining*3.6f:F1} -> {middle*3.6f:F1} -> {walkSpeed*3.6f:F1} km/h within {recover:F2}s");
            }
            Travel(0);
            Ramp(SapporoWalker.Walk*3.6f,.5f);
            Release(.275f,.15f,0);
            var stopped=feet;
            void StandFor(float seconds)
            {
                for(int i=0;i<Mathf.RoundToInt(fps*seconds);i++) MoveWalk(Vector2.zero,1f/fps);
            }
            StandFor(2.85f);
            Expect(walker.PersonalWeight==0 && walker.Gait==0 && feet==stopped,$"idle neutral after stop {fps}fps");
            if(fps==60)
            {
                yaw=heading+180;
                Place();
                Shot("stand-neutral");
            }
            StandFor(.45f);
            Expect(walker.PersonalWeight>.3f && walker.PersonalWeight<.7f,$"idle blending at 3.3s {fps}fps");
            StandFor(.5f);
            Expect(walker.PersonalWeight==1 && feet==stopped,$"idle personal pose {fps}fps");
            if(fps==60)
            {
                Shot("stand-personal");
                yaw=heading;
            }
            MoveWalk(Vector2.up,1f/fps);
            Expect(walker.PersonalWeight>0 && walker.PersonalWeight<1,$"idle smooth departure {fps}fps");
            StandFor(2.5f);
            Expect(walker.PersonalWeight==0,$"idle moving restarts wait {fps}fps");
            SteerAfterRelease(SapporoWalker.Walk*3.6f,-1,.275f);
            Travel(0);
            TapShift();
            Ramp(20.52f,1.2f);
            Resume(.32f,.55f);
            Release(1.90f,3.89f,2);
            // Start from a camera not aligned to the body, as on a bend.
            yaw=heading+63;
            float straight=heading;
            UpdateWalkLook(true,Vector2.up,0);
            OrbitWalk(new Vector2(-50,6),0);
            for(int i=0;i<fps;i++) MoveWalk(Vector2.up,1f/fps);
            Expect(heading==straight && walkSpeed>5 && pace.Jogging,$"W keeps heading during C orbit at {fps}fps");
            UpdateWalkLook(false,Vector2.up,0);
            Expect(Mathf.Abs(Mathf.DeltaAngle(heading,yaw))<.01f && lookReturn>0,"C release rebases steering on body");
            for(int i=0;i<fps/2;i++)
            {
                UpdateWalkLook(false,Vector2.up,1f/fps);
                MoveWalk(Vector2.up,1f/fps);
            }
            Expect(lookOffset==Vector2.zero && Mathf.Abs(heading-straight)<.01f &&
                Mathf.Abs(walkSpeed-SapporoWalker.Jog)<.02f,$"C returns without swerving at {fps}fps");
            SteerAfterRelease(20.52f,1,1.90f);
            Travel(0);
            ToggleRace();
            Ramp(Target(1),2);
            Release(3.24f,16.1f,5);
            SteerAfterRelease(Target(1),-1,3.24f);
            // Unlike shifts queued while running, a preset gear is a single
            // push-off. Sample actual ground speed, not the requested pace.
            void PresetStart(int gear,string scenario)
            {
                bool smooth=pace.Gear==gear && walkSpeed==0;
                float prior=0,lastGain=float.PositiveInfinity;
                float seconds=2+(gear-1)/3f;
                int frame=0;
                string samples="";
                for(int part=1;part<=6;part++)
                {
                    int until=Mathf.RoundToInt(fps*seconds*part/6);
                    for(;frame<until;frame++)
                    {
                        float old=walkSpeed;
                        MoveWalk(Vector2.up,1f/fps);
                        smooth&=walkSpeed>=old-.005f && walkSpeed-old<=13f/fps+.005f;
                    }
                    float kmh=walkSpeed*3.6f,gain=kmh-prior;
                    smooth&=gain>0 && gain<lastGain;
                    samples+=$" {kmh:F2}";
                    prior=kmh;
                    lastGain=gain;
                }
                Expect(smooth && pace.Gear==gear && Mathf.Abs(prior-Target(gear))<.1f &&
                    Mathf.Abs(walker.Gait-(3+(gear-1)/3f))<.01f,
                    $"gear {gear} {scenario} {fps}fps {seconds:F2}s km/h at sixths:{samples}");
            }
            for(int gear=2;gear<=4;gear++)
            {
                Travel(0);
                TapShift();
                PresetStart(gear,"preset");
                if(gear==4) break; // The camera checks below continue at full speed.
                if(gear==2) Release(3.71f,22.1f,5);
                else Release(4.23f,29.55f,6);
                PresetStart(gear,"restart");
                Resume(1.4f,1.75f);
                if(gear==2) Resume(3f,2.4f);
                else Resume(3.5f,2.75f);
            }
            var sprintStart=feet;
            UpdateWalkLook(true,Vector2.up,0);
            for(int i=0;i<fps;i++)
            {
                OrbitWalk(new Vector2(225f/fps,0),0);
                MoveWalk(Vector2.up,1f/fps);
            }
            Place();
            Expect(heading==straight && Mathf.Abs(feet.z-sprintStart.z)<.01f &&
                Mathf.Abs((sprintStart.x-feet.x)*3.6f-peak)<.1f && pace.Gear==4 &&
                Quaternion.Angle(cam.transform.rotation,Quaternion.Euler(WalkHomePitch,straight+180,0))<.1f,
                $"C orbit 540 degrees at {fps}fps, straight sprint {walkSpeed*3.6f:F2} km/h");
            bool stable=true;
            for(int i=0;i<fps/2;i++)
            {
                float before=Mathf.Abs(lookOffset.x);
                UpdateWalkLook(false,Vector2.up,1f/fps);
                MoveWalk(Vector2.up,1f/fps);
                stable&=Mathf.Abs(lookOffset.x)<=before+.001f && Mathf.Abs(heading-straight)<.01f;
            }
            Expect(stable && lookReturn==0 && pace.Gear==4 && Mathf.Abs(walkSpeed*3.6f-peak)<.1f,
                $"C smooth return preserves fourth gear at {fps}fps");
            Resume(.25f,.55f);
            Resume(1.4f,1.75f);
            Release(4.81f,38.65f,8);
            PresetStart(4,"restart");
            SteerAfterRelease(peak,1,4.81f);
            Travel(0);
            for(int i=0;i<7*fps;i++) MoveWalk(Vector2.up,1f/fps);
            // Re-press W during the last short steps, still in fourth.
            Resume(4.1f,3.05f);
            // Outside free look a brief correction still returns to centre.
            float sideStart=feet.z;
            for(int i=0;i<Mathf.RoundToInt(.1f*fps);i++) MoveWalk(diagonal,1f/fps);
            for(int i=0;i<Mathf.RoundToInt(.1f*fps);i++) MoveWalk(Vector2.up+Vector2.left,1f/fps);
            for(int i=0;i<fps/4;i++) MoveWalk(Vector2.up,1f/fps);
            Expect(Mathf.Abs(feet.z-sideStart)<.06f && Mathf.Abs(Mathf.DeltaAngle(heading,yaw))<.05f,
                $"steer reversal {fps}fps shift={feet.z-sideStart:F3}m");
            // Interrupt a partial return with the opposite key. It must steer
            // through centre without waiting for the original return to end.
            for(int i=0;i<Mathf.RoundToInt(.1f*fps);i++) MoveWalk(diagonal,1f/fps);
            for(int i=0;i<Mathf.RoundToInt(.1f*fps);i++) MoveWalk(Vector2.up,1f/fps);
            float partial=Mathf.DeltaAngle(yaw,heading);
            for(int i=0;i<Mathf.RoundToInt(.1f*fps);i++) MoveWalk(Vector2.up+Vector2.left,1f/fps);
            Expect(partial>.5f && Mathf.DeltaAngle(yaw,heading)<-.5f,
                $"steer takeover {fps}fps {partial:F2} -> {Mathf.DeltaAngle(yaw,heading):F2}");
            for(int i=0;i<fps;i++) MoveWalk(diagonal,1f/fps);
            float heldTurn=Mathf.DeltaAngle(yaw,heading);
            Expect(heldTurn>19 && heldTurn<28 && pace.Gear==4,
                $"steer hold {fps}fps angle={Mathf.DeltaAngle(yaw,heading):F1}");
            for(int i=0;i<fps;i++) MoveWalk(Vector2.zero,1f/fps,false);
            Expect(walkSpeed==0 && !pace.Coasting && walker.Gait==0,$"UI stops promptly {fps}fps");
            Travel(0);
            for(int i=0;i<7*fps;i++) MoveWalk(Vector2.up,1f/fps);
            UpdateWalkLook(true,Vector2.up,0);
            OrbitWalk(new Vector2(55,0),0);
            float watch=yaw+lookOffset.x;
            foreach(float side in new[]{1f,-1f})
            {
                float startHeading=heading;
                var turnKeys=new Vector2(side,1);
                // Unequal turns leave a different final bearing, so a return
                // to the original heading on C release cannot pass unnoticed.
                for(int i=0;i<Mathf.RoundToInt((side>0?.3f:.22f)*fps);i++)
                {
                    UpdateWalkLook(true,turnKeys,1f/fps);
                    MoveWalk(turnKeys,1f/fps);
                }
                float turned=heading;
                var turnEnd=feet;
                for(int i=0;i<fps/2;i++)
                {
                    UpdateWalkLook(true,Vector2.up,1f/fps);
                    MoveWalk(Vector2.up,1f/fps);
                }
                var line=Quaternion.Euler(0,turned,0)*V.forward;
                Expect(side*Mathf.DeltaAngle(startHeading,turned)>3 && Mathf.Abs(Mathf.DeltaAngle(turned,heading))<.02f &&
                    V.Dot((feet-turnEnd).normalized,line)>.9999f && Mathf.Abs(Mathf.DeltaAngle(watch,yaw+lookOffset.x))<.02f,
                    $"C straight after turn {side} at {fps}fps start={startHeading:F2} turn={turned:F2} end={heading:F2}");
            }
            float lastTurn=heading;
            for(int i=0;i<fps/2;i++)
            {
                UpdateWalkLook(false,Vector2.up,1f/fps);
                MoveWalk(Vector2.up,1f/fps);
            }
            Expect(lookOffset==Vector2.zero && Mathf.Abs(Mathf.DeltaAngle(lastTurn,heading))<.02f &&
                Mathf.Abs(Mathf.DeltaAngle(lastTurn,yaw))<.02f && pace.Gear==4,$"C follow new heading {fps}fps");
            for(int i=0;i<Mathf.RoundToInt(.1f*fps);i++)
            {
                UpdateWalkLook(true,diagonal,1f/fps);
                MoveWalk(diagonal,1f/fps);
            }
            float tapped=heading;
            UpdateWalkLook(false,Vector2.up,1f/fps);
            MoveWalk(Vector2.up,1f/fps);
            Expect(Mathf.DeltaAngle(lastTurn,tapped)>.5f && Mathf.Abs(Mathf.DeltaAngle(tapped,yaw))<.02f &&
                Mathf.Abs(Mathf.DeltaAngle(tapped,heading))<.02f,$"C and D released together {fps}fps");
            CheckWalkFollow(fps,Expect);
            CheckWalkJump(fps,Expect);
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
        yield return Advance(72,true);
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
        Expect(pace.Jogging && walkSpeed>0,"jog coasts after release");
        yield return Advance(100);
        Expect(walkSpeed==0 && pace.Jogging,"jog selection persists at rest");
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
        Expect(Mathf.Abs(Kmh(from,30)-Target(1))<.15f && Mathf.Abs(walker.Gait-3)<.01f,$"run {Kmh(from,30):F2} km/h");
        if(captureSpeedometer) Expect(speedometer.Tenths==Mathf.RoundToInt(Target(1)*10),"speedometer first gear");
        Shot("race");
        for(int gear=2;gear<=4;gear++)
        {
            TapShift();
            yield return Advance(90,true);
            Expect(pace.Gear==gear && Mathf.Abs(walkSpeed*3.6f-Target(gear))<.1f &&
                (!captureSpeedometer || speedometer.Gear==gear),$"gear {gear} at {walkSpeed*3.6f:F2} km/h");
        }
        from=feet;
        yield return Advance(30,true);
        Expect(Mathf.Abs(Kmh(from,30)-peak)<.15f && walker.Gait>3.99f && cam.fieldOfView>walkFov+4 &&
            radius>walkRadius+.35f,$"sprint {Kmh(from,30):F2} km/h FOV={cam.fieldOfView:F1}");
        Shot("sprint");
        if(captureSpeedometer)
        {
            // Render the nine combinations without moving the camera or the runner.
            Expect(speedometer.Tenths==Mathf.RoundToInt(peak*10),"speedometer fourth gear");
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
        Expect(turn>3 && turn<25 && turnBank>2 && walkSpeed<peak/3.6f-.1f,$"turn={turn:F2} bank={turnBank:F2}");
        Shot("bend");
        from=feet;
        // The preceding 0.15 s emergency turn has already shed 3.3 m/s.
        float afterBend=walkSpeed*3.6f;
        yield return Advance(7);
        Expect(walkSpeed>0 && torsoLean<0,"braking");
        yield return Advance(50);
        Expect(walkSpeed>1 && walker.Gait>1,"sprint still moving after 0.95 s");
        yield return Advance(95);
        Expect(walkSpeed>0 && walker.Gait>0 && walker.Gait<1.6f,"short steps after sprint");
        yield return Advance(75);
        Expect(walkSpeed>0 && walkSpeed<.1f,$"last short step after turn at {walkSpeed:F3}m/s");
        yield return Advance(6);
        float runout=V.Distance(from,feet);
        Expect(walkSpeed==0 && walker.Gait<.01f && Mathf.Abs(afterBend-51.28f)<.1f &&
            Mathf.Abs(runout-23.65f)<.35f && cam.fieldOfView==walkFov,
            $"settle after turn from {afterBend:F2} km/h in {runout:F2}m");
        Travel(0);
        heading=yaw=0;
        for(int i=0;i<30;i++) MoveWalk(Vector2.up,.09f);
        Expect(feet.z>114 && feet.z<115.72f && walkSpeed<.001f && Mathf.Abs(walker.Gait-2)<.01f,$"blocked sprint {feet.z:F2} speed={walkSpeed:F2} gait={walker.Gait:F2}");
        if(captureSpeedometer) Expect(speedometer.Tenths==0,"speedometer blocked");
        Travel(1);
        Expect(pace.Gear==4 && walkSpeed==0 && walker.Gait==0 && cam.fieldOfView==walkFov,"travel resets momentum and keeps pace");
        ChangeTime(2);
        yield return new WaitForSecondsRealtime(1.7f);
        yield return Advance(120,true);
        Expect(walkSpeed*3.6f>Target(3) && walkSpeed*3.6f<peak,"fourth gear accelerates through the lower gears");
        yield return Advance(60,true);
        Expect(Mathf.Abs(walkSpeed*3.6f-peak)<.1f && pace.Gear==4,"standing fourth gear reaches sprint in three seconds");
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
        var option=ui.CharactersList.content.GetComponentsInChildren<UmaUIContainer>(true).First(x=>x.Id=="1002");
        option.Button.onClick.Invoke();
        yield return null;
        ui.CostumeList.content.GetChild(0).GetComponent<UmaUIContainer>().Button.onClick.Invoke();
        yield return null;
        Expect(walking && AttachWalker() && racing && walker.CanRace && walker.Model!=previous && course==loaded && feet==location &&
            pace.Profile.id==1002 && Mathf.Abs(pace.Profile.kmh-720f/10.8f)<.001f,"change character and targets in place");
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
        Expect(pace.Profile.id==1003 && Mathf.Abs(walkSpeed*3.6f-2160f/35)<.15f && walker.Gait>3.99f,"type 3 sprint");
        bool widened=cam.fieldOfView>walkFov;
        ReleaseWalkPointer();
        ToggleWalk();
        Expect(!walkCursorFree && !shiftPending && !pace.Jogging && !racing && !UsesWalkEscape &&
            !lookingAround && lookOffset==Vector2.zero,"exit clears walk input");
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
        if(selectionCheck)
        {
            ToggleWalk();
            foreach(var canvas in canvases) if(canvas) canvas.enabled=true;
            if(!ui.SelectCharacterPannel.activeSelf) ui.ToggleUIPanel(ui.SelectCharacterPannel);
            yield return null;
            panel.Click("Gallery");
            yield return null;
            Expect(!course && !walking && panel.Misses==0 && ui.SelectCharacterPannel.activeSelf &&
                restored && restored.UmaAnimator.runtimeAnimatorController && restored.transform.position.sqrMagnitude<.01f,
                "selection explicit gallery restores character viewer");
        }
        else ExitCourse();
        Expect(!course && !worldReady && Shader.GetGlobalVector(DriftId)==Vector4.zero,"cleanup");
        Debug.Log("[ExploreCheck] failed="+failed);
        Application.Quit(failed==0?0:3);
    }
}

internal sealed partial class SapporoWalkSurface
{
    internal void CheckCourseGeometry(SapporoDetail details,System.Action<bool,string> expect)
    {
        // A quarter span avoids the centre support and sleeve. Check all
        // the bends as well as the straight with a probe from above.
        int samples=0,missing=0;
        float error=0;
        foreach(var span in details.rails)
        {
            V p=details.transform.TransformPoint(V.Lerp(span.a,span.b,.25f));
            float radius=Mathf.Max(.088f,span.radius+.012f);
            samples++;
            if(!world.Raycast(p+V.up*.45f,V.down,out var hit,.65f,1<<RailLayer,
                QueryTriggerInteraction.Ignore)) { missing++; continue; }
            error=Mathf.Max(error,Mathf.Abs(hit.point.y-(p.y-.057f+radius)));
        }
        expect(samples>1750 && missing==0 && error<.025f,
            $"running rails n={samples} missed={missing} maxTopError={error:F4}m");

        foreach(int side in new[]{-1,1})
        {
            const float line=115.7515f;
            bool ok=Snap(new V(68,0,line-side*1.25f),out var start);
            V stop=Move(start,V.forward*(side*3),out bool blocked);
            float gap=Mathf.Abs(stop.z-line)-Radius-Skin;
            expect(ok && blocked && Snap(stop,out _) && (line-stop.z)*side>0 &&
                Mathf.Abs(gap-.0955f)<.005f,$"rail side={side} outer radius={gap:F4} z={stop.z:F3}");
        }
        foreach(float x in new[]{83f,85,86})
        {
            bool ok=Snap(new V(x,0,103),out var start);
            V end=Move(start,V.forward*38);
            V back=Move(end,V.back*38);
            expect(ok && Mathf.Abs(end.z-141)<.02f && V.Distance(back,start)<.03f,
                $"track opening x={x} end={end:F3} back={back:F3}");
        }
        expect(Snap(new V(78.855f,0,159.65f),out var door) && !Headroom(door,1.2f) &&
            Headroom(new V(78.855f,0,156),1.2f),"low lintel occupies only the doorway");
        // The seat back is higher than its seat, with room on the far side.
        // Do not grant rail assistance, extra speed, or a clipped landing.
        foreach(int fps in new[]{30,60,144})
        foreach(float speed in new[]{SapporoWalker.Jog,14f})
        {
            float dt=1f/fps;
            var jump=new SapporoWalker.JumpState();
            jump.Begin(speed);
            jump.Step(jump.Load,speed);
            float z=138.76f-speed*jump.Duration*.5f;
            bool ok=Snap(new V(106,0,z),out var start);
            V stop=Move(start,V.forward*6,out bool blocked);
            V pos=start;
            for(int i=0;i<fps && jump.Airborne;i++)
            {
                float t=Mathf.Min(dt,-jump.After);
                V next=MoveAir(pos,V.forward,t,true,V.zero,ref jump,out _);
                ok&=!jump.Pass.Assisted && Mathf.Abs(next.z-pos.z-speed*t)<.001f;
                pos=next;
                jump.Step(t,speed);
            }
            expect(ok && blocked && stop.z<138.5f && pos.z>139.35f && Snap(pos,out _),
                $"bench run and jump {fps}fps {speed:F1}m/s from={start.z:F3} stop={stop.z:F3} land={pos.z:F3}");
        }
    }

    // Optional local survey of the two circuits. Each row is a world X/Z pair
    // in metres, with the starting point repeated at the end to close the lap.
    internal void CheckRoutes(string folder,System.Action<bool,string> expect)
    {
        var culture=System.Globalization.CultureInfo.InvariantCulture;
        foreach(var lane in new[]{"turf","dirt"})
        {
            var points=File.ReadAllLines(Path.Combine(folder,lane+".txt")).Select(row=>{
                var pair=row.Split(' ');
                return new V(float.Parse(pair[0],culture),0,float.Parse(pair[1],culture));
            }).ToArray();
            int count=points.Length-1;
            foreach(int offset in new[]{-6,-3,0,3,6})
            {
                V feet=V.zero;
                float maxError=0;
                int i=0;
                for(;i<=count;i++)
                {
                    var dir=(points[(i+3)%count]-points[(i+count-3)%count]).normalized;
                    V target=points[i]+V.Cross(V.up,dir)*offset;
                    if(i==0 && !Snap(target,out feet)) break;
                    feet=Move(feet,target-feet);
                    maxError=Mathf.Max(maxError,V.ProjectOnPlane(feet-target,V.up).magnitude);
                    if(maxError>.03f) break;
                }
                expect(count>1000 && i==points.Length,
                    $"lap {lane} offset={offset} samples={i} maxError={maxError:F4}m end={feet:F3}");
            }
        }
    }
}
