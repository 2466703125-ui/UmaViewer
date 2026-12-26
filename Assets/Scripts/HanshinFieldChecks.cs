using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    // Same solver and layers as live movement. Exercise the whole segment at
    // frame-sized strides, and inspect the first actual contact when blocked.
    internal bool FieldRoute(StreamWriter f,string label,V[] path,float stride,float scale){
        SetHanshinBodyScale(scale);
        bool valid=Snap(path[0],out var p);
        float walked=0;int overlaps=0,unsupported=0;float maxRise=0;
        int j=1;
        lastHanshinArc="";
        if(valid)for(;j<path.Length;j++){
            V delta=V.ProjectOnPlane(path[j]-p,V.up);
            V dir=delta.normalized;float remaining=delta.magnitude;V initial=p;
            while(remaining>.0005f){
                float wanted=Mathf.Min(stride,remaining);
                // Accumulate requested distance in the leg frame to avoid drift
                // after thousands of 17.5mm world-space increments.
                var next=Move(p,wanted*dir,out bool contact);
                if(!Clear(next,Walls))overlaps++;
                if(!HanshinFloor(next,out var support,true)||Mathf.Abs(next.y-support.y)>MaxStep+.003f)unsupported++;
                maxRise=Mathf.Max(maxRise,Mathf.Abs(next.y-p.y));
                walked+=V.ProjectOnPlane(next-p,V.up).magnitude;
                float advanced=V.Dot(next-initial,dir);
                remaining=delta.magnitude-advanced;
                if(V.Dot(next-p,dir)<Mathf.Max(.00005f,wanted-.003f)){
                    DescribeHanshinBlock(next,next+dir*.5f,Walls,0,"stop");
                    p=next;break;
                }
                p=next;
            }
            if(V.Distance(p,path[j])>.21f)break;
        }
        bool ok=valid&&j==path.Length&&overlaps==0&&unsupported==0;
        f.WriteLine(FormattableString.Invariant($"{label},{scale:F2},{stride:F4},{ok},{valid},{j},{walked:F3},{p.x:F3},{p.y:F3},{p.z:F3},{overlaps},{unsupported},{maxRise:F4},{lastHanshinArc.Replace(',', '|')}"));
        return ok;
    }
    internal bool FieldBarriers(string folder){
        int tested=0,safe=0;
        using(var f=new StreamWriter(Path.Combine(folder,"barriers.csv"))){
            f.WriteLine("label,stride,valid,dx,dy,dz,clear,wall");
            void Probe(string label,V start,V step,Func<V,bool> check){
                foreach(float stride in new[]{.025f,.18f,.72f,1.8f}){
                    bool valid=Snap(start,out V p);V first=p;bool block=false;
                    if(valid)for(float rem=step.magnitude;rem>.00001f;rem-=stride){
                        p=Move(p,step.normalized*Mathf.Min(rem,stride),out var hit);block|=hit;
                    }
                    bool ok=valid&&Clear(p,Walls)&&block&&check(p-first);
                    tested++;if(ok)safe++;
                    f.WriteLine(FormattableString.Invariant($"{label},{stride:F3},{valid},{p.x-first.x:F3},{p.y-first.y:F3},{p.z-first.z:F3},{ok},{block}"));
                }
            }
            V u=HanshinCoord(1,0),n=HanshinCoord(0,1);
            Probe("original-wall",HanshinCoord(100,262.5f),-n*10,d=>V.Dot(d,-n)>2&&V.Dot(d,-n)<4.4f);
            // One continuous wall and one pilaster that physically projects 18cm.
            Probe("wall-glance",HanshinCoord(94,261.6f),u*6-n*5,d=>V.Dot(d,u)>5.7f&&V.Dot(d,-n)<3.5f);
            Probe("pilaster",HanshinCoord(98,261.6f),u*6-n*5,d=>V.Dot(d,u)>5&&V.Dot(d,u)<5.7f&&V.Dot(d,-n)<3.5f);
            Probe("seat-shell",HanshinCoord(77,211),n*14,d=>V.Dot(d,n)<13);
            Probe("tunnel-wall",new V(588,-5.6f,378),new V(0,0,12),d=>d.z>4&&d.z<5);
            Probe("tunnel-glance",new V(588,-5.6f,378),new V(9,0,9),d=>d.z<5&&d.x>8.5f);
            Probe("gallery-guard",HanshinCoord(204,275,5.55f),n*13,d=>V.Dot(d,n)>6&&V.Dot(d,n)<7);
            Probe("gate-housing",HanshinCoord(160.24f,366,5.55f),-n*10,d=>V.Dot(d,-n)>3&&V.Dot(d,-n)<5);
            Probe("paddock-rail",HanshinCoord(204,285,.56f),n*7,d=>V.Dot(d,n)<4.1f);
        }
        Debug.Log($"[HanshinField] barriers and oblique contacts={safe}/{tested}");
        return tested==safe;
    }
}

