using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    internal float TokyoRadius=>Radius;
    internal float TokyoSkin=>Skin;
}

public sealed partial class CourseScene {
    // Distances to the FIRST visible solid, measured directly in the generators.
    // They do not come from a cast against the collider being tested.
    IEnumerator TokyoContactChecks(string path,Action<bool,string> check,Action<string> shot){
        var tests=new List<(string name,float u,float n,float h,float du,float dn,float edge)>();
        tests.Add(("fuji-counter",17,281.6f,1.055f,0,1,1.792f));
        tests.Add(("fuji-right-door",-190.53f,276.63f,5.305f,0,1,1.836f));
        tests.Add(("fuji-stair-rail",-205.2f,281.1f,9.555f,1,0,2.2755f));
        tests.Add(("memorial-bench",198,281.12f,27.555f,0,1,1.155f));
        tests.Add(("main-canopy",-45.51f,301.7f,5.305f,1,0,2.0245f));
        for(int i=0;i<5;i++){
            tests.Add(("food-"+(62+i),132+9*i,255.05f,-4.195f,0,-1,1.283f));
            tests.Add(("table-"+i,132+9*i,259,-4.195f,0,1,1.389f));
        }
        foreach(int core in new[]{141,198}){
            tests.Add(("basement-rail-"+core,core-1.5f,276.57f,.055f,0,1,1.2615f));
            tests.Add(("stair-shaft-"+core,core-4.9f,282.62f,-4.195f,1,0,.9245f));
        }
        tests.Add(("video-entry",184.09f,269.6f,-4.195f,0,-1,.6975f));
        tests.Add(("family-bench",179.4f,267.112f,-4.195f,1,0,1.1745f));
        tests.Add(("diaper-station",179.44f,260.437f,-4.195f,1,0,1.1545f));
        // A ray below the drip tray sees the recessed machine at N=252.018.
        // An adult capsule first meets its exposed metal lip at waist level.
        tests.Add(("tea-tray",175.76f,253.33f,-4.195f,0,-1,253.33f-(252.149f+.349f*.5f)));
        tests.Add(("video-seat",190.7365f,253.59f,-4.195f,0,1,1.398f));
        // Right-hand turnstile centred 0.79m off axis, top plate is 1.88m long.
        tests.Add(("keio-gate",-42.6915f,449.88853f,10.02f,.0317788f,.9994949f,1.68f));
        tests.Add(("keio-station",-36.13128f,624.8626f,10.02f,.0357314f,.9993614f,1.68f));
        tests.Add(("west-gate",-403.13696f,263.21015f,8.88f,-.4997225f,-.8661856f,1.68f));
        tests.Add(("jr-station",-705.15859f,448.60231f,14.14f,-.2105515f,.9775828f,1.68f));
        V World(float u,float n,float h)=>new V(u*.999390827f-n*.034899497f,h,u*.034899497f+n*.999390827f);
        using(var w=new StreamWriter(Path.Combine(path,"contacts.csv"))){
            w.WriteLine("test,edge,travel,bodyRadius,skin,gap,error,slide,body,support,head,view,ok");
            foreach(var t in tests){
                ResetTokyoCar();
                V p=World(t.u,t.n,t.h),d=World(t.du,t.dn,0).normalized;
                if(!surface.Snap(p,out var start)||Mathf.Abs(p.y-start.y)>.095f){
                    check(false,"no approach "+t.name+" "+start);continue;
                }
                HanshinProofPose(start,d);
                bool clear=true,supported=true,head=true,view=true;
                float drift=0,progress=0;
                int steps=Mathf.CeilToInt((t.edge+1.2f)*60);
                for(int i=0;i<steps;i++){
                    MoveWalk(Vector2.up,1f/60);
                    clear&=surface.ClearBody(feet);
                    supported&=surface.Snap(feet,out var floor)&&Mathf.Abs(floor.y-feet.y)<.12f;
                    head&=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                    view&=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                    progress=V.Dot(feet-start,d);
                    drift=Mathf.Max(drift,Mathf.Abs(V.Dot(feet-start,V.Cross(d,V.up))));
                }
                float gap=t.edge-progress-surface.TokyoRadius;
                float residual=gap-surface.TokyoSkin;
                bool ok=clear&&supported&&head&&view&&Mathf.Abs(residual)<.035f&&drift<.06f&&progress>.15f;
                w.WriteLine(FormattableString.Invariant($"{t.name},{t.edge:F4},{progress:F5},{surface.TokyoRadius:F4},{surface.TokyoSkin:F4},{gap:F5},{residual:F5},{drift:F5},{clear},{supported},{head},{view},{ok}"));
                check(ok,$"contact {t.name} gap={gap:F4} residual={residual:F4} drift={drift:F4} clear={clear}/{supported}/{head}/{view} "+surface.TokyoContact(feet,d));
                if(!ok||t.name=="fuji-right-door"||t.name=="food-64"||t.name=="west-gate")shot("contact-"+t.name);
                yield return null;
            }
        }
    }

