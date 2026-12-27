using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene {
    // Explicit, local-only harness for the shipping selector and walker.
    IEnumerator KyotoChecks(){
        Debug.unityLogger.logEnabled=true;testing=true;
        var args=Environment.GetCommandLineArgs();
        string Arg(string name,string fallback=""){int i=Array.IndexOf(args,name);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
        string root=Arg("-kyoto-qa"),tag=Arg("-kyoto-pass","trial");
        if(!KyotoActive||!Directory.Exists(root)||string.IsNullOrWhiteSpace(tag)||tag.IndexOfAny(Path.GetInvalidFileNameChars())>=0||
           tag.Contains("..")||tag=="."||File.Exists(Path.Combine(root,tag,"shots.csv"))){
            Debug.LogError("[KyotoQA] no live track or survey");Application.Quit(3);yield break;
        }
        var dir=Path.Combine(root,tag);Directory.CreateDirectory(dir);
        bool photos=!args.Contains("-motion-only"),full=!args.Contains("-photos-only"),fast=args.Contains("-short");
        int fails=0;
        void Expect(bool v,string msg){
            if(!v)fails++;
            Debug.Log("[KyotoQA] "+(v?"OK ":"FAILED ")+msg);
        }
        float F(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
        V Vec(string[] a,int i)=>new V(F(a[i]),F(a[i+1]),F(a[i+2]));
        IEnumerable<string[]> Rows(string name)=>File.ReadLines(Path.Combine(root,name)).Skip(1).Where(l=>l.Trim().Length>0).Select(l=>l.Split(','));
        Debug.Log($"[KyotoQA] {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} profile={ResourceProfiles.Selected}");
        Expect(KyotoActive&&hanshin.Architecture.Yodo&&hanshin.Architecture.HasScreen&&hanshin.WalkRailTops.Count>500,"Yodo geometry, timing and fixed running rails");
        Expect(Screen.width==2560&&Screen.height==1440,"2K camera");
        yield return null;
        if(args.Contains("-test-select")){
            yield return KyotoSwitches(dir,Expect);
            Debug.Log($"[KyotoQA] Finish selector faults={fails}");Close();Application.Quit(fails==0?0:4);yield break;
        }
        if(args.Contains("-kyoto-perf")){yield return KyotoPerformance(dir);yield break;}
        foreach(var c in FindObjectsOfType<Canvas>())c.enabled=false;
        hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetAA(0);
        var routeSets=new Dictionary<string,V[]>();
        var folders=new[]{"Track","Gate","Stand","Park","Horse","Plaza","Apron","Hedges","Rails","Ground"};
        foreach(var folder in folders){
            if(args.Contains("-track-test")&&folder!="Track")continue;
            var csv=folder+"/routes.csv";
            if(!File.Exists(Path.Combine(root,csv)))continue;
            foreach(var g in Rows(csv).GroupBy(t=>t[0])){
                var pts=g.Select(a=>Vec(a,1)).ToArray();
                routeSets.Add(g.Key,pts);
                if(folder!="Track"&&folder!="Horse"&&pts.Length>1&&V.Distance(pts[0],pts.Last())>.65f)
                    routeSets.Add("back-"+g.Key,pts.Reverse().ToArray());
            }
        }
        if(File.Exists(Path.Combine(root,"Track/groves.csv"))){
            foreach(var g in Rows("Track/groves.csv").GroupBy(t=>t[0])){
                var pts=g.Select(a=>Vec(a,1)).ToArray();
                routeSets.Add(g.Key,pts);
                routeSets.Add("back-"+g.Key,pts.Reverse().ToArray());
            }
        }
        if(File.Exists(Path.Combine(root,"Track/official.csv")))
            foreach(var g in Rows("Track/official.csv").GroupBy(t=>t[0]))
                routeSets.Add(g.Key,g.Select(a=>Vec(a,1)).ToArray());
        if(args.Contains("-sprint"))foreach(var pair in routeSets.Where(p=>p.Key.StartsWith("lap-")).ToArray())
            routeSets.Add("pace-"+pair.Key.Substring(4),pair.Value);
        if(args.Contains("-starts")&&File.Exists(Path.Combine(root,"Track/starts.csv")))
            foreach(var g in Rows("Track/starts.csv").GroupBy(t=>t[0]))
                routeSets.Add(g.Key,g.Select(a=>Vec(a,1)).ToArray());
        bool brisk=!args.Contains("-slow");
        int samples=Arg("-kyoto-msaa")=="8"?8:Arg("-kyoto-msaa")=="1"?1:4;
        using(var frames=new CheckFrames(cam,true,samples)){
            void Shot(string n){
                if(!photos)return;
                Place();hanshinClimate.SyncCamera();hanshin.KyotoImmediate(cam);
                frames.Draw();
                var t=frames.Capture();
                if(n.StartsWith("finish-")||n.StartsWith("portrait-"))File.WriteAllBytes(Path.Combine(dir,n+".png"),t.EncodeToPNG());
                else File.WriteAllBytes(Path.Combine(dir,n+".jpg"),t.EncodeToJPG(97));
                Destroy(t);
            }
            void Eye(string n,V p,V q,float f){
                focus=q;V d=q-p;radius=d.magnitude;d.Normalize();
                yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;pitch=-Mathf.Asin(d.y)*Mathf.Rad2Deg;
                cam.fieldOfView=f;Shot(n);
            }
            if(photos&&!args.Contains("-focus-test")){
                Overview();Shot("overview");
                Eye("south",new V(-289,117,-196),new V(-68,9,166),56);
                Eye("above",new V(-330,640,-530),new V(-52,0,39),61);
                Eye("home",new V(-210,1.61f,152),new V(80,6,122),44);
                foreach(var folder in folders){
                    if(args.Contains("-field-views")&&Array.IndexOf(folders,folder)<6)continue;
                    var csv=folder+"/shots.csv";
                    if(!File.Exists(Path.Combine(root,csv)))continue;
                    foreach(var a in Rows(csv)){
                        if(Arg("-view-filter")!=""&&!a[0].Contains(Arg("-view-filter")))continue;
                        Eye(a[0],Vec(a,1),Vec(a,4),F(a[7]));yield return null;
                    }
                }
                if(args.Contains("-surface-test")){
                    // Identical locations in every weather setting, including
                    // a view from either side of a real upper-tier pane.
                    foreach(var state in new[]{(0,1),(0,0),(1,1),(2,1),(3,1),(0,2),(0,3)}){
                        hanshinClimate.SetWeather(state.Item1,true);
                        hanshinClimate.SetTime(state.Item2,true);
                        string suffix="-"+state.Item1+"-"+state.Item2;
                        foreach(string file in new[]{"Track","Hedges","Ground"})
                            foreach(var a in Rows(file+"/shots.csv")){
                                if(a[0]!="kyoto-dirt-macro"&&a[0]!="kyoto-turf-macro"&&
                                    a[0]!="HedgeLowMound"&&a[0]!="HedgeOuter"&&a[0]!="Surface-station")continue;
                                Eye("Light-"+a[0]+suffix,Vec(a,1),Vec(a,4),F(a[7]));
                                yield return null;
                            }
                        Eye("Light-Goal"+suffix,YodoLocal(59.3f,36.05f,11.25f),YodoLocal(70,30.8f,10.98f),53);
                        Eye("Light-Bowl"+suffix,YodoLocal(65,28.11f,11.26f),YodoLocal(69,31.01f,11.4f),63);
                        yield return null;
                    }
                    hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);
                }
                Eye("goal-side",new V(-98,4,97),new V(-36,20,204),54);
                Eye("station-side",new V(-286,2,168),new V(-245,17,246),58);
                Eye("vision",new V(-55,4,131),hanshin.BoardFocus,46);
                Eye("pond",new V(7,25,3),hanshin.TreeFocus,55);
                foreach(int w in new[]{1,2,3,0}){
                    hanshinClimate.SetWeather(w,true);hanshinClimate.SetTime(w==0?2:1,true);
                    Eye("climate-"+w,new V(-224,3.4f,152),new V(-114,16,207),49);
                    yield return null;
                }
                hanshinClimate.SetTime(3,true);
                Eye("vision-night",new V(-46,3,131),hanshin.BoardFocus,45);
                Eye("vision-aux-night",new V(-243,4,133),new V(-269.1555f,8.44919f,74.4168f),36);
                Eye("stands-night",new V(-224,3.4f,152),new V(-114,16,207),49);
                foreach(string folder in new[]{"Stand","Gate","Horse"}){
                    string csv=folder+"/shots.csv";
                    if(!File.Exists(Path.Combine(root,csv)))continue;
                    foreach(var a in Rows(csv)){
                        if(a[0]=="Goal-2F"||a[0]=="Station-7F"||a[0]=="yodo-way"||a[0].EndsWith("Lining")){
                            Eye(a[0]+"-night",Vec(a,1),Vec(a,4),F(a[7]));yield return null;
                        }
                    }
                }
                hanshinClimate.SetTime(1,true);cam.fieldOfView=50;
            }
            if(full){
                if(CanUseLocalRunnerForProof())ToggleWalk();
                Expect(walking&&walker!=null&&walker.Animated&&surface!=null,"animated local avatar in production exploration");
                if(walking && walker!=null && surface!=null){
                    yield return null;
                    using(var marks=new StreamWriter(Path.Combine(dir,"stops.csv"))){
                        marks.WriteLine("stop,feetX,Y,Z,snap,cover,head,body,view");
                        for(int k=0;k<ActiveWalkSpots.Length;k++){
                            var spot=ActiveWalkSpots[k];
                            Travel(k);MoveWalk(Vector2.zero,0);
                            var head=walker.Model.HeadBone.transform.position;
                            bool placed=walkSpot==k&&V.Distance(feet,spot.point)<.4f;
                            bool clear=surface.ClearBody(feet),headOK=surface.WingHeadClear(head),view=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                            bool roof=hanshin.Architecture.Sheltered(head);
                            marks.WriteLine($"{spot.en},{feet.x:F3},{feet.y:F3},{feet.z:F3},{placed},{roof},{headOK},{clear},{view}");
                            if(!placed||!headOK||!clear||!view)Expect(false,"Stop "+k+" "+spot.en+" "+feet+" "+surface.TokyoContact(spot.point,V.forward));
                            if(photos&&placed&&!args.Contains("-focus-test")){Shot("stop-"+k.ToString("00"));yield return null;}
                        }
                    }
                    if(photos){
                        Travel(0);yield return null;V savedFeet=feet;
                        for(int k=0;k<4;k++){
                            int id=hanshin.CycleGuide();
                            Expect(id==(k==3?-1:k)&&V.Distance(savedFeet,feet)<.001f,"practice marks "+k);
                            if(k==0)Shot("practice-inner");
                        }
                    }
                    using(var log=new StreamWriter(Path.Combine(dir,"avatar.csv")))
                    using(var summary=new StreamWriter(Path.Combine(dir,"routes.csv"))){
                        log.WriteLine("run,frame,leg,u,n,height,clear,supported,distance,speed,headClear,viewClear,follow,headY");
                        summary.WriteLine("run,legs,expected,steps,distance,endGap,rise,body,head,view,ok");
                        foreach(var pair in routeSets){
                            string name=pair.Key;
                            if(Arg("-only")!=""&&!Arg("-only").Split(',').Any(prefix=>name.StartsWith(prefix)))continue;
                            bool sprint=name.StartsWith("pace-"),lap=sprint||name.StartsWith("lap-")||name.StartsWith("measure-");
                            if(fast&&lap)continue;
                            if(name.StartsWith("turf")||name.StartsWith("dirt")){
                                StopWalk();
                                bool dirt=name.StartsWith("dirt");int length=int.Parse(name.Substring(4).Split('-')[0]);
                                int loop=name.EndsWith("-inner")?2:name.EndsWith("-outer")?3:0;
                                int gate=Array.FindIndex(Choices,a=>a.dirt==dirt&&a.routes.Any(t=>t.distance==length&&(loop==0||t.loop==loop)));
                                if(gate<0)gate=Array.FindIndex(Choices,a=>a.dirt==dirt&&a.routes.Any(t=>t.distance==length));
                                if(gate<0){Expect(false,name+" not in selector");continue;}
                                SetGate(gate,false);
                                var opts=Choices[gate].routes;
                                int ix=Array.FindIndex(opts,a=>a.distance==length&&(loop==0||a.loop==loop));
                                SelectRoute(ix<0?Array.FindIndex(opts,a=>a.distance==length):ix);
                                Expect(startObject&&CurrentRoute.distance==length,"start visible "+name+" loop="+CurrentRoute?.loop);
                                if(startObject&&photos){Shot("gate-"+name);yield return null;}
                                SetStart(false);
                                Expect(hanshin.Architecture.VisionCourse.x==length,"live selection "+name);
                                ToggleWalk();
                                if(!walking){Expect(false,"walk "+name);break;}
                            }
                            var route=pair.Value;
                            if(!surface.Snap(route[0],out V start)||Mathf.Abs(start.y-route[0].y)>.42f){
                                Expect(false,"start "+name+" "+route[0].ToString("F3")+" "+surface.TokyoContact(route[0],V.forward));continue;
                            }
                            HanshinProofPose(start,V.ProjectOnPlane(route[1]-start,V.up).normalized);
                            hanshin.Architecture.ResetVision();
                            if(sprint)pace.ToggleMode(0);else if(lap)pace.Shift(0);
                            int count=0,legs=0,bad=0,heads=0,cuts=0;
                            double distance=0;float rise=0;
                            void Record(int leg,float speed){
                                bool clear=surface.ClearBody(feet),supported=surface.Snap(feet,out var support)&&Mathf.Abs(feet.y-support.y)<.244f;
                                V head=walker.Model.HeadBone.transform.position;
                                bool headOK=surface.WingHeadClear(head),viewOK=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                                if(!clear||!supported)bad++;if(!headOK)heads++;if(!viewOK)cuts++;
                                if((!clear||!supported||!headOK||!viewOK)&&bad+heads+cuts<3)
                                    Debug.Log($"[KyotoIssue] {name} step={count} leg={leg} feet={feet:F3} clear={clear} supported={supported} head={headOK} view={viewOK} {surface.TokyoContact(feet,Quaternion.Euler(0,heading,0)*V.forward)}");
                                log.WriteLine(FormattableString.Invariant($"{name},{++count},{leg},{feet.x:F5},{feet.z:F5},{feet.y:F5},{clear},{supported},{distance:F5},{speed:F5},{headOK},{viewOK},{radius:F3},{head.y:F3}"));
                            }
                            MoveWalk(Vector2.zero,0);Record(1,0);
                            for(int i=1;i<route.Length;i++){
                                V d=V.ProjectOnPlane(route[i]-feet,V.up);float len=d.magnitude;d.Normalize();
                                V from=feet;
                                // A waypoint supplies just a steering angle. No warping or velocity reset.
                                yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
                                int stalled=0;
                                for(int j=0;j<Mathf.CeilToInt(len*75)+120 && V.Dot(feet-from,d)<len-(lap?.041f:.052f);j++){
                                    if(!lap){
                                        V toward=route[i]-feet;
                                        if(brisk){
                                            // Shift to a jog for open runs. Slow down in advance of
                                            // a turn without changing velocity or snapping the pose.
                                            float span=V.ProjectOnPlane(toward,V.up).magnitude;
                                            if(pace.Jogging?span<5.35f:span>8.2f)pace.Shift(walkSpeed);
                                        }
                                        yaw=Mathf.Atan2(toward.x,toward.z)*Mathf.Rad2Deg;
                                    }
                                    V before=feet; MoveWalk(Vector2.up,1f/60);
                                    float step=V.ProjectOnPlane(feet-before,V.up).magnitude;distance+=step;
                                    rise=Mathf.Max(rise,Mathf.Abs(feet.y-before.y));
                                    Record(i,step*60);
                                    stalled=step<.00008f?stalled+1:0;
                                    if(stalled>40)break;
                                    if(count%260==0){Place();yield return null;}
                                    if(photos&&!lap&&j==20&&i==1&&!name.StartsWith("back-")){Shot("walk-"+name);yield return null;}
                                    if(photos&&lap&&i%94==4&&j==10){Shot(name+"-"+i);yield return null;}
                                }
                                if(V.ProjectOnPlane(feet-route[i],V.up).magnitude>(lap?.65f:.34f)||Mathf.Abs(feet.y-route[i].y)>(lap?.15f:.48f)){
                                    Debug.Log($"[KyotoIssue] stop {name} leg={i} at {feet:F3} target {route[i]:F3} "+surface.TokyoContact(feet,d));
                                    Shot("issue-"+name);break;
                                }
                                legs++;
                            }
                            float gap=V.Distance(route.Last(),feet);
                            var board=hanshin.Architecture.VisionRun;
                            bool ok=legs==route.Length-1&&bad+heads+cuts==0&&Math.Abs(board.x-distance)<.15;
                            summary.WriteLine(FormattableString.Invariant($"{name},{legs},{route.Length-1},{count},{distance:F4},{gap:F4},{rise:F4},{bad},{heads},{cuts},{ok}"));
                            summary.Flush();log.Flush();
                            Expect(ok,$"{name} legs={legs}/{route.Length-1} travel={distance:F3} board={board.x:F3} end={gap:F3} body={bad} head={heads} view={cuts}");
                            if(photos&&lap)Eye("time-"+name,new V(-63,5,133),hanshin.BoardFocus,43);
                            yield return null;
                        }
                    }
                    if(walking&&photos&&ActiveWalkSpots.Length>18&&(Arg("-only")==""||Arg("-only").Contains("face"))){
                        var pass=walker.WeatherCoat.FaceLight;
                        using(var f=new StreamWriter(Path.Combine(dir,"faces.csv"))){
                            f.WriteLine("location,weather,covered,gain,sky,slots");
                            foreach(var k in new[]{0,6,13,18}){
                                Travel(k);
                                yield return null;
                                walker.Freeze(true);
                                foreach(int w in new[]{0,1,2,3}){
                                    weather=w;hanshinClimate.SetWeather(w,true);MoveWalk(Vector2.zero,0);
                                    focus=walker.Model.HeadBone.transform.position+V.up*(.074f*walker.Model.BodyScale);
                                    cam.fieldOfView=36;radius=1.14f;pitch=0;yaw=heading+180;
                                    bool covered=hanshin.Architecture.Sheltered(focus);
                                    float air=SapporoRunnerFaceLight.WeatherGain(hanshinClimate.Climate,hanshinClimate.Daylight);
                                    int startDraws=pass.DrawnSlots;Shot($"face-{k}-{w}");
                                    int draws=pass.DrawnSlots-startDraws;
                                    f.WriteLine($"{k},{w},{covered},{pass.Gain:F4},{air:F4},{draws}");
                                    float prior=KyotoBaseFaceGain(air,covered?1f:0f,hanshinClimate.Climate.z,hanshinClimate.Daylight.z);
                                    bool lift=!covered&&(w==1||w==3);
                                    bool bounded=draws==(w==0?0:1) && (lift?
                                        pass.Gain>prior && pass.Gain<=prior*1.0651f && pass.Gain<1f:
                                        Mathf.Abs(pass.Gain-prior)<.0001f);
                                    Expect(covered==(k!=0)&&bounded,"face "+k+" "+w+" "+pass.Gain);
                                }
                                walker.Freeze(false);
                            }
                        }
                        weather=0;hanshinClimate.SetWeather(0,true);cam.fieldOfView=50;
                    }
                    if(walking&&File.Exists(Path.Combine(root,"Park/jumps.csv"))&&!args.Contains("-no-jump")&&(Arg("-only")==""||Arg("-only").Contains("jump"))){
                        var jumps=Rows("Park/jumps.csv").Select(a=>(p:Vec(a,1),dir:new V(F(a[4]),0,F(a[5])),depth:F(a[7]))).ToArray();
                        Expect(jumps.Length>=8,"obstacle survey");
                        float angle=F(Arg("-approach-deg","0"));
                        yield return TokyoJumps(dir,jumps.Take(8).ToArray(),Expect,Shot,angle);
                        if(jumps.Length==9){
                            yield return KyotoBank(dir,jumps[8].p,jumps[8].dir,Expect,Shot);
                            yield return KyotoBank(dir,jumps[8].p,-jumps[8].dir,Expect,Shot);
                        }
                    }
                    if(args.Contains("-kyoto-finish-test")&&walking&&photos)
                        yield return KyotoFinishChecks(dir,Expect,Shot);
                    if(args.Contains("-kyoto-face-pairs")&&walking&&photos)
                        yield return KyotoFacePairs(dir,Expect,Shot);
                    if(args.Contains("-surface-test")&&walking)
                        yield return KyotoPaneChecks(dir,Expect,Shot);
                    if(args.Contains("-field-test")&&walking)
                        yield return KyotoVaultChecks(root,dir,Expect,Shot,args.Contains("-field-rates"));
                    StopWalk();
                }
            }
        }
        Debug.Log($"[KyotoQA] Finish faults={fails}");Close();Application.Quit(fails==0?0:4);
    }
    // Same frozen pose and sky. The only switch between the images is
    // runner coverage in the course composite. Save the resolved R8 as well
    // so that arbitrary differences outside visible geometry can be tested.
    IEnumerator KyotoFinishChecks(string dir,Action<bool,string> expect,Action<string> shot){
        var mask=walker.KyotoMask;
        if(mask==null){expect(false,"runner coverage unavailable");yield break;}
        void Pair(string name,float angle,bool portrait=false){
            var model=walker.Model;
            focus=portrait?model.HeadBone.transform.position+V.up*(.074f*model.BodyScale):
                feet+V.up*(1.12f*model.BodyScale);
            cam.fieldOfView=36;radius=portrait?1.16f:2.06f;pitch=0;yaw=heading+180+angle;
            string key="finish-"+name;
            try{mask.Bypass=true;shot(key+"-before");}
            finally{mask.Bypass=false;}
            int before=mask.Draws;
            shot(key+"-after");
            var tex=mask.Coverage;
            expect(mask.Draws>before && tex && tex.width==2560 && tex.height==1440 && surface.ClearBody(feet),
                $"runner {name} opaque={mask.Draws-before} coverage={tex?.width}x{tex?.height} samples={tex?.antiAliasing}");
            if(!tex)return;
            RenderTexture active=RenderTexture.active;
            var copy=RenderTexture.GetTemporary(tex.width,tex.height,0,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Linear);
            var read=new Texture2D(tex.width,tex.height,TextureFormat.RGB24,false,true);
            try{
                Graphics.Blit(tex,copy);RenderTexture.active=copy;
                read.ReadPixels(new Rect(0,0,tex.width,tex.height),0,0);
                File.WriteAllBytes(Path.Combine(dir,key+"-mask.png"),read.EncodeToPNG());
            }finally{
                RenderTexture.active=active;Destroy(read);RenderTexture.ReleaseTemporary(copy);
            }
        }
        weather=0;hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);
        Travel(0);yield return null;pace.ToggleMode(0);
        // Let the avatar's LateUpdate and physics finish every pose before
        // measuring it. A batch of locomotion steps in one render frame
        // leaves the head and hair at the previous animation sample.
        var origin=feet;
        bool clear=true;
        for(int i=1;i<=105;i++){
            MoveWalk(Vector2.up,1f/60);
            clear&=surface.ClearBody(feet) && surface.WingHeadClear(walker.Model.HeadBone.transform.position);
            Place();yield return null;
            if(i!=90 && i!=105)continue;
            var saved=(focus,yaw,pitch,radius,cam.fieldOfView);
            walker.Freeze(true);
            try{
                if(i==90){Pair("left",-56);Pair("right",43);Pair("cheek",36,true);}
                else Pair("stride",-31);
            }finally{
                walker.Freeze(false);
                (focus,yaw,pitch,radius,cam.fieldOfView)=saved;
            }
        }
        expect(walkSpeed>2 && clear && V.Distance(origin,feet)>4,
            $"Kyoto close-up in motion {walkSpeed:F2} m/s, {V.Distance(origin,feet):F2} m, 105 frames");
        Travel(6);yield return null;walker.Freeze(true);
        Pair("stand",-28);
        weather=3;hanshinClimate.SetWeather(weather,true);MoveWalk(Vector2.zero,0);
        Pair("snow",25);
        walker.Freeze(false);
        Travel(13);yield return null;walker.Freeze(true);
        weather=2;hanshinClimate.SetWeather(weather,true);MoveWalk(Vector2.zero,0);
        Pair("rain",-38,true);
        hanshinClimate.SetTime(3,true);Pair("night",24);
        walker.Freeze(false);
        weather=0;hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);cam.fieldOfView=50;
    }
    // Render both versions before the next frame, with identical posture,
    // weather, sky and camera. The second draw always uses the live callback.
    IEnumerator KyotoFacePairs(string dir,Action<bool,string> expect,Action<string> shot){
        var coat=walker.WeatherCoat;
        var face=walker.Model.FaceRenderer;
        using(var csv=new StreamWriter(Path.Combine(dir,"face-pairs.csv"))){
            csv.WriteLine("place,weather,hour,cover,sky,previous,current,draws");
            foreach(string place in new[]{"apron","gallery","turf"}){
                bool indoor=place=="gallery",turf=place=="turf";
                V point=turf?ActiveWalkSpots[0].point:indoor?YodoLocal(65.5f,33.8f,9.6f):YodoLocal(74,-.8f,0);
                if(!surface.Snap(point,out V start)||Mathf.Abs(start.y-point.y)>.04f){
                    expect(false,place+" standing height");continue;
                }
                V aim=indoor?YodoLocal(65.5f,34.8f,9.6f):YodoLocal(73.7f,-1.8f,0);
                if(turf)Travel(0);else HanshinProofPose(start,aim-point);
                yield return null;
                walker.Freeze(true);
                foreach(var state in new[]{(0,1),(1,1),(2,1),(3,1),(3,2),(3,3),(2,3)}){
                    weather=state.Item1;
                    hanshinClimate.SetWeather(weather,true);hanshinClimate.SetTime(state.Item2,true);
                    if(turf){
                        // Let the real wet/snow overlay settle before comparing
                        // face gain, so clothing, arms and hair are in frame.
                        for(int i=0;i<180;i++){MoveWalk(Vector2.zero,1f/60);yield return null;}
                        if(weather==3)expect(coat.State.Snow>.99f,"snow coat settled");
                    }
                    MoveWalk(Vector2.zero,0);
                    focus=turf?feet+V.up*(1.10f*walker.Model.BodyScale):
                        walker.Model.HeadBone.transform.position+V.up*(.074f*walker.Model.BodyScale);
                    cam.fieldOfView=36;radius=turf?2.26f:1.14f;pitch=0;yaw=heading+180;
                    V head=feet+V.up*(1.76f*walker.Model.BodyScale+walker.Jump.Height);
                    float cover=hanshin.Architecture.FaceCover(head);
                    float air=SapporoRunnerFaceLight.WeatherGain(hanshinClimate.Climate,hanshinClimate.Daylight);
                    float before=KyotoBaseFaceGain(air,cover,hanshinClimate.Climate.z,hanshinClimate.Daylight.z);
                    string key=$"portrait-{place}-{weather}-{state.Item2}";
                    try{
                        coat.BindFaceLight(face,()=>before);
                        shot(key+"-before");
                    }finally{coat.BindFaceLight(face,RunnerFaceGain);}
                    shot(key+"-after");
                    var pass=coat.FaceLight;
                    float gain=pass.Gain;
                    bool lift=!indoor&&(weather==1||weather==3)&&state.Item2!=3;
                    bool bounded=pass.DrawnSlots==(weather==0?0:1) && (lift?
                        gain>before && gain<=before*1.0651f && gain<1f:Mathf.Abs(gain-before)<.0001f);
                    expect(bounded&&Mathf.Abs(cover-(indoor?1:0))<.01f&&surface.ClearBody(feet),
                        $"face pair {key} cover={cover:F3} {before:F4} to {gain:F4}");
                    csv.WriteLine(FormattableString.Invariant($"{place},{weather},{state.Item2},{cover:F4},{air:F4},{before:F4},{gain:F4},{pass.DrawnSlots}"));
                    yield return null;
                }
                walker.Freeze(false);
            }
        }
        weather=0;hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);cam.fieldOfView=50;
    }
    IEnumerator KyotoBank(string dir,V p,V d,Action<bool,string> check,Action<string> shot){
        using(var trace=new StreamWriter(Path.Combine(dir,d.x<0?"bank.csv":"bank-reverse.csv"))){
            trace.WriteLine("frame,progress,height,air,body,head,view");
            if(!surface.Snap(p-d*26,out V start)){check(false,"bank spawn");yield break;}
            HanshinProofPose(start,d);pace.ToggleMode(0);
            float Pos()=>V.Dot(feet-p,d);
            bool pressed=false,peak=false,clear=true;
            for(int i=0;i<460&&Pos()<18;i++){
                if(!pressed&&Pos()+7.95f>-.378f*walkSpeed)pressed=TryWalkJump(Vector2.up);
                MoveWalk(Vector2.up,1f/60);
                var state=walker.Jump;
                bool valid=surface.ClearBody(feet+V.up*state.Height);
                bool headOK=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                bool view=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                if(!peak&&!state.Airborne&&Mathf.Abs(Pos())<7.92f&&feet.y-p.y>.6f){peak=true;shot(d.x<0?"bank":"bank-reverse");}
                clear&=valid&&headOK&&view;
                trace.WriteLine($"{i},{Pos():F4},{feet.y:F4},{state.Height:F4},{valid},{headOK},{view}");
                if(i%72==0)yield return null;
            }
            check(peak&&clear&&Pos()>=17.9f&&surface.Snap(feet,out var last)&&V.Distance(feet,last)<.08f,$"bank peak={peak} clear={clear} position={Pos():F2} feet={feet:F3}");
        }
    }
    IEnumerator KyotoSwitches(string path,Action<bool,string> expect){
        panel.Show();yield return null;
        IEnumerator SelectFromPanel(string id){
            panel.Click("Tracks");yield return null;
            var sorted=Courses.Keys.OrderBy(x=>x).ToArray();
            int from=Array.IndexOf(sorted,selected)/8,to=Array.IndexOf(sorted,id)/8;
            while(from!=to){panel.Click(from<to?"Next":"Prev");from+=from<to?1:-1;yield return null;}
            panel.Click("Option"+Array.IndexOf(sorted,id));yield return null;
        }
        var original=course;
        foreach(int w in new[]{2,3,1,0}){
            panel.Click("Weather"+w);yield return null;
            expect(course==original&&weather==w&&KyotoActive&&hanshinClimate.Weather==w,"persistent camera and course, weather "+w);
        }
        HanshinNativeToggle();yield return null;
        expect(!KyotoActive&&course&&selected=="10008","F8 restores native course");
        HanshinNativeToggle();yield return null;
        expect(KyotoActive,"F8 restores Kyoto");
        yield return SelectFromPanel("10009");expect(selected=="10009"&&HanshinNativeActive&&!hanshin.Tokyo,"Hanshin selector");
        yield return SelectFromPanel("10006");expect(selected=="10006"&&TokyoActive,"Tokyo selector");
        yield return SelectFromPanel("10001");expect(selected=="10001"&&course&&details&&!hanshin,"Sapporo selector");
        yield return SelectFromPanel("10008");expect(KyotoActive&&FindObjectsOfType<HanshinDetail>().Length==1,"Kyoto selector return");
        if(KyotoActive){
            panel.Click("Weather2");yield return null;yield return new WaitForSecondsRealtime(2.3f);
            expect(hanshinClimate.Climate.y>.98f,"rain settles");
            ToggleWalk();yield return null;
            expect(walking&&walker!=null&&walker.Animated,"walker reattached after switching");
            var active=walker?.KyotoMask;
            using(var view=new CheckFrames(cam,true)){
                Place();hanshinClimate.SyncCamera();view.Draw();
                expect(active!=null&&active.Draws>0&&active.Coverage,"Kyoto mask after course switch");
                StopWalk();
                expect(active!=null&&!active.Coverage,"release Kyoto mask on exit");
                ToggleWalk();
                Place();hanshinClimate.SyncCamera();view.Draw();
                expect(walker?.KyotoMask!=null&&walker.KyotoMask!=active&&walker.KyotoMask.Draws>0,
                    "fresh Kyoto mask on reentry");
                StopWalk();
            }
        }
    }
    IEnumerator KyotoPerformance(string path){
        if(Application.isBatchMode||!CanUseLocalRunnerForProof()){Application.Quit(3);yield break;}
        Application.runInBackground=true;
        ToggleWalk();
        if(!walking){Application.Quit(3);yield break;}
        using(var w=new StreamWriter(Path.Combine(path,"milliseconds.csv"))){
            w.WriteLine("leg,frame,ms,X,Y,Z");
            int[] spots=Environment.GetCommandLineArgs().Contains("-gallery")?
                new[]{0,9,11}.Concat(Enumerable.Range(18,ActiveWalkSpots.Length-18)).Distinct().ToArray():new[]{0,6,9,18,22};
            foreach(int spot in spots){
                Travel(spot);yield return null;
                double last=Time.realtimeSinceStartupAsDouble;
                for(int i=-120;i<480;i++){
                    yield return null;
                    double t=Time.realtimeSinceStartupAsDouble;double dt=t-last;last=t;
                    if(spot==0)MoveWalk(Vector2.up,Mathf.Clamp((float)dt,.001f,.1f));
                    else{yaw+=(float)dt*22;MoveWalk(Vector2.zero,0);}
                    Place();
                    if(i>=0)w.WriteLine(FormattableString.Invariant($"{spot},{i},{dt*1000:F4},{feet.x:F3},{feet.y:F3},{feet.z:F3}"));
                }
            }
        }
        Debug.Log($"[KyotoBench] window={Screen.width}x{Screen.height} vSync={QualitySettings.vSyncCount} limit={Application.targetFrameRate} MSAA={QualitySettings.antiAliasing} URP={UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset.msaaSampleCount}");
        Close();Application.Quit(0);
    }
}
