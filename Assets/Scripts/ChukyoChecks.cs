using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using V = UnityEngine.Vector3;

// Local Player checks only. No test colliders or alternate controller.
internal sealed partial class SapporoWalkSurface
{
    internal string ChukyoGround(V point)
    {
        return world.Raycast(point+V.up*.22f,V.down,out var h,.54f,Floors|Platforms,QueryTriggerInteraction.Ignore)
            ? h.collider.name.Replace(',', '_') : "none";
    }

    internal bool ChukyoBarrier(V point,V direction,float distance,out RaycastHit hit) =>
        world.CapsuleCast(point+Lower,point+Upper,Radius,direction,out hit,distance,Walls,QueryTriggerInteraction.Ignore);
}

public sealed partial class CourseScene
{
    sealed class ChukyoTest
    {
        readonly string[] args = Environment.GetCommandLineArgs();
        readonly string[] modes, filter;
        readonly string plan, output;
        public readonly bool pictures;
        readonly string[] shotFilter;
        public bool Capture(string label) => pictures && shotFilter.Any(prefix=>label.StartsWith(prefix,StringComparison.Ordinal));
        public int failures;

        public ChukyoTest()
        {
            string Arg(string key,string fallback) {
                int i = Array.IndexOf(args,key);
                return i>=0 && i+1<args.Length ? args[i+1] : fallback;
            }
            string root = Arg("-chukyo-qa","");
            if (!Directory.Exists(root)) throw new DirectoryNotFoundException("Missing -chukyo-qa directory " + root);
            plan = Arg("-chukyo-plan",root);
            output = Path.Combine(root,Label(Arg("-chukyo-pass","trial")));
            Directory.CreateDirectory(output);
            modes = Arg("-chukyo-mode","laps").Split(',');
            string[] known = { "laps","branches","links","probes","jumps","jump-controls","spots","photos","select","perf" };
            foreach (var mode in modes)
                if (!known.Contains(mode)) throw new ArgumentException("Unknown Chukyo mode " + mode);
            filter = Arg("-only","").Split(',');
            pictures = !args.Contains("-motion-only");
            shotFilter = Arg("-chukyo-shots","").Split(',');
            if (Mode("photos") && !pictures) throw new ArgumentException("photos conflicts with -motion-only");
            Debug.Log($"[ChukyoQA] plan={plan} output={output} modes={string.Join(",",modes)} filter={string.Join(",",filter)}");
        }

