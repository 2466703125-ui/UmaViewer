using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    internal bool CheckTrees(string dir,V[] trees){
        int count=0;
        using(var f=new StreamWriter(Path.Combine(dir,"roots.csv"))){
            f.WriteLine("i,x,y,z,snap,radialStops,clear,ok");
            for(int j=0;j<trees.Length;j++){
                V t=trees[j];int safe=0,hits=0,valid=0;
                for(int k=0;k<4;k++){
                    V d=Quaternion.Euler(0,k*90,0)*V.right;
                    if(!Snap(t-d*1.5f,out V from))continue;
                    valid++;
                    var to=Move(from,d*2.4f,out bool hit);
                    float stop=V.Dot(t-to,d);
                    if(hit&&stop>.25f&&stop<.68f)hits++;
                    if(ClearBody(to)&&Snap(to,out var land)&&Mathf.Abs(to.y-land.y)<.13f)safe++;
                }
                bool ok=valid==4&&hits==4&&safe==4;
                if(ok)count++;
                f.WriteLine(FormattableString.Invariant($"{j},{t.x},{t.y},{t.z},{valid},{hits},{safe},{ok}"));
            }
        }
        Debug.Log($"[Vision] rooted solids {count}/{trees.Length}");
        return count==trees.Length;
    }
    internal void SurveyLines(string path,Dictionary<string,V[]> samples){
        using(var file=new StreamWriter(Path.Combine(path,"lines.csv"))){
            file.WriteLine("line,i,offset,floor,block");
            foreach(string key in new[]{"inner","outer","dirt"}){
                var q=samples[key];
                for(int k=0;k<q.Length;k++){
                    V right=V.Cross(q[(k+1)%q.Length]-q[(k+q.Length-1)%q.Length],V.up).normalized;
                    for(int m=-8;m<=34;m++){
                        V pos=q[k]+right*(m*.5f);
                        bool floor=HanshinFloor(pos,out V p,false);
                        string block="";
                        if(!Clear(p,Walls)){
                            var hits=new Collider[4];
                            int n=world.OverlapCapsule(p+Lower,p+Upper,Radius,hits,Walls,QueryTriggerInteraction.Ignore);
                            block=n==0?"blocked":hits[0].name;
                        }
                        file.WriteLine(FormattableString.Invariant($"{key},{k},{m*.5f},{(floor?p.y:-80):F3},{block}"));
                    }
                }
            }
        }
    }
    internal void VisionGrid(string dir){
        void Grid(string name,int w,int h,float step,Func<float,float,V> origin){
            using(var file=new BinaryWriter(File.Create(Path.Combine(dir,name+".bin")))){
                for(int j=0;j<h;j++)for(int i=0;i<w;i++){
                    V p=origin(i*step,j*step);
                    if(!world.Raycast(p,V.down,out var hit,17,Floors,QueryTriggerInteraction.Ignore)){
                        file.Write(-80f);continue;
                    }
                    file.Write(Clear(hit.point,Walls)?hit.point.y:hit.point.y-40);
                }
            }
        }
        Grid("infield",1561,621,.5f,(u,n)=>HanshinCoord(-370+u,-185+n,3.95f));
        Grid("park",441,401,.25f,(u,n)=>HanshinCoord(64+u,37+n,4.05f));
        Grid("rear",761,281,.5f,(u,n)=>HanshinCoord(-12+u,254+n,3.9f));
        Grid("garden",761,331,.5f,(u,n)=>HanshinCoord(-12+u,251+n,8.45f));
        Grid("city",611,321,.5f,(x,z)=>new V(395+x,3.7f,293+z));
    }
}
public sealed partial class CourseScene {
    internal IEnumerator HanshinVisionChecks(){
        testing=true;
        string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Vision");
        var opt=Environment.GetCommandLineArgs();
        int indexOfPass=Array.IndexOf(opt,"-vision-pass");
        if(indexOfPass>=0 && indexOfPass+1<opt.Length && opt[indexOfPass+1].All(char.IsLetterOrDigit))
            dir=Path.Combine(dir,opt[indexOfPass+1]);
        Directory.CreateDirectory(dir);
        if(!HanshinNativeActive||!hanshin.Architecture||!hanshin.Architecture.Nigawa){Debug.LogError("[Vision] no live field");Application.Quit(3);yield break;}
        if(Environment.GetCommandLineArgs().Contains("-vision-map"))
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))ph.VisionGrid(dir);
        int failures=0;
        void Check(bool ok,string label){
            if(!ok){failures++;Debug.LogError("[Vision] FAIL "+label);}
            else Debug.Log("[Vision] PASS "+label);
        }
        V C(float u,float n,float y=0)=>SapporoWalkSurface.HanshinCoord(u,n,y);
        V U=C(1,0),N=C(0,1);
        Debug.Log($"[Vision] board={hanshin.BoardFocus:F3} u={V.Dot(hanshin.BoardFocus,U)} n={V.Dot(hanshin.BoardFocus,N)} focus={V.Dot(hanshin.StandFocus,U)}/{V.Dot(hanshin.StandFocus,N)}");
        bool fast=Environment.GetCommandLineArgs().Contains("-vision-fast");
        var paths=new Dictionary<string,V[]>();
        var blocks=new List<(string name,V p,V d,float lo,float hi)>();
        void Route(string label,params V[] pts){paths.Add(label,pts);}
        void StopAt(string label,float u,float n,float h,V d,float expected,float margin=.21f){
            blocks.Add((label,C(u,n,h),d,expected-margin,expected+margin));
        }
        var args=Environment.GetCommandLineArgs();

        var samples=File.ReadAllLines(args[Array.IndexOf(args,"-circuit-file")+1]).Select(x=>x.Split(','))
            .GroupBy(x=>x[0]).ToDictionary(g=>g.Key,g=>g.Select(r=>new V(
            float.Parse(r[1],System.Globalization.CultureInfo.InvariantCulture),
            float.Parse(r[2],System.Globalization.CultureInfo.InvariantCulture),
            float.Parse(r[3],System.Globalization.CultureInfo.InvariantCulture))).ToArray());
        bool infield=samples.ContainsKey("obstacle1");
        var views=new List<(string name,V p,V q,float fov)>();
        if(infield){
            void View(string name,V p,V q,float fov)=>views.Add((name,p,q,fov));
            InfieldRouteSamples(samples,paths,blocks,View);
            RailSamples(View,blocks);
            Check(CheckNativeStems(dir,blocks),"original thickets");
            Check(CheckParallelLanes(dir,samples),"parallel lanes");
        }
        if(args.Contains("-vision-map"))
            using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))ph.SurveyLines(dir,samples);
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))Check(ph.CheckTrees(dir,samples["tree"]),"trunk and root clearance");
        var laps=new Dictionary<string,V[]>();
        foreach(string key in new[]{"inner","outer","dirt"}){
            var line=samples[key];
            var targets=new List<V>();
            using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject)){
                for(int j=0;j<line.Length-2;j+=6){
                    var p=line[j];
                    if(ph.Snap(p,out var at)&&Mathf.Abs(p.y-at.y)<.20f)targets.Add(at);
                    else{Check(false,"missing surface "+key+" "+j+" "+p);targets.Add(p);}
                }
            }
            targets.Add(targets[0]);laps.Add("lap-"+key,targets.ToArray());
        }
        V X=new V(.92323f,0,-.384252f).normalized,Z=new V(-X.z,0,X.x);
        V B(float x,float z,float y=-.7f)=>new V(139.2428f,y,45.59295f)+X*x+Z*z;
        Route("rear",C(31,269),C(147,269));
        StopAt("bench",48,269,0,-N,2.33f);
        Route("east-sill",C(33,261.14f),C(135,261.14f));
        Route("west-sill",C(275,261.14f),C(312,261.14f));
        Route("west",C(272,270),C(313,270),C(313,275),C(327,275));
        Route("garden",C(74,269),C(74,303),C(95,303),C(95,292),C(98,292),C(98,318),C(74,318),C(74,303));
        Route("flowers",C(204,304,.045f),C(219,304,.045f),C(224,304,.045f),C(224,307,.045f));
        Route("parade",C(184,304,.045f),C(184,308,.045f),C(183,304,.045f),C(200,304,.045f));
        Route("west-grove",C(286,270),C(286,289),C(300,289),C(300,304),C(288,304),C(288,309));
        Route("east-arcade",C(32,268),C(32,275),C(53,275),C(53,280),C(58,280),C(58,291));
        Route("west-portal",C(318.4f,271),C(318.4f,261),C(318.4f,254),C(314,254));
        Route("east-portal",C(17,271),C(17,261),C(17,255));
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject)){
            V Measured(float s,float t){
                V p=B(s,t);
                if(ph.Snap(p,out var foot)&&Mathf.Abs(p.y-foot.y)<1f)return foot;
                Check(false,"board landing "+s+"/"+t);return p;
            }
            Route("display",Measured(-23,4.27f),Measured(0,4.27f),Measured(30,4.27f));
            Route("cabinet",Measured(-35,-6.3f),Measured(0,-6.3f),Measured(30,-6.3f));
            Route("display-lawn",Measured(27,27),Measured(5,27),Measured(-19,27));
            for(int j=0;j<4;j++){
                float s=-28+j*16;
                blocks.Add(("TV-"+j,Measured(s,-7),Z,2.71f,3.16f));
            }
            blocks.Add(("support",Measured(-34.5f,-6),Z,2.51f,3.04f));
        }
        StopAt("east-sill",35,262,0,-N,2.54f,.29f);
        StopAt("east-pier",38.225f,262,0,-N,2.46f);
        StopAt("west-pier",287.36f,262,0,-N,2.46f);
        StopAt("west-lamp",303,275,0,N,3.53f);
        StopAt("east-lamp",62,275,0,N,3.53f);
        StopAt("cherry",48,280,0,N,2.17f);
        StopAt("west-bed",287,303,0,-N,3.17f);
        StopAt("ring-north",204,304,.045f,N,4.4f);
        StopAt("ring-south",204,304,.045f,-N,4.4f);
        StopAt("west-canopy",314.96f,260,0,N,1.69f);
        var trees=samples["tree"];
        for(int i=0;i<trees.Length;i++)
            blocks.Add(("root-"+i,trees[i]-V.right*1.5f,V.right,.82f,1.255f));
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))
        using(var file=new StreamWriter(Path.Combine(dir,"stride.csv"))){
            file.WriteLine("route,scale,stride,ok,snap,leg,travel,x,y,z,overlaps,unsupported,maxRise,firstBlock");
            int total=0,ok=0;
            foreach(var pair in paths){
                foreach(float scale in fast?new[]{1f}:new[]{.84f,1f,1.13f})
                foreach(float stride in fast?new[]{.18f}:new[]{.04f,.135f,.246f,.78f})for(int r=0;r<2;r++){
                    if(ph.FieldRoute(file,pair.Key+(r==0?"-out":"-back"),r==0?pair.Value:pair.Value.Reverse().ToArray(),stride,scale))ok++;
                    total++;
                }
            }
            Check(total==ok,$"paths {ok}/{total}");
            Check(ph.WingContacts(dir,blocks),"geometry contacts");
        }
        foreach(var canvas in FindObjectsOfType<Canvas>())canvas.enabled=false;
        hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetAA(0);
        using(var frames=new CheckFrames(cam,true)){
            void Shot(string name){
                if(infield&&(name.StartsWith("face-")||name.StartsWith("base-")||name.StartsWith("stop-rail")||name.StartsWith("stop-timber")||
                    name.StartsWith("stop-brush")||name.StartsWith("visit-")&&!name.StartsWith("visit-runup")
                    ||name.StartsWith("stop-")&&!name.StartsWith("stop-root-")))return;
                Place();hanshin.Architecture.UpdateDetail(cam.transform.position);hanshinClimate.SyncCamera();hanshin.Nature?.UpdateForCamera(cam,true);frames.Draw();
                var t=frames.Capture();File.WriteAllBytes(Path.Combine(dir,name+".png"),t.EncodeToPNG());Destroy(t);
            }
            void Eye(string name,V p,V q,float fov){
                focus=q;V d=q-p;radius=d.magnitude;d.Normalize();
                yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;pitch=-Mathf.Asin(d.y)*Mathf.Rad2Deg;
                cam.fieldOfView=fov;Shot(name);
            }
            foreach(var item in views){Eye(item.name,item.p,item.q,item.fov);yield return null;}
            if(infield){
                foreach(var item in views.Where(o=>o.name=="pool"||o.name=="dirt-bend"||o.name=="woodland"||o.name=="outer-bend")){
                    foreach(int w in new[]{1,2,3}){
                        hanshinClimate.SetWeather(w,true);
                        Eye(item.name+"-w"+w,item.p,item.q,item.fov);yield return null;
                    }
                    hanshinClimate.SetWeather(0,true);
                    hanshinClimate.SetTime(2,true);Eye(item.name+"-dusk",item.p,item.q,item.fov);yield return null;
                    hanshinClimate.SetTime(1,true);
                }
            }
            V b=hanshin.BoardFocus;
            Eye("01-board",b+new V(20,-4,48),b,38);yield return null;
            Eye("02-park",b+new V(-12,36,11),b,67);yield return null;
            Eye("03-rack",b+new V(7,-4,-47),b,52);yield return null;
            Eye("04-rear",C(156,365,39),C(162,254,14),63);yield return null;
            Eye("05-west",C(275,329,9),C(239,257,15),51);yield return null;
            Eye("06-east",C(75,325,5),C(100,256,13),54);yield return null;
            Eye("09-paddock",C(110,342,8),C(160,277,8),60);yield return null;
            Check(hanshin.Architecture.HasScreen,"live scoreboard");
            hanshinClimate.SetWeather(2,true);hanshinClimate.SetTime(3,true);
            Eye("10-night",b+new V(22,-3,46),b,40);yield return null;
            Check(hanshin.Architecture.VisionCourse.z==2,"weather signal");
            hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);
            for(int i=0;i<6;i++){
                int j=new[]{90,213,310,545,681,754}[i];
                V start=samples["outer"][j],end=samples["outer"][j+10];
                V outDir=V.Cross((end-start).normalized,V.up);
                Eye("bend-"+i,start+V.up*1.82f,end+outDir*15+V.up*3,63);yield return null;
            }
            Eye("11-full",new V(264,529,514),new V(12,0,18),53);yield return null;
            Eye("12-portal",C(12,281,2),C(25,260,4.5f),58);yield return null;
            Eye("13-sill",C(38,261.93f,1.65f),C(59,258.6f,2.32f),62);yield return null;
            Eye("14-promenade",C(315,289,1.73f),C(283,259,6.87f),58);yield return null;
            Eye("15-cherry",C(42,275,1.79f),C(48,284.61f,3.22f),56);yield return null;
            Eye("16-lawn",C(211,304,1.63f),C(205,311,1.082f),54);yield return null;
            Eye("17-equipment",B(-22,-9,1),B(-6,-3,2.906f),57);yield return null;
            Eye("18-gantry",B(-14,-18,16),B(14,-3,9),62);yield return null;
            Eye("19-long",C(177,215,5.8f),b,25);yield return null;
            Eye("20-paddock",C(164,304,4),C(204,304,2),49);yield return null;
            hanshinClimate.SetTime(2,true);
            Eye("21-sunset",C(38,343,9),C(129,257,10),52);yield return null;
            hanshinClimate.SetTime(3,true);hanshinClimate.SetWeather(2,true);
            Eye("22-rain",C(59,285,2),C(89,257,9),59);yield return null;
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);
            var saved=(gateIndex,routeIndex,startVisible);
            using(var f=new StreamWriter(Path.Combine(dir,"selector.csv"))){
                f.WriteLine("route,scale,stride,ok,snap,leg,travel,x,y,z,overlaps,unsupported,maxRise,firstBlock");
                foreach(int length in new[]{2000,2600,3200}){
                    gateIndex=0;routeIndex=Array.FindIndex(Choices[0].routes,r=>r.distance==length);
                    startVisible=false;ApplyStart();
                    var info=hanshin.Architecture.VisionCourse;
                    Check(info.x==length&&info.y==(length==2000?1:length==2600?2:0),"selected "+length);
                    using(var test=new SapporoWalkSurface(hanshin,gateObject,startObject)){
                        foreach(var l in laps){
                            if(l.Key=="lap-dirt"||length==2000&&l.Key=="lap-outer"||length==2600&&l.Key=="lap-inner")continue;
                            Check(test.FieldRoute(f,length+"-"+l.Key,l.Value,.45f,1),"selected lap "+length+" "+l.Key);
                        }
                    }
                    Eye("selected-"+length,B(16,50,3),b,33);yield return null;
                }
            }
            (gateIndex,routeIndex,startVisible)=saved;
            ApplyStart();
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);
            if(CanUseLocalRunnerForProof())ToggleWalk();
            Check(walking&&walker!=null&&walker.Animated&&surface!=null,"local animated avatar");
            if(walking&&walker!=null&&surface!=null){
                var pass=walker.WeatherCoat.FaceLight;
                Check(pass!=null&&pass.PartCount>0,"face shader skin slots");
                using(var record=new StreamWriter(Path.Combine(dir,"face.csv"))){
                    record.WriteLine("region,w,indoors,expected,gain,openGain,draws,feetY,headY");
                    foreach(var spot in new (string id,V p,V dir,bool cover)[]{
                        ("station",new V(644,-5.60f,378),V.left,true),
                        ("bridge",new V(400,5.55f,378),V.left,true),
                        ("hall",C(175.9f,254,5.55f),-N,true),
                        ("apron",C(151,206),-N,false)}){
                        if(!surface.Snap(spot.p,out V at)){Check(false,"pose "+spot.id);continue;}
                        HanshinProofPose(at,spot.dir);
                        yield return null;
                        walker.Freeze(true);
                        for(int w=0;w<4;w++){
                            hanshinClimate.SetWeather(w,true);
                            MoveWalk(Vector2.zero,0);
                            focus=walker.Model.HeadBone.transform.position+V.up*(.074f*walker.Model.BodyScale);
                            cam.fieldOfView=36;radius=1.06f;pitch=0;yaw=heading+180;
                            float air=SapporoRunnerFaceLight.WeatherGain(hanshinClimate.Climate,hanshinClimate.Daylight);
                            bool inside=hanshin.Architecture.Sheltered(focus);
                            int draws=pass.DrawnSlots;
                            Shot("face-"+spot.id+w);
                            record.WriteLine(FormattableString.Invariant($"{spot.id},{w},{inside},{spot.cover},{pass.Gain:F4},{air:F4},{pass.DrawnSlots-draws},{feet.y:F3},{focus.y:F3}"));
                            Check(inside==spot.cover && (w==0?pass.Gain==1:
                                inside?pass.Gain>.94f && pass.Gain<1:Mathf.Abs(pass.Gain-air)<.0001f),"overhead and gain "+spot.id+w);
                            if(w==2){
                                pass.Bypass=true;
                                Shot("base-"+spot.id);
                                pass.Bypass=false;
                                focus=walker.Model.transform.position+V.up*(1.0f*walker.Model.BodyScale);
                                radius=3.15f;Shot("rain-"+spot.id);
                            }
                        }
                        walker.Freeze(false);
                    }
                }
                hanshinClimate.SetWeather(2,true);
                using(var edge=new StreamWriter(Path.Combine(dir,"threshold.csv"))){
                    edge.WriteLine("x,gain");
                    float min=1,max=0,worst=0,last=0;
                    for(int k=0;k<=210;k++){
                        V at=new V(648+k*.02f,-5.6f,378);
                        if(!surface.Snap(at,out var start))continue;
                        HanshinProofPose(start,V.right);
                        float gain=pass.Gain;
                        if(last!=0)worst=Mathf.Max(worst,Mathf.Abs(gain-last));
                        last=gain;min=Mathf.Min(gain,min);max=Mathf.Max(gain,max);
                        edge.WriteLine(FormattableString.Invariant($"{start.x:F3},{gain:F6}"));
                    }
                    Check(max>.95f&&min<.73f&&worst<.015f,$"soffit range {min:F3} to {max:F3} peak step {worst:F4}");
                }
                hanshinClimate.SetWeather(0,true);
                if(infield)yield return SteepleTrials(dir,samples,Check,Shot);
                for(int k=18;k<=(infield?23:20);k++){
                    Travel(k);yield return null;
                    Check(walkSpot==k&&V.Distance(feet,ActiveWalkSpots[k].point)<.1f,"bookmark "+k);
                    Shot("travel-"+k);yield return null;
                }
                var runs=fast?new Dictionary<string,V[]>():new Dictionary<string,V[]>(laps);
                if(infield&&!fast)foreach(var lap in laps)runs.Add(lap.Key.Replace("lap-","pace-"),lap.Value);
                foreach(var pair in paths)runs.Add(pair.Key,pair.Value.Concat(pair.Value.Reverse().Skip(1)).ToArray());
                using(var file=new StreamWriter(Path.Combine(dir,"avatar.csv"))){
                    file.WriteLine("run,frame,leg,u,n,height,clear,supported,distance,speed,headClear,viewClear,follow,headY");
                    foreach(var pair in runs){
                        V[] route=pair.Value;
                        bool sprint=pair.Key.StartsWith("pace-");
                        bool lap=sprint||pair.Key.StartsWith("lap-");
                        hanshin.Architecture.ResetVision();
                        double distance=0;float rise=0;int count=0,bad=0,legs=0,heads=0,cuts=0;
                        if(surface.Snap(route[0],out V first)){
                            HanshinProofPose(first,U);
                            for(int i=1;i<route.Length;i++){
                                V d=V.ProjectOnPlane(route[i]-feet,V.up);float len=d.magnitude;d.Normalize();
                                V start=feet;
                                if(lap && i>1)heading=yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
                                else{HanshinProofPose(feet,d);if(sprint)pace.ToggleMode(0);else pace.Shift(0);}
                                int stopped=0;
                                for(int j=0;j<Mathf.CeilToInt(len*70)+110&&V.Dot(feet-start,d)<len-.041f;j++){
                                    V before=feet;MoveWalk(Vector2.up,1f/60);
                                    float move=V.ProjectOnPlane(feet-before,V.up).magnitude;
                                    distance+=move;rise=Mathf.Max(rise,Mathf.Abs(feet.y-before.y));
                                    bool clear=surface.ClearBody(feet),supported=surface.Snap(feet,out V support)&&Mathf.Abs(feet.y-support.y)<.244f;
                                    if(!clear||!supported)bad++;
                                    V head=walker.Model.HeadBone.transform.position;
                                    bool headOK=surface.WingHeadClear(head),viewOK=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                                    if(!headOK)heads++;
                                    if(!viewOK)cuts++;
                                    file.WriteLine(FormattableString.Invariant($"{pair.Key},{++count},{i},{V.Dot(U,feet):F3},{V.Dot(N,feet):F3},{feet.y:F3},{clear},{supported},{distance:F3},{walkSpeed:F2},{headOK},{viewOK},{radius:F3},{head.y:F3}"));
                                    if(count%240==0){Place();yield return null;}
                                    stopped=move<.0001f?stopped+1:0;if(stopped>25)break;
                                    if(lap && i%(sprint?60:30)==2 && j==12){
                                        Shot(pair.Key+"-"+i.ToString("000"));yield return null;
                                    }
                                    if(!lap&&i==1&&j==33)Shot("visit-"+pair.Key);

                                }
                                if(V.Distance(feet,route[i])>.214f){
                                    Debug.LogError($"[Vision] stopped {pair.Key} leg {i} at {V.Dot(U,feet):F3}/{V.Dot(N,feet):F3}/{feet.y:F3}");
                                    break;
                                }
                                legs++;
                            }
                        }
                        if(lap){
                            var board=hanshin.Architecture;
                            Check(Math.Abs(distance-board.VisionRun.x)<.005&&board.VisionSplits.z>0,$"split readback {pair.Key} distance={board.VisionRun.x:F1} times={board.VisionSplits:F2}");
                            Eye("time-"+pair.Key,B(22,51,4),hanshin.BoardFocus,36);yield return null;
                        }
                        Check(legs==route.Length-1&&bad==0&&rise<.244f&&heads==0&&cuts==0,$"avatar {pair.Key} {legs}/{route.Length-1} travel={distance:F2}m samples={count} unsafe={bad} maxRise={rise:F4} headHits={heads} viewHits={cuts}");
                    }
                }
                // Independent forward presses against real solids. The start
                // poses use the same public approach as the multi-stride checks.
                int passed=0;
                using(var f=new StreamWriter(Path.Combine(dir,"push.csv"))){
                    f.WriteLine("case,snap,advance,lo,hi,clear,supported,headClear,viewClear,drift,ok");
                    foreach(var block in blocks){
                        bool valid=surface.Snap(block.p,out var from);
                        bool clear=valid,support=valid,head=valid,view=valid;
                        float drift=0,advance=0;
                        if(valid){
                            HanshinProofPose(from,block.d);pace.Shift(0);
                            for(int t=0;t<125;t++){
                                V prev=feet;
                                MoveWalk(Vector2.up,1f/60);
                                clear&=surface.ClearBody(feet);
                                bool ok=surface.Snap(feet,out var floorPoint)&&Mathf.Abs(floorPoint.y-feet.y)<.244f;
                                if(!ok&&support)Debug.Log($"[Vision] contact {block.name} frame={t} u={V.Dot(U,feet):F3} n={V.Dot(N,feet):F3} h={feet.y:F3} support={floorPoint.y:F3}");
                                support&=ok;
                                head&=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                                view&=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                                if(t>=112)drift+=V.Distance(feet,prev);
                            }
                            advance=V.Dot(feet-from,block.d);
                            if(!block.name.StartsWith("root-")||block.name=="root-15"||block.name=="root-36"||
                               block.name=="root-71"||block.name=="root-126"||block.name=="root-161"||block.name=="root-220"){
                                Shot("stop-"+block.name);
                                yield return null;
                            }
                        }
                        bool passedHere=valid&&advance>block.lo&&advance<block.hi&&clear&&support&&head&&view&&drift<.025f;
                        f.WriteLine(FormattableString.Invariant($"{block.name},{valid},{advance:F4},{block.lo:F2},{block.hi:F2},{clear},{support},{head},{view},{drift:F5},{passedHere}"));
                        if(passedHere)passed++;
                    }
                }
                Check(passed==blocks.Count,$"avatar stops {passed}/{blocks.Count}");
                StopWalk();
            }
        }
        Close();yield return null;
        Debug.Log("[Vision] failures="+failures);Application.Quit(failures==0?0:3);
    }
}
