using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    // Search for the first usable opening on foot along the near side.
    // Only probes select the route. Real forward inputs must then reach it.
    internal float AlongToOpening(V start,V dir){
        V lateral=V.Cross(V.up,dir);
        V left=start,right=start;bool l=true,r=true;
        for(int i=1;i<290;i++){
            for(int k=-1;k<=1;k+=2){
                if(k<0?!l:!r)continue;
                V a=k<0?left:right,b=Move(a,lateral*k*.145f);
                if(V.Dot(b-a,lateral*k)<.139f||Mathf.Abs(V.Dot(b-start,dir))>.09f){
                    if(k<0)l=false;else r=false;
                    continue;
                }
                if(k<0)left=b;else right=b;
                if(i<8||!HitRail(b,dir,1.7f,out var h)||h.distance<.9f||V.Dot(h.normal,dir)>-.88f)continue;
                bool clear=true;
                for(int j=-1;j<=1;j++){
                    V p=b+lateral*(j*.38f);
                    if(!HitRail(p,dir,1.78f,out _)||world.CapsuleCast(p+Lower,p+Upper,Radius,dir,out _,4.30f,Solid,QueryTriggerInteraction.Ignore)
                       ||!Snap(p+dir*3.24f,out var far)||Mathf.Abs(far.y-p.y)>.23f)clear=false;
                }
                if(clear)return V.Dot(b-start,lateral);
            }
        }
        return 0;
    }
    internal void ObserveJump(){hanshinAudit=true;lastHanshinArc="";}
    internal string ArcReason=>lastHanshinArc.Replace(',', '|');
    internal string Contact(V feet,V d){
        return world.CapsuleCast(feet+Lower,feet+Upper,Radius,d,out var h,.8f,Walls,QueryTriggerInteraction.Ignore)
         ? (h.collider.name+" "+h.point.ToString("F3")).Replace(',','|'):"-";
    }
    internal bool ClearBody(V feet)=>Clear(feet,Walls);
}
public sealed partial class CourseScene {
    internal IEnumerator HanshinClearanceChecks(){
        testing=true;
        if(!HanshinNativeActive||!CanUseLocalRunnerForProof()){Debug.LogError("[Clearance] no local runner or course");Application.Quit(3);yield break;}
        var folder=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Clearance");
        Directory.CreateDirectory(folder);
        var cases=new List<(string id,V top,V d)>();
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))ph.HanshinAudit(hanshin,folder,"sample-");
        // Re-use all original directed survey points, even after the failed
        // set shrinks. The indices are test inputs, never movement rules.
        var ids=new HashSet<string>{"422p","754p","755p","849p","851m","851p","963m","1024p","1030p","1297p","1298p","1307p"};
        foreach(var line in File.ReadLines(Path.Combine(folder,"sample-rails.csv")).Skip(1)){
            var s=line.Split(',');
            if(!ids.Contains(s[0]+(s[1]=="1"?"p":"m")))continue;
            float F(int n)=>float.Parse(s[n],System.Globalization.CultureInfo.InvariantCulture);
            cases.Add((s[0]+(s[1]=="1"?"p":"m"),new V(F(2),F(3),F(4)),new V(F(17),0,F(18)).normalized));
        }
        V C(float u,float n,float y=0)=>SapporoWalkSurface.HanshinCoord(u,n,y);
        cases.Add(("slope",C(62,219.8f),C(0,1).normalized));
        foreach(var ramp in new[]{(62f,215.66f,221.93f),(116.9f,216.71f,222.90f),(275f,214.02f,217.58f),(222f,214.52f,220.47f)}){
            V a=C(ramp.Item1,ramp.Item2,1.16f),b=C(ramp.Item1,ramp.Item3,-.28f);
            cases.Add(("r"+(int)ramp.Item1+"down",b,(b-a).normalized));
            cases.Add(("r"+(int)ramp.Item1+"up",a,(a-b).normalized));
        }
        int fail=cases.Count==21?0:1;
        string[] hard={"422p","754p","755p","963m"};
        foreach(var item in cases.Where(x=>hard.Contains(x.id)).ToArray())cases.Add(("detour"+item.id,item.top,item.d));
        foreach(var cv in FindObjectsOfType<Canvas>())cv.enabled=false;
        hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);hanshinClimate.SetAA(0);
        if(!walking)ToggleWalk();yield return null;
        if(!walking||walker==null||!walker.Animated){Debug.LogError("[Clearance] actor");Application.Quit(3);yield break;}
        using(var frames=new CheckFrames(cam,true))
        using(var output=new StreamWriter(Path.Combine(folder,"cases.csv")))
        using(var trace=new StreamWriter(Path.Combine(folder,"frames.csv"))){
            output.WriteLine("id,x,y,z,dx,dz,begin,pre,jump,assisted,landing,finish,lateral,clear,airFrames,supported,contact,arc");
            trace.WriteLine("id,frame,x,y,z,height,speed,along,side,airborne,assisted,clear");
            void Shot(string name,V eye,V look){
                cam.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(look-eye));cam.fieldOfView=50;
                hanshinClimate.SyncCamera();frames.Draw();var im=frames.Capture();
                File.WriteAllBytes(Path.Combine(folder,name+".png"),im.EncodeToPNG());Destroy(im);
            }
            foreach(var c in cases){
                bool ramp=c.id.StartsWith("r"),slope=ramp||c.id=="slope";V d=V.ProjectOnPlane(c.d,V.up).normalized,top=c.top,side=V.Cross(V.up,d);
                V start=slope?C(62,217):top-d*1.65f-V.up*.82f;
                if(ramp){
                    float span=c.id.StartsWith("r275")?3.56f:c.id.StartsWith("r222")?5.95f:c.id.StartsWith("r116")?6.19f:6.27f;
                    start=top-d*span;start.y=d.z>0?1.16f:-.28f;
                }
                if(!surface.Snap(start,out var p)){fail++;Debug.LogError("[Clearance] snap "+c.id);continue;}
                bool detour=c.id.StartsWith("detour");
                if(detour){
                    float alongRail=surface.AlongToOpening(p,d);
                    // North corner: the same verge is narrow for its entire
                    // length. Also exercise the next surveyed span, 965,
                    // with the same real runner and no positional reset.
                    if(Mathf.Abs(alongRail)<.5f&&c.id=="detour963m")
                        alongRail=V.Dot(new V(487.3301f,.8414f,-178.9311f)-top,side);
                    Debug.Log($"[Clearance] {c.id} alternative along rail={alongRail:F2}");
                    if(Mathf.Abs(alongRail)<.5f){fail++;continue;}
                    V lateral=side*Mathf.Sign(alongRail);
                    HanshinProofPose(p,lateral);
                    pace.Shift(0);
                    for(int j=0;j<420&&V.Dot(feet-p,lateral)<Mathf.Abs(alongRail)-.045f;j++){
                        MoveWalk(Vector2.up,1f/30);Place();yield return null;
                    }
                    float walked=V.Dot(feet-p,side);
                    if(Mathf.Abs(walked-alongRail)>.14f){Debug.LogError("[Clearance] side approach interrupted "+c.id);fail++;continue;}
                    p=feet;top+=side*walked;
                }
                HanshinProofPose(p,d);walkRadius=4;pitch=16;surface.ObserveJump();
                if(!pace.Jogging)pace.Shift(0);
                float along()=>V.Dot(feet-top,d);
                float pre=-99,landing=-99;bool jump=false,assist=false,safe=true;int air=0;
                string contact="";
                for(int i=0;i<69;i++){
                    if(i==27){
                        pre=along();contact=surface.Contact(feet,d);
                        if(!slope)jump=TryWalkJump(Vector2.up);
                    }
                    MoveWalk(ramp&&along()>=-.07f?Vector2.zero:Vector2.up,1f/30);Place();
                    bool airborne=walker.Jump.Airborne;
                    if(airborne)air++;else if(air>0&&landing< -90)landing=along();
                    bool clear=surface.ClearBody(feet+V.up*walker.Jump.Height);
                    safe&=clear;assist|=walker.Jump.Pass.Assisted;
                    trace.WriteLine(FormattableString.Invariant($"{c.id},{i},{feet.x:F5},{feet.y:F5},{feet.z:F5},{walker.Jump.Height:F4},{walkSpeed:F3},{along():F4},{V.Dot(feet-top,side):F4},{airborne},{walker.Jump.Pass.Assisted},{clear}"));
                    yield return null;
                    if(i==25&&!ramp)Shot(c.id+"-entry",top-d*4.6f+V.up*1.9f+side*1.4f,top+V.up*.25f);
                    if(i==38&&!ramp)Shot(c.id+"-side",top+side*5+V.up*2.4f,top+V.up*.48f);
                    if(ramp&&i==19)Shot(c.id+"-grade",feet-d*3.65f+V.up*2.17f,feet+V.up*.4f);
                    if(i==68&&!ramp)Shot(c.id+"-exit",top+V.up*6+side*2.2f-d*.5f,top);
                }
                bool valid=surface.Snap(feet,out V ground)&&Mathf.Abs(ground.y-feet.y)<.08f;
                output.WriteLine(FormattableString.Invariant($"{c.id},{top.x:R},{top.y:R},{top.z:R},{d.x:R},{d.z:R},{V.Dot(p-top,d):F4},{pre:F4},{jump},{assist},{landing:F4},{along():F4},{V.Dot(feet-top,side):F4},{safe},{air},{valid},{contact},{surface.ArcReason}"));
                bool pass=safe&&valid&&(slope?along()>-.13f:hard.Contains(c.id)?along()<-.10f:jump&&air>0&&along()>.42f&&landing>.40f);
                if(!pass){fail++;Debug.LogError("[Clearance] FAIL "+c.id);}
                output.Flush();trace.Flush();
                Debug.Log($"[Clearance] {c.id} pre={pre:F2} landing={landing:F2} exit={along():F2} clear={safe} supported={valid}");
            }
        }
        StopWalk();Close();yield return null;Debug.Log("[Clearance] failures="+fail);Application.Quit(fail==0?0:3);
    }
}
