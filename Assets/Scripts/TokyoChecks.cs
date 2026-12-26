using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    internal string TokyoContact(V f,V d){
        if(world.CapsuleCast(f+Lower,f+Upper,Radius,d,out var hit,1f,Walls,QueryTriggerInteraction.Ignore))
            return $"{hit.collider.name} at {hit.point:F3} normal={hit.normal:F2}";
        if(world.OverlapCapsule(f+Lower,f+Upper,Radius,overlap,Walls,QueryTriggerInteraction.Ignore)>0)return overlap[0].name;
        return "support or turn";
    }
}

public sealed partial class CourseScene {
    // Explicit, local-only harness for the shipping selector and walker.
    IEnumerator TokyoChecks(){
        Debug.unityLogger.logEnabled=true;testing=true;
        var args=Environment.GetCommandLineArgs();
        string Arg(string name,string fallback=""){int i=Array.IndexOf(args,name);return i>=0&&i+1<args.Length?args[i+1]:fallback;}
        string root=Arg("-tokyo-qa"),tag=Arg("-tokyo-pass","trial");
        if(args.Contains("-links-check")&&Directory.Exists(root)&&tag.IndexOfAny(Path.GetInvalidFileNameChars())<0){
            yield return LinkChecks(root,tag,args);yield break;
        }
        if(args.Contains("-horseway")&&Directory.Exists(root)&&tag.IndexOfAny(Path.GetInvalidFileNameChars())<0){
            yield return PassageChecks(root,tag,args);yield break;
        }
        if(!TokyoActive||!Directory.Exists(root)||tag.IndexOfAny(Path.GetInvalidFileNameChars())>=0){
            Debug.LogError("[TokyoQA] no live track or survey");Application.Quit(3);yield break;
        }
        var dir=Path.Combine(root,tag);Directory.CreateDirectory(dir);
        bool photos=!args.Contains("-motion-only"),full=!args.Contains("-photos-only"),fast=args.Contains("-short");
        int fails=0;
        void Expect(bool v,string msg){
            if(!v)fails++;
            Debug.Log("[TokyoQA] "+(v?"OK ":"FAILED ")+msg);
        }
        float F(string s)=>float.Parse(s,CultureInfo.InvariantCulture);
        V Vec(string[] a,int i)=>new V(F(a[i]),F(a[i+1]),F(a[i+2]));
        IEnumerable<string[]> Rows(string name)=>File.ReadLines(Path.Combine(root,name)).Skip(1).Where(l=>l.Trim().Length>0).Select(l=>l.Split(','));
        Debug.Log($"[TokyoQA] {Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName} profile={ResourceProfiles.Selected}");
        Expect(TokyoActive&&hanshin.Architecture.Fuchu&&hanshin.Architecture.HasScreen&&hanshin.WalkRailTops.Count>500,"Fuchu geometry, timing and fixed running rails");
        Expect(Screen.width==2560&&Screen.height==1440,"2K camera");
        yield return null;
        if(args.Contains("-test-select")){
            yield return TokyoSwitches(dir,Expect);
            Debug.Log($"[TokyoQA] Finish selector faults={fails}");Close();Application.Quit(fails==0?0:4);yield break;
        }
        if(args.Contains("-tokyo-perf")){yield return TokyoPerformance(dir);yield break;}
        foreach(var c in FindObjectsOfType<Canvas>())c.enabled=false;
        hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetAA(0);
        var routeSets=new Dictionary<string,V[]>();
        foreach(var csv in new[]{"Track/routes.csv","Park/routes.csv","Stand/routes.csv","Link-routes.csv"})
            foreach(var g in Rows(csv).GroupBy(t=>t[0]))routeSets.Add(g.Key,g.Select(a=>Vec(a,1)).ToArray());
        foreach(var p in new[]{"turf","dirt"})routeSets.Add("pace-"+p,routeSets["lap-"+p]);
        foreach(var g in Rows("Track/branches.csv").GroupBy(t=>t[0]))routeSets.Add(g.Key,g.Select(a=>Vec(a,1)).ToArray());
        bool gallery=args.Contains("-gallery"),all=args.Contains("-all-venues");
        bool brisk=args.Contains("-jog-aisles");
        Place();
        Expect(horizon.Length>0&&horizon.All(r=>!r.enabled||r.forceRenderingOff),"venue backdrop clear of station approaches");
        string[] layers={"Interior","Basement","Access"};
        if(gallery)routeSets.Clear();
        if(gallery||all){
            foreach(string layer in layers)foreach(var g in Rows(layer+"/routes.csv").GroupBy(t=>t[0]))
                routeSets.Add(g.Key,g.Select(a=>Vec(a,1)).ToArray());
            if(File.Exists(Path.Combine(root,"Connections.csv")))
                foreach(var g in Rows("Connections.csv").GroupBy(t=>t[0]))routeSets.Add(g.Key,g.Select(a=>Vec(a,1)).ToArray());
        }
        using(var frames=new CheckFrames(cam,true)){
            void Shot(string n){
                if(!photos)return;
                Place();hanshinClimate.SyncCamera();hanshin.TokyoImmediate(cam);
                frames.Draw();
                var t=frames.Capture();
                File.WriteAllBytes(Path.Combine(dir,n+".png"),t.EncodeToPNG());Destroy(t);
            }
            void Eye(string n,V p,V q,float f){
                focus=q;V d=q-p;radius=d.magnitude;d.Normalize();
                yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;pitch=-Mathf.Asin(d.y)*Mathf.Rad2Deg;
                cam.fieldOfView=f;Shot(n);
            }
            if(photos&&(all||gallery)){
                foreach(var csv in layers){
                    foreach(var a in Rows(csv+"/shots.csv")){
                        if(Arg("-view-filter")!=""&&!a[0].Contains(Arg("-view-filter")))continue;
                        Eye(a[0],Vec(a,1),Vec(a,4),F(a[7]));yield return null;
                    }
                }
                foreach(string csv in new[]{"Stand","Basement","Interior","Access"}){
                    var samples=Rows(csv+"/shots.csv").ToList();
                    int j=0;
                    foreach(var a in samples){
                        if(csv!="Stand"&&j++%4!=0)continue;
                        if(csv=="Stand"&&!new[]{"stand-link","stand-concourse","stand-elevator","stand-east-hall","stand-west","stand-stairs"}.Contains(a[0]))continue;
                        hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);
                        Eye("day-"+a[0],Vec(a,1),Vec(a,4),F(a[7]));yield return null;
                        hanshinClimate.SetWeather(2,true);hanshinClimate.SetTime(3,true);
                        Eye("night-"+a[0],Vec(a,1),Vec(a,4),F(a[7]));yield return null;
                    }
                }
                hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);cam.fieldOfView=50;
            }
            if(photos&&!gallery){
                Overview();Shot("overview");Finish();Shot("finish");
                Eye("aerial",new V(-445,317,539),new V(-20,0,105),56);
                Eye("grandstand",new V(107,58,120),new V(-136,14,259),52);
                Eye("from-track",new V(-134,1.61f,193),new V(-218,13,251),54);
                Eye("circuit",new V(203,683,-514),new V(-17,0,49),49);
                Eye("fuchu",new V(-108,115,508),new V(-119,1,190),59);
                Eye("west-board",new V(-108,4,150),hanshin.BoardFocus,39);
                Eye("east-board",new V(145,4,149),new V(130,8,98),32);
                Eye("west-service",new V(-120,3,41),new V(-89,5,80),47);
                foreach(var csv in new[]{"Track/shots.csv","Park/shots.csv","Stand/shots.csv","Link-shots.csv"}){
                    foreach(var a in Rows(csv)){
                        if(Arg("-view-filter")!=""&&!a[0].Contains(Arg("-view-filter")))continue;
                        Eye(a[0],Vec(a,1),Vec(a,4),F(a[7]));yield return null;
                    }
                }
                foreach(int w in new[]{1,2,3,0}){
                    hanshinClimate.SetWeather(w,true);hanshinClimate.SetTime(w==0?2:1,true);
                    Eye("climate-"+w,new V(-223,2.1f,164),new V(-135,14,242),54);
                    yield return null;
                }
                hanshinClimate.SetTime(3,true);
                Eye("vision-night",new V(-128,3,152),hanshin.BoardFocus,44);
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
                            if(photos&&placed){Shot("stop-"+k.ToString("00"));yield return null;}
                        }
                    }
                    using(var log=new StreamWriter(Path.Combine(dir,"avatar.csv")))
                    using(var summary=new StreamWriter(Path.Combine(dir,"routes.csv"))){
                        log.WriteLine("run,frame,leg,u,n,height,clear,supported,distance,speed,headClear,viewClear,follow,headY");
                        summary.WriteLine("run,legs,expected,steps,distance,endGap,rise,body,head,view,ok");
                        foreach(var pair in routeSets){
                            string name=pair.Key;
                            if(Arg("-only")!=""&&!Arg("-only").Split(',').Any(prefix=>name.StartsWith(prefix)))continue;
                            bool sprint=name.StartsWith("pace-"),lap=sprint||name.StartsWith("lap-");
                            if(fast&&lap)continue;
                            if(name.StartsWith("turf")||name.StartsWith("dirt")){
                                StopWalk();
                                bool dirt=name.StartsWith("dirt");int length=int.Parse(name.Substring(4));
                                int gate=Array.FindIndex(Choices,a=>a.dirt==dirt&&a.routes.Any(t=>t.distance==length));
                                if(gate<0){Expect(false,name+" not in selector");continue;}
                                SetGate(gate,false);
                                SelectRoute(Array.FindIndex(Choices[gate].routes,a=>a.distance==length));
                                Expect(startObject&&CurrentRoute.distance==length,"start visible "+name);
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
                                    Debug.Log($"[TokyoIssue] {name} step={count} leg={leg} feet={feet:F3} clear={clear} supported={supported} head={headOK} view={viewOK} {surface.TokyoContact(feet,Quaternion.Euler(0,heading,0)*V.forward)}");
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
                                        if(brisk&&(name.StartsWith("hall-")||name.StartsWith("shop-")||
                                            name.StartsWith("access-")||name.StartsWith("visit-"))){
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
                                    if(photos&&name=="visit-keio-b1-jr"&&j==0&&
                                        (i%6==1||i==16||i==26||i==135||i==141||i==156)){
                                        Shot("walking-"+i);yield return null;
                                    }
                                    if(photos&&lap&&i%58==4&&j==10){Shot(name+"-"+i);yield return null;}
                                }
                                if(V.ProjectOnPlane(feet-route[i],V.up).magnitude>(lap?.65f:.34f)||Mathf.Abs(feet.y-route[i].y)>(lap?.15f:.48f)){
                                    Debug.Log($"[TokyoIssue] stop {name} leg={i} at {feet:F3} target {route[i]:F3} "+surface.TokyoContact(feet,d));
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
                            if(photos&&lap)Eye("time-"+name,new V(-90,5,142),hanshin.BoardFocus,38);
                            yield return null;
                        }
                    }
                    if(walking&&(gallery||all)&&!args.Contains("-skip-contact"))
                        yield return TokyoContactChecks(dir,Expect,Shot);
                    if(walking&&(gallery||all)&&!args.Contains("-skip-cars")){
                        yield return TokyoCabins(dir,Expect,Shot);
                        if(photos)yield return TokyoInteriorsWeather(dir,Shot,Expect);
                    }
                    if(walking&&photos&&(Arg("-only")==""||Arg("-only").Contains("face"))){
                        var pass=walker.WeatherCoat.FaceLight;
                        using(var f=new StreamWriter(Path.Combine(dir,"faces.csv"))){
                            f.WriteLine("location,weather,covered,gain,sky,slots");
                            foreach(var k in (gallery||all)?new[]{0,5,9,19,21,23,26}:new[]{0,5,9}){
                                Travel(k);
                                yield return null;
                                walker.Freeze(true);
                                foreach(int w in new[]{0,1,2,3}){
                                    weather=w;hanshinClimate.SetWeather(w,true);MoveWalk(Vector2.zero,0);
                                    focus=walker.Model.HeadBone.transform.position+V.up*(.074f*walker.Model.BodyScale);
                                    cam.fieldOfView=36;radius=1.14f;pitch=0;yaw=heading+180;
                                    bool covered=hanshin.Architecture.Sheltered(focus);
                                    float air=SapporoRunnerFaceLight.WeatherGain(hanshinClimate.Climate,hanshinClimate.Daylight);
                                    int draws=pass.DrawnSlots;Shot($"face-{k}-{w}");
                                    f.WriteLine($"{k},{w},{covered},{pass.Gain:F4},{air:F4},{pass.DrawnSlots-draws}");
                                    Expect(k==0?!covered&&Mathf.Abs(pass.Gain-air)<.001f:covered&&(w==0?pass.Gain==1:pass.Gain>.94f),"face "+k+" "+w+" "+pass.Gain);
                                }
                                walker.Freeze(false);
                            }
                        }
                        weather=0;hanshinClimate.SetWeather(0,true);cam.fieldOfView=50;
                    }
                    if(walking&&!gallery&&(Arg("-only")==""||Arg("-only").Contains("jump"))){
                        var jumps=Rows("Park/jumps.csv").Select(a=>(p:Vec(a,1),dir:new V(F(a[4]),0,F(a[5])),depth:F(a[7]))).ToArray();
                        float angle=F(Arg("-approach-deg","0"));
                        yield return TokyoJumps(dir,jumps,Expect,Shot,angle);
                        if(args.Contains("-walk-jump"))yield return TokyoWalkJump(dir,jumps,Expect);
                    }
                    StopWalk();
                }
            }
        }
        Debug.Log($"[TokyoQA] Finish faults={fails}");Close();Application.Quit(fails==0?0:4);
    }
    IEnumerator TokyoWalkJump(string dir,(V p,V dir,float depth)[] samples,Action<bool,string> check){
        using(var csv=new StreamWriter(Path.Combine(dir,"walking-jumps.csv"))){
            csv.WriteLine("id,press,speed,apex,last,drift,landed,body,head,view,supported");
            for(int j=0;j<samples.Length;j++){
                var (p,d,depth)=samples[j];
                if(!surface.Snap(p-d*5,out V start)){check(false,"walk jump spawn "+(j+1));continue;}
                HanshinProofPose(start,d);
                float at=-99,speed=0,peak=0,end=0,drift=0;
                bool pressed=false,air=false,landed=false,body=true,head=true,view=true;
                for(int i=0;i<462;i++){
                    float pos=V.Dot(feet-p,d);
                    if(at==-99 && pos>=-1.85f){
                        at=pos;speed=walkSpeed;pressed=TryWalkJump(Vector2.up);
                    }
                    MoveWalk(Vector2.up,1f/60);
                    var state=walker.Jump;
                    if(state.Airborne)air=true;
                    if(air&&!state.Airborne)landed=true;
                    peak=Mathf.Max(peak,state.Height);
                    body&=surface.ClearBody(feet+V.up*state.Height);
                    head&=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                    view&=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                    float location=V.Dot(feet-p,d);
                    if(i==414)end=location;
                    if(i>414)drift=Mathf.Max(drift,Mathf.Abs(location-end));
                    if(i%60==0)yield return null;
                }
                bool stable=surface.Snap(feet,out V ground)&&Mathf.Abs(feet.y-ground.y)<.08f;
                csv.WriteLine(FormattableString.Invariant($"{j+1},{at:F4},{speed:F4},{peak:F4},{end:F4},{drift:F5},{landed},{body},{head},{view},{stable}"));
                check(pressed&&landed&&body&&head&&view&&stable&&end<-.24f&&end> -depth*.5f-1.24f&&drift<.025f,
                    $"walk jump {j+1} v={speed:F2} peak={peak:F2} end={end:F2} drift={drift:F4} landed={landed} clear={body}/{head}/{view} support={stable}");
            }
        }
    }
    IEnumerator TokyoJumps(string dir,(V p,V dir,float depth)[] samples,Action<bool,string> check,Action<string> shot,float angle){
        V Approach(V n)=>angle==0?n:angle==180?-n:Quaternion.Euler(0,-angle,0)*n;
        using(var ground=new StreamWriter(Path.Combine(dir,"stops-hurdles.csv"))){
            ground.WriteLine("id,advance,endpoint,drift,ok,body,head,view,first,angle_deg,lateral_m,approach_drift_m");
            for(int j=0;j<samples.Length;j++){
                var target=samples[j];
                // Oblique input will slide along the obstacle. Measure penetration on
                // its surveyed normal and record both other displacements separately.
                V p=target.p,d=Approach(target.dir);
                V normal=V.Dot(d,target.dir)<0?-target.dir:target.dir;
                V side=V.Cross(normal,V.up),rest=V.zero;float across=0,along=0;
                if(!surface.Snap(p-d*5,out V from)){check(false,"stop spawn "+(j+1));continue;}
                HanshinProofPose(from,d);
                float end=0,drift=0;bool body=true,head=true,view=true;
                for(int i=0;i<390;i++){
                    MoveWalk(Vector2.up,1f/60);
                    float dist=V.Dot(feet-p,normal);
                    body&=surface.ClearBody(feet);
                    head&=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                    view&=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                    if(i==342){end=dist;rest=feet;}
                    if(i>342){
                        drift=Mathf.Max(drift,Mathf.Abs(end-dist));
                        across=Mathf.Max(across,Mathf.Abs(V.Dot(feet-rest,side)));
                        along=Mathf.Max(along,Mathf.Abs(V.Dot(feet-rest,d)));
                    }
                }
                bool ok=end<-.24f&&end> -target.depth*.5f-1.24f&&drift<.025f&&body&&head&&view;
                ground.WriteLine($"{j+1},{V.Distance(feet,from):F4},{end:F4},{drift:F5},{ok},{body},{head},{view},\"{surface.TokyoContact(feet,d)}\",{angle:F1},{across:F5},{along:F5}");
                check(ok,"walk into hurdle "+(j+1)+" last "+end+" drift "+drift);
                shot("press-"+(j+1));yield return null;
            }
        }
        using(var file=new StreamWriter(Path.Combine(dir,"jumps.csv")))
        using(var trace=new StreamWriter(Path.Combine(dir,"flight.csv"))){
            file.WriteLine("id,sign,start,press,takeoff,speed,peak,landing,end,bodyHits,headHits,cuts,ok");
            trace.WriteLine("id,sign,frame,progress,lateral,speed,airborne,sole,air,body,head,view,flight");
            for(int j=1;j<=8;j++){
                var f=samples[j-1];
                V p=f.p;
                foreach(int sign in new[]{1}){
                    V dirn=Approach(f.dir)*sign,side=V.Cross(dirn,V.up);
                    if(!surface.Snap(p-dirn*25+V.up*.16f,out V start)){check(false,"jump start "+j);continue;}
                    HanshinProofPose(start,dirn);pace.ToggleMode(0);
                    bool tried=false,pressed=false,landed=false,seen=false,air=false;
                    int body=0,head=0,cuts=0;
                    float at=-99,off=-99,landing=-99,peak=0,speed=0;
                    float Pos()=>V.Dot(feet-p,dirn);
                    for(int k=0;k<360&&Pos()<9;k++){
                        if(!tried && Pos()>=-(.393f+.149f)*walkSpeed+(j==1?.23f:0f)){
                            at=Pos();tried=true;pressed=TryWalkJump(Vector2.up);
                        }
                        MoveWalk(Vector2.up,1f/60);
                        var state=walker.Jump;
                        if(!air&&state.Airborne){off=Pos();speed=walkSpeed;air=true;}
                        if(air&&!landed&&!state.Airborne){landing=Pos();landed=true;}
                        peak=Mathf.Max(peak,state.Height);
                        bool valid=surface.ClearBody(feet+V.up*state.Height);
                        bool headOK=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                        bool view=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                        if(!valid)body++;if(!headOK)head++;if(!view)cuts++;
                        trace.WriteLine(FormattableString.Invariant($"{j},{sign},{k},{Pos():F4},{V.Dot(feet-p,side):F4},{walkSpeed:F3},{state.Airborne},{feet.y+state.Height:F4},{state.Height:F4},{valid},{headOK},{view},{state.Pass.Seconds:F3}"));
                        if(!seen&&state.Airborne&&Pos()>-.11f){
                            seen=true;var save=(focus,yaw,pitch,radius);
                            focus=feet+V.up*1.87f;radius=6.3f;pitch=12;yaw=heading+74;
                            shot($"flight-{j}-{sign}");(focus,yaw,pitch,radius)=save;
                            Place();yield return null;
                        }
                        if(k%30==0)yield return null;
                    }
                    bool ok=pressed&&seen&&landed&&landing>(f.depth*.5f+.31f)&&Pos()>=8.9f&&
                        body==0&&head==0&&cuts==0&&surface.Snap(feet,out V land)&&Mathf.Abs(land.y-feet.y)<.08f;
                    file.WriteLine(FormattableString.Invariant($"{j},{sign},{V.Dot(start-p,dirn):F3},{at:F3},{off:F3},{speed:F3},{peak:F4},{landing:F3},{Pos():F3},{body},{head},{cuts},{ok}"));
                    check(ok,$"Steeple {j}/{sign} takeoff={off:F2} apex={peak:F2} landing={landing:F2} body={body} head={head} camera={cuts}");
                }
            }
        }
    }
    IEnumerator TokyoSwitches(string path,Action<bool,string> expect){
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
            expect(course==original&&weather==w&&TokyoActive&&hanshinClimate.Weather==w,"persistent camera and course, weather "+w);
        }
        HanshinNativeToggle();yield return null;
        expect(!TokyoActive&&course&&selected=="10006","F8 restores native course");
        HanshinNativeToggle();yield return null;
        expect(TokyoActive,"F8 restores Tokyo");
        yield return SelectFromPanel("10009");expect(selected=="10009"&&HanshinNativeActive&&!hanshin.Tokyo,"Hanshin selector");
        yield return SelectFromPanel("10001");expect(selected=="10001"&&course&&details&&!hanshin,"Sapporo selector");
        yield return SelectFromPanel("10006");expect(TokyoActive&&FindObjectsOfType<HanshinDetail>().Length==1,"Tokyo selector return");
        if(TokyoActive){
            panel.Click("Weather2");yield return null;yield return new WaitForSecondsRealtime(2.3f);
            expect(hanshinClimate.Climate.y>.98f,"rain settles");
            ToggleWalk();yield return null;
            expect(walking&&walker!=null&&walker.Animated,"walker reattached after switching");
            StopWalk();
        }
    }
    IEnumerator TokyoPerformance(string path){
        if(Application.isBatchMode||!CanUseLocalRunnerForProof()){Application.Quit(3);yield break;}
        Application.runInBackground=true;
        ToggleWalk();
        if(!walking){Application.Quit(3);yield break;}
        using(var w=new StreamWriter(Path.Combine(path,"milliseconds.csv"))){
            w.WriteLine("leg,frame,ms,X,Y,Z");
            int[] spots=Environment.GetCommandLineArgs().Contains("-gallery")?
                new[]{0,9,11}.Concat(Enumerable.Range(18,ActiveWalkSpots.Length-18)).Distinct().ToArray():new[]{0,6};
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
        Debug.Log($"[TokyoBench] window={Screen.width}x{Screen.height} vSync={QualitySettings.vSyncCount} limit={Application.targetFrameRate} MSAA={QualitySettings.antiAliasing} URP={UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset.msaaSampleCount}");
        Close();Application.Quit(0);
    }
}