public sealed partial class CourseScene {
    internal IEnumerator HanshinFieldChecks(){
        testing=true;
        bool baseline=Environment.GetCommandLineArgs().Contains("-hanshin-field-baseline");
        string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views",baseline?"FieldBefore":"Field");
        Directory.CreateDirectory(dir);
        int fail=0;
        void Check(bool ok,string what){if(!ok){fail++;Debug.LogError("[HanshinField] FAIL "+what);}else Debug.Log("[HanshinField] PASS "+what);}
        if(!HanshinNativeActive||!hanshin.Architecture||!baseline&&!hanshin.Architecture.Nigawa){
            Debug.LogError("[HanshinField] no live field");Application.Quit(3);yield break;
        }
        V C(float u,float n,float y=0)=>SapporoWalkSurface.HanshinCoord(u,n,y);
        var route=new[]{new V(674,-.9f,378),new V(637,-5.6f,378),new V(541,-5.6f,378),new V(502,5.55f,378),
            new V(289.96f,5.55f,378),C(161,425,5.55f),C(161,368,5.55f),C(161,332,5.55f),C(161,282,5.55f),C(161,262.5f),C(181.28f,262.5f),C(181.28f,250),C(181.28f,241,2.76f),C(181.28f,205)};
        var paths=new Dictionary<string,V[]>{
            {"old-west",new[]{C(157.75f,250.25f),C(157.75f,241.3f,2.75f)}},
            {"old-east",new[]{C(181.28f,249.75f),C(181.28f,240.95f,2.75f)}},
            {"old-aisle",new[]{C(281,207.5f),C(281.09f,214.47f,1.142f),C(281.56f,224.05f,3.447f)}},
            {"old-portal",new[]{C(172,271),C(172,250)}}
        };
        if(!baseline){
            Check(hanshin.Architecture.Sheltered(new V(600,-3.8f,378))&&!hanshin.Architecture.Sheltered(C(62,162,3.5f)),"tunnel and outdoor exposure");
            Check(hanshin.Architecture.Sheltered(C(230,246,10.1f))&&hanshin.Architecture.Sheltered(C(161,371,7.31f)),"stand roof and gate exposure");
            paths.Add("station",route);
            paths.Add("ramp",new[]{C(261,266),C(261,310,2.775f),C(266,310,2.775f),C(266,265,5.55f),C(256,265,5.55f),C(256,284,5.55f),C(247,284,5.55f)});
            paths.Add("upper",new[]{C(228.36f,280,5.55f),C(228.36f,265,8.308f),C(228.36f,249,8.308f)});
            paths.Add("far-stair",new[]{C(247,262.5f),C(247,281,5.55f)});
            paths.Add("paddock",new[]{C(165,304),C(243,304)});}
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))
        using(var file=new StreamWriter(Path.Combine(dir,"stride.csv"))){
            file.WriteLine("route,scale,stride,ok,snap,leg,travel,x,y,z,overlaps,unsupported,maxRise,firstBlock");
            foreach(var pair in paths){
                int total=0,ok=0;
                foreach(float s in new[]{.84f,1f,1.13f})foreach(float stride in new[]{.0175f,.061f,.135f,.246f,.39f,.78f})
                for(int reverse=0;reverse<=1;reverse++){
                    if(ph.FieldRoute(file,pair.Key+(reverse==0?"-out":"-back"),reverse==0?pair.Value:pair.Value.Reverse().ToArray(),stride,s))ok++;
                    total++;
                }
                Check(total==ok,$"{pair.Key} {ok}/{total}");
            }
            ph.SetHanshinBodyScale(1);
            if(!baseline)Check(ph.FieldBarriers(dir),"physical walls and diagonal motion");
        }
        foreach(var c in FindObjectsOfType<Canvas>())c.enabled=false;
        hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);hanshinClimate.SetAA(0);
        using(var frames=new CheckFrames(cam,true)){
            void Shot(string label){
                Place();hanshinClimate.SyncCamera();hanshin.Nature?.UpdateForCamera(cam,true);frames.Draw();var tex=frames.Capture();
                File.WriteAllBytes(Path.Combine(dir,label+".png"),tex.EncodeToPNG());Destroy(tex);
            }
            void Eye(string label,V p,V q){
                focus=q;V dir=q-p;radius=dir.magnitude;dir.Normalize();
                yaw=Mathf.Atan2(dir.x,dir.z)*Mathf.Rad2Deg;pitch=-Mathf.Asin(dir.y)*Mathf.Rad2Deg;Shot(label);
            }
            Overview();Shot("01-overview");yield return null;
            Eye("02-approach",C(370,556,170),C(180,225,6));yield return null;
            Eye("03-ring",C(176,324,7.15f),C(208,290,6.4f));yield return null;
            Eye("04-rail",C(204,285.6f,2.13f),C(204,325,8.21f));yield return null;
            Eye("05-under",C(172,271,1.67f),C(184,250,2.04f));yield return null;
            Eye("06-turf",C(62,162,1.57f),C(251,165,5));yield return null;
            Eye("07-seats",C(264,221,4.9f),C(86,152,1.7f));yield return null;
            if(!baseline){
                Eye("08-passage",new V(619,-4.02f,376),new V(570,-3.68f,378));yield return null;
                Eye("09-nigawa",new V(405,7.18f,378),new V(349,7.34f,378));yield return null;
                Eye("10-main",C(161,372,7.10f),C(161,354,7.58f));yield return null;
                Eye("11-balcony",C(229,247,10.0f),C(208,270,7.2f));yield return null;
                Eye("12-upper",C(175,276,7.1f),C(198,262,7.28f));yield return null;
                Eye("13-garden",C(305,309,1.6f),C(294,314,1.94f));yield return null;
                hanshinClimate.SetWeather(2,true);hanshinClimate.SetTime(3,true);
                Eye("14-rain",C(161,371,7.23f),C(161,358,8.1f));yield return null;
                Eye("15-rain-hall",new V(609,-3.95f,377),new V(587,-3.68f,378));yield return null;
                hanshinClimate.SetWeather(3,true);hanshinClimate.SetTime(0,true);
                Eye("16-snow",C(238,288,8.64f),C(197,307,5.56f));yield return null;
                hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(2,true);
                Eye("17-sunset",C(13,150,18),C(290,194,5));yield return null;
                hanshinClimate.SetTime(1,true);
                if(CanUseLocalRunnerForProof())ToggleWalk();
                Check(walking&&walker!=null&&surface!=null,"local third-person");
                if(walking&&surface!=null){
                    for(int i=4;i<8;i++){
                        Travel(i);yield return null;
                        Check(walkSpot==i&&V.Distance(feet,ActiveWalkSpots[i].point)<.15f,"travel "+i);
                        Shot("travel-"+i);
                    }
                    // Drive the actual gait, acceleration, slide and animation code,
                    // including low frame rates with multiple physics steps per frame.
                    foreach(int fps in new[]{15,30,60,120}){
                        V n=C(0,1),u=C(1,0);
                        bool RunLeg(V p,V dir,float length,Func<V,bool> goal){
                            if(!surface.Snap(p,out V a))return false;
                            HanshinProofPose(a,dir);
                            pace.Shift(0);float peak=0;
                            for(int frame=0;frame<fps*6&&V.Dot(feet-a,dir)<length;frame++){
                                MoveWalk(Vector2.up,1f/fps);peak=Mathf.Max(peak,walkSpeed);
                            }
                            V d=feet-a;
                            Debug.Log($"[FieldGait] fps={fps} start={a:F2} end={feet:F2} along={V.Dot(d,dir):F3} peak={peak:F2}");
                            return peak>1.3f&&goal(d)&&surface.Snap(feet,out _);
                        }
                        Check(RunLeg(C(181.28f,251),-n,10,d=>d.y>2.60f&&V.Dot(d,-n)>9.9f),"jog up "+fps);
                        Check(RunLeg(C(181.28f,240.95f,2.75f),n,10,d=>d.y< -2.60f&&V.Dot(d,n)>9.9f),"jog down "+fps);
                        Check(RunLeg(new V(588,-5.6f,378),new V(1,0,1).normalized,10,d=>d.z>4&&d.z<5&&d.x>9),"glance tunnel "+fps);
                        Check(RunLeg(C(100,265),-n,10,d=>V.Dot(d,-n)>5.7f&&V.Dot(d,-n)<6.7f),"brake wall "+fps);
                    }
                    if(surface.Snap(route[0],out var first)){
                        HanshinProofPose(first,V.left);
                        float distance=0;int reached=0;
                        for(int i=1;i<route.Length;i++){
                            V d=V.ProjectOnPlane(route[i]-feet,V.up);float len=d.magnitude;d.Normalize();
                            V start=feet;HanshinProofPose(feet,d);
                            for(int j=0;j<Mathf.CeilToInt(len*42)+100&&V.Dot(feet-start,d)<len-.045f;j++){
                                MoveWalk(Vector2.up,1f/30);
                                if(j%280==0){Place();yield return null;}
                            }
                            distance+=V.ProjectOnPlane(feet-start,V.up).magnitude;
                            if(V.Distance(feet,route[i])>.26f){Debug.LogWarning($"[HanshinField] stopped leg {i} {feet:F3} target {route[i]:F3}");break;}
                            reached++;
                        }
                        Shot("18-walk-end");
                        Check(reached==route.Length-1,$"avatar {reached}/{route.Length-1} total {distance:F2}m");
                    }else Check(false,"station starting support");
                    StopWalk();
                }
            }
        }
        Close();yield return null;yield return null;
        Check(FindObjectsOfType<HanshinArchitecture>(true).Length==0,"field unloaded");
        Debug.Log("[HanshinField] failures="+fail);Application.Quit(fail==0?0:3);
    }
}
