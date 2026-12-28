using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

// Player-only diagnostics, activated by -course 10103 -kawasaki-check.
// Inputs are surveyed world coordinates in metres. No scene assets are packed
// into these files and no controller settings are changed for the tests.
public sealed partial class CourseScene
{
    const float KawasakiDt = 1f/60;
    static float KawasakiNumber(string s)
    {
        float value=float.Parse(s,CultureInfo.InvariantCulture);
        if(float.IsNaN(value)||float.IsInfinity(value)) throw new InvalidDataException(s);
        return value;
    }
    static V KawasakiPoint(string[] row,int i=1) =>
        new V(KawasakiNumber(row[i]),KawasakiNumber(row[i+1]),KawasakiNumber(row[i+2]));
    static string KawasakiKey(string key)
    {
        if(string.IsNullOrWhiteSpace(key)||key=="."||key==".."||key.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
            throw new InvalidDataException("Invalid Kawasaki QA label: "+key);
        return key;
    }
    static IEnumerable<string[]> KawasakiRows(string root,string name) =>
        File.ReadLines(Path.Combine(root,name+".csv")).Skip(1)
            .Where(s=>!string.IsNullOrWhiteSpace(s)).Select(s=>s.Split(','));

    // Drain nested check iterators here so malformed test data cannot leave an
    // unattended Player running after a coroutine exception.
    IEnumerator KawasakiChecks()
    {
        testing=true;
        Debug.unityLogger.logEnabled=true;
        Application.runInBackground=true;
        int faults=0;
        void Check(bool ok,string info)
        {
            if(!ok)faults++;
            Debug.Log("[KawasakiQA] "+(ok?"OK ":"FAIL ")+info);
        }
        var stack=new Stack<IEnumerator>();
        stack.Push(KawasakiSuite(Environment.GetCommandLineArgs(),Check));
        while(stack.Count>0)
        {
            object step;
            try
            {
                var test=stack.Peek();
                if(!test.MoveNext()){stack.Pop();continue;}
                step=test.Current;
            }
            catch(Exception e)
            {
                Debug.LogException(e);
                faults++;
                while(stack.Count>0)(stack.Pop() as IDisposable)?.Dispose();
                break;
            }
            if(step is IEnumerator nested)stack.Push(nested);
            else yield return step;
        }
        Close();
        yield return null;
        yield return null;
        Check(!hanshin&&!hanshinClimate&&!walking&&walker==null&&surface==null&&
              FindObjectsOfType<HanshinDetail>(true).Length==0&&FindObjectsOfType<HanshinClimate>(true).Length==0,
              "released venue, climate and walker");
        Debug.Log("[KawasakiQA] Finish faults="+faults);
        Application.Quit(faults==0?0:4);
    }

    IEnumerator KawasakiStairs(bool verify)
    {
        int index=Array.FindIndex(ActiveWalkSpots,s=>s.en=="4F rear stairs");
        if(index>=0)
        {
            walkSpot=index;
            yield return BeginWalk(false);
        }
        if(verify)yield return KawasakiChecks();
    }

    IEnumerator KawasakiSuite(string[] args,Action<bool,string> check)
    {
        string Arg(string key,string fallback="")
        {
            int i=Array.IndexOf(args,key);
            return i>=0&&i+1<args.Length?args[i+1]:fallback;
        }
        string root=Arg("-kawasaki-qa"),dir=Path.Combine(root,KawasakiKey(Arg("-kawasaki-pass","trial")));
        if(!Directory.Exists(root))throw new DirectoryNotFoundException("Missing -kawasaki-qa");
        Directory.CreateDirectory(dir);
        bool photos=!args.Contains("-motion-only"),pair=args.Contains("-stock-pair");
        if(new[]{"-test-select","-kawasaki-perf","-motion-only","-photos-only","-stock-pair"}.Count(args.Contains)>1)
            throw new ArgumentException("Choose one Kawasaki check mode per output tag.");
        yield return null;
        check(KawasakiActive&&selected=="10103","enhanced selector "+selected);
        check(Screen.width==2560&&Screen.height==1440,$"{Screen.width}x{Screen.height} {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}");
        if(!KawasakiActive)yield break;
        if(args.Contains("-kawasaki-stairs"))
            check(walking&&walkerPlaced&&ActiveWalkSpots[walkSpot].en=="4F rear stairs"&&
                V.Distance(feet,ActiveWalkSpots[walkSpot].point)<.1f&&Mathf.Abs(Mathf.DeltaAngle(heading,180))<1&&
                KawasakiMask(out _)==0,$"4F stairs startup spot={walkSpot} feet={feet:F3} heading={heading:F1}");
        if(args.Contains("-test-select")){yield return KawasakiSelect(check);yield break;}
        if(args.Contains("-kawasaki-perf")){yield return KawasakiBench(dir,check);yield break;}

        var hud=FindObjectsOfType<Canvas>(true).Where(c=>c.enabled).ToArray();
        foreach(var c in hud)c.enabled=false;
        try
        {
            using(var frames=new CheckFrames(cam,photos))
            {
                void Shot(string name)
                {
                    if(!photos)return;
                    Place();
                    if(KawasakiActive)hanshinClimate.SyncCamera();
                    // Temporal AA renders to a single-sample camera target.
                    // Never resolve a previous 4x MSAA shot over its colour.
                    using(var temporal=KawasakiActive&&hanshinClimate.Temporal?new CheckFrames(cam,true,1):null)
                    {
                        var target=temporal??frames;
                        if(temporal!=null)for(int k=0;k<8;k++)target.Draw();
                        target.Draw();
                        SaveShot(name,target);
                    }
                }
                void SaveShot(string name,CheckFrames target)
                {
                    var photo=target.Capture();
                    try { File.WriteAllBytes(Path.Combine(dir,KawasakiKey(name)+".png"),photo.EncodeToPNG()); }
                    finally { Destroy(photo); }
                }
                if(photos)yield return KawasakiViews(root,dir,pair,Arg("-view-filter"),Shot,check);
                if(pair||args.Contains("-photos-only"))
                {
                    check(photos,"photo output enabled");
                    yield break;
                }
                string appearance=Arg("-kawasaki-runner");
                if(CanUseLocalRunnerForProof())
                {
                    if(appearance!="")yield return KawasakiLoadRunner(appearance);
                    if(!walking)ToggleWalk();
                }
                yield return null;
                bool attached=walking&&walker!=null&&walker.Animated&&walker.CanRace&&surface!=null;
                check(attached,"local animated runner with race clips");
                if(!attached)yield break;
                if(appearance!="")KawasakiVerifyRunner(dir,appearance);
                Debug.Log($"[KawasakiRun] model={walker.Model.name} scale={walker.Model.BodyScale:F3} radius={surface.TokyoRadius:F3} gear1={walker.Profile.Run:F3}m/s step=1/60s");
                if(Arg("-only")=="portrait")
                {
                    if(!photos)throw new ArgumentException("Portraits require photo output.");
                    yield return KawasakiPortraits(Shot,check);
                    yield break;
                }
                if(Arg("-only")==""||Arg("-only")=="stops")
                {
                    using(var stops=new StreamWriter(Path.Combine(dir,"stops.csv")))
                    {
                        stops.WriteLine("index,name,x,y,z,gap,mask,covered");
                        var spots=ActiveWalkSpots;
                        check(spots.Length>0,"travel destinations="+spots.Length);
                        for(int k=0;k<spots.Length;k++)
                        {
                            Travel(k);
                            yield return null;
                            if(!walking){check(false,"unloaded at stop "+k);yield break;}
                            MoveWalk(Vector2.zero,0);
                            int mask=KawasakiMask(out var head);
                            float gap=V.Distance(feet,spots[k].point);
                            stops.WriteLine(FormattableString.Invariant($"{k},{spots[k].en},{feet.x:F5},{feet.y:F5},{feet.z:F5},{gap:F5},{mask},{KawasakiCovered(head)}"));
                            check(walkSpot==k&&gap<.28f&&mask==0,$"stop {k} {spots[k].en} gap={gap:F3} mask={mask} feet={feet:F3}");
                            Shot("stop-"+k.ToString("00"));
                        }
                    }
                }
                if(Arg("-only")!="stops"&&Arg("-only")!="probes"&&Arg("-only")!="rails")
                {
                    bool animate=args.Contains("-kawasaki-frame-step");
                    float saved=Time.captureDeltaTime;
                    try
                    {
                        if(animate)Time.captureDeltaTime=KawasakiDt;
                        yield return KawasakiRoutes(root,dir,Arg("-only"),Shot,check,
                            args.Contains("-kawasaki-outfit"),photos&&args.Contains("-kawasaki-burst"),animate);
                    }
                    finally { if(animate)Time.captureDeltaTime=saved; }
                }
                if(Arg("-only")=="probes"||Arg("-only")==""&&File.Exists(Path.Combine(root,"probes.csv")))
                    yield return KawasakiProbes(root,dir,Shot,check);
                if(Arg("-only")=="rails"||Arg("-only")==""&&File.Exists(Path.Combine(root,"rails.csv")))
                    yield return KawasakiRails(root,dir,Shot,check);
            }
        }
        finally { foreach(var c in hud)if(c)c.enabled=true; }
    }

    IEnumerator KawasakiViews(string root,string dir,bool pair,string filter,Action<string> shot,Action<bool,string> check)
    {
        var first=new Dictionary<string,(V position,Quaternion rotation,float fov)>();
        using(var file=new StreamWriter(Path.Combine(dir,"views.csv")))
        {
            file.WriteLine("name,x,y,z,yaw,pitch,fov,weather,period");
            for(int pass=0;pass<(pair?2:1);pass++)
            {
                string prefix=pair?(pass==0?"enhanced-":"stock-"):"";
                if(pass==1)
                {
                    HanshinNativeToggle();
                    yield return null;
                    check(course&&selected=="10103"&&!HanshinNativeActive,"stock F8 comparison");
                }
                void CaptureView(string label)
                {
                    shot(prefix+label);
                    var t=cam.transform;
                    V p=t.position;
                    file.WriteLine(FormattableString.Invariant($"{prefix}{label},{p.x:F5},{p.y:F5},{p.z:F5},{yaw:F5},{pitch:F5},{cam.fieldOfView:F3},{weather},{(KawasakiActive?hanshinClimate.Period:1)}"));
                    if(pass==0)first.Add(label,(p,t.rotation,cam.fieldOfView));
                    else
                    {
                        var a=first[label];
                        check(V.Distance(a.position,p)<.002f&&Quaternion.Angle(a.rotation,t.rotation)<.1f&&
                              Mathf.Abs(a.fov-cam.fieldOfView)<.001f,"matched camera "+label);
                    }
                }
                cam.fieldOfView=50;
                if(KawasakiActive){weather=0;hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);}
                if(filter=="")
                {
                    Overview();CaptureView("overview");
                    Finish();CaptureView("finish");
                    if(pair)foreach(int angle in new[]{0,90,180,270})
                    {
                        focus=goal;pitch=9;radius=90;yaw=angle;
                        CaptureView(angle.ToString());yield return null;
                    }
                }
                if(!File.Exists(Path.Combine(root,"shots.csv")))continue;
                foreach(var row in KawasakiRows(root,"shots"))
                {
                    if(!row[0].Contains(filter))continue;
                    int w=row.Length>8?int.Parse(row[8]):0,time=row.Length>9?int.Parse(row[9]):1;
                    if(pair&&(w!=0||time!=1))continue;
                    if(KawasakiActive)
                    {
                        weather=w;hanshinClimate.SetWeather(w,true);hanshinClimate.SetTime(time,true);
                    }
                    focus=KawasakiPoint(row,4);
                    var look=focus-KawasakiPoint(row);
                    radius=look.magnitude;
                    yaw=Mathf.Atan2(look.x,look.z)*Mathf.Rad2Deg;
                    pitch=-Mathf.Asin(look.y/radius)*Mathf.Rad2Deg;
                    cam.fieldOfView=KawasakiNumber(row[7]);
                    CaptureView(row[0]);
                    yield return null;
                }
            }
        }
        check(first.Count>0,"camera views="+first.Count);
        if(pair){HanshinNativeToggle();yield return null;check(KawasakiActive,"enhancement restored");}
        if(KawasakiActive){weather=0;hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);}
        cam.fieldOfView=50;
    }

    // Reproduce the walk camera in the covered arcade and at the infield
    // ramp. Freeze only for paired exposures, keeping the live skinned model.
    IEnumerator KawasakiPortraits(Action<string> shot,Action<bool,string> check)
    {
        // With the skin pass bypassed, the same frozen frame reproduces
        // the original Kawasaki grade, including weather, hair and clothing.
        var pass=walker.WeatherCoat?.FaceLight;
        check(pass!=null&&pass.PartCount>0,"portrait skin material");
        if(pass==null||pass.PartCount==0)yield break;
        void Compare(string label)
        {
            pass.Bypass=true;
            try {shot("before-"+label);}
            finally {pass.Bypass=false;}
            int draws=pass.DrawnSlots;
            shot(label);
            float gain=pass.Gain;
            int period=hanshinClimate.Period;
            float noon=new[]{.9700f,.9900f,.9508f,.8900f}[hanshinClimate.Weather];
            float daylight=new[]{.75f,1f,.65f,0f}[period];
            var head=feet+V.up*(1.76f*walker.Model.BodyScale+walker.Jump.Height);
            float expected=Mathf.Lerp(1,noon,daylight*(1-.5f*hanshin.Architecture.FaceCover(head)));
            check(Mathf.Abs(gain-expected)<.0001f&&(period==3?pass.DrawnSlots==draws:pass.DrawnSlots>draws),
                  $"portrait {label} skin gain={gain:F4} expected={expected:F4}");
        }
        foreach(var pose in new (string id,V point,V facing)[]{
            ("ramp",new V(-128.5f,0,8.6f),V.back),
            ("track",new V(-110,0,94),V.right),
            ("hall",new V(-124,.034f,150.15f),V.left),
            ("arcade",new V(-110.04f,.034f,138.22f),new V(-.828f,0,.56f)),
            ("behind",new V(-118.5f,.034f,141.14f),V.back)})
        {
            if(!surface.Snap(pose.point,out var ground)){check(false,"portrait support "+pose.id);continue;}
            HanshinProofPose(ground,pose.facing);
            yield return null;
            walker.Freeze(true);
            try
            {
                MoveWalk(Vector2.zero,0);
                var model=walker.Model;
                check(surface.ClearBody(feet),"portrait "+pose.id+" feet="+feet.ToString("F3"));
                void Face()
                {
                    focus=model.HeadBone.transform.position+V.up*(.074f*model.BodyScale);
                    cam.fieldOfView=36;radius=1.06f;pitch=0;yaw=heading+180;
                }
                if(pose.id=="arcade")
                {
                    focus=feet+V.up*1.15f;cam.fieldOfView=37;radius=3.02f;pitch=5.45f;yaw=heading;
                    shot("runner-arcade");
                    continue;
                }
                focus=feet+V.up*(.94f*model.BodyScale);
                cam.fieldOfView=37;radius=pose.id=="behind"?4.8f:2.71f;pitch=1;yaw=heading+180;
                shot("runner-"+pose.id);
                if(pose.id=="behind")continue;
                Face();
                bool hadBlock=model.FaceRenderer.HasPropertyBlock();
                int draws=hanshinClimate.RunnerMaskDraws;
                Compare("face-"+pose.id);
                check(hanshinClimate.RunnerMaskDraws>draws&&model.FaceRenderer.HasPropertyBlock()==hadBlock,
                      "runner coverage and restored face "+pose.id);
                if(pose.id=="ramp")
                {
                    var overlay=hanshinClimate.GetComponentsInChildren<MeshRenderer>().Single(r=>r.name=="Atmosphere");
                    overlay.forceRenderingOff=true;
                    try {shot("control-clear");}
                    finally {overlay.forceRenderingOff=false;}
                    hanshinClimate.SetQuality(0);
                    shot("control-low");
                    hanshinClimate.SetQuality(2);
                    foreach(int angle in new[]{-38,38})
                    {
                        yaw=heading+180+angle;
                        shot("profile-"+(angle>0?"right":"left"));
                    }
                    // A profile-to-front cut and multiple camera.Render calls
                    // in the same tick can share old temporal history. Let URP
                    // see the new view on distinct frames before judging AA.
                    Face();
                    Place();
                    hanshinClimate.SyncCamera();
                    yield return null;
                    try
                    {
                        for(int mode=1;mode<=3;mode++)
                        {
                            hanshinClimate.SetAA(mode);
                            for(int frame=0;frame<8;frame++)yield return null;
                            shot("aa-"+mode);
                            Debug.Log($"[KawasakiQA] AA={mode} temporal={hanshinClimate.Temporal} upscaled={hanshinClimate.Upscaled}");
                        }
                    }
                    finally {hanshinClimate.SetAA(0);}
                }
                foreach(var condition in new[]{
                    (2,1,"rain"),(0,3,"night"),(3,2,"snow"),(3,1,"snow-noon"),
                    (1,1,"cloudy"),(1,0,"cloudy-morning"),(1,2,"cloudy-dusk"),
                    (1,3,"cloudy-night"),(3,0,"snow-morning"),(3,3,"snow-night")})
                {
                    hanshinClimate.SetWeather(condition.Item1,true);
                    hanshinClimate.SetTime(condition.Item2,true);
                    var coat=walker.WeatherCoat;
                    var original=coat.State;
                    try
                    {
                        // Match the open straight after snow has settled.
                        bool snowTrack=pose.id=="track"&&condition.Item3=="snow-noon";
                        if(snowTrack)for(int i=0;i<12;i++)coat.State.Advance(3,.25f,0,0);
                        Compare("face-"+pose.id+"-"+condition.Item3);
                        if(pose.id=="track"&&condition.Item2==1)
                        {
                            focus=feet+V.up*(.94f*model.BodyScale);radius=2.71f;
                            Compare("runner-track-"+condition.Item3);
                            Face();
                        }
                    }
                    finally {coat.State=original;}
                }
                if(pose.id=="track")
                {
                    // The synchronous PNG captures above take longer than a fade.
                    // Start the clock on a fresh Player frame after that work.
                    hanshinClimate.SetTime(1,true);
                    hanshinClimate.SetWeather(3,true);
                    yield return null;
                    yield return null;
                    foreach(int next in new[]{1,3})
                    {
                        float start=pass.Gain,previous=start;
                        int firstFrame=Time.frameCount;
                        float target=next==1?.99f:.89f;
                        hanshinClimate.SetWeather(next);
                        bool smooth=true;
                        int between=0;
                        float until=Time.unscaledTime+2.45f;
                        while(Time.unscaledTime<until)
                        {
                            yield return null;
                            float current=pass.Gain;
                            smooth&=(current-previous)*Mathf.Sign(target-start)>=-.0001f;
                            if(current>.891f&&current<.989f)between++;
                            previous=current;
                        }
                        check(smooth&&between>0&&Mathf.Abs(previous-target)<.0001f,
                              $"face weather fade {start:F4} to {previous:F4} intermediate={between} frames={Time.frameCount-firstFrame}");
                    }
                }
            }
            finally
            {
                hanshinClimate.SetTime(1,true);
                hanshinClimate.SetWeather(0,true);
                walker.Freeze(false);
            }
        }
        // The K03 wall is 38 mm thick. Walk at it from both sides, then
        // walk through the nearby opening with the same controller input.
        foreach(bool doorway in new[]{false,true})
        foreach(int sign in new[]{-1,1})
        {
            var dir=V.forward*sign;
            var origin=new V(doorway?-134.5f:-118.5f,.034f,139.8f);
            if(!surface.Snap(origin-dir*2,out var start)){check(false,"glass approach support");continue;}
            HanshinProofPose(start,dir);
            string first=surface.KawasakiFirstContact(start,dir,4);
            int invalid=0;
            float drift=0;
            V rest=feet;
            for(int i=0;i<236;i++)
            {
                MoveWalk(Vector2.up,KawasakiDt);
                if(KawasakiMask(out _)!=0)invalid++;
                if(i==190)rest=feet;
                if(i>190)drift=Mathf.Max(drift,V.Distance(rest,feet));
                if(doorway&&V.Dot(feet-origin,dir)>1.8f)break;
            }
            float gap=V.Dot(origin-feet,dir)-.019f-surface.TokyoRadius-surface.TokyoSkin;
            bool ok=doorway?V.Dot(feet-origin,dir)>1.8f&&first=="no hit":
                first.Contains("K03")&&Mathf.Abs(gap)<.045f&&drift<.025f;
            string motion=doorway?$"door advance={V.Dot(feet-start,dir):F3}":$"glass gap={gap:F4} drift={drift:F4}";
            check(ok&&invalid==0,$"{motion} side={sign} from={start:F3} to={feet:F3} invalid={invalid} {first}");
            yield return null;
        }
    }

    bool KawasakiCovered(V head)=>hanshin.Architecture&&hanshin.Architecture.Sheltered(head);
    int KawasakiMask(out V head)
    {
        int mask=0;
        head=walker.Model.HeadBone.transform.position;
        if(!surface.ClearBody(feet))mask|=1;
        if(!surface.Snap(feet,out var ground)||Mathf.Abs(feet.y-ground.y)>.12f)mask|=2;
        if(!surface.WingHeadClear(head))mask|=4;
        if(!surface.WingViewClear(focus,WalkRotation*V.back,radius))mask|=8;
        return mask;
    }

    // Each direction is an independent run. Only the first point may place
    // the runner. All remaining points supply bearings to MoveWalk.
    IEnumerator KawasakiRoutes(string root,string dir,string only,Action<string> shot,Action<bool,string> check,
                               bool inspectOutfit,bool burst,bool animate)
    {
        int tested=0;
        var bones=walker.Model.GetHumanBones();
        var left=bones.Find(t=>t&&t.name=="Toe_L");
        var right=bones.Find(t=>t&&t.name=="Toe_R");
        if(!left||!right||walker.WeatherCoat==null||walker.WeatherCoat.PartCount==0)
        {
            check(false,"animated toes and active weather coat required");yield break;
        }
        var requested=new HashSet<string>(only.Split(','));
        using(var outfit=inspectOutfit?new KawasakiOutfitProbe(this,dir):null)
        using(var cameras=burst?new StreamWriter(Path.Combine(dir,"burst.csv")):null)
        using(var laps=new StreamWriter(Path.Combine(dir,"avatar.csv")))
        using(var links=new StreamWriter(Path.Combine(dir,"travel.csv")))
        using(var summary=new StreamWriter(Path.Combine(dir,"routes.csv")))
        {
            cameras?.WriteLine("name,x,y,z,yaw,pitch,fov,run,frame,leg");
            laps.WriteLine("run,frame,leg,u,n,height,distance,speed,clear,supported,headClear,viewClear,follow,headY,gear,weather,mud,wet,coatMud,toeLY,toeRY");
            links.WriteLine("run,frame,leg,x,y,z,step,mask,covered,headY,follow,weather");
            summary.WriteLine("run,legs,planned,samples,distance,peakStep,rise,gap,worstWaypoint,invalid,covered,passed");
            foreach(string source in new[]{"laps","links"})
            {
                bool lap=source=="laps";
                if(only!=""&&!File.Exists(Path.Combine(root,source+".csv")))continue;
                var runs=KawasakiRows(root,source).GroupBy(row=>KawasakiKey(row[0])).ToArray();
                if(only=="")check(runs.Length>0,source+" planned="+runs.Length);
                foreach(var group in runs)
                {
                    if(only!=""&&only!=source&&!requested.Contains(group.Key))continue;
                    requested.Remove(group.Key);
                    var path=group.Select(row=>KawasakiPoint(row)).ToArray();
                    if(path.Length<(lap?4:2)||lap&&V.Distance(path[0],path.Last())>.01f)
                        throw new InvalidDataException("Incomplete route "+group.Key);
                    for(int direction=0;direction<(lap?1:2);direction++)
                    {
                        if(direction==1)Array.Reverse(path);
                        tested++;
                        string name=group.Key+(lap?"":direction==0?"-out":"-back");
                        bool jog=lap&&name.StartsWith("jog-",StringComparison.Ordinal);
                        weather=direction==1||name.Contains("rain")||name.Contains("reverse")?2:0;
                        hanshinClimate.SetWeather(weather,true);
                        if(!surface.Snap(path[0],out var start)||V.Distance(start,path[0])>.28f)
                        {
                            check(false,$"{name} spawn={path[0]:F3} support={start:F3} "+surface.TokyoContact(path[0],V.forward));
                            continue;
                        }
                        HanshinProofPose(start,V.ProjectOnPlane(path[1]-start,V.up).normalized);
                        if(lap){if(jog)pace.Shift(0);else pace.ToggleMode(0);}
                        yield return null;
                        // Keep the burst directory small. Always capture faults.
                        if(!burst)ShotStation("start");
                        void ShotStation(string tag)=>shot(name+"-"+tag);
                        int suspects=0;
                        int count=0,bad=0,covered=0,legs=0,photo=0,dirt=0;
                        float rise=0,peak=0,worst=0;
                        double distance=0;
                        bool rear=name.StartsWith("rear-",StringComparison.Ordinal)&&name.Contains("-descent-");
                        float next=lap?160:rear?2:18;
                        void Record(int leg,float step)
                        {
                            int mask=KawasakiMask(out var head);
                            if(outfit!=null&&count%12==0&&outfit.Sample(name,count)>0&&++suspects<=2)
                                ShotStation("inspect-"+count);
                            bool roof=KawasakiCovered(head);
                            if(roof)covered++;
                            if(mask!=0&&++bad<=2)
                            {
                                V aim=Quaternion.Euler(0,heading,0)*V.forward;
                                Debug.Log($"[KawasakiRun] {name} frame={count+(lap?1:0)} leg={leg} mask={mask} feet={feet:F4} heading={heading:F2} speed={walkSpeed:F3} "+surface.KawasakiGround(feet)+" "+surface.TokyoContact(feet,aim));
                                ShotStation("fault-"+bad);
                            }
                            if(lap)
                            {
                                float soil=surface.MudFactorAt(feet);
                                if(soil>.99f)dirt++;
                                var coat=walker.WeatherCoat.State;
                                laps.WriteLine(FormattableString.Invariant($"{name},{count+1},{leg},{feet.x:F5},{feet.z:F5},{feet.y:F5},{distance:F5},{step*60:F5},{(mask&1)==0},{(mask&2)==0},{(mask&4)==0},{(mask&8)==0},{radius:F4},{head.y:F4},{pace.Gear},{weather},{soil:F3},{coat.Wet:F4},{coat.Mud:F4},{left.position.y:F5},{right.position.y:F5}"));
                            }
                            else links.WriteLine(FormattableString.Invariant($"{name},{count},{leg},{feet.x:F5},{feet.y:F5},{feet.z:F5},{step:F5},{mask},{roof},{head.y:F4},{radius:F4},{weather}"));
                            count++;
                        }
                        if(lap)Record(1,0);
                        else if(KawasakiMask(out _)!=0)check(false,"unclear link spawn "+name);
                        Debug.Log($"[KawasakiRun] {name} start={start:F4} heading={heading:F2} gear={pace.Gear} weather={weather} "+surface.KawasakiGround(start));
                        for(int i=1;i<path.Length;i++)
                        {
                            var target=path[i];
                            var dirn=V.ProjectOnPlane(target-feet,V.up);
                            float length=dirn.magnitude;
                            dirn.Normalize();
                            yaw=Mathf.Atan2(dirn.x,dirn.z)*Mathf.Rad2Deg;
                            int stalled=0,first=count;
                            for(int j=0;j<Mathf.CeilToInt(length*70)+170;j++)
                            {
                                var aim=target-feet;
                                if(V.Dot(aim,dirn)<(lap?.052f:.045f))break;
                                if(!lap)
                                {
                                    float span=V.ProjectOnPlane(aim,V.up).magnitude;
                                    if(pace.Jogging?span<4.35f:span>7f)pace.Shift(walkSpeed);
                                    yaw=Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg;
                                }
                                V prev=feet;
                                MoveWalk(Vector2.up,KawasakiDt);
                                float step=V.ProjectOnPlane(feet-prev,V.up).magnitude;
                                rise=Mathf.Max(rise,Mathf.Abs(feet.y-prev.y));
                                distance+=step;
                                peak=Mathf.Max(peak,step);
                                // Let the native hair, clothing and tail springs finish
                                // their LateUpdate before sampling near a stair.
                                if(animate)yield return null;
                                Record(i,step);
                                if(burst&&KawasakiBurstFrame(name,i,j,out var label))
                                {
                                    shot(label);
                                    var t=cam.transform;
                                    V p=t.position,a=t.eulerAngles;
                                    cameras.WriteLine(FormattableString.Invariant($"{label},{p.x:F6},{p.y:F6},{p.z:F6},{a.y:F6},{a.x:F6},{cam.fieldOfView:F4},{name},{count-1},{i}"));
                                    if(!animate)yield return null;
                                }
                                if(!burst&&distance>next)
                                {
                                    ShotStation((++photo).ToString("00"));
                                    next+=lap?300:rear?2:70;
                                }
                                stalled=step<.00008f?stalled+1:0;
                                if(stalled>40)break;
                                if(!animate&&count%220==0){Place();yield return null;}
                            }
                            float miss=V.Distance(feet,target);
                            worst=Mathf.Max(worst,miss);
                            if(count==first||miss>(lap?.46f:.34f)||stalled>40)
                            {
                                Debug.Log($"[KawasakiRun] STOP {name} frame={count} leg={i} feet={feet:F4} target={target:F4} heading={heading:F2} speed={walkSpeed:F3} "+surface.KawasakiGround(feet)+" "+surface.TokyoContact(feet,dirn));
                                ShotStation("stuck");
                                break;
                            }
                            legs++;
                        }
                        float gap=V.Distance(lap?start:path.Last(),feet);
                        bool ok=legs==path.Length-1&&bad==0&&rise<.185f&&peak<=(lap?.26f:.10f)&&gap<(lap?.24f:.23f);
                        if(lap)
                        {
                            var coat=walker.WeatherCoat.State;
                            bool weatherOk=dirt==count&&(weather!=2||coat.Wet>.9f&&coat.Mud>.7f);
                            Debug.Log($"[KawasakiRun] {name} dirt={dirt}/{count} wet={coat.Wet:F3} mud={coat.Mud:F3} weatherOK={weatherOk}");
                            ok&=weatherOk;
                        }
                        summary.WriteLine(FormattableString.Invariant($"{name},{legs},{path.Length-1},{count},{distance:F5},{peak:F5},{rise:F5},{gap:F5},{worst:F5},{bad},{covered},{ok}"));
                        summary.Flush();laps.Flush();links.Flush();
                        check(ok,$"{name} legs={legs}/{path.Length-1} steps={count} distance={distance:F3} peakStep={peak:F5} rise={rise:F5} gap={gap:F4} worst={worst:F4} maskFailures={bad} roof={covered}");
                        if(!burst)ShotStation("end");
                        yield return null;
                    }
                }
            }
        }
        check(tested>0,"route count="+tested);
        if(only!=""&&only!="links"&&only!="laps")check(requested.Count==0,"unmatched routes "+string.Join(",",requested));
    }

    // Test the actual visible inner faces of a pair of parallel barriers.
    // Each survey row contains a centre point, world XZ normal and clear
    // half-width (not a wall centreline or the outer edge of a railing).
    IEnumerator KawasakiProbes(string root,string dir,Action<string> shot,Action<bool,string> check)
    {
        weather=0;hanshinClimate.SetWeather(0,true);
        using(var file=new StreamWriter(Path.Combine(dir,"contact.csv")))
        using(var geo=new StreamWriter(Path.Combine(dir,"geometry.csv")))
        {
            file.WriteLine("test,sign,advance,radius,skin,gapError,invalid,name,drift,firstHit");
            geo.WriteLine("test,sign,stride,advance,gapError,hit,invalid");
            int index=0;
            foreach(var row in KawasakiRows(root,"probes"))
            {
                var anchor=KawasakiPoint(row);
                var across=new V(KawasakiNumber(row[4]),0,KawasakiNumber(row[5])).normalized;
                float width=KawasakiNumber(row[6]);
                if(width<=0||across.sqrMagnitude<.9f)throw new InvalidDataException(row[0]);
                foreach(int sign in new[]{-1,1})
                {
                    V dirn=across*sign;
                    if(!surface.Snap(anchor,out var start)||V.Distance(anchor,start)>.16f)
                    {
                        check(false,"probe placement "+row[0]);continue;
                    }
                    float expected=width-surface.TokyoRadius-surface.TokyoSkin;
                    float Progress(V p)=>V.Dot(p-start,dirn);
                    foreach(float stride in new[]{.036f,.18f,.72f})
                    {
                        var pos=start;
                        bool hit=false;
                        int invalid=0;
                        for(float left=width+1;left>.0001f;left-=stride)
                        {
                            pos=surface.Move(pos,dirn*Mathf.Min(left,stride),out var touched);
                            hit|=touched;
                            if(!surface.ClearBody(pos)||!surface.Snap(pos,out var support)||Mathf.Abs(pos.y-support.y)>.12f)invalid++;
                        }
                        float delta=expected-Progress(pos);
                        geo.WriteLine(FormattableString.Invariant($"{index},{sign},{stride:F3},{Progress(pos):F5},{delta:F5},{hit},{invalid}"));
                        if(!hit||invalid!=0||Mathf.Abs(delta)>=.045f)
                            check(false,$"sweep {row[0]} side={sign} stride={stride} error={delta:F4} bad={invalid}");
                    }
                    HanshinProofPose(start,dirn);
                    string contact=surface.KawasakiFirstContact(start,dirn,width+1);
                    int bad=0,steps=Mathf.CeilToInt(width/SapporoWalker.Walk*60)+110;
                    float drift=0;
                    V rest=start;
                    for(int i=0;i<steps;i++)
                    {
                        MoveWalk(Vector2.up,KawasakiDt);
                        if(KawasakiMask(out _)!=0)bad++;
                        if(i==steps-46)rest=feet;
                        if(i>steps-46)drift=Mathf.Max(drift,V.Distance(feet,rest));
                    }
                    float advance=Progress(feet),error=expected-advance;
                    file.WriteLine(FormattableString.Invariant($"{index},{sign},{advance:F5},{surface.TokyoRadius:F5},{surface.TokyoSkin:F5},{error:F5},{bad},{row[0]},{drift:F5},\"{contact.Replace("\"","'")}\""));
                    bool ok=Mathf.Abs(error)<.045f&&bad==0&&drift<.025f;
                    check(ok,$"contact {row[0]} side={sign} from={start:F4} to={feet:F4} error={error:F4} drift={drift:F4} invalid={bad} {contact}");
                    if(!ok)shot("contact-"+index+"-"+sign);
                    yield return null;
                }
                index++;
            }
            check(index>0,"two-sided contact stations="+index);
        }
    }

    IEnumerator KawasakiSelect(Action<bool,string> check)
    {
        panel.Show();
        yield return null;
        var before=course;
        var view=cam.transform.position;
        foreach(int w in new[]{2,3,1,0})
        {
            panel.Click("Weather"+w);
            yield return null;
            check(course==before&&KawasakiActive&&weather==w&&hanshinClimate.Weather==w&&cam.transform.position==view,"in-place panel weather "+w);
        }
        var choices=Choices;
        check(choices.Length==6&&choices.All(g=>g.dirt)&&choices[0].routes.Select(r=>r.distance).SequenceEqual(new[]{1400,1600,2100}),
              "original dirt gates and standard distances");
        for(int gate=0;gate<choices.Length;gate++)
        {
            var option=choices[gate];
            panel.Click("Gates");yield return null;
            panel.Click("Option"+gate);yield return null;
            for(int i=0;i<option.routes.Length;i++)
            {
                if(option.Multiple)
                {
                    if(i!=0){panel.Click("Distances");yield return null;}
                    panel.Click("Option"+i);yield return null;
                }
                var route=option.routes[i];
                check(KawasakiActive&&gateIndex==gate&&gateObject&&CurrentRoute==route&&startObject&&
                      V.Distance(startObject.transform.position,route.startPoint)<.002f,
                      $"gate {gate} start {route.distance}m {route.startPoint:F3}");
            }
        }
        if(startObject){panel.Click("StartToggle");yield return null;}
        if(gateObject){panel.Click("Toggle");yield return null;}
        check(!startObject&&!gateObject,"panel hides starts and gates");
        HanshinNativeToggle();
        yield return null;
        check(!HanshinNativeActive&&course&&selected=="10103"&&!hanshin&&!hanshinClimate,"F8 stock course");
        HanshinNativeToggle();
        yield return null;
        check(KawasakiActive,"F8 enhancement");
        if(!KawasakiActive)yield break;
        var sorted=Courses.Keys.OrderBy(x=>x).ToArray();
        IEnumerator Change(string id)
        {
            panel.Click("Tracks");yield return null;
            int from=Array.IndexOf(sorted,selected)/8,index=Array.IndexOf(sorted,id),to=index/8;
            while(from!=to)
            {
                panel.Click(from<to?"Next":"Prev");
                from+=from<to?1:-1;
                yield return null;
            }
            panel.Click("Option"+index);
            yield return null;
            yield return null;
            check(course&&selected==id&&!walking&&walker==null&&surface==null,"track panel "+id+" and old walker released");
        }
        if(!CanUseLocalRunnerForProof()){check(false,"local runner unavailable");yield break;}
        panel.Click("Explore");yield return null;
        panel.Click("Walk");yield return null;
        check(walking&&walker!=null&&walker.Animated&&surface!=null,"animated panel walker");
        panel.Click("Back");yield return null;
        var old=hanshin;
        var oldWeather=hanshinClimate;
        var oldSurface=surface;
        yield return Change("10009");
        check(!old&&!oldWeather&&HanshinNativeActive&&!TokyoActive&&!KawasakiActive,"Hanshin and old enhancement released");
        yield return Change("10006");
        check(TokyoActive&&!KawasakiActive,"Tokyo");
        yield return Change("10001");
        check(course&&details&&!hanshin&&!hanshinClimate,"Sapporo");
        yield return Change("10103");
        check(KawasakiActive&&FindObjectsOfType<HanshinDetail>(true).Length==1&&
              FindObjectsOfType<HanshinClimate>(true).Length==1,"one Kawasaki course and climate on return");
        check(oldSurface!=null&&oldSurface.KawasakiReleased,"previous private physics scene unloaded");
        if(!KawasakiActive)yield break;
        panel.Click("Weather2");yield return null;
        yield return new WaitForSecondsRealtime(2.3f);
        check(hanshinClimate.Climate.y>.98f,"rain settles after return");
        panel.Click("Explore");yield return null;
        panel.Click("Walk");yield return null;
        if(walking&&walker!=null&&walker.Animated&&surface!=null)
        {
            panel.Click("Travel0");yield return null;
            check(walkSpot==0&&V.Distance(ActiveWalkSpots[0].point,feet)<.28f&&KawasakiMask(out _)==0,
                  "animated runner reattached at first stop");
        }
        else check(false,"runner reattach");
        check(panel.Misses==0,"selector missed hit tests="+panel.Misses);
    }

    IEnumerator KawasakiBench(string dir,Action<bool,string> check)
    {
        if(Application.isBatchMode||!CanUseLocalRunnerForProof()){check(false,"windowed local runner required");yield break;}
        ToggleWalk();
        if(!walking||walker==null||!walker.Animated){check(false,"windowed runner");yield break;}
        int count=ActiveWalkSpots.Length;
        Debug.Log($"[KawasakiBench] window={Screen.width}x{Screen.height} vSync={QualitySettings.vSyncCount} limit={Application.targetFrameRate} MSAA={QualitySettings.antiAliasing} URP={UnityEngine.Rendering.Universal.UniversalRenderPipeline.asset.msaaSampleCount} GPU={SystemInfo.graphicsDeviceName} API={SystemInfo.graphicsDeviceType}");
        using(var file=new StreamWriter(Path.Combine(dir,"milliseconds.csv")))
        {
            file.WriteLine("spot,frame,ms,x,y,z,yaw");
            // Test the grass at the play park as well as the track cameras.
            foreach(int k in new[]{0,1,14}.Where(i=>i<count))
            {
                Travel(k);
                yield return null;
                double last=Time.realtimeSinceStartupAsDouble;
                var ms=new List<double>();
                for(int frame=-120;frame<480;frame++)
                {
                    yield return null;
                    double now=Time.realtimeSinceStartupAsDouble,dt=now-last;
                    last=now;
                    if(k==0)MoveWalk(Vector2.up,Mathf.Clamp((float)dt,.001f,.09f));
                    else{yaw+=22*(float)dt;MoveWalk(Vector2.zero,0);}
                    Place();
                    if(frame<0)continue;
                    ms.Add(dt*1000);
                    file.WriteLine(FormattableString.Invariant($"{k},{frame},{dt*1000:F5},{feet.x:F4},{feet.y:F4},{feet.z:F4},{yaw:F3}"));
                }
                ms.Sort();
                double low=1000/ms.Skip(ms.Count-(int)Math.Ceiling(.01*ms.Count)).Average();
                Debug.Log($"[KawasakiBench] spot={k} n={ms.Count} seconds={ms.Sum()/1000:F3} FPS={1000/ms.Average():F2} P99ms={ms[(int)Math.Ceiling(.99*ms.Count)-1]:F3} slowest1pctFPS={low:F2}");
                check(walking&&walkSpot==k,"bench "+k+" "+ActiveWalkSpots[k].en);
            }
        }
    }
}

internal sealed partial class SapporoWalkSurface
{
    internal bool KawasakiReleased=>disposed&&(!scene.IsValid()||!scene.isLoaded);
    internal string KawasakiFirstContact(V p,V dirn,float reach)=>
        world.CapsuleCast(p+Lower,p+Upper,Radius,dirn,out var hit,reach,Walls,QueryTriggerInteraction.Ignore)
        ? $"{hit.collider.name} at {hit.point:F4} normal={hit.normal:F4}" : "no hit";
    internal string KawasakiGround(V p)=>
        world.Raycast(p+V.up*.24f,V.down,out var hit,.52f,Floors|Platforms,QueryTriggerInteraction.Ignore)
        ? $"ground={hit.collider.name} at {hit.point:F4}" : "no floor below foot centre";
}