        public bool Mode(string key) => modes.Contains(key);
        public bool Selected(string name) => filter.Any(x => name.StartsWith(x,StringComparison.Ordinal));
        public bool Filtered => !filter.Contains("");
        public void Check(bool ok,string result)
        {
            if (!ok) failures++;
            Debug.Log("[ChukyoQA] " + (ok?"OK ":"FAIL ") + result);
        }
        public static string Label(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.TrimEnd(' ','.')!=name ||
                name.IndexOfAny(Path.GetInvalidFileNameChars())>=0)
                throw new InvalidDataException("Invalid label " + name);
            return name;
        }
        public static float Number(string cell)
        {
            float value = float.Parse(cell, CultureInfo.InvariantCulture);
            if (float.IsInfinity(value) || float.IsNaN(value)) throw new InvalidDataException("Invalid coordinate " + cell);
            return value;
        }
        public static V Point(string[] a,int index=1) => new V(Number(a[index]),Number(a[index+1]),Number(a[index+2]));
        public bool Has(string file) => File.Exists(Path.Combine(plan,file));
        public IEnumerable<string[]> Rows(string file) => File.ReadLines(Path.Combine(plan,file)).Skip(1)
            .Where(s=>!string.IsNullOrWhiteSpace(s)).Select(s=>s.Split(','));
        FileStream New(string name) => new FileStream(Path.Combine(output,Label(name)),FileMode.CreateNew,FileAccess.Write,FileShare.Read);
        public StreamWriter Csv(string name,string header)
        {
            var writer = new StreamWriter(New(name+".csv"));
            writer.WriteLine(header);
            return writer;
        }
        public void Image(string name,Texture2D image)
        {
            using (var f=New(name+".png")) {
                var bytes=image.EncodeToPNG();
                f.Write(bytes,0,bytes.Length);
            }
        }
    }

    // Forward failures from nested iterators to the calling script. In particular,
    // a missing plan or asset should not leave a batch Player waiting forever.
    IEnumerator ChukyoChecks()
    {
        Debug.unityLogger.logEnabled=true;
        testing=true;
        Application.runInBackground=true;
        var pending=new Stack<IEnumerator>();
        pending.Push(ChukyoSuite());
        while (pending.Count>0) {
            object next;
            try {
                var top=pending.Peek();
                if (!top.MoveNext()) { pending.Pop(); continue; }
                next=top.Current;
                if (next is IEnumerator nested) { pending.Push(nested); continue; }
            } catch (Exception ex) {
                Debug.LogException(ex);
                Application.Quit(3);
                while (pending.Count>0) (pending.Pop() as IDisposable)?.Dispose();
                yield break;
            }
            yield return next;
        }
    }

    bool ChukyoRunnerReady => walking && walker!=null && walker.Animated && walkerPlaced &&
        walker.Model && walker.Model.HeadBone && surface!=null;
    bool ChukyoTestReady => selected=="10007" && HanshinNativeActive && hanshin.Architecture;

    IEnumerator ChukyoSuite()
    {
        var q=new ChukyoTest();
        yield return null;
        Debug.Log($"[ChukyoQA] course={selected} {Screen.width}x{Screen.height} {Screen.fullScreenMode} batch={Application.isBatchMode} " +
                  $"{SystemInfo.graphicsDeviceName} {SystemInfo.graphicsDeviceType} Unity={Application.unityVersion} profile={ResourceProfiles.Selected} " +
                  $"vsync={QualitySettings.vSyncCount} limit={Application.targetFrameRate} AA={QualitySettings.antiAliasing} " +
                  $"URP={UniversalRenderPipeline.asset.msaaSampleCount} scale={UniversalRenderPipeline.asset.renderScale:F3}");
        q.Check(Screen.width==2560 && Screen.height==1440,"2K Player");
        if (!ChukyoTestReady || !CanUseLocalRunnerForProof())
            throw new InvalidOperationException("Requires active 10007 and local-only resource profile");
        if (q.Mode("select")) yield return ChukyoSelection(q);
        if (!ChukyoTestReady) throw new InvalidOperationException("10007 missing after selector round trip");
        if (q.Mode("perf")) yield return ChukyoPerformance(q);
        bool routes=q.Mode("laps") || q.Mode("links") || q.Mode("branches");
        bool probes=q.Mode("probes") || (q.Mode("links") && q.Has("probes.csv") && !q.Filtered);
        bool walk=routes || q.Mode("spots") || probes || q.Mode("jumps") || q.Mode("jump-controls");
        if (walk || q.Mode("photos")) {
            var canvases=FindObjectsOfType<Canvas>(true).Where(c=>c.enabled).ToArray();
            foreach (var c in canvases) c.enabled=false;
            using (var frames=new CheckFrames(cam,q.pictures)) {
                void Shot(string label) {
                    if (!q.Capture(label)) return;
                    Place();
                    hanshinClimate.SyncCamera();
                    frames.Draw();
                    var image=frames.Capture();
                    try { q.Image(label,image); } finally { Destroy(image); }
                }
                ChukyoWeather(0);
                if (q.Mode("photos")) yield return ChukyoPhotos(q,Shot);
                if (walk) {
                    if (!walking) ToggleWalk();
                    yield return null;
                    if (!ChukyoRunnerReady) throw new InvalidOperationException("No live animated walker");
                    Debug.Log($"[ChukyoQA] animated={walker.Animated} profile={walker.Profile.id} scale={walker.Model.BodyScale:F4} " +
                              $"raceType={walker.RunningType} run={walker.Profile.Run:F4} radius={surface.TokyoRadius:F4} skin={surface.TokyoSkin:F4}");
                    if (q.Mode("spots")) yield return ChukyoSpots(q,Shot);
                    if (probes) yield return ChukyoContacts(q,Shot);
                    if (q.Mode("jumps")) yield return ChukyoJumps(q,Shot);
                    if (q.Mode("jump-controls")) yield return ChukyoJumpControls(q,Shot);
                    if (routes) yield return ChukyoPaths(q,Shot);
                    StopWalk();
                }
            }
            foreach (var c in canvases) if (c) c.enabled=true;
        }
        Close();
        yield return null;
        yield return null;
        q.Check(!course && !walking && surface==null && walker==null &&
            FindObjectsOfType<HanshinDetail>(true).Length==0 && FindObjectsOfType<HanshinClimate>(true).Length==0,
            "course, weather and walker released");
        Debug.Log("[ChukyoQA] Finish faults="+q.failures);
        Application.Quit(q.failures==0 ? 0 : 4);
    }

    void ChukyoWeather(int state,int period=1)
    {
        weather=state;
        hanshinClimate.SetWeather(state,true);
        hanshinClimate.SetTime(period,true);
    }

    int ChukyoMask(out bool covered)
    {
        V head=walker.Model.HeadBone.transform.position;
        covered=hanshin.Architecture.Sheltered(head);
        int mask=0;
        if (!surface.ClearBody(feet)) mask|=1;
        if (!surface.Snap(feet,out var floor) || Mathf.Abs(feet.y-floor.y)>.12f) mask|=2;
        if (!surface.WingHeadClear(head)) mask|=4;
        if (!surface.WingViewClear(focus,WalkRotation*V.back,radius)) mask|=8;
        return mask;
    }

    IEnumerator ChukyoSpots(ChukyoTest q,Action<string> shot)
    {
        var stops=ActiveWalkSpots;
        q.Check(stops.Length>0,"navigation stops="+stops.Length);
        using (var log=q.Csv("stops","index,x,y,z,gap,mask,covered,ground,placed")) {
            for (int i=0;i<stops.Length;i++) {
                Travel(i);
                if (!ChukyoRunnerReady) throw new InvalidOperationException("Walker detached at stop "+i);
                MoveWalk(Vector2.zero,0);
                yield return null;
                float gap=V.Distance(feet,stops[i].point);
                int mask=ChukyoMask(out bool covered);
                bool ok=walkSpot==i && gap<.35f && mask==0;
                q.Check(ok,$"stop {i} {stops[i].en} feet={feet:F3} gap={gap:F3} mask={mask} covered={covered}");
                log.WriteLine(FormattableString.Invariant($"{i},{feet.x:F4},{feet.y:F4},{feet.z:F4},{gap:F4},{mask},{covered},{surface.ChukyoGround(feet)},{ok}"));
                shot("stop-"+i.ToString("00"));
            }
        }
    }

    IEnumerator ChukyoPhotos(ChukyoTest q,Action<string> shot)
    {
        float fov=cam.fieldOfView;
        Overview();
        shot("overview");
        Finish();
        foreach (int state in new[]{0,1,2,3}) {
            ChukyoWeather(state);
            yield return null;
            shot("finish-weather-"+state);
        }
        ChukyoWeather(2,3);
        yield return null;
        shot("finish-rain-night");
        ChukyoWeather(0);
        if (q.Has("shots.csv")) foreach (var row in q.Rows("shots.csv")) {
            if (!q.Selected(row[0])) continue;
            V eye=ChukyoTest.Point(row);
            focus=ChukyoTest.Point(row,4);
            V d=focus-eye;
            radius=d.magnitude;
            if (radius<.01f) throw new InvalidDataException("Zero view vector "+row[0]);
            yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
            pitch=-Mathf.Asin(d.y/radius)*Mathf.Rad2Deg;
            cam.fieldOfView=ChukyoTest.Number(row[7]);
            Place();
            yield return null;
            shot("view-"+row[0]);
        }
        cam.fieldOfView=fov;
        Overview();
        Place();
    }

    // Waypoints supply headings only. One placement per run. Keep all movement,
    // including stuck frames, in the same odometer and support trace.
    IEnumerator ChukyoPaths(ChukyoTest q,Action<string> shot)
    {
        var runs=new List<(string name,V[] path,bool link,bool branch)>();
        void Add(string name,V[] path,bool link=false,bool branch=false)
        {
            ChukyoTest.Label(name);
            if (!q.Selected(name)) return;
            if (path.Length<2 || runs.Any(x=>x.name==name)) throw new InvalidDataException("Bad or duplicate route "+name);
            for (int i=1;i<path.Length;i++)
                if (V.ProjectOnPlane(path[i]-path[i-1],V.up).magnitude<.06f)
                    throw new InvalidDataException($"Degenerate horizontal leg {name} {i}");
            runs.Add((name,path,link,branch));
        }
        void Read(string mode,string file)
        {
            if (!q.Mode(mode)) return;
            int before=runs.Count;
            foreach (var group in q.Rows(file).GroupBy(row=>row[0])) {
                var path=group.Select(row=>ChukyoTest.Point(row)).ToArray();
                if (mode=="links") {
                    Add(group.Key+"-out",path,true);
                    Add(group.Key+"-back",path.Reverse().ToArray(),true);
                } else if (mode=="laps") {
                    if (!group.Key.StartsWith("lap-") || V.Distance(path[0],path.Last())>.01f)
                        throw new InvalidDataException("Require closed lap-* track: "+group.Key);
                    Add(group.Key,path);
                    Add("pace-"+group.Key.Substring(4),path);
                } else Add(group.Key,path,false,true);
            }
            if (!q.Filtered) q.Check(runs.Count>before,mode+" plans="+(runs.Count-before));
        }
        Read("laps","routes.csv");
        if (q.Mode("laps") && !q.Filtered)
            foreach (string lap in new[]{"lap-turf","lap-dirt"})
                q.Check(runs.Any(x=>x.name==lap),"expected "+lap);
        Read("links","links.csv");
        Read("branches","branches.csv");
        if (runs.Count==0) throw new InvalidDataException("No matching routes");

        using (var summary=q.Csv("routes","run,legs,expected,steps,distance,endGap,maxRise,worstWaypoint,bad,stalled,ok"))
        using (var avatar=runs.Any(x=>!x.link) ? q.Csv("avatar","run,frame,leg,u,n,height,clear,supported,distance,speed,headClear,viewClear,follow,headY,ground,heading,weather") : null)
        using (var travel=runs.Any(x=>x.link) ? q.Csv("travel","run,frame,leg,x,y,z,step,mask,covered") : null)
        using (var poses=q.Csv("starts","run,x,y,z,heading,weather,bodyScale,ground,mask,covered")) {
            foreach (var run in runs) {
                string name=run.name;
                V[] path=run.path;
                bool lap=!run.link && !run.branch;
                bool fast=lap && name.StartsWith("pace-");
                if (!ChukyoRunnerReady && !run.branch) {
                    if (!walking) ToggleWalk();
                    if (!ChukyoRunnerReady) { q.Check(false,"No runner for "+name); continue; }
                }
                if (fast && !walker.CanRace) { q.Check(false,"Missing race clips "+name); continue; }
                ChukyoWeather(run.link && name.EndsWith("-back") ? 2 : 0);
                if (run.branch && (name.StartsWith("dirt") || name.StartsWith("turf")) &&
                    int.TryParse(name.Substring(4),out int length)) {
                    bool dirt=name.StartsWith("dirt");
                    int gate=Array.FindIndex(Choices,g=>g.dirt==dirt && g.routes.Any(t=>t.distance==length));
                    if (gate<0) { q.Check(false,"No selector entry "+name); continue; }
                    SetGate(gate,false);
                    SelectRoute(Array.FindIndex(Choices[gate].routes,t=>t.distance==length));
                    q.Check(startObject && CurrentRoute?.distance==length && CurrentGate.dirt==dirt,"gate "+name);
                    if (startObject) shot("gate-"+name);
                    SetStart(false);
                    yield return null;
                    ToggleWalk();
                    yield return null;
                    if (!ChukyoRunnerReady) { q.Check(false,"No runner for "+name); continue; }
                }

                if (!ChukyoRunnerReady) { q.Check(false,"No runner for "+name); continue; }
                V initial=V.ProjectOnPlane(path[1]-path[0],V.up).normalized;
                if (!surface.Snap(path[0],out V start) || Mathf.Abs(start.y-path[0].y)>.28f) {
                    q.Check(false,$"{name} spawn={path[0]:F4} ground={start:F4} "+surface.TokyoContact(path[0],initial));
                    continue;
                }
                HanshinProofPose(start,initial);
                hanshin.Architecture.ResetVision();
                if (fast) ToggleRace();
                else if (lap) pace.Shift(0);
                int samples=0,completed=0,bad=0,maxStall=0;
                double distance=0;
                float maxRise=0,worst=0;
                string problem="";
                void Record(int leg,float step,bool origin=false) {
                    int mask=ChukyoMask(out bool covered);
                    if (origin) poses.WriteLine(FormattableString.Invariant($"{name},{(double)feet.x:F5},{(double)feet.y:F5},{(double)feet.z:F5},{heading:F4},{weather},{walker.Model.BodyScale:F4},{surface.ChukyoGround(feet)},{mask},{covered}"));
                    if (mask!=0 && ++bad==1) {
                        V forward=Quaternion.Euler(0,heading,0)*V.forward;
                        problem=$"first fault leg={leg} frame={(run.link?samples:samples+1)} mask={mask} pos={feet:F4} speed={walkSpeed:F3} heading={heading:F3} floor={surface.ChukyoGround(feet)} {surface.TokyoContact(feet,forward)}";
                        Debug.Log("[ChukyoQA] "+name+" "+problem);
                        shot(name+"-fault");
                    }
                    if (run.link) {
                        if (origin) return;
                        travel.WriteLine(FormattableString.Invariant($"{name},{samples},{leg},{(double)feet.x:F5},{(double)feet.y:F5},{(double)feet.z:F5},{step:F6},{mask},{covered}"));
                    } else {
                        V head=walker.Model.HeadBone.transform.position;
                        avatar.WriteLine(FormattableString.Invariant($"{name},{samples+1},{leg},{(double)feet.x:F5},{(double)feet.z:F5},{(double)feet.y:F5},{(mask&1)==0},{(mask&2)==0},{distance:F6},{step*60:F5},{(mask&4)==0},{(mask&8)==0},{radius:F4},{head.y:F4},{surface.ChukyoGround(feet)},{heading:F3},{weather}"));
                    }
                    samples++;
                }

                Record(1,0,true);
                shot(name+"-start");
                int seen=0;
                int stride=Math.Max(1,(path.Length-1)/(lap?5:3));
                for (int i=1;i<path.Length;i++) {
                    V aim=V.ProjectOnPlane(path[i]-feet,V.up);
                    V d=aim.normalized;
                    int limit=Mathf.CeilToInt(aim.magnitude*75)+180;
                    int stall=0,steps=0;
                    yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
                    while (steps<limit && V.Dot(path[i]-feet,d)>(lap?.041f:.045f)) {
                        if (!lap) {
                            aim=V.ProjectOnPlane(path[i]-feet,V.up);
                            if (run.link && (pace.Jogging ? aim.magnitude<4.35f : aim.magnitude>7f))
                                pace.Shift(walkSpeed);
                            yaw=Mathf.Atan2(aim.x,aim.z)*Mathf.Rad2Deg;
                        }
                        V previous=feet;
                        MoveWalk(Vector2.up,1f/60);
                        float step=V.ProjectOnPlane(feet-previous,V.up).magnitude;
                        distance+=step;
                        maxRise=Mathf.Max(maxRise,Mathf.Abs(feet.y-previous.y));
                        Record(i,step);
                        steps++;
                        stall=step<.00008f?stall+1:0;
                        maxStall=Math.Max(maxStall,stall);
                        if (stall>40) break;
                        if (samples%240==0) { Place(); yield return null; }
                    }
                    float error=V.Distance(feet,path[i]);
                    worst=Mathf.Max(worst,error);
                    if (steps==0 || steps==limit || stall>40 || error>(lap?.65f:.34f) ||
                        (lap && Mathf.Abs(path[i].y-feet.y)>.15f)) {
                        Debug.Log($"[ChukyoQA] {name} stop leg={i} samples={samples} pos={feet:F4} target={path[i]:F4} error={error:F4} heading={heading:F2} v={walkSpeed:F4} ground={surface.ChukyoGround(feet)} "+surface.TokyoContact(feet,d));
                        shot(name+"-stop");
                        break;
                    }
                    completed++;
                    if (q.pictures && i%stride==0 && i<path.Length-1) {
                        shot(name+"-mid-"+(++seen));
                        yield return null;
                    }
                }
                float gap=V.Distance(feet,lap?start:path.Last());
                bool board=hanshin.Architecture.HasScreen;
                bool ok=completed==path.Length-1 && distance>0 && gap<(lap?.20f:.23f) && bad==0 &&
                    maxRise<(lap?.03f:.185f) && (!board || Math.Abs(distance-hanshin.Architecture.VisionRun.x)<.15);
                summary.WriteLine(FormattableString.Invariant($"{name},{completed},{path.Length-1},{samples},{distance:F5},{gap:F5},{maxRise:F5},{worst:F5},{bad},{maxStall},{ok}"));
                summary.Flush(); poses.Flush(); avatar?.Flush(); travel?.Flush();
                q.Check(ok,$"{name} legs={completed}/{path.Length-1} frames={samples} distance={distance:F4} endGap={gap:F4} rise={maxRise:F4} bad={bad} maxStall={maxStall} LED={board}/{hanshin.Architecture.VisionRun.x:F2} {problem}");
                shot(name+"-end");
                yield return null;
            }
        }
    }

    IEnumerator ChukyoContacts(ChukyoTest q,Action<string> shot)
    {
        using (var log=q.Csv("contact","test,sign,advance,radius,skin,gapError,invalid,expected,cast,pointX,pointY,pointZ,nx,ny,nz,drift,collider")) {
            int index=0;
            foreach (var row in q.Rows("probes.csv")) {
                V p=ChukyoTest.Point(row,0);
                V axis=new V(ChukyoTest.Number(row[3]),0,ChukyoTest.Number(row[4])).normalized;
                float edge=ChukyoTest.Number(row[5]);
                if (axis==V.zero || edge<=surface.TokyoRadius) throw new InvalidDataException("Bad probe "+index);
                foreach (int side in new[]{-1,1}) {
                    V d=axis*side;
                    if (!surface.Snap(p,out var start) || Mathf.Abs(start.y-p.y)>.16f) {
                        q.Check(false,$"contact spawn {index}/{side} at {p:F4} "+surface.TokyoContact(p,d));
                        continue;
                    }
                    HanshinProofPose(start,d);
                    bool found=surface.ChukyoBarrier(start,d,edge+.15f,out var hit);
                    string entity=found ? hit.collider.name.Replace(',','_') : "none";
                    int invalid=0;
                    int frames=Mathf.CeilToInt((edge/SapporoWalker.Walk+1.6f)*60);
                    float drift=0;
                    V rest=start;
                    for (int k=0;k<frames;k++) {
                        MoveWalk(Vector2.up,1f/60);
                        if (ChukyoMask(out _)!=0) invalid++;
                        if (k==frames-40) rest=feet;
                        if (k>frames-40) drift=Mathf.Max(drift,V.Distance(feet,rest));
                    }
                    float advance=V.Dot(feet-start,d);
                    float residual=edge-advance-surface.TokyoRadius-surface.TokyoSkin;
                    bool ok=found && invalid==0 && advance>0 && Mathf.Abs(residual)<.045f && drift<.025f;
                    log.WriteLine(FormattableString.Invariant($"{index},{side},{advance:F5},{surface.TokyoRadius:F5},{surface.TokyoSkin:F5},{residual:F5},{invalid},{edge:F5},{hit.distance:F5},{hit.point.x:F4},{hit.point.y:F4},{hit.point.z:F4},{hit.normal.x:F4},{hit.normal.y:F4},{hit.normal.z:F4},{drift:F5},{entity}"));
                    q.Check(ok,$"contact {index}/{side} advance={advance:F4} residual={residual:F4} drift={drift:F4} invalid={invalid} {entity} point={hit.point:F4} normal={hit.normal:F3}");
                    if (!ok || index==0) shot($"contact-{index}-{side}");
                    yield return null;
                }
                index++;
            }
            q.Check(index>0,"contact stations="+index);
        }
    }

    // Independent start per direction and hurdle. Check the physical stop first:
    // an absent seasonal fence must never count as a successful jump.
    IEnumerator ChukyoJumps(ChukyoTest q,Action<string> shot)
    {
        if (!walker.CanRace) throw new InvalidOperationException("Jump test requires race animation");
        using (var log=q.Csv("jumps","name,stop,drift,press,takeoff,takeoffSpeed,apex,landing,end,mask,ok"))
        using (var trace=q.Csv("flight","name,step,x,y,z,progress,speed,airborne,air,sole,mask")) {
            int count=0;
            foreach (var row in q.Rows("jumps.csv")) {
                string name=ChukyoTest.Label(row[0]);
                if (!q.Selected(name)) continue;
                count++;
                V p=ChukyoTest.Point(row);
                V d=new V(ChukyoTest.Number(row[4]),0,ChukyoTest.Number(row[5])).normalized;
                float depth=ChukyoTest.Number(row[6]);
                if (d==V.zero || depth<=0) throw new InvalidDataException("Bad hurdle "+name);
                if (!surface.Snap(p-d*5,out V from) || !surface.Snap(p-d*25+V.up*.55f,out V start) ||
                    Mathf.Abs(from.y-p.y)>.25f || Mathf.Abs(start.y-p.y)>.8f) {
                    q.Check(false,"hurdle spawn "+name);
                    continue;
                }
                float Progress()=>V.Dot(feet-p,d);
                HanshinProofPose(from,d);
                int mask=0;
                float stopped=0,drift=0;
                for (int i=0;i<390;i++) {
                    MoveWalk(Vector2.up,1f/60);
                    mask|=ChukyoMask(out _);
                    if (i==341) stopped=Progress();
                    if (i>341) drift=Mathf.Max(drift,Mathf.Abs(Progress()-stopped));
                }
                q.Check(stopped<-.24f && stopped> -depth*.5f-1.24f && drift<.025f && mask==0,
                    $"hurdle {name} stop={stopped:F3} drift={drift:F4} mask={mask} "+surface.TokyoContact(feet,d));
                shot("press-"+name);
                HanshinProofPose(start,d);
                pace.ToggleMode(0);
                float press=-99,off=-99,speed=0,apex=0,landing=-99;
                bool tried=false,pressed=false,air=false,above=false,landed=false;
                for (int i=0;i<360 && Progress()<9;i++) {
                    if (!tried && Progress()>=-.542f*walkSpeed) {
                        press=Progress();
                        tried=true;
                        pressed=TryWalkJump(Vector2.up);
                    }
                    MoveWalk(Vector2.up,1f/60);
                    var state=walker.Jump;
                    if (!air && state.Airborne) { off=Progress(); speed=walkSpeed; air=true; }
                    if (air && !landed && !state.Airborne) { landing=Progress(); landed=true; }
                    apex=Mathf.Max(apex,state.Height);
                    int issues=surface.ClearBody(feet+V.up*state.Height)?0:1;
                    if (!surface.WingHeadClear(walker.Model.HeadBone.transform.position)) issues|=4;
                    if (!surface.WingViewClear(focus,WalkRotation*V.back,radius)) issues|=8;
                    mask|=issues;
                    trace.WriteLine(FormattableString.Invariant($"{name},{i},{(double)feet.x:F5},{(double)feet.y:F5},{(double)feet.z:F5},{Progress():F5},{walkSpeed:F4},{state.Airborne},{state.Height:F5},{(double)feet.y+state.Height:F5},{issues}"));
                    if (!above && state.Airborne && Progress()>-.11f) {
                        above=true;
                        var saved=(focus,yaw,pitch,radius);
                        focus=feet+V.up*1.87f; radius=6.3f; pitch=12; yaw=heading+74;
                        shot("air-"+name);
                        (focus,yaw,pitch,radius)=saved;
                        Place();
                    }
                    if (i%90==0) yield return null;
                }
                bool ok=pressed && above && landed && landing>depth*.5f+.31f && Progress()>=8.9f &&
                    mask==0 && surface.Snap(feet,out V land) && Mathf.Abs(land.y-feet.y)<.08f;
                log.WriteLine(FormattableString.Invariant($"{name},{stopped:F4},{drift:F4},{press:F4},{off:F4},{speed:F4},{apex:F4},{landing:F4},{Progress():F4},{mask},{ok}"));
                q.Check(ok,$"jump {name} takeoff={off:F3} apex={apex:F3} landing={landing:F3} end={Progress():F3} mask={mask}");
                shot("exit-"+name);
                yield return null;
            }
            q.Check(q.Filtered ? count>0 : count==7,"hurdle approaches="+count);
        }
    }

    IEnumerator ChukyoJumpControls(ChukyoTest q,Action<string> shot)
    {
        if (!walker.CanRace || !hanshin.Architecture.ChukyoDeployed)
            throw new InvalidOperationException("jump-controls requires race clips and -chukyo-hurdles");
        using (var log=q.Csv("jump-controls","name,angle,slow,press,takeoff,speed,apex,landing,end,drift,mask,ok"))
        using (var trace=q.Csv("control-flight","name,angle,step,x,y,z,normal,speed,airborne,air,mask")) {
            int tested=0;
            foreach (var row in q.Rows("jumps.csv")) {
                string name=ChukyoTest.Label(row[0]);
                if (!q.Selected(name)) continue;
                V p=ChukyoTest.Point(row);
                V axis=new V(ChukyoTest.Number(row[4]),0,ChukyoTest.Number(row[5])).normalized;
                float depth=ChukyoTest.Number(row[6]);
                foreach (int angle in new[]{0,-15,15}) {
                    bool slow=angle==0;
                    V d=Quaternion.Euler(0,angle,0)*axis;
                    if (!surface.Snap(p-d*(slow?5:25)+V.up*.55f,out V start) || Mathf.Abs(start.y-p.y)>.8f) {
                        q.Check(false,$"control {name} spawn {angle}");
                        continue;
                    }
                    HanshinProofPose(start,d);
                    if (!slow) ToggleRace();
                    float Normal()=>V.Dot(feet-p,axis);
                    int mask=0;
                    float press=-99,off=-99,speed=0,peak=0,land=-99,drift=0;
                    bool tried=false,pressed=false,air=false,landed=false;
                    V rest=V.zero;
                    for (int i=0;i<430 && Normal()<9;i++) {
                        if (!tried && V.Dot(feet-p,d)>=(slow ? -depth*.5f-.80f : -.542f*walkSpeed)) {
                            tried=true; press=Normal(); pressed=TryWalkJump(Vector2.up);
                        }
                        MoveWalk(Vector2.up,1f/60);
                        var state=walker.Jump;
                        if (!air && state.Airborne) { air=true; off=Normal(); speed=walkSpeed; }
                        if (air && !landed && !state.Airborne) { landed=true; land=Normal(); }
                        peak=Mathf.Max(peak,state.Height);
                        int issues=surface.ClearBody(feet+V.up*state.Height)?0:1;
                        if (!surface.WingHeadClear(walker.Model.HeadBone.transform.position)) issues|=4;
                        if (!surface.WingViewClear(focus,WalkRotation*V.back,radius)) issues|=8;
                        mask|=issues;
                        if (i==380) rest=feet;
                        if (i>380) drift=Mathf.Max(drift,V.Distance(rest,feet));
                        trace.WriteLine(FormattableString.Invariant($"{name},{angle},{i},{(double)feet.x:F5},{(double)feet.y:F5},{(double)feet.z:F5},{Normal():F5},{walkSpeed:F4},{state.Airborne},{state.Height:F5},{issues}"));
                        if (i%180==0) yield return null;
                    }
                    bool outcome=slow ? speed<2 && land<0 && Normal()<-.24f && Normal()>-depth*.5f-1.24f && drift<.025f
                                      : speed>=8 && land>depth*.5f+.31f && Normal()>=8.9f;
                    bool ok=pressed && landed && outcome && mask==0 && surface.Snap(feet,out var floor) && Mathf.Abs(feet.y-floor.y)<.08f;
                    log.WriteLine(FormattableString.Invariant($"{name},{angle},{slow},{press:F4},{off:F4},{speed:F4},{peak:F4},{land:F4},{Normal():F4},{drift:F5},{mask},{ok}"));
                    q.Check(ok,$"control {name} angle={angle} slow={slow} pressed={pressed} speed={speed:F3} landed={land:F4} end={Normal():F4} drift={drift:F4} mask={mask}");
                    if (!ok) shot($"issue-{name}-{angle}");
                    tested++;
                }
            }
            q.Check(q.Filtered ? tested>0 : tested==21,"jump controls="+tested);
        }
    }

    IEnumerator ChukyoSelection(ChukyoTest q)
    {
        panel.Show();
        yield return null;
        var original=course;
        var view=cam.transform.position;
        int misses=panel.Misses;
        foreach (int w in new[]{2,3,1,0}) {
            panel.Click("Weather"+w);
            yield return null;
            q.Check(ChukyoTestReady && course==original && weather==w && hanshinClimate.Weather==w &&
                cam.transform.position==view,"weather "+w+" preserves camera and course");
            if (w==2) {
                yield return new WaitForSecondsRealtime(2.35f);
                q.Check(hanshinClimate.Climate.y>.98f,"rain transition");
            }
        }
        HanshinNativeToggle();
        yield return null;
        q.Check(!HanshinNativeActive && course && selected=="10007","F8 native");
        HanshinNativeToggle();
        yield return null;
        q.Check(ChukyoTestReady,"F8 enhanced");

        if (ChukyoTestReady) {
            var venue=hanshin.Architecture;
            bool initial=venue.ChukyoDeployed;
            for (int i=0;i<4;i++) {
                venue.ToggleChukyoHurdles();
                yield return null;
                bool on=(i%2==0) ? !initial : initial;
                int expected=on ? 7 : 0;
                int walls=venue.WalkMeshes.Count(m=>!m.floor && m.mesh.name.StartsWith("Chukyo | hurdle "));
                int visible=venue.GetComponentsInChildren<MeshRenderer>()
                    .Count(r=>r.enabled && r.name.StartsWith("Chukyo | hurdle ") && !r.name.EndsWith(" | fine brush"));
                q.Check(venue.ChukyoDeployed==on && walls==expected && visible==expected,
                    $"hurdle toggle {i+1} expected={expected} visual={visible} physics={walls}");
            }
        }

        var ids=Courses.Keys.OrderBy(x=>x).ToArray();
        foreach (string id in new[]{"10006","10007","10009","10001","10007"}) {
            panel.Click("Tracks");
            yield return null;
            int from=Array.IndexOf(ids,selected)/8,to=Array.IndexOf(ids,id)/8;
            while (from!=to) {
                panel.Click(from<to?"Next":"Prev");
                from+=from<to?1:-1;
                yield return null;
            }
            panel.Click("Option"+Array.IndexOf(ids,id));
            yield return null;
            yield return null;
            bool stage=id=="10001" ? details && !hanshin : HanshinNativeActive && hanshin.Tokyo==(id=="10006");
            int expected=id=="10001"?0:1;
            q.Check(course && selected==id && stage && !walking && surface==null &&
                FindObjectsOfType<HanshinDetail>(true).Length==expected &&
                FindObjectsOfType<HanshinClimate>(true).Length==expected,"selector "+id+" active="+selected);
        }
        q.Check(panel.Misses==misses,"UI hit test misses="+(panel.Misses-misses));
        if (ChukyoTestReady) {
            ToggleWalk();
            yield return null;
            q.Check(ChukyoRunnerReady,"animated walker reattached");
            if (ChukyoRunnerReady) {
                V before=feet;
                for (int i=0;i<60;i++) MoveWalk(Vector2.up,1f/60);
                q.Check(V.Distance(feet,before)>.4f && ChukyoMask(out _)==0,"re-entered course has working motion");
            }
            StopWalk();
        }
    }

    // Capture successive rendered frame intervals with no manual camera draws
    // or CSV formatting in the measured loop. Retain stalls in the raw trace.
    IEnumerator ChukyoPerformance(ChukyoTest q)
    {
        if (Application.isBatchMode) throw new InvalidOperationException("perf requires a normal Player window");
        ToggleWalk();
        yield return null;
        if (!ChukyoRunnerReady) throw new InvalidOperationException("perf requires an animated walker");
        const int warm=120, count=480;
        var times=new double[count];
        var positions=new V[count];
        using (var log=q.Csv("milliseconds","spot,frame,ms,x,y,z")) {
            int n=ActiveWalkSpots.Length;
            // The last two are measurement poses, never added to the public navigation list.
            foreach (int spot in new[]{0,Math.Min(n-1,5),n-1,n,n+1}.Distinct()) {
                bool nearby=spot>=n;
                if (nearby) {
                    var target=spot==n?new V(132.1f,0,-45.36f):new V(246.5f,.01f,-73);
                    if(!surface.Snap(target,out V landing) || Mathf.Abs(landing.y-target.y)>.08f)
                        throw new InvalidDataException("Missing detail surface "+spot);
                    HanshinProofPose(landing,spot==n?V.back:V.right);
                } else Travel(spot);
                if (!ChukyoRunnerReady || (!nearby && walkSpot!=spot)) {
                    q.Check(false,"perf unavailable at "+spot);
                    continue;
                }
                yield return null;
                double last=Time.realtimeSinceStartupAsDouble;
                for (int i=-warm;i<count;i++) {
                    yield return null;
                    double now=Time.realtimeSinceStartupAsDouble;
                    double dt=now-last;
                    last=now;
                    float delta=Mathf.Clamp((float)dt,.001f,.1f);
                    if (spot==0) MoveWalk(Vector2.up,delta);
                    else { yaw+=22*delta; MoveWalk(Vector2.zero,delta); }
                    Place();
                    if (i>=0) { times[i]=dt*1000; positions[i]=feet; }
                }
                for (int i=0;i<count;i++) {
                    V p=positions[i];
                    log.WriteLine(FormattableString.Invariant($"{spot},{i},{times[i]:F5},{p.x:F4},{p.y:F4},{p.z:F4}"));
                }
                Array.Sort(times);
                double p99=times[(int)Math.Ceiling(.99*count)-1];
                double slow=times.Skip(count-(int)Math.Ceiling(.01*count)).Average();
                float moved=V.Distance(positions[0],positions[count-1]);
                q.Check(times[0]>0 && (spot!=0 || moved>.4f),$"perf spot={spot} movement={moved:F3} m warmup={warm} frames={count} duration={times.Sum()/1000:F2} s average={1000/times.Average():F2} FPS p99={p99:F2} ms slowest1pct={1000/slow:F2} FPS");
            }
        }
        StopWalk();
    }
}
