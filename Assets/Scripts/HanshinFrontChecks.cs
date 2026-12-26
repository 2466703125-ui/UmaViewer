using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

internal sealed partial class SapporoWalkSurface {
    internal void FrontGrid(string dir){
        using(var file=new BinaryWriter(File.Create(Path.Combine(dir,"grade.bin")))){
            for(int j=0;j<=340;j++)for(int i=0;i<=1360;i++){
                var p=HanshinCoord(i*.25f,164+j*.25f,5.01f);
                if(!world.Raycast(p,V.down,out var hit,10,Floors,QueryTriggerInteraction.Ignore)){
                    file.Write(-80f);file.Write(0f);continue;
                }
                file.Write(Clear(hit.point,Walls)?hit.point.y:hit.point.y-40);
                var o=hit.point+V.up*.09f;
                file.Write(world.Raycast(o,V.up,out var roof,9f,Floors|Walls,QueryTriggerInteraction.Ignore)?roof.distance+.09f:10f);
            }
        }
    }
}
public sealed partial class CourseScene {
    internal IEnumerator HanshinFrontChecks(){
        testing=true;
        string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Views","Front");
        Directory.CreateDirectory(dir);
        if(!HanshinNativeActive||!hanshin.Architecture||!hanshin.Architecture.Nigawa){Debug.LogError("[Front] no live field");Application.Quit(3);yield break;}
        using(var ph=new SapporoWalkSurface(hanshin,gateObject,startObject))ph.FrontGrid(dir);
        int failures=0;
        void Check(bool ok,string label){
            if(!ok){failures++;Debug.LogError("[Front] FAIL "+label);}
            else Debug.Log("[Front] PASS "+label);
        }
        V C(float u,float n,float y=0)=>SapporoWalkSurface.HanshinCoord(u,n,y);
        V U=C(1,0),N=C(0,1);
        Debug.Log($"[Front] goal={V.Dot(goal,U)}/{V.Dot(goal,N)} focus={V.Dot(hanshin.StandFocus,U)}/{V.Dot(hanshin.StandFocus,N)}");
        bool fast=Environment.GetCommandLineArgs().Contains("-front-fast");
        var paths=new Dictionary<string,V[]>();
        var blocks=new List<(string name,V p,V d,float lo,float hi)>();
        void Route(string label,params V[] pts){paths.Add(label,pts);}
        void StopAt(string label,float u,float n,float h,V d,float expected,float margin=.21f){
            blocks.Add((label,C(u,n,h),d,expected-margin,expected+margin));
        }
        Route("terrace",C(19,206),C(142,206),C(242,206),C(277,206,.1f));
        Route("barrier-east",C(69,193),C(159,193));
        Route("barrier-west",C(174,193),C(243,193));
        Route("seats-east",C(20,214,.87f),C(143,214,.5f));
        Route("seats-west",C(195,213.35f,.27f),C(268,213.35f,.32f));
        Route("turf",C(71,170,-1.7f),C(206,170),C(309,170));
        Route("promenade",C(151,206),C(132,206),C(132,193),C(162,193),C(162,206));
        Route("east-way",C(157.93f,207),C(157.5f,238.32f,2.78f));
        Route("west-way",C(179.67f,207),C(180.9f,238.34f,2.78f));
        Route("sky-bridge",C(157.51f,238.3f,2.78f),C(180.88f,238.3f,2.78f));
        Route("post-east",C(150.24f,205),C(149.96f,233.8f,-2.43f));
        Route("post-centre",C(168.91f,204),C(169.11f,233.79f,-2.41f));
        Route("post-west",C(187.33f,204),C(188.91f,232.76f,-2.26f));
        StopAt("east-gate",149.93f,230,-1.91f,N,4.39f,.17f);
        Route("centre-open",C(169.1f,230,-1.90f),C(169.16f,244,-3.47f));
        StopAt("west-gate",188.83f,229,-1.81f,N,4.50f,.18f);
        foreach(var r in new[]{("east",63.46f,222.57f),("middle",116.9f,223.60f),("west",222.05f,221.29f),("far",275.15f,218.35f)}){
            Route("entry-"+r.Item1,C(r.Item2,207),C(r.Item2,r.Item3-.92f,-.36f));
            // 3.30 m to jamb, 262 mm proud of jamb, then body radius and skin.
            StopAt("door-"+r.Item1,r.Item2,r.Item3-3.3f,.23f,N,2.74f,.125f);
        }
        foreach(var r in new[]{("east",150f,146.92f,153.29f),("main",169f,162.8f,175.24f),("west",188f,185.17f,191.42f)}){
            float y=r.Item2==188?-1.05f:-.94f;
            StopAt(r.Item1+"-left",r.Item2,223,y,-U,r.Item2-r.Item3-.31f);
            StopAt(r.Item1+"-right",r.Item2,223,y,U,r.Item4-r.Item2-.31f);
        }
        Route("winner",C(249.38f,193),C(266.7f,193),C(266.7f,199.91f),C(249.38f,199.91f));
        Route("winner-apron",C(249,206),C(276,206,.1f));
        Route("winner-line",C(254.86f,187.4f),C(254.86f,199.95f));
        Route("return",C(264,193),C(264,187),C(254,187));
        Route("service",C(283.61f,209),C(302,209));
        for(int j=0;j<7;j++){
            float u=287.32f+j*2.78f,entry=212.88f-.119f*j;
            Route("bay-"+(j+1),C(u,209),C(u+.18f,entry+3.24f));
            StopAt("divider-"+(j+1),u-1.38f,209,0,N,entry-209-.31f);
        }
        StopAt("divider-8",305.38f,209,0,N,2.78f);
        StopAt("east-chair",94,213,.53f,N,3.64f,.16f);
        StopAt("west-chair",237,211.4f,.12f,N,4.08f,.16f);
        Route("rostrum",C(258.59f,194),C(258.59f,201.17f,.155f));
        StopAt("flower-border",253.45f,198,0,N,3.2f,.21f);
        StopAt("rostrum-light",254.4f,198,0,N,2.53f,.24f);
        StopAt("winner-inner",249.5f,194.3f,0,-U,2.23f,.14f);
        StopAt("winner-post",242,194.30f,.02f,U,2.67f,.16f);
        StopAt("east-hand",157.83f,222,1.29f,-U,2.79f,.22f);
        StopAt("west-hand",180f,222,1.26f,U,3.22f,.24f);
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
                Place();hanshin.Architecture.UpdateDetail(cam.transform.position);hanshinClimate.SyncCamera();hanshin.Nature?.UpdateForCamera(cam,true);frames.Draw();
                var t=frames.Capture();File.WriteAllBytes(Path.Combine(dir,name+".png"),t.EncodeToPNG());Destroy(t);
            }
            void Eye(string name,V p,V q,float fov){
                focus=q;V d=q-p;radius=d.magnitude;d.Normalize();
                yaw=Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;pitch=-Mathf.Asin(d.y)*Mathf.Rad2Deg;
                cam.fieldOfView=fov;Shot(name);
            }
            Eye("01-homestretch",C(208f,162f,3.33f),C(166f,221f,6.75f),40);yield return null;
            Eye("02-front",C(167.5f,175f,4.1f),C(168f,226f,12.9f),55);yield return null;
            Eye("03-axis",C(168.5f,198f,3.2f),C(168.6f,234f,6.45f),64);yield return null;
            Eye("04-apron",C(147.44f,206f,2.76f),C(217f,212.4f,4.7f),59);yield return null;
            Eye("05-east",C(95f,182.3f,3.2f),C(64f,223f,7.75f),59);yield return null;
            Eye("06-west",C(252f,182.6f,3.34f),C(274f,221f,6.56f),59);yield return null;
            Eye("07-above",C(182f,179f,77f),C(169f,216f,0f),63);yield return null;
            Eye("08-stairs",C(191f,208f,3.11f),C(188f,234f,5.84f),59);yield return null;
            Eye("09-upper",C(169.3f,231.5f,6.9f),C(170.1f,174f,2.4f),59);yield return null;
            Eye("10-trackside",C(209f,189f,2.75f),C(172.9f,183f,1.62f),59);yield return null;
            Eye("11-rail",C(224f,179.67f,2.21f),C(274f,184.1f,2.04f),59);yield return null;
            Eye("12-seats",C(268.63f,215.15f,3.66f),C(245f,218.3f,2.89f),59);yield return null;
            Eye("13-aisle",C(85.1f,215.18f,2.71f),C(112f,216.3f,2.54f),59);yield return null;
            Eye("14-window",C(131f,217f,5.15f),C(86f,226f,12f),59);yield return null;
            Eye("15-crown",C(249f,161f,40f),C(176f,222f,21f),59);yield return null;
            Eye("16-turn",C(319f,209f,5.63f),C(256f,213f,4.04f),59);yield return null;
            Eye("17-top",C(177f,213f,23f),C(174f,219f,1.66f),59);yield return null;
            Eye("18-line",C(201f,160f,2.47f),C(175f,214f,5.52f),36);yield return null;
            Eye("19-winner",C(244f,175f,6.04f),C(258.7f,193.55f,1.52f),45);yield return null;
            Eye("20-garden",C(250.22f,199.9f,1.59f),C(268f,186f,0.94f),59);yield return null;
            Eye("21-arc",C(295f,182f,31.85f),C(264f,199f,0f),51);yield return null;
            Eye("22-walk",C(245f,204.75f,1.52f),C(273f,202.6f,1.45f),59);yield return null;
            Eye("23-boxes",C(278f,206.01f,2f),C(299f,217f,1.56f),59);yield return null;
            Eye("24-chute",C(168.7f,222f,0.71f),C(169.12f,235f,1.05f),59);yield return null;
            Eye("25-slip",C(157.8f,214.76f,2.07f),C(157.2f,236f,4.64f),59);yield return null;
            Eye("26-westdoor",C(220.92f,211.5f,1.87f),C(222.95f,221.38f,1.81f),59);yield return null;
            Eye("27-eastdoor",C(60.72f,212.58f,2.22f),C(63.68f,227.43f,2.28f),59);yield return null;
            Eye("28-gates",C(277f,214.5f,2.9f),C(267f,227f,4.3f),59);yield return null;
            Eye("29-verge",C(92f,191f,1.66f),C(119f,189f,1.15f),59);yield return null;
            Eye("30-westhigh",C(274f,200f,48f),C(254f,201f,0f),52);yield return null;
            Eye("31-seatdetail",C(124.69f,217.19f,2.51f),C(134.47f,219.81f,1.25f),59);yield return null;
            Eye("32-turf",C(263f,156f,1.76f),C(226f,181.57f,0.93f),59);yield return null;
            Eye("33-panels",C(197.04f,181f,11f),C(166.94f,232.5f,7.97f),37);yield return null;
            Eye("34-rise",C(157.7f,238.08f,4.37f),C(157.9f,214f,2.16f),59);yield return null;
            Eye("35-apron2",C(237f,205.8f,2.43f),C(191f,208.37f,1.8f),59);yield return null;
            Eye("36-backtrack",C(277f,188f,2.13f),C(256f,197f,1.21f),59);yield return null;
            hanshinClimate.SetTime(2,true);hanshinClimate.SetWeather(0,true);
            Eye("37-twilight",C(202f,157f,8f),C(165f,227f,12f),51);yield return null;
            hanshinClimate.SetTime(3,true);hanshinClimate.SetWeather(2,true);
            Eye("38-rain",C(208f,162f,3.33f),C(166f,221f,6.75f),40);yield return null;
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(3,true);
            Eye("39-winter",C(191f,208f,3.11f),C(188f,234f,5.84f),59);yield return null;
            hanshinClimate.SetTime(1,true);hanshinClimate.SetWeather(0,true);
            if(CanUseLocalRunnerForProof())ToggleWalk();
            Check(walking&&walker!=null&&walker.Animated&&surface!=null,"local animated avatar");
            if(walking&&walker!=null&&surface!=null){
                var circuit=new List<V>{
                    C(21,206),C(157.93f,206),C(157.5f,238.32f,2.78f),C(180.9f,238.34f,2.78f),
                    C(179.67f,207),C(179.67f,205),C(188.1f,205),C(188.91f,232.76f,-2.26f),C(187.33f,204),
                    C(168.91f,204),C(169.11f,233.79f,-2.41f),C(168.91f,204),C(150.24f,204),C(149.96f,233.8f,-2.43f),
                    C(150.24f,205),C(277,206,.1f),C(227,206),C(227,193),C(211,193),C(211,206),
                    C(62,206),C(62,193),C(132,193),C(132,206),C(21,206)
                };
                var runs=new Dictionary<string,V[]>{{"circuit",circuit.ToArray()}};
                if(!fast)foreach(var pair in paths)
                    runs.Add(pair.Key,pair.Value.Concat(pair.Value.Reverse().Skip(1)).ToArray());
                using(var file=new StreamWriter(Path.Combine(dir,"avatar.csv"))){
                    file.WriteLine("run,frame,leg,u,n,height,clear,supported,distance,speed,headClear,viewClear,follow,headY");
                    foreach(var pair in runs){
                        V[] route=pair.Value;
                        float distance=0,rise=0;int count=0,bad=0,legs=0,heads=0,cuts=0;
                        if(surface.Snap(route[0],out V first)){
                            HanshinProofPose(first,U);
                            for(int i=1;i<route.Length;i++){
                                V d=V.ProjectOnPlane(route[i]-feet,V.up);float len=d.magnitude;d.Normalize();
                                V start=feet;HanshinProofPose(feet,d);pace.Shift(0);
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
                                    if(pair.Key=="circuit"&&j==(len<5?8:54)){
                                        Shot("route-"+i.ToString("000"));yield return null;
                                    }
                                    if(pair.Key!="circuit"&&i==1&&j==55)Shot("visit-"+pair.Key);
                                    if(pair.Key.StartsWith("post-")&&i==1&&j==298)Shot("bottom-"+pair.Key);
                                }
                                if(V.Distance(feet,route[i])>.214f){
                                    Debug.LogError($"[Front] stopped {pair.Key} leg {i} at {V.Dot(U,feet):F3}/{V.Dot(N,feet):F3}/{feet.y:F3}");
                                    break;
                                }
                                legs++;
                            }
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
                                if(!ok&&support)Debug.Log($"[Front] contact {block.name} frame={t} u={V.Dot(U,feet):F3} n={V.Dot(N,feet):F3} h={feet.y:F3} support={floorPoint.y:F3}");
                                support&=ok;
                                head&=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                                view&=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                                if(t>=112)drift+=V.Distance(feet,prev);
                            }
                            advance=V.Dot(feet-from,block.d);
                            {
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
        Debug.Log("[Front] failures="+failures);Application.Quit(failures==0?0:3);
    }
}