    IEnumerator TokyoCabins(string path,Action<bool,string> check,Action<string> shot){
        var doors=hanshin.Architecture.TokyoDoors;
        check(doors.Count==37,"lift landings "+doors.Count);
        var forward=new V(-.034899497f,0,.999390827f);
        using(var w=new StreamWriter(Path.Combine(path,"elevators.csv"))){
            w.WriteLine("bank,from,to,entry,blocked,changed,exit,clear,head,view,support,steps,ok");
            foreach(var origin in doors){
                ResetTokyoCar();
                int min=origin.bank==5?0:1, next=origin.level==6?min:origin.level+1;
                var destination=doors.Single(d=>d.bank==origin.bank&&d.level==next);
                V start=origin.Point(275.54f);
                if(!surface.Snap(start,out var p)||Mathf.Abs(start.y-p.y)>.12f){
                    check(false,"lift approach "+origin.bank+" "+origin.Level);continue;
                }
                HanshinProofPose(p,forward);
                bool clear=true,head=true,view=true,support=true;
                int step=0;
                void Tick(bool drive){
                    MoveWalk(drive?Vector2.up:Vector2.zero,1f/60,drive);
                    clear&=surface.ClearBody(feet);
                    head&=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                    view&=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                    support&=surface.Snap(feet,out var floor)&&Mathf.Abs(floor.y-feet.y)<.12f;
                    step++;
                }
                float Along()=>V.Dot(feet,forward);
                // Normal walking movement across the physical sill.
                for(int i=0;i<340&&Along()<280.23f;i++)Tick(true);
                bool entry=cabin==origin&&liftReady&&Along()>280.15f&&origin.travel>.999f;
                bool photograph=origin.bank==5&&(origin.level==6||origin.level==0)||origin.bank==1&&origin.level==2;
                if(photograph){shot($"lift-{origin.bank}-{origin.level}-in");yield return null;}
                bool called=entry&&TokyoLiftRequest(next),blocked=false;
                for(int i=0;i<189&&requestedCabin!=null;i++){
                    Tick(false);
                    if(origin.travel<.001f&&requestedCabin!=null)
                        blocked|=!surface.ClearBody(origin.Point(HanshinArchitecture.TokyoDoor.N));
                }
                bool swapped=called&&cabin==destination&&requestedCabin==null&&Mathf.Abs(feet.y-destination.h)<.03f;
                if(swapped){
                    for(int i=0;i<30;i++)Tick(false);
                    if(photograph){shot($"lift-{origin.bank}-{origin.level}-out");yield return null;}
                    for(int i=0;i<350&&Along()>275.24f;i++)Tick(true);
                }
                bool exit=swapped&&Along()<275.35f;
                bool ok=entry&&exit&&blocked&&clear&&head&&view&&support;
                w.WriteLine($"{origin.bank+1},{origin.Level},{destination.Level},{entry},{blocked},{swapped},{exit},{clear},{head},{view},{support},{step},{ok}");
                if(!ok){
                    shot("lift-issue-"+origin.bank+"-"+origin.level);
                    Debug.Log($"[TokyoIssue] car {origin.bank} {origin.Level} {feet:F3} {surface.TokyoContact(feet,exit?forward:-forward)}");
                }
                check(ok,$"Lift {origin.bank+1} {origin.Level}-{destination.Level} in={entry} barrier={blocked} changed={swapped} out={exit} clear={clear}/{head}/{view}/{support}");
                yield return null;
            }
        }
        ResetTokyoCar();
    }

    IEnumerator TokyoInteriorsWeather(string path,Action<string> shot,Action<bool,string> check){
        using(var w=new StreamWriter(Path.Combine(path,"gallery-weather.csv"))){
            w.WriteLine("spot,place,weather,period,covered,gain,head,view");
            foreach(var n in Enumerable.Range(18,ActiveWalkSpots.Length-18).Concat(new[]{9,10,11})){
                Travel(n);yield return null;
                foreach(var weatherTime in new[]{(2,1),(3,3)}){
                    weather=weatherTime.Item1;hanshinClimate.SetWeather(weather,true);
                    hanshinClimate.SetTime(weatherTime.Item2,true);
                    MoveWalk(Vector2.zero,0);Place();yield return null;
                    var head=walker.Model.HeadBone.transform.position;
                    bool cover=hanshin.Architecture.Sheltered(head);
                    float gain=walker.WeatherCoat.FaceLight.Gain;
                    bool clear=surface.WingHeadClear(head),view=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                    w.WriteLine(FormattableString.Invariant($"{n},{ActiveWalkSpots[n].en},{weather},{weatherTime.Item2},{cover},{gain:F4},{clear},{view}"));
                    check(clear&&view&&walkSpot==n,"climate spot "+n+" "+weather+" roof="+cover);
                    shot($"gallery-{n}-{weather}");
                }
            }
        }
        weather=0;hanshinClimate.SetWeather(0,true);hanshinClimate.SetTime(1,true);
    }
}
