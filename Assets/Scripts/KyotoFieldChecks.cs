using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using V=UnityEngine.Vector3;

public sealed partial class CourseScene {
    IEnumerator KyotoVaultChecks(string root,string dir,Action<bool,string> expect,Action<string> shot,bool rates){
        float F(string t)=>float.Parse(t,CultureInfo.InvariantCulture);
        using(var csv=new StreamWriter(Path.Combine(dir,"vaults.csv")))
        using(var trace=new StreamWriter(Path.Combine(dir,"vault-frames.csv"))){
            csv.WriteLine("target,side,hz,mode,launch,peak,margin,land,body,head,view,accepted,grounded,ok");
            trace.WriteLine("target,side,hz,mode,frame,along,x,y,z,jump,body,head,view");
            foreach(var folder in new[]{"Rails","Hedges"})
            foreach(var line in File.ReadLines(Path.Combine(root,folder,"jumps.csv")).Skip(1).Where(s=>s.Length>1)){
                var a=line.Split(',');
                V point=new V(F(a[1]),F(a[2]),F(a[3]));
                float half=.5f*F(a[7]),height=F(a[6]);
                bool tall=a[9]=="tall";
                foreach(int hz in rates?new[]{30,60,120}:new[]{60})
                foreach(int side in new[]{1,-1})
                foreach(var mode in tall?new[]{"stop"}:hz==60?new[]{"stop","jog","left","right"}:new[]{"stop","jog"}){
                    V d=new V(F(a[4]),0,F(a[5])).normalized*side;
                    float Along()=>V.Dot(feet-point,d);
                    float tilt=mode=="left"?-12:mode=="right"?12:0;
                    V course=Quaternion.AngleAxis(tilt,V.up)*d;
                    string id=$"{a[0]},{side},{hz},{mode}";
                    float step=1f/hz;
                    bool jog=mode!="stop";
                    var approach=point-course*(half+(jog?3.18f:1.56f));
                    // The Mound is only 0.61 m from a parallel rail. A long
                    // diagonal through its centre would start inside that rail.
                    // Approach its open shoulder, keeping the full 12° input.
                    bool nearRail=a[0]=="Mound"&&side*tilt<0;
                    if(nearRail)approach=point-course*2.04f+new V(.14831f,0,.98894f)*.25f;
                    if(!surface.Snap(approach,out var start)){
                        expect(false,"no approach "+id);csv.WriteLine(id+",,,,,,,,,,False");continue;
                    }
                    HanshinProofPose(start,course);
                    if(jog)pace.Shift(0);
                    bool attempted=false,accepted=false,lift=false,landed=false,photo=false;
                    int bad=0,heads=0,views=0,contact=0;
                    float launch=0,peak=0,margin=99;
                    for(int i=0;i<4*hz;i++){
                        if(!attempted&&(jog?Along()>=-half-(nearRail?.88f:1.75f):contact>=hz/6)){
                            launch=Along();attempted=true;accepted=TryWalkJump(Vector2.up);
                        }
                        float last=Along();
                        MoveWalk(Vector2.up,step);Place();
                        if(!attempted&&Mathf.Abs(Along()-last)<.005f*step)contact++;else contact=0;
                        var j=walker.Jump;
                        var body=feet+V.up*j.Height;
                        bool good=surface.ClearBody(body),head=surface.WingHeadClear(walker.Model.HeadBone.transform.position);
                        bool view=surface.WingViewClear(focus,WalkRotation*V.back,radius);
                        if(!good)bad++;if(!head)heads++;if(!view)views++;
                        trace.WriteLine($"{id},{i},{Along():F4},{body.x:F4},{body.y:F4},{body.z:F4},{j.Height:F4},{good},{head},{view}");
                        if(j.Airborne){
                            lift=true;peak=Mathf.Max(peak,j.Height);
                            if(Mathf.Abs(Along())<=half+.016f)margin=Mathf.Min(margin,body.y-point.y-height);
                            if(!photo&&hz==60&&side==1&&!jog&&j.Progress>=.51f){
                                shot("vault-"+a[0]);photo=true;
                                if(!tall){
                                    // A second eye at right angles makes the shoe gap
                                    // legible. Restore the live follow camera immediately.
                                    var saved=(focus,yaw,pitch,radius,cam.fieldOfView,lookOffset);
                                    lookOffset=Vector2.zero;
                                    focus=point+V.up*1.57f;
                                    yaw=heading+78;pitch=3;radius=5.6f;cam.fieldOfView=42;
                                    shot("side-"+a[0]);
                                    (focus,yaw,pitch,radius,cam.fieldOfView,lookOffset)=saved;
                                    Place();
                                }
                            }
                        }else if(lift){landed=true;break;}
                        if(i%96==0)yield return null;
                    }
                    bool grounded=surface.Snap(feet,out var ground)&&V.Distance(feet,ground)<.095f;
                    bool passed=tall?Along()<-half:Along()>half+.15f&&peak>height&&margin>=-.018f&&margin<99;
                    if(tall)margin=0;
                    bool ok=attempted&&accepted&&landed&&grounded&&passed&&bad+heads+views==0&&
                        launch<-half&&(jog||launch>-half-.96f);
                    csv.WriteLine($"{id},{launch:F3},{peak:F3},{margin:F3},{Along():F3},{bad},{heads},{views},{accepted},{grounded},{ok}");
                    expect(ok,$"vault {id} takeoff={launch:F2} peak={peak:F2} margin={margin:F2} end={Along():F3} body/head/view={bad}/{heads}/{views} accepted={accepted} landed={landed} grounded={grounded}"+
                        (ok?"":" "+surface.TokyoContact(feet,d)));
                    yield return null;
                }
            }
        }
    }
}
